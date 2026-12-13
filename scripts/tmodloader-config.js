'use strict';

const fs = require('fs');
const path = require('path');
const os = require('os');
const { execFileSync } = require('child_process');

function readConfiguredTModLoaderPath(configPath) {
  if (!fs.existsSync(configPath)) {
    return undefined;
  }

  const contents = fs.readFileSync(configPath, 'utf8').replace(/<!--[\s\S]*?-->/g, '');
  const match = contents.match(/<TModLoaderPath>([\s\S]*?)<\/TModLoaderPath>/);
  if (!match || !match[1].trim()) {
    return undefined;
  }

  return match[1].trim()
    .replace(/&quot;/g, '"')
    .replace(/&apos;/g, "'")
    .replace(/&gt;/g, '>')
    .replace(/&lt;/g, '<')
    .replace(/&amp;/g, '&');
}

function findDevelopmentDotnet() {
  const isWindows = process.platform === 'win32';
  const executable = isWindows ? 'dotnet.exe' : 'dotnet';
  const pathKey = Object.keys(process.env).find((key) => key.toUpperCase() === 'PATH') || 'PATH';
  const roots = [
    process.env[`DOTNET_ROOT_${process.arch.toUpperCase()}`],
    process.env.DOTNET_ROOT,
    ...(process.env[pathKey] || '').split(path.delimiter).filter(Boolean),
    path.join(os.homedir(), '.dotnet'),
  ];
  if (isWindows) {
    for (const directory of [process.env.ProgramFiles, process.env['ProgramFiles(x86)']].filter(Boolean)) {
      roots.push(path.join(directory, 'dotnet'));
    }
  } else {
    roots.push('/usr/local/share/dotnet', '/usr/local/share/dotnet/x64', '/usr/share/dotnet', '/usr/lib/dotnet');
  }

  const checked = new Set();
  for (const root of roots.filter(Boolean)) {
    try {
      const candidate = fs.realpathSync(path.join(root.replace(/^"|"$/g, ''), executable));
      if (checked.has(candidate)) continue;
      checked.add(candidate);
      const options = { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], timeout: 5000, windowsHide: true };
      const sdks = execFileSync(candidate, ['--list-sdks'], options);
      if (!/^8\.\d+\.\d+(?:-\S+)?\s+\[/m.test(sdks)) continue;
      const runtimes = execFileSync(candidate, ['--list-runtimes'], options);
      if (!/^Microsoft\.NETCore\.App 8\./m.test(runtimes)) continue;
      // tML checks the first working dotnet from PATH and then requires SDK 8.
      // An installation containing only SDK 10 must not hide a later SDK 8 host.
      execFileSync(candidate, ['--version'], options);
      let architecture;
      try {
        const info = execFileSync(candidate, ['--info'], options);
        architecture = info.match(/(?:Architecture|架构):\s*(x64|arm64|x86)\b/i)?.[1].toUpperCase();
      } catch {
        // The generic root and absolute host path still work without this optional label.
      }
      return { program: candidate, architecture };
    } catch {
      // Missing hosts, runtime-only installations and failed probes use the next root.
    }
  }
  return undefined;
}

function tModLoaderLaunchOptions(tModLoaderPath) {
  const isMacOS = process.platform === 'darwin';
  const isWindows = process.platform === 'win32';
  const runtimeDirectories = isMacOS && process.arch === 'arm64'
    ? ['dotnet_arm64', 'dotnet']
    : ['dotnet'];
  const bundledRuntime = runtimeDirectories
    .map((directory) => path.join(tModLoaderPath, directory, isWindows ? 'dotnet.exe' : 'dotnet'))
    .find(fs.existsSync);
  const developmentDotnet = findDevelopmentDotnet();
  const pathKey = Object.keys(process.env).find((key) => key.toUpperCase() === 'PATH') || 'PATH';
  const inheritedPath = process.env[pathKey] || '';
  const launchEnvironment = {};
  const searchDirectories = [];
  if (developmentDotnet) {
    const root = path.dirname(developmentDotnet.program);
    searchDirectories.push(root);
    launchEnvironment.DOTNET_ROOT = root;
    launchEnvironment.DOTNET_HOST_PATH = developmentDotnet.program;
    if (developmentDotnet.architecture) {
      launchEnvironment[`DOTNET_ROOT_${developmentDotnet.architecture}`] = root;
    }
  }
  const options = {
    // 开发启动优先使用具备 SDK 8 与运行时 8 的 host，缺少时回退到游戏运行时。
    program: developmentDotnet?.program || bundledRuntime || 'dotnet',
    args: [path.join(tModLoaderPath, 'tModLoader.dll')],
    cwd: tModLoaderPath,
  };

  // -nosteam 的专用服务器不会通过 Steam API 定位创意工坊。
  // Steam 安装目录为 steamapps/common/tModLoader，订阅目录为 steamapps/workshop。
  const workshopDirectory = path.resolve(tModLoaderPath, '..', '..', 'workshop');
  if (fs.existsSync(workshopDirectory)) {
    options.args.push('-steamworkshopfolder', workshopDirectory);
  }

  if (isMacOS) {
    const nativeLibraryPath = path.join(tModLoaderPath, 'Libraries', 'Native', 'OSX');
    launchEnvironment.DYLD_LIBRARY_PATH = [nativeLibraryPath, process.env.DYLD_LIBRARY_PATH].filter(Boolean).join(path.delimiter);
    launchEnvironment.VK_ICD_FILENAMES = path.join(nativeLibraryPath, 'MoltenVK_icd.json');
  } else if (isWindows) {
    const nativeLibraryPath = path.join(tModLoaderPath, 'Libraries', 'Native', 'Windows');
    searchDirectories.push(nativeLibraryPath);
  }
  if (searchDirectories.length) {
    launchEnvironment[pathKey] = [...searchDirectories, inheritedPath].filter(Boolean).join(path.delimiter);
  }
  if (Object.keys(launchEnvironment).length) options.env = launchEnvironment;

  return options;
}

module.exports = { readConfiguredTModLoaderPath, tModLoaderLaunchOptions };
