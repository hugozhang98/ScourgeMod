// Positions are in world pixels relative to the arena center. The mesh only
// limits overdraw. The shader measures the true circle, including between vertices.
float4x4 uTransform;
float2 uPlayer;
float4 uCoreColor; // straight RGB and coverage of the line at the arena radius
float4 uShape; // radius, influence distance, width scale, time in seconds
float3 uResponse; // sensitivity, maximum outward travel, pixel grid size (0 = smooth)

struct VertexOutput {
    float4 position : POSITION0;
    float4 color : COLOR0;
    float2 offset : TEXCOORD0;
};

VertexOutput ArenaVS(float4 position : POSITION0, float4 color : COLOR0) {
    VertexOutput output;
    output.position = mul(float4(position.xy, 0.0, 1.0), uTransform);
    output.color = color;
    output.offset = position.xy;
    return output;
}

float Glow(float x) {
    return exp2(-1.442695 * x * x);
}

float Mist(float2 rim, float travel, float t) {
    // Use continuous coordinates on the circle so the mist has no angle seam.
    // All frequencies loop over 100 seconds, matching the client clock.
    const float tau = 6.28318530718;
    float soft = 0.52
        + 0.25 * sin(dot(rim, float2(0.019, 0.035)) - t * (tau * 0.26))
        + 0.14 * cos(dot(rim, float2(-0.057, 0.074)) + t * (tau * 0.39))
        + 0.085 * sin(dot(rim, float2(0.143, 0.171)) + t * (tau * 0.22));
    float phase = frac(t * 0.52
        + 0.16 * sin(dot(rim, float2(-0.022, 0.019)) + t * (tau * 0.08))
        + 0.03 * sin(dot(rim, float2(0.061, 0.068)) - t * (tau * 0.16)));
    float plume = 0.09 + phase * 0.55;
    float cloud = Glow(travel / (0.35 * (0.68 + soft)))
        + 0.52 * Glow((travel - plume) / 0.133) * sin(phase * 3.141593);
    return cloud * soft * 0.62 * (1.0 - smoothstep(0.75, 1.0, travel));
}

// Repeat in groups of four so the half- and quarter-frequency motifs also
// join at the polar seam. x in each pattern is outward travel in [0,1].
static const float Tau = 6.28318530718;
float Cells(float2 rim, float pitch) {
    float groups = max(1.0, floor(uShape.x * (0.25 * Tau) / pitch + 0.5));
    return atan2(rim.y, rim.x) * (4.0 / Tau) * groups;
}

float Stroke(float d, float halfWidth) {
    return 1.0 - smoothstep(0.55 * halfWidth, 1.35 * halfWidth, abs(d));
}

float SmoothUnion(float a, float b, float k) {
    float h = saturate(1.0 - abs(a - b) / k);
    return min(a, b) - 0.25 * k * h * h;
}

float4 BloodBand(float2 rim, float x, float t, float3 dye) {
    // A sliding film stretches into thin necks, rounded lobes and free beads.
    float v = Cells(rim, 76.0) - 0.28 * t;
    float id = floor(v);
    float pulse = sin(Tau * (0.25 * id + 0.37 * t));
    float end = 0.38 + 0.14 * pulse + 0.09 * cos(Tau * (0.5 * id - 0.22 * t));
    float y = (frac(v) - 0.5) * 0.53 + 0.042 * sin(10.0 * x + Tau * (0.25 * id - t * 0.31));
    float film = x - 0.13 - 0.049 * sin(Tau * (1.5 * v + t * 0.11));
    float neck = max(abs(y) - 0.023 - 0.038 * (1.0 - x), x - end);
    float bulb = length(float2(x - end, y)) - 0.087 - 0.022 * pulse;
    float d = SmoothUnion(film, SmoothUnion(neck, bulb, 0.061), 0.16);
    float drop = frac(0.58 * t + 0.25 * id);
    float2 bead = float2(x - end - drop * drop * 0.46, y - 0.028 * drop);
    d = SmoothUnion(d, length(bead) - 0.041 * sin(3.141593 * drop), 0.035);
    float body = 1.0 - smoothstep(-0.006, 0.006, d);
    float wet = Stroke(d + 0.024, 0.009) * smoothstep(-0.02, 0.05, -y)
        * (1.0 - smoothstep(0.16, 0.22, abs(y)));
    float3 pigment = dye * (0.30 + 0.65 * smoothstep(0.0, 0.12, -d)) + 0.73 * wet;
    return float4(pigment * body + dye * 0.22 * Glow(d / 0.046), body);
}

float4 CyberBand(float2 rim, float x, float t, float3 dye) {
    float v = Cells(rim, 96.0);
    float y = frac(v) - 0.5;
    float scan = Glow((frac(v * 0.25 - 0.38 * t) - 0.5) / 0.12);
    float ticks = Stroke(frac(8.0 * v) - 0.5, 0.086) * Stroke(x - 0.14, 0.043 + 0.055 * step(0.4, abs(y)));
    float trace = 0.35 + 0.103 * saturate(8.0 * (abs(y) - 0.18));
    float circuit = Stroke(x - trace, 0.009) * step(abs(y), 0.44);
    float rail = Stroke(x - 0.24, 0.009) + Stroke(x - 0.54, 0.017) * step(abs(y), 0.39);
    float bars = Stroke(x - 0.66, 0.046) * step(0.24, frac(6.0 * v)) *
        step(0.52, frac(0.25 * floor(v * 6.0) + floor(t * 7.0) * 0.25));
    float glyph = saturate(rail + ticks + circuit + bars);
    float glow = 0.38 * Glow((x - trace) / 0.05) + 0.45 * scan * Glow((x - 0.42) / 0.22);
    float glass = 0.49 * Stroke(x - 0.38, 0.27);
    return float4(dye * (glyph + glow + 0.065 * glass) + glyph * (0.15 + scan), max(glass, glyph * 0.84));
}

float Zig(float v) {
    return 4.0 * abs(frac(v) - 0.5) - 1.0;
}

float4 LightningBand(float2 rim, float x, float t, float3 dye) {
    float v = Cells(rim, 145.0);
    // Piecewise linear turns keep the bolt angular, with no full-screen flash.
    float j = 0.12 * Zig(v + 1.33 * t) + 0.065 * Zig(3.0 * v - 1.79 * t)
        + 0.036 * Zig(7.0 * v + 2.71 * t) + 0.018 * Zig(16.0 * v - 2.0 * t);
    float bolt = 0.31 + j + 0.085 * sin(Tau * (v * 0.25 - t * 0.73));
    float branch = frac(v + 0.56 * t);
    float fork = bolt + 0.30 * branch + 0.078 * Zig(5.0 * v - t * 1.64) * saturate(6.0 * branch);
    float d = abs(x - bolt);
    float f = abs(x - fork);
    float spark = Glow(d / 0.018) + Glow(f / 0.011) * (1.0 - branch);
    float arc = Glow(d / 0.069) + 0.65 * Glow(f / 0.047) * (1.0 - branch);
    return float4(1.24 * spark + dye * (0.87 * arc + 0.25 * Glow(d / 0.18)), saturate(arc));
}

float4 RuneBand(float2 rim, float x, float t, float3 dye) {
    float v = Cells(rim, 74.0) - t * 0.32;
    float y = frac(v) - 0.5;
    float u = (x - 0.40) * 2.12;
    float kind = frac(floor(v) * 0.25);
    // Alternate diamonds, forked sigils, crossed stems and hourglasses.
    float a = abs(y), b = abs(u);
    float diamond = abs(a + b - 0.27);
    float fork = abs(a - 0.63 * (u + 0.24)) + max(0.0, b - 0.22);
    float crossMark = abs(a - 0.86 * b) + max(0.0, b - 0.24);
    float mark = kind < 0.25 ? diamond : (kind < 0.5 ? fork : crossMark);
    float bar = kind < 0.75 ? max(a, b - 0.32) : max(abs(b - 0.24), a - 0.21);
    float symbol = Stroke(min(mark, bar), 0.026);
    float rails = Stroke(b - 0.46, 0.018) + Stroke(b - 0.56, 0.009);
    float stud = Stroke(abs(a - 0.48) + b - 0.06, 0.022);
    float etched = saturate(rails + stud + symbol);
    float pulse = 0.5 + 0.5 * cos(Tau * (v * 0.25 + 0.57 * t));
    float disk = Stroke(b, 0.57);
    return float4(dye * (0.155 * disk + etched + 0.24 * Glow((b - 0.46) / 0.088))
        + etched * (0.14 + 0.69 * pulse), saturate(0.63 * disk + 0.36 * etched));
}

float4 IceBand(float2 rim, float x, float t, float3 dye) {
    float v = Cells(rim, 62.0);
    float id = floor(v);
    float phase = Tau * (id * 0.25 + 0.28 * t);
    float len = 0.53 + 0.17 * sin(phase) + 0.115 * cos(Tau * id * 0.5);
    float y = frac(v) - 0.5;
    float h = x / len;
    float facet = y - 0.14 * cos(phase) * h;
    float edge = 0.45 * (1.0 - h) - abs(facet);
    float shard = smoothstep(-0.018, 0.018, edge);
    float chips = smoothstep(-0.02, 0.02, 0.37 - abs(frac(v * 2.0 + 0.5) - 0.5) - x * 1.08);
    float glint = Glow((h - 1.32 * frac(0.37 * t - id * 0.25)) / 0.11);
    float face = 0.30 + 0.36 * step(0.0, facet) + 0.19 * step(0.53 + facet, h);
    float shine = (Stroke(edge, 0.028) + 0.47 * Stroke(facet, 0.025) + glint * 0.58) * shard;
    return float4(dye * (face * shard + chips * 0.43) + shine, 0.90 * max(shard, chips));
}

float4 SpectralBand(float2 rim, float x, float t, float3 dye) {
    // At the 100-second wrap the four wisp phases must line up again.
    float v = Cells(rim, 106.0) - 0.20 * t;
    float phase = Tau * (v + 0.29 * t);
    float wave = 0.29 + 0.14 * sin(phase) + 0.068 * cos(phase * 2.0 - 9.0 * x);
    float ribbon = Glow((x - wave) / 0.041) + 0.7 * Glow((x - 0.61 * wave) / 0.028);
    float life = frac(t * 0.32 + floor(v) * 0.25);
    float y = frac(v) - 0.5 + 0.12 * sin(Tau * (t * 0.44 + x));
    float tip = 0.22 + 0.55 * life;
    float head = length(float2(1.6 * (x - tip), y)) - 0.105;
    float tail = max(abs(y) - 0.08 + 0.24 * (tip - x), x - tip);
    float soul = 1.0 - smoothstep(-0.06, 0.035, SmoothUnion(head, tail, 0.055));
    float wisp = (soul + 0.46 * Glow(head / 0.09)) * sin(3.141593 * life);
    float fog = Glow((x - wave) / 0.17);
    return float4(dye * (0.24 * fog + 0.70 * ribbon + 0.89 * wisp) + wisp * 0.53,
        saturate(0.32 * fog + 0.38 * ribbon + 0.58 * wisp));
}

float4 LavaBand(float2 rim, float x, float t, float3 dye) {
    float v = Cells(rim, 59.0);
    float crust = 0.41 + 0.08 * sin(Tau * (v * 0.5 - t * 0.24)) + 0.043 * sin(Tau * (1.5 * v + t * 0.32));
    float2 p = float2(v - 0.12 * t, 3.6 * x);
    p += 0.12 * sin(Tau * (p.yx + float2(t * 0.18, t * 0.22))) + 0.05 * sin(Tau * (2.0 * p + t * 0.13));
    float2 a = abs(frac(p) - 0.5), b = abs(frac(p + 0.5) - 0.5);
    float crack = abs(dot(a, a) - dot(b, b));
    float rock = 1.0 - smoothstep(-0.017, 0.018, x - crust);
    float heat = Glow(crack / 0.086) + Glow((x - crust) / 0.026);
    float stream = 2.0 * v + x * 0.26;
    float f = frac(t * 0.72 + 0.25 * floor(stream));
    float2 spark = float2(x - 0.44 - 0.5 * f, (frac(stream) - 0.5) * 0.26);
    float ember = Glow(length(spark) / 0.022) * (1.0 - f);
    float3 molten = dye * (0.13 + 0.28 * Glow(crack / 0.23) + heat);
    float3 fire = saturate(dye + 0.58 * dye.brg);
    return float4(rock * (molten + fire * heat) + dye * Glow((x - crust) / 0.058)
        + fire * ember, max(rock, ember));
}

float4 VoidBand(float2 rim, float x, float t, float3 dye) {
    float v = Cells(rim, 158.0);
    float phase = Tau * (v - 0.23 * t);
    float gap = 0.36 + 0.086 * sin(phase) + 0.039 * sin(3.0 * phase + 12.0 * x)
        + 0.018 * Zig(13.0 * v + t * 0.67);
    float d = x - gap;
    float horizon = Glow(d / 0.017);
    float halo = Glow(d / 0.089);
    float tear = 1.0 - smoothstep(-0.012, 0.014, d);
    float y = v * 3.0 + 0.65 * x * x;
    float f = frac(t * 0.54 + floor(y) * 0.25);
    float2 mote = float2(x - 0.87 + f * 0.73, frac(y) - 0.5);
    float star = Glow(length(mote * float2(22.0, 18.0))) * sin(3.141593 * f);
    float spiral = Glow((d - 0.105 - 0.08 * cos(phase + 4.0 * x)) / 0.013);
    float3 space = dye * (0.043 * tear + 0.70 * halo + 0.6 * spiral + horizon);
    return float4(space + 0.75 * horizon + star, saturate(tear + 0.7 * halo + 0.34 * spiral));
}

// Each technique supplies a compile-time constant. FXC strips the other styles.
float4 ArenaPS(float4 tint : COLOR0, float2 offset : TEXCOORD0, uniform int style) : COLOR0 {
    float radius = uShape.x;
    float radial = length(offset);
    // Sample at cell centers in arena space so camera motion never slides the
    // pattern through the grid. Keep the true radius for clipping and fine lines.
    float grid = uResponse.z;
    float2 sampleOffset = offset;
    if (grid > 1.0)
        sampleOffset = (floor(offset / grid) + 0.5) * grid;
    float sampleRadius = length(sampleOffset);
    float2 rim = sampleOffset * (radius / max(sampleRadius, 0.0001));
    // Measure to the point on the circumference, not to the pixel in the mist.
    float weight = 1.0 - smoothstep(0.0, uShape.y, distance(rim, uPlayer));
    float boosted = weight * uResponse.x;
    float proximity = boosted / max(1.0 - weight + boosted, 0.0001);
    float d = radial - radius;
    float core = 1.3 + (style == 0 ? 13.0 : 4.8) * proximity;
    float haze = 9.0 + 54.0 * proximity;
    float reach = uResponse.y * proximity;
    clip(max(3.0 * haze * uShape.z, d > 0.0 ? reach : 0.0) - abs(d));

    float ink = sampleRadius - radius;
    float r = d / uShape.z;
    if (grid > 1.0) {
        // A sub-cell hairline must not disappear between adjacent cell centers.
        float snap = smoothstep(0.75 * grid, 1.5 * grid, core * uShape.z);
        r = lerp(d, ink, snap) / uShape.z;
    }
    float spine = Glow(r / core);
    float inner = Glow(r / (core * 1.96));
    float air = 0.41 * Glow(r / haze) + 0.1 * Glow(r / (1.88 * haze));
    air *= 1.0 - smoothstep(2.4 * haze, 3.0 * haze, abs(r));
    // Keep the travel limit independent from the width of the stationary glow.
    if (style == 0) {
        [branch] if (d > 0.0 && d < reach) {
            float cloud = Mist(rim, saturate(ink / reach), uShape.w);
            if (grid > 1.0)
                cloud = lerp(cloud, floor(cloud * 12.0 + 0.5) / 12.0, 0.75);
            air += smoothstep(0.0, core, r) * cloud;
        }
    } else {
        air *= 0.58;
    }
    air *= proximity;

    float coverage = uCoreColor.a * (0.72 * spine + 0.28 * inner);
    float3 glow = tint.rgb * (0.65 * inner + 0.75 * air) + 0.17 * air;

    // The automatic core is 75% white. Emit its neutral component as light
    // without bleaching saturated overrides such as gold or red.
    float neutral = min(uCoreColor.r, min(uCoreColor.g, uCoreColor.b));
    float white = saturate(neutral / 0.75) * uCoreColor.a;
    float highlight = white * spine;
    float3 light = lerp(glow, uCoreColor.rgb, coverage) + 0.6 * highlight;

    // FNA's premultiplied AlphaBlend adds the highlight at the center.
    // Keep colored edges visible against clouds without dimming the outer mist.
    float opacity = lerp(white * inner, 1.0, coverage) - highlight;
    float4 result = float4(light, opacity);
    if (style != 0) {
        [branch] if (d > 0.0 && d < reach) {
            float x = saturate(ink / reach);
            float4 band;
            if (style == 1) band = BloodBand(rim, x, uShape.w, tint.rgb);
            else if (style == 2) band = CyberBand(rim, x, uShape.w, tint.rgb);
            else if (style == 3) band = LightningBand(rim, x, uShape.w, tint.rgb);
            else if (style == 4) band = RuneBand(rim, x, uShape.w, tint.rgb);
            else if (style == 5) band = IceBand(rim, x, uShape.w, tint.rgb);
            else if (style == 6) band = SpectralBand(rim, x, uShape.w, tint.rgb);
            else if (style == 7) band = LavaBand(rim, x, uShape.w, tint.rgb);
            else band = VoidBand(rim, x, uShape.w, tint.rgb);
            if (grid > 1.0) {
                // Quantize brightness rather than individual channels, preserving
                // the chosen hue and the continuous falloff outside the artwork.
                float peak = max(band.r, max(band.g, band.b));
                float solid = saturate(4.0 * peak);
                float steps = floor(peak * 6.0 + 0.5);
                band.rgb *= lerp(1.0, steps / max(peak * 6.0, 0.0001), solid);
                band.a = lerp(band.a, floor(band.a * 6.0 + 0.5) / 6.0, solid);
            }
            band *= smoothstep(0.0, core, r) * (1.0 - smoothstep(0.88, 1.0, x));
            result = band + result * (1.0 - band.a);
        }
    }
    return result * (tint.a * (0.135 + 0.865 * proximity));
}

#define ARENA_PASS(ID) pass P0 { VertexShader = compile vs_3_0 ArenaVS(); PixelShader = compile ps_3_0 ArenaPS(ID); }
technique ArenaBoundary { ARENA_PASS(0) }
technique Blood         { ARENA_PASS(1) }
technique Cyber         { ARENA_PASS(2) }
technique Lightning     { ARENA_PASS(3) }
technique Runes         { ARENA_PASS(4) }
technique Ice           { ARENA_PASS(5) }
technique Spectral      { ARENA_PASS(6) }
technique Lava          { ARENA_PASS(7) }
technique Void          { ARENA_PASS(8) }
