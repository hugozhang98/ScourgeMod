// 2D effects for FNA SpriteBatch. The batch supplies its normal vertex shader.
// Algorithm reference: https://gitee.com/HuaYiNB/2-d_-shader
// Input textures and output colors use premultiplied alpha.
texture uImage0;
texture uAuxiliary;
texture uNoise;

sampler ImageSampler : register(s0) = sampler_state { Texture = <uImage0>; };
sampler AuxiliarySampler : register(s1) = sampler_state {
    Texture = <uAuxiliary>;
    MinFilter = Point; MagFilter = Point; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
};
sampler NoiseSampler : register(s2) = sampler_state {
    Texture = <uNoise>;
    MinFilter = Linear; MagFilter = Linear; MipFilter = None;
    AddressU = Wrap; AddressV = Wrap;
};

float4 uFrame; // Normalized source rectangle: x, y, width, height.
float2 uTextureSize;
float2 uPadding; // Symmetrical padding in source pixels.
float uTime;
float uAuxIsSource;
float4 uParameters0;
float4 uParameters1;
float4 uParameters2;
float4 uParameters3;
float4 uColor0;
float4 uColor1;
float4 uColor2;
float4 uColor3;

static const float Tau = 6.28318530718;

float2 FrameSize() { return max(uFrame.zw * uTextureSize, 1.0); }

float2 LocalUV(float2 quadUV) {
    float2 size = FrameSize();
    return (quadUV * (size + uPadding * 2.0) - uPadding) / size;
}

float Inside(float2 uv) {
    return step(0.0, uv.x) * step(0.0, uv.y) * step(uv.x, 1.0) * step(uv.y, 1.0);
}

float2 AtlasUV(float2 local) {
    float2 halfPixel = 0.5 / FrameSize();
    return uFrame.xy + clamp(local, halfPixel, 1.0 - halfPixel) * uFrame.zw;
}

float4 Source(float2 local) {
    return tex2D(ImageSampler, AtlasUV(local)) * Inside(local);
}

float3 StraightRGB(float4 premultiplied) {
    return premultiplied.rgb / max(premultiplied.a, 0.00001);
}

float4 Finish(float3 rgb, float alpha, float4 tint) {
    alpha = saturate(alpha);
    return float4(max(rgb, 0.0) * alpha, alpha) * tint;
}

float4 Auxiliary(float2 local) {
    float4 value = tex2D(AuxiliarySampler, lerp(local, AtlasUV(local), uAuxIsSource));
    return value * Inside(local);
}

float2 NoiseOffset(float2 local, float scale, float2 speed) {
    float2 uv = local * scale + uTime * speed;
    return float2(tex2D(NoiseSampler, uv).r, tex2D(NoiseSampler, uv + 0.371).r) * 2.0 - 1.0;
}

float4 HueShiftPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float4 source = Source(LocalUV(uv));
    float3 rgb = StraightRGB(source);
    float brightness = 1.0 + uParameters0.z;
    float cosine = brightness * (1.0 + uParameters0.y) * cos(uParameters0.x);
    float sine = brightness * (1.0 + uParameters0.y) * sin(uParameters0.x);
    float3 shifted;
    shifted.r = dot(rgb, float3(0.299 * brightness + 0.701 * cosine + 0.168 * sine,
        0.587 * brightness - 0.587 * cosine + 0.330 * sine, 0.114 * brightness - 0.114 * cosine - 0.497 * sine));
    shifted.g = dot(rgb, float3(0.299 * brightness - 0.299 * cosine - 0.328 * sine,
        0.587 * brightness + 0.413 * cosine + 0.035 * sine, 0.114 * brightness - 0.114 * cosine + 0.292 * sine));
    shifted.b = dot(rgb, float3(0.299 * brightness - 0.299 * cosine + 1.250 * sine,
        0.587 * brightness - 0.587 * cosine - 1.050 * sine, 0.114 * brightness + 0.886 * cosine - 0.203 * sine));
    return Finish(shifted, source.a, tint);
}

float4 ColorSwapPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float3 rgb = StraightRGB(source);
    float4 maskSample = Auxiliary(local);
    float3 mask = maskSample.rgb;
    float luminance = dot(rgb, float3(0.3, 0.59, 0.11));
    float3 replacement = rgb * saturate(1.0 - mask.r - mask.g - mask.b);
    replacement += uColor0.rgb * mask.r * saturate(luminance + uParameters0.x);
    replacement += uColor1.rgb * mask.g * saturate(luminance + uParameters0.y);
    replacement += uColor2.rgb * mask.b * saturate(luminance + uParameters0.z);
    return Finish(lerp(rgb, replacement, uParameters0.w), source.a, tint);
}

float4 GradientPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float2 blend = pow(saturate(local), max(uParameters0.yz, 0.01));
    float3 gradient = lerp(lerp(uColor0.rgb, uColor1.rgb, blend.x), lerp(uColor2.rgb, uColor3.rgb, blend.x), blend.y);
    return Finish(lerp(StraightRGB(source), gradient, uParameters0.x), source.a, tint);
}

float4 FadePS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float noise = tex2D(NoiseSampler, local * uParameters0.z).r;
    float survive = step(uParameters0.x, noise) * (1.0 - step(1.0, uParameters0.x));
    float burn = step(noise, uParameters0.x + uParameters0.y) * step(0.00001, uParameters0.x);
    float3 rgb = lerp(StraightRGB(source), uColor0.rgb, burn * uColor0.a);
    return Finish(rgb, source.a * survive, tint);
}

float4 OutlinePS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float noise = NoiseOffset(local, uParameters0.w, uParameters1.xy).x;
    float width = max(0.0, uParameters0.x + noise * uParameters0.z);
    float2 pixel = width / FrameSize();
    float coverage = Source(local + float2(pixel.x, 0)).a;
    coverage = max(coverage, Source(local - float2(pixel.x, 0)).a);
    coverage = max(coverage, Source(local + float2(0, pixel.y)).a);
    coverage = max(coverage, Source(local - float2(0, pixel.y)).a);
    coverage = max(coverage, Source(local + pixel).a);
    coverage = max(coverage, Source(local - pixel).a);
    coverage = max(coverage, Source(local + float2(pixel.x, -pixel.y)).a);
    coverage = max(coverage, Source(local + float2(-pixel.x, pixel.y)).a);
    float alpha = coverage * uParameters0.y * uColor0.a * (1.0 - source.a) * step(0.00001, width);
    return (source + float4(uColor0.rgb * alpha, alpha)) * tint;
}

float4 InnerOutlinePS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float2 pixel = uParameters0.x / FrameSize();
    float3 edge = abs(StraightRGB(Source(local + float2(pixel.x, 0))) - StraightRGB(Source(local - float2(pixel.x, 0))));
    edge += abs(StraightRGB(Source(local + float2(0, pixel.y))) - StraightRGB(Source(local - float2(0, pixel.y))));
    float3 rgb = StraightRGB(source) + length(edge) * uParameters0.y * uParameters0.z * uColor0.rgb * uColor0.a;
    return Finish(rgb, source.a, tint);
}

float4 GlowPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float2 offset = NoiseOffset(local, uParameters0.z, uParameters1.xy) * uParameters0.y;
    float4 emission = Auxiliary(local + offset);
    float noise = tex2D(NoiseSampler, local * uParameters0.z + offset + uTime * uParameters1.xy).r;
    float3 rgb = StraightRGB(source) + emission.rgb * uParameters0.x * uColor0.rgb * uColor0.a * noise;
    return Finish(rgb, source.a, tint);
}

float4 ShinePS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float2 direction = float2(cos(uParameters0.y), sin(uParameters0.y));
    float projection = dot(local - 0.5, direction) + 0.5;
    float shine = saturate(1.0 - abs(projection - uParameters0.x) / max(uParameters0.z, 0.0001));
    return Finish(StraightRGB(source) + shine * uParameters0.w * uColor0.rgb * uColor0.a, source.a, tint);
}

float4 ShadowPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float alpha = Source(local - uParameters0.xy / FrameSize()).a * uParameters0.z * uColor0.a * (1.0 - source.a);
    return (source + float4(uColor0.rgb * alpha, alpha)) * tint;
}

float4 GhostPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float4 source = Source(LocalUV(uv));
    float3 rgb = StraightRGB(source);
    float luminance = dot(rgb, float3(0.3, 0.59, 0.11));
    float alpha = source.a * lerp(1.0, saturate(luminance - uParameters0.y), uParameters0.z);
    rgb = lerp(rgb, rgb * (luminance + uParameters0.x), uParameters0.z);
    return Finish(rgb, alpha, tint);
}

float4 HologramPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float4 source = Source(local);
    float stripes = 0.5 + 0.5 * sin((local.y * FrameSize().y - uTime * uParameters0.y) / max(uParameters0.x, 1.0) * Tau);
    float alpha = lerp(uParameters0.z, uParameters0.w, stripes);
    return Finish(lerp(StraightRGB(source), uColor0.rgb, uParameters1.x),
        source.a * lerp(1.0, alpha * uColor0.a, uParameters1.x), tint);
}

float Random(float2 seed) { return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453); }

float4 GlitchPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float block = floor(local.y * FrameSize().y / max(uParameters0.y, 1.0));
    float time = floor(uTime * uParameters0.z);
    float noise = Random(float2(block, time));
    local.x += (noise * 2.0 - 1.0) * step(0.65, noise) * uParameters0.x / FrameSize().x;
    return Source(local) * tint;
}

float4 PixelPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 size = FrameSize();
    float2 local = LocalUV(uv);
    float block = max(uParameters0.x, 1.0);
    float2 pixel = floor(local * size / block) * block;
    float2 blockEnd = min(pixel + block, size);
    float4 source = Source((pixel + blockEnd) * 0.5 / size) * Inside(local);
    return source * step(uParameters0.y, source.a) * tint;
}

float GaussianWeight(int offset) {
    int distance = abs(offset);
    return distance == 0 ? 6.0 : (distance == 1 ? 4.0 : 1.0);
}

float4 BlurPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float2 offset = uParameters0.x * 0.5 / FrameSize();
    float4 blurred = 0;
    // Bounded 5x5 Gaussian approximation: 25 samples instead of the demo's 256.
    [unroll] for (int y = -2; y <= 2; y++) {
        [unroll] for (int x = -2; x <= 2; x++) {
            blurred += Source(local + float2(x, y) * offset) * GaussianWeight(x) * GaussianWeight(y);
        }
    }
    return blurred * (1.0 / 256.0) * tint;
}

float4 TikTokPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float2 offset = float2(uParameters0.x / FrameSize().x, 0);
    float4 source = Source(local);
    float4 red = Source(local + offset);
    float4 blue = Source(local - offset);
    float alpha = max(source.a, max(red.a, blue.a) * uParameters0.y);
    float3 rgb = float3(StraightRGB(red).r, StraightRGB(source).g, StraightRGB(blue).b);
    return Finish(rgb, alpha, tint);
}

float4 ScrollPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    return Source(frac(local + uTime * uParameters0.xy + uParameters0.zw)) * Inside(local) * tint;
}

float4 ShakePS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float phase = uTime * uParameters0.z * Tau + uParameters0.w;
    float2 offset = float2(sin(phase), cos(phase)) * uParameters0.xy / FrameSize();
    return Source(LocalUV(uv) + offset) * tint;
}

float4 DistortionPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    local += NoiseOffset(local, uParameters0.y, uParameters1.xy) * uParameters0.x / FrameSize();
    return Source(local) * tint;
}

float4 FillPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float visible = step(uParameters0.x, local.x) * step(local.x, 1.0 - uParameters0.y);
    visible *= step(uParameters0.z, local.y) * step(local.y, 1.0 - uParameters0.w);
    visible *= (1.0 - step(1.0, uParameters0.x + uParameters0.y)) * (1.0 - step(1.0, uParameters0.z + uParameters0.w));
    return Source(local) * visible * tint;
}

float4 ZoomPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    return Source((local - uParameters0.yz) / max(uParameters0.x, 0.01) + uParameters0.yz) * tint;
}

float4 TwistPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 size = FrameSize();
    float2 aspect = size / min(size.x, size.y);
    float2 local = LocalUV(uv);
    float2 delta = (local - uParameters0.zw) * aspect;
    float angle = uParameters0.x * pow(saturate(1.0 - length(delta) / max(uParameters0.y, 0.0001)), 2.0);
    float sine = sin(angle), cosine = cos(angle);
    float2 rotated = float2(delta.x * cosine - delta.y * sine, delta.x * sine + delta.y * cosine);
    return Source(rotated / aspect + uParameters0.zw) * tint;
}

float2 RadialUV(float2 local, float amount, float2 center, bool fishEye) {
    float2 delta = local - center;
    float radius = length(delta);
    float boundary = max(length(max(center, 1.0 - center)), 0.0001);
    float k = max(amount, 0.00001) * 2.7 / boundary;
    float mapped = fishEye ? tan(min(radius * k, 1.5)) * boundary / tan(boundary * k)
        : atan(radius * k) * boundary / atan(boundary * k);
    float ratio = mapped / max(radius, 0.00001);
    return center + delta * lerp(1.0, ratio, step(0.00001, amount));
}

float4 PinchPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    return Source(RadialUV(LocalUV(uv), uParameters0.x, uParameters0.yz, false)) * tint;
}

float4 FishEyePS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    return Source(RadialUV(LocalUV(uv), uParameters0.x, uParameters0.yz, true)) * tint;
}

float4 WavePS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float2 delta = (local - uParameters1.xy) * FrameSize();
    float radius = length(delta);
    float phase = (radius / max(uParameters0.y, 1.0) - uTime * uParameters0.z) * Tau;
    float2 offset = delta / max(radius, 0.0001) * sin(phase) * uParameters0.x;
    return Source(local + offset / FrameSize()) * tint;
}

float4 HandDrawnPS(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0 {
    float2 local = LocalUV(uv);
    float time = floor(uTime * uParameters0.z);
    float2 offset = float2(sin(local.x * uParameters0.y * Tau + time * 1.73), cos(local.y * uParameters0.y * Tau + time * 2.31));
    return Source(local + offset * uParameters0.x / FrameSize()) * tint;
}

technique HueShift { pass P0 { PixelShader = compile ps_3_0 HueShiftPS(); } }
technique ColorSwap { pass P0 { PixelShader = compile ps_3_0 ColorSwapPS(); } }
technique Gradient { pass P0 { PixelShader = compile ps_3_0 GradientPS(); } }
technique Fade { pass P0 { PixelShader = compile ps_3_0 FadePS(); } }
technique Outline { pass P0 { PixelShader = compile ps_3_0 OutlinePS(); } }
technique InnerOutline { pass P0 { PixelShader = compile ps_3_0 InnerOutlinePS(); } }
technique Glow { pass P0 { PixelShader = compile ps_3_0 GlowPS(); } }
technique Shine { pass P0 { PixelShader = compile ps_3_0 ShinePS(); } }
technique Shadow { pass P0 { PixelShader = compile ps_3_0 ShadowPS(); } }
technique Ghost { pass P0 { PixelShader = compile ps_3_0 GhostPS(); } }
technique Hologram { pass P0 { PixelShader = compile ps_3_0 HologramPS(); } }
technique Glitch { pass P0 { PixelShader = compile ps_3_0 GlitchPS(); } }
technique Pixel { pass P0 { PixelShader = compile ps_3_0 PixelPS(); } }
technique Blur { pass P0 { PixelShader = compile ps_3_0 BlurPS(); } }
technique TikTok { pass P0 { PixelShader = compile ps_3_0 TikTokPS(); } }
technique Scroll { pass P0 { PixelShader = compile ps_3_0 ScrollPS(); } }
technique Shake { pass P0 { PixelShader = compile ps_3_0 ShakePS(); } }
technique Distortion { pass P0 { PixelShader = compile ps_3_0 DistortionPS(); } }
technique Fill { pass P0 { PixelShader = compile ps_3_0 FillPS(); } }
technique Zoom { pass P0 { PixelShader = compile ps_3_0 ZoomPS(); } }
technique Twist { pass P0 { PixelShader = compile ps_3_0 TwistPS(); } }
technique Pinch { pass P0 { PixelShader = compile ps_3_0 PinchPS(); } }
technique FishEye { pass P0 { PixelShader = compile ps_3_0 FishEyePS(); } }
technique Wave { pass P0 { PixelShader = compile ps_3_0 WavePS(); } }
technique HandDrawn { pass P0 { PixelShader = compile ps_3_0 HandDrawnPS(); } }
