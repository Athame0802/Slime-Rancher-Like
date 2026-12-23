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

half3 MarkedJellyTint(float3 rest, float2 uv, float pixel, half3 tint, half4 accent)
{
    half amount = 0;
    if (accent.a == 1)
    {
        float2 patch = (uv - float2(0, 0.42)) / float2(0.365, 0.247);
        float angle = atan2(patch.y, patch.x + 0.0001);
        float edge = (length(patch) - 1 - 0.12*cos(8*angle) - 0.07*sin(5*angle)) * 0.247;
        amount = (1 - smoothstep(-pixel, pixel, edge)) * smoothstep(0.08, 0.18, rest.z);
    }
    else if (accent.a == 2)
    {
        float level = uv.y + 0.045 * sin(rest.x * 8 + rest.z * 3);
        amount = smoothstep(0.62, 0.70, level);
    }
    else if (accent.a == 3)
    {
        float ripple = sin(rest.x*6 + rest.z*3)*0.045 + sin(rest.z*11-rest.x*6)*0.018;
        float height = rest.y + ripple;
        float layer = min(abs(height-.20), min(abs(height-.61), abs(height-.71)));
        amount = 1 - smoothstep(.010-pixel,.010+pixel,layer);
    }
    else if (accent.a == 4 || accent.a == 5)
    {
        float2 q = float2(uv.x * (rest.z >= 0 ? 1 : -1), uv.y);
        if (accent.a == 4)
        {
            half upper = Chevron(q,float2(-.36,.67),float2(-.20,.75),float2(.03,.69),pixel);
            upper = max(upper,Stroke(q,float2(-.20,.75),float2(-.18,.87),.010,pixel));
            upper = max(upper,Stroke(q,float2(.03,.69),float2(.105,.75),.007,pixel));
            half lower = Chevron(q,float2(.36,.205),float2(.22,.255),float2(.095,.145),pixel);
            amount = max(upper, lower)*.92;
        }
        else
        {
            float2 join = float2(.236,.588);
            half main = max(Stroke(q,float2(.314,.379),join,.019,pixel),
                            Stroke(q,join,float2(.096,.825),.014,pixel));
            half offshoot = max(Stroke(q,join,float2(.361,.685),.009,pixel),
                                Stroke(q,float2(.173,.695),float2(-.025,.655),.010,pixel));
            float lip = (1-smoothstep(.013-pixel,.013+pixel,abs(q.y-.197-sin(rest.x*6+rest.z*6)*.026)));
            amount = max(max(main,offshoot),lip*.84);
        }
        amount *= smoothstep(.015,.145,abs(rest.z));
    }

    else if (accent.a == 6)
    {
        float2 p = (uv - float2(-0.015,0.251)) / float2(0.151,0.128);
        float outside = length(p) - 1;
        float cutout = length(p - float2(0.39,0.31)) - 0.84;
        float edge = max(outside,-cutout) * 0.128;
        amount = (1 - smoothstep(-pixel,pixel,edge)) * smoothstep(0.075,0.22,rest.z);
    }
    else if (accent.a == 8)
    {
        float2 p = uv - float2(0.0,0.253);
        p.x *= 0.84;
        float ring = length(p);
        float distanceToGroove = min(abs(ring-.055),min(abs(ring-.100),abs(ring-.149)));
        amount = (1 - smoothstep(.008-pixel,.008+pixel,distanceToGroove)) * smoothstep(.090,.240,rest.z);
        float bevel = 1 - smoothstep(.003-pixel,.003+pixel,abs(distanceToGroove-.011));
        tint = lerp(tint,tint * 1.15h,bevel * smoothstep(.12,.25,rest.z)*.47h);
    }
    else if (accent.a == 9)
    {
        float tape = abs(uv.x + .063 + .028 * smoothstep(.70,1,uv.y));
        float folded = abs(uv.y-.704 + uv.x*.08);
        float width = (1-smoothstep(.101-pixel,.101+pixel,tape)) * smoothstep(.595,.675,uv.y);
        float join = (1-smoothstep(.009-pixel,.009+pixel,folded)) * width;
        amount = width * lerp(.9h,.46h,join);
    }
    return lerp(tint, accent.rgb, amount);
}

half2 FireflyLights(float3 rest, float2 uv, float pixel)
{
    float t = _Time.y * 0.88 + unity_ObjectToWorld._m03 * 0.41 + unity_ObjectToWorld._m23 * 0.25;
    float2 front = float2(uv.x * (rest.z >= 0 ? 1 : -1),uv.y);
    float2 p = front - float2(0.135*sin(t),.234 + .055*cos(t*1.21));
    float2 q = front - float2(-.245+.066*cos(t*.77+1.4),.36+.043*sin(t*1.34));
    float2 r = front - float2(.247+.072*sin(t*.61-1),.557+.062*cos(t*.94+2.6));
    half aura = max(SoftEllipse(p,float2(.100,.100),pixel)*.59,SoftEllipse(q,float2(.065,.065),pixel)*.43);
    aura = max(aura,SoftEllipse(r,float2(.077,.077),pixel)*.48);
    half core = max(SoftEllipse(p,float2(.046,.046),pixel),SoftEllipse(q,float2(.024,.024),pixel)*.80);
    core = max(core,SoftEllipse(r,float2(.030,.030),pixel)*.88);
    return half2(aura,core) * smoothstep(.04,.22,abs(rest.z)) * (.86h+.14h*sin(t*2.1));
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
