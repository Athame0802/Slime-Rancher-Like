#ifndef RANCH_DEW_GLINTS_INCLUDED
#define RANCH_DEW_GLINTS_INCLUDED

half4 _RanchDewCool, _RanchDewWarm;

float3 DewSeed(float2 cell)
{
    float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yzz) * p.zyx);
}

half3 DewGlints(float3 positionWS, half3 view, half sunlight, half strength)
{
    float2 grid = mul(float2x2(0.93, -0.37, 0.37, 0.93), positionWS.xz) * 1.52;
    float2 dx = ddx(grid), dy = ddy(grid);
    float footprint = max(0.0004, min(length(dx), length(dy)));
    float3 seed = DewSeed(floor(grid));
    float2 delta = frac(grid) - lerp(0.16, 0.84, seed.xy);

    // Keep the diffraction cross legible at grazing angles and attached to the ground.
    float det = dx.x * dy.y - dx.y * dy.x;
    float2 pixel = float2(delta.x * dy.y - delta.y * dy.x, dx.x * delta.y - dx.y * delta.x)
        / (abs(det) > 0.0000001 ? det : 0.0000001);
    float tilt = (seed.x - 0.5) * 0.65;
    pixel = abs(float2(pixel.x + tilt * pixel.y, pixel.y - tilt * pixel.x));
    float radius = clamp(0.42 + (0.006 + 0.012 * seed.z) / footprint, 0.55, 2.1);
    float2 p = pixel / radius;
    half bead = exp2(-2.0 * dot(p,p));
    float arm = 2.1 + 3.5 * seed.z;
    half cross = saturate(1.0 - min(p.x / arm + p.y * 1.45, p.y / arm + p.x * 1.45));
    half phase = sin(_Time.y * (0.95 + 1.35 * seed.x) + seed.y * 24.0
        + dot(view.xz, seed.xy - 0.5) * 7.0);
    half flash = smoothstep(0.10h, 0.95h, phase);
    half sparkle = bead * (0.045h + flash) + cross * cross * flash;
    half visibility = smoothstep(0.48h, 0.75h, seed.z) * (1.0 - smoothstep(0.027, 0.086, footprint));
    half3 cool = _RanchCloudState.w > 0 ? _RanchDewCool.rgb : half3(0.58, 1.28, 1.68);
    half3 warm = _RanchCloudState.w > 0 ? _RanchDewWarm.rgb : half3(1.65, 0.78, 1.03);
    return lerp(cool, warm, seed.x) * (sparkle * visibility * sunlight * strength * 2.65h);
}
#endif
