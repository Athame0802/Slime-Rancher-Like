#ifndef SLIME_JELLY_SURFACE_INCLUDED
#define SLIME_JELLY_SURFACE_INCLUDED

half3 CandyColor(half3 srgb)
{
    #ifdef UNITY_COLORSPACE_GAMMA
        return srgb;
    #else
        return SRGBToLinear(srgb);
    #endif
}

half SoftEllipse(float2 p, float2 radii, float pixel)
{
    float distanceToEdge = (length(p/radii)-1) * min(radii.x,radii.y);
    return 1-smoothstep(-pixel,pixel,distanceToEdge);
}

half Stroke(float2 p, float2 a, float2 b, float thickness, float pixel)
{
    float2 segment = b-a;
    float2 nearest = a + segment*saturate(dot(p-a,segment)/dot(segment,segment));
    return 1-smoothstep(thickness-pixel, thickness+pixel, length(p-nearest));
}

half Chevron(float2 p, float2 a, float2 tip, float2 b, float pixel)
{
    return max(Stroke(p,a,tip,0.013,pixel), Stroke(p,tip,b,0.013,pixel));
}

half Bubble(float2 p, float radius, float pixel)
{
    half edge = SoftEllipse(p,radius.xx,pixel);
    half center = SoftEllipse(p,radius.xx*0.72,pixel);
    half glint = SoftEllipse(p-float2(radius*0.30,radius*0.35),radius.xx*0.24,pixel);
    return max(edge-center*0.76,glint);
}

half3 JellyPigment(float3 rest, half3 tint)
{
    half warm = 1 - smoothstep(0.14h, 0.89h, rest.y + 0.12h * rest.x);
    half3 pigment = PastelPigment(tint, _SkyTint.rgb, _BlushTint.rgb, warm, _PaletteStrength);
    half cushion = smoothstep(0.02h, 0.23h, rest.y);
    return lerp(pigment * 0.88h, pigment, cushion);
}

void PaintJelly(float3 rest, float2 uv, float pixel, half facing,
    half4 baseColor, half2 surface, int contour, inout half3 color, out half opacity)
{
    half upper = smoothstep(0.49,0.97,rest.y);
    half rim = (1-smoothstep(0.09,0.47,facing)) * smoothstep(0.06,0.33,rest.y);
    half3 pearl = CandyColor(half3(0.94,0.98,1));
    half3 rimTint = lerp(_BlushTint.rgb, _SkyTint.rgb, upper);
    color += rimTint * (rim * surface.y * 0.08h);

    half front = smoothstep(0.035,0.185,rest.z);

    half bubbles = 0;
    if (surface.x == 1 || surface.x == 3)
    {
        bubbles = max(Bubble(uv-float2(-0.328,0.317),0.025,pixel),
            Bubble(uv-float2(-0.274,0.242),0.016,pixel));
        bubbles = max(bubbles,Bubble(uv-float2(0.344,0.291),0.022,pixel));
        color = lerp(color,pearl,bubbles*front*0.69);
    }
    else if (surface.x == 2 || surface.x == 4)
    {
        half spots = max(SoftEllipse(uv-float2(-0.297,0.26),float2(0.021,0.017),pixel),
            SoftEllipse(uv-float2(-0.358,0.31),float2(0.012,0.013),pixel));
        spots = max(spots,SoftEllipse(uv-float2(0.328,0.28),float2(0.018,0.013),pixel));
        half3 fleck = surface.x == 2 ? CandyColor(half3(1,0.70,0.24)) : CandyColor(half3(0.52,0.46,0.76));
        color = lerp(color,fleck,spots*front*0.54);
    }

    half glint = 0;
    if (contour != Classic && rest.z > 0.06 && rest.y > 0.56 && rest.y < 0.90)
    {
        float2 shine = uv-float2(0.248,0.741);
        float2 tilt = float2(dot(shine,float2(0.83,-0.56)),dot(shine,float2(0.56,0.83)));
        glint = SoftEllipse(tilt,float2(0.071,0.034),pixel);
        glint = max(glint,SoftEllipse(uv-float2(0.351,0.662),float2(0.024,0.021),pixel)*0.85);
        if (contour == Eared)
        {
            float2 innerEar = float2(abs(uv.x)-0.373,uv.y-0.801);
            half ear = SoftEllipse(innerEar,float2(0.038,0.060),pixel);
            color = lerp(color,lerp(baseColor.rgb,pearl,0.67),ear*front*0.56);
        }
        color += pearl * (glint * front * (0.08h + surface.y * 0.25h));
    }

    half fresnel = Pow4(1 - facing);
    opacity = lerp(baseColor.a,1,saturate(upper*0.42 + max(rim,fresnel)*0.42 + (bubbles*0.36 + glint*0.54)*front));
}

#endif
