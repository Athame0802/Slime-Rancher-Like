#ifndef SLIME_FACE_INCLUDED
#define SLIME_FACE_INCLUDED

// These values match the serialized SlimeExpression enum.
static const int Neutral = 0, Happy = 1, Surprised = 2, Angry = 3, Sleepy = 4,
    Focused = 5, Chewing = 6, Calling = 7, Pleased = 8, Curious = 9,
    Excited = 10, Hungry = 11, Eager = 12, Worried = 13, Teary = 14,
    Bashful = 15, Determined = 16, Dizzy = 17, Relieved = 18, Playful = 19;

half FaceArc(float2 p, float width, float curve, float thickness, float pixel)
{
    float x = clamp(p.x,-width,width);
    return 1-smoothstep(thickness-pixel,thickness+pixel,length(float2(p.x-x,p.y-curve*(x*x/(width*width)-0.45))));
}

half FaceStar(float2 p, float size, float pixel)
{
    float2 q = sqrt(abs(p)/size);
    float aa = pixel / size;
    return 1-smoothstep(0.96-aa,0.96+aa,q.x+q.y);
}

half4 SolidEye(float2 p, float2 size, float openness, half3 ink, float pixel)
{
    size.y *= lerp(0.17,1,openness);
    half silhouette = SoftEllipse(p,size,pixel);
    float radius = min(size.x,size.y)*0.22;
    half highlight = SoftEllipse(p-size*float2(0.27,0.31),radius.xx,pixel);
    highlight *= smoothstep(0.28,0.76,openness);
    return half4(lerp(ink,CandyColor(half3(1,0.98,1)),highlight),silhouette);
}

half4 SlimeEye(float2 e, int mood, float side, float blink, float wave, float phase, float pixel, half3 ink)
{
    float2 inward = float2(-side*e.x,e.y);
    half mark = 0;
    switch (mood)
    {
        case Happy: case Chewing:
            mark = FaceArc(e,0.047,mood == Happy ? -0.047 : -0.025,0.011,pixel);
            break;
        case Sleepy: case Relieved:
            mark = FaceArc(e,float(0.046),mood == Sleepy ? 0.026 : 0.042,0.010,pixel);
            break;
        case Bashful:
            mark = FaceArc(e+float2(0,0.013),0.039,-0.032,0.009,pixel);
            break;
        case Angry:
            mark = Stroke(inward,float2(-0.048,0.035),float2(0.035,-0.009),0.015,pixel);
            mark = max(mark,SoftEllipse(inward-float2(0.009,-0.009),float2(0.028,0.022),pixel));
            break;
        case Determined:
            mark = Chevron(inward,float2(-0.042,0.037),float2(0.027,0),float2(-0.044,-0.024),pixel);
            break;
        case Dizzy:
        {
            float radius = length(e);
            float angle = atan2(e.y,e.x+0.00001);
            float spiral = abs(frac(angle/6.283185 - radius*33.0 + phase + side*0.13)-0.5);
            float distanceToLine = spiral*max(0.031, radius*3.8);
            mark = (1-smoothstep(0.008-pixel,0.008+pixel,distanceToLine)) *
                (1-smoothstep(0.061-pixel,0.061+pixel,radius));
            break;
        }
        case Playful:
            if (side < 0)
            {
                mark = FaceArc(e,0.049,-0.045,0.013,pixel);
                break;
            }
            return SolidEye(e,float2(0.061,0.065),blink,ink,pixel);
        case Excited:
            return SolidEye(e,float2(0.065,0.069),blink,ink,pixel);
        case Surprised:
            return SolidEye(e,float2(0.043,0.069),blink,ink,pixel);
        case Focused: case Curious: case Worried: case Hungry: case Teary:
        {
            float2 size = float2(0.048,0.054);
            float2 offset = 0;
            float raise = 0;
            if (mood == Focused) { size *= float2(0.79,0.74); raise = -0.013; }
            if (mood == Curious && side > 0) { size *= 1.20; offset.y = -0.009; raise = 0.011; }
            if (mood == Worried) { raise = 0.014; offset.y = 0.010; }
            if (mood == Hungry) { size *= float2(0.95,0.76); offset.y = 0.015; }
            if (mood == Teary) { size *= float2(1.18,0.87); offset.y = 0.008; }
            half4 eye = SolidEye(e+offset,size,blink,ink,pixel);
            if (mood != Curious || side > 0)
            {
                half brow = FaceArc(inward-float2(0,0.070+raise),0.028,-0.011,0.0065,pixel);
                if (mood == Worried || mood == Teary)
                    brow = Stroke(inward,float2(-0.024,0.052),float2(0.026,0.078),0.0065,pixel);
                if (mood == Focused)
                    brow = Stroke(inward,float2(-0.027,0.052),float2(0.024,0.041),0.0065,pixel);
                eye.rgb = lerp(eye.rgb,ink,brow);
                eye.a = max(eye.a,brow*0.92);
            }
            return eye;
        }
        default:
        {
            float2 size = float2(0.054,0.062);
            if (mood == Pleased) size *= 1.10;
            if (mood == Calling) size *= 0.79;
            if (mood == Eager) size *= 1.19 + 0.035*wave;
            return SolidEye(e,size,blink,ink,pixel);
        }
    }
    return half4(ink,mark);
}

half4 FaceMouth(float2 m, int mood, float chew, float wave, float pixel, half3 lip, half3 dark, half3 tongueColor)
{
    half mark = 0;
    float2 size = 0;
    float cut = 1;
    switch (mood)
    {
        case Happy: case Excited:
            size = mood == Happy ? float2(0.074,0.055) : float2(0.079,0.067);
            m.y += 0.014;
            cut = smoothstep(-pixel,pixel,0.015 + 3.6*m.x*m.x - m.y);
            break;
        case Surprised: case Calling: case Sleepy:
            size = mood == Surprised ? float2(0.039,0.050) : float2(0.058,0.046+0.019*wave);
            if (mood == Sleepy)
            {
                size = float2(0.032+0.008*wave,0.023+0.019*wave);
                m.y += 0.007;
            }
            break;
        case Eager: case Playful:
            size = float2(0.056,0.046);
            m.x += mood == Playful ? -0.014 : 0;
            m.y += 0.008;
            cut = smoothstep(-pixel,pixel,0.012 - 0.21*m.x - m.y);
            break;
        case Chewing:
            mark = max(FaceArc(m+float2(0.026,0.009+0.015*chew),0.027,0.025,0.009,pixel),
                FaceArc(m+float2(-0.026,0.009+0.015*chew),0.027,0.025,0.009,pixel));
            return half4(lip,mark);
        case Focused:
            mark = SoftEllipse(m,float2(0.020,0.014),pixel);
            return half4(lip,mark);
        case Curious:
            mark = SoftEllipse(m-float2(0.013,0.004),float2(0.021,0.025),pixel) -
                SoftEllipse(m-float2(0.013,0.004),float2(0.012,0.015),pixel);
            return half4(lip,mark);
        case Bashful:
            m.x -= 0.013;
            mark = max(FaceArc(m.yx+float2(0.013,0),0.013,0.021,0.0065,pixel),
                FaceArc(m.yx+float2(-0.013,0),0.013,0.021,0.0065,pixel));
            return half4(lip,mark);
        case Determined:
            mark = Stroke(m,float2(-0.038,0),float2(0.038,0),0.0085,pixel);
            return half4(lip,mark);
        case Angry: case Dizzy: case Hungry:
        {
            float width = mood == Dizzy ? 0.054 : 0.043;
            float x = clamp(m.x,-width,width);
            float squiggle = sin(x * (mood == Dizzy ? 103 : 169)+(mood == Hungry ? wave*2.8 : 0));
            float y = squiggle*(mood == Dizzy ? 0.012 : 0.006);
            mark = 1-smoothstep(0.008-pixel,0.008+pixel,length(m-float2(x,y)));
            return half4(lip,mark);
        }
        case Worried: case Teary:
            mark = FaceArc(m,mood == Teary ? 0.045 : 0.031,mood == Teary ? -0.041 : -0.028,0.009,pixel);
            return half4(lip,mark);
        default:
            mark = FaceArc(m,mood == Neutral ? 0.032 : 0.056,mood == Relieved ? 0.047 : 0.030,0.009,pixel);
            return half4(lip,mark);
    }

    mark = SoftEllipse(m,size,pixel)*cut;
    half inside = SoftEllipse(m,size*float2(0.86,0.84),pixel)*cut;
    float2 tongue = m-float2(size.x*0.15,-size.y*0.59);
    half tongueMask = SoftEllipse(tongue,size*float2(0.62,0.42),pixel);
    half gleam = SoftEllipse(tongue-float2(0.009,0.006),float2(0.013,0.0055),pixel);
    half3 tongueTint = lerp(tongueColor,CandyColor(half3(1,0.76,0.79)),gleam*0.70);
    return half4(lerp(lip,lerp(dark,tongueTint,tongueMask),inside),mark);
}

void PaintFace(float3 rest, float2 p, float pixel, inout half3 color, inout half opacity)
{
    float4 eyes = SLIME(_SlimeEyes), mouth = SLIME(_SlimeMouth), face = SLIME(_SlimeExpression);
    if (rest.z <= 0 || p.y < min(eyes.y-0.195,mouth.y-0.107) || p.y > max(eyes.y+0.134,mouth.y+0.099)) return;

    int mood = (int)face.x;
    float wave = 0.5-0.5*cos(face.w*6.283185);
    half3 ink = CandyColor(half3(0.21,0.105,0.27));
    half3 lip = CandyColor(half3(0.43,0.15,0.29));
    half3 coral = CandyColor(half3(1,0.50,0.65));
    half3 blushColor = CandyColor(half3(1,0.39,0.58));
    half3 water = CandyColor(half3(0.50,0.83,1));
    half3 light = CandyColor(half3(0.96,0.99,1));
    [unroll] for (int i = 0; i < 2; i++)
    {
        float side = i == 0 ? -1.0 : 1.0;
        float2 e = p-(eyes.xy + float2(side*eyes.z,0));
        float2 cheek = e - float2(side*(0.084+0.012*face.z*(mood == Chewing ? 1 : 0)),-0.071);
        bool pink = mood == Happy || mood == Bashful || mood == Playful || mood == Excited;
        if (abs(cheek.x) < 0.075 + pixel && abs(cheek.y) < 0.039 + pixel)
        {
            half blush = SoftEllipse(cheek,float2(0.064,0.029),pixel) * (pink ? 0.66 : 0.39);
            color = lerp(color,blushColor,blush);
            opacity = lerp(opacity,1,blush*0.46);
            if (pink || mood == Chewing || mood == Angry)
            {
                half marks = 0;
                [unroll] for (int stripe = -1; stripe <= 1; stripe++)
                {
                    float2 streak = cheek-float2(stripe*0.018,0);
                    marks = max(marks,Stroke(streak,float2(0.007,-0.012),float2(-0.007,0.012),0.0037,pixel));
                }
                color = lerp(color,lerp(blushColor,lip,0.48),marks*(mood == Bashful ? 0.88 : 0.52));
            }
        }

        if (mood == Teary && abs(e.x) < 0.061 + pixel && e.y < -0.027 && e.y > -0.193)
        {
            float drip = frac(face.w+(i == 0 ? 0 : 0.34));
            float track = side*0.022;
            half trail = Stroke(e,float2(track,-0.042),float2(track*1.55,-0.163),0.013,pixel);
            float2 drop = e-float2(track*(1+0.53*drip),-0.057-0.096*drip);
            half bead = SoftEllipse(drop,float2(0.022,0.032),pixel)*(1-smoothstep(0.78,1,drip));
            half shine = SoftEllipse(drop-float2(-0.006,-0.006),float2(0.006,0.012),pixel)*bead;
            color = lerp(color,water,max(trail*0.77,bead));
            color = lerp(color,light,shine*0.92);
            opacity = lerp(opacity,1,max(trail,bead)*0.69);
        }
        if (abs(e.x) < 0.098 + pixel && abs(e.y) < 0.109 + pixel)
        {
            half4 eye = SlimeEye(e,mood,side,face.y,wave,face.w,pixel,ink);
            color = lerp(color,eye.rgb,eye.a);
            opacity = lerp(opacity,1,eye.a);
        }

        if (abs(e.x-side*0.104) < 0.047 + pixel && abs(e.y-0.054) < 0.064 + pixel)
        {
            float2 accent = e-float2(side*0.104,0.054);
            if (mood == Excited || mood == Eager)
            {
                float size = 0.027+0.014*(i == 0 ? wave : 1-wave);
                half star = FaceStar(accent,size,pixel);
                color = lerp(color,CandyColor(half3(1,0.99,0.77)),star*0.91);
                opacity = lerp(opacity,1,star);
            }
            if (mood == Worried && i == 1)
            {
                accent.y += 0.012*wave;
                half drop = SoftEllipse(accent,float2(0.023,0.032),pixel);
                half tip = Stroke(accent,float2(0,0.034),float2(-0.009,0.004),0.010,pixel);
                half shine = SoftEllipse(accent-float2(0.007,-0.004),float2(0.005,0.009),pixel);
                color = lerp(color,water,max(drop,tip));
                color = lerp(color,light,shine);
                opacity = lerp(opacity,1,max(drop,tip));
            }
        }
    }

    float2 m = p-mouth.xy;
    if (abs(m.x) > 0.115 + pixel || abs(m.y) > 0.098 + pixel) return;
    half4 lips = FaceMouth(m,mood,face.z,wave,pixel,lip,ink,coral);
    color = lerp(color,lips.rgb,lips.a);
    opacity = lerp(opacity,1,lips.a);
    if (mood == Playful)
    {
        float2 tongue = m - float2(0.033,-0.033);
        half outline = SoftEllipse(tongue,float2(0.025,0.031),pixel);
        half center = SoftEllipse(tongue,float2(0.019,0.025),pixel);
        half groove = Stroke(tongue,float2(-0.002,-0.010),float2(0.002,0.011),0.003,pixel);
        half3 pink = lerp(coral,lip,groove*0.53);
        color = lerp(color,lerp(lip,pink,center),outline);
        opacity = lerp(opacity,1,outline);
    }
    if (mood == Sleepy)
    {
        float2 bubble = m-float2(0.056+0.013*wave,0.019+0.023*wave);
        half mask = Bubble(bubble,0.018+0.014*wave,pixel);
        color = lerp(color,light,mask*0.87);
        opacity = lerp(opacity,1,mask*0.77);
    }
}

#endif
