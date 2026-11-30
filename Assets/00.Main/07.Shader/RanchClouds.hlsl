#ifndef RANCH_CLOUDS_INCLUDED
#define RANCH_CLOUDS_INCLUDED

// The sky, the light shafts and the pools of light on the ground intersect the same cloud layer.
TEXTURE2D(_CloudMap);
SAMPLER(sampler_CloudMap);
static const float RanchCloudHeight = 620.0;
// Wind offset in UVs, coverage and UVs per metre, shared by all three shaders.
float4 _RanchCloudState;
float _RanchGlareFadeRadians;

half RanchGlareVisibility(float3 sun)
{
    float3 viewSun = mul((float3x3)GetWorldToViewMatrix(), sun);
    float4x4 projection = GetViewToHClipMatrix();
    float2 scale = float2(projection[0][0], projection[1][1]);
    float2 shift = float2(projection[0][2], projection[1][2]);
    float2 edgeSlope = (1.0 + sign(scale * viewSun.xy) * shift) / max(abs(scale), 0.0001);
    // An orthographic view has parallel rays and no perspective field of view.
    float2 halfAngles = unity_OrthoParams.w > 0.5 ? float2(0, 0) : atan(edgeSlope);
    float2 angles = atan2(max(abs(viewSun.xy), 0.000001), -viewSun.z);
    float outside = length(max(angles - halfAngles, 0.0));
    float fade = _RanchGlareFadeRadians > 0.0 ? _RanchGlareFadeRadians : radians(22.0);
    return 1.0h - smoothstep(0.0, fade, outside);
}

float RanchCloudScale()
{
    return _RanchCloudState.w > 0.0 ? _RanchCloudState.w : 1.0 / 3600.0;
}

half RanchCloudCover()
{
    return _RanchCloudState.w > 0.0 ? saturate(_RanchCloudState.z) : 0.44h;
}

float2 RanchCloudUV(float2 worldXZ)
{
    return worldXZ * RanchCloudScale() + float2(0.975, 0.20) + _RanchCloudState.xy;
}

float RanchCloudTravel(float3 origin, float3 direction, float heightOffset)
{
    return max(0.0, RanchCloudHeight + heightOffset - origin.y) / max(direction.y, 0.035);
}

float2 RanchCloudIntersection(float3 origin, float3 direction)
{
    return origin.xz + direction.xz * RanchCloudTravel(origin, direction, 0.0);
}

half RanchSunTransmission(float2 cloudUV)
{
    half3 bank = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, cloudUV, 1.0).rgb;
    half coverage = RanchCloudCover();
    half mass = bank.r + (coverage - 0.50h) * 0.95h;
    half opening = 1.0h - smoothstep(0.43h, 0.66h, mass);
    // Wind shears a second, thinner layer into narrow openings across the broad cloud gaps.
    float2 cirrusUV = float2(cloudUV.y + 0.23 * cloudUV.x, 1.45 * cloudUV.x - 0.67 * cloudUV.y);
    half cirrus = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, cirrusUV, 1.3).b;
    half streak = 1.0h - smoothstep(0.35h, 0.63h, cirrus);
    half transmission = lerp(0.11h, 1.0h, opening) * lerp(0.10h, 1.0h, streak);
    return lerp(1.0h, transmission, smoothstep(0.0h, 0.16h, coverage));
}

// A ring of samples around the solar disc gives each gap a different angular width.
// Use the same aperture for the distant sky and for the illuminated mist in front of geometry.
half RanchSunFan(float3 ray, float3 sun, float2 sunUV)
{
    float3 reference = abs(sun.y) < 0.98 ? float3(0,1,0) : float3(0,0,1);
    float3 right = SafeNormalize(cross(reference, sun));
    float2 radial = float2(dot(ray, right), dot(ray, cross(sun, right)));
    float r = max(length(radial), 0.0001);
    float2 ringUV = sunUV + radial / r * float2(0.122, 0.086);
    half2 edge = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, ringUV, 1.0).gb;
    half gap = smoothstep(0.38h, 0.73h, dot(edge, half2(0.75, 0.25)));
    return lerp(0.45h, gap, smoothstep(0.018, 0.070, r));
}
#endif
