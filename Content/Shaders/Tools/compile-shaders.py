#!/usr/bin/env python3
"""Compile the required D3D9 Effects used by tModLoader/FNA, or check their source hashes."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def process_effect(parser, args, directory, effect_name, compiler=None):
    source = directory / f"{effect_name}.fx"
    output = directory / f"{effect_name}.fxc"
    manifest = directory / f"{effect_name}.fxc.json"
    source_hash = sha256(source)
    techniques = re.findall(r"^technique\s+(\w+)\b", source.read_text(encoding="utf-8"), re.MULTILINE)

    if args.check:
        for required in (output, manifest):
            if not required.is_file():
                parser.error(f"{required.name} is missing. Compile {source.name} first.")
        try:
            metadata = json.loads(manifest.read_text(encoding="utf-8"))
        except ValueError as error:
            parser.error(f"Invalid manifest {manifest.name}: {error}")
        if metadata.get("disable_preshaders") is not True:
            parser.error(f"{output.name} must be recompiled with preshaders disabled (/Op).")
        if metadata.get("source_sha256") != sha256(source):
            parser.error(f"{source.name} changed. Recompile before building the mod.")
        if metadata.get("bytecode_sha256") != sha256(output):
            parser.error(f"{output.name} differs from {manifest.name}. Recompile {source.name}.")
        if metadata.get("techniques") != techniques:
            parser.error(f"The technique list in {source.name} differs from {manifest.name}.")
        print(f"Verified {source.name}: {len(techniques)} techniques; source and bytecode match the manifest.")
        return 0

    prefix = [args.wine] if args.wine else []
    # Relative paths work both in native FXC and in Wine's mapped current directory.
    # Compile to a temporary file so a failed compile preserves the working resource.
    with tempfile.TemporaryDirectory(prefix="shader-build-", dir=directory) as temporary:
        target = Path(temporary) / output.name
        # FNA's legacy Effect path needs GPU sin/cos; FXC preshaders can produce
        # different uniform-only trigonometry on MojoShader. /Op disables them.
        command = prefix + [str(compiler), "/nologo", "/T", "fx_2_0", "/O3", "/Op", "/Fo",
                            str(target.relative_to(directory)), source.name]
        result = subprocess.run(command, cwd=directory, check=False)
        if result.returncode:
            print(f"FXC failed while compiling {source.name} (exit code {result.returncode}).", file=sys.stderr)
            return result.returncode
        if not target.is_file() or target.stat().st_size < 16:
            parser.error(f"FXC returned without producing a valid {output.name}.")
        # FEFF0901 is the D3D9 Effect container, accepted by FNA's MojoShader.
        if target.read_bytes()[:4] != bytes.fromhex("0109fffe"):
            parser.error(f"Unexpected format in {output.name}. Use fx_2_0, not DXIL, SPIR-V, or MGFX.")
        if sha256(source) != source_hash:
            parser.error(f"{source.name} changed during compilation. Run the compiler again.")
        target.replace(output)

    metadata = {
        "target": "fx_2_0",
        "pixel_shader": "ps_3_0",
        "disable_preshaders": True,
        "source_sha256": source_hash,
        "bytecode_sha256": sha256(output),
        "techniques": techniques,
    }
    manifest.write_text(json.dumps(metadata, indent=2, ensure_ascii=True) + "\n", encoding="utf-8")
    print(f"Compiled {len(techniques)} techniques to {output.name} ({output.stat().st_size} bytes).")
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--fxc", default=os.environ.get("FXC"), help="Path to Microsoft's fxc.exe")
    parser.add_argument("--wine", default=os.environ.get("WINE"), help="Optional Wine executable on macOS/Linux")
    parser.add_argument("--check", action="store_true", help="Check the shipped bytecode against its source and manifest")
    parser.add_argument("--effect", choices=("SpriteEffects", "ArenaBoundary"),
                        help="Select one Effect; by default both required Effects are processed")
    args = parser.parse_args()
    directory = Path(__file__).resolve().parents[1] / "Effects"
    effect_names = [args.effect] if args.effect else ["SpriteEffects", "ArenaBoundary"]
    for effect_name in effect_names:
        source = directory / f"{effect_name}.fx"
        if not source.is_file():
            parser.error(f"Required shader source {source.name} is missing: {source}")

    compiler = None
    if not args.check:
        compiler = args.fxc or shutil.which("fxc")
        if not compiler and os.name == "nt":
            sdk = Path(os.environ.get("ProgramFiles(x86)", "C:/Program Files (x86)"))
            candidates = sorted(sdk.glob("Windows Kits/10/bin/*/x64/fxc.exe"))
            compiler = str(candidates[-1]) if candidates else None
        if not compiler:
            parser.error("Install the Windows SDK and pass --fxc PATH. On macOS/Linux also pass --wine PATH.")
        if Path(compiler).is_file():
            compiler = str(Path(compiler).resolve())
        if args.wine and Path(args.wine).is_file():
            args.wine = str(Path(args.wine).resolve())

    for effect_name in effect_names:
        result = process_effect(parser, args, directory, effect_name, compiler)
        if result:
            return result
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, ValueError) as error:
        print(f"Shader build failed: {error}", file=sys.stderr)
        sys.exit(1)
