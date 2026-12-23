#ifndef SLIME_SILHOUETTE_INCLUDED
#define SLIME_SILHOUETTE_INCLUDED

// ContourRest in SlimePrototypeBody uses these same profiles for CPU surface anchors.
static const int Classic = 0, Pudding = 1, Eared = 2, Droplet = 3, Flame = 4, Boulder = 5, RoundedParcel = 6;

float SlimeCap(float t)
{
    // Match the smoothed cap used by the CPU surface anchors.
    const float blend = 0.32;
    const float normalization = 1 + blend * blend / 3;
    if (t <= 1 - blend) return sqrt(t * (2 - t) / normalization);
    float edge = max(0, 1 + blend - t);
    return sqrt(1 - edge * edge * edge / (6 * blend * normalization));
}

float SlimeRadius(float y, float4 shape)
{
    return shape.x * SlimeCap(y / shape.y) * SlimeCap((1-y) / shape.z) * (1-shape.w*y);
}

float ContourBlend(float a, float b, float value)
{
    float t = saturate((value-a)/(b-a));
    return t * t * t * (t * (6*t-15) + 10);
}

float3 ContourRest(float y, float2 radial, float radius, int contour)
{
    float3 rest = float3(radial.x*radius,y,radial.y*radius);
    switch (contour)
    {
        case Pudding:
            radius *= 1 + 0.027 * (1-ContourBlend(0.30,0.64,y));
            return float3(radial.x*radius,y,radial.y*radius*0.95);
        case Eared:
        {
            float ears = ContourBlend(0.75,0.99,abs(radial.x)*0.94 + radial.y*0.34)
                * (1-ContourBlend(0.018,0.182,abs(y-0.793)));
            return float3(rest.x*(1+0.045*ears),y+0.135*ears,rest.z*0.95);
        }
        case Droplet:
        {
            float neck = ContourBlend(0.46,1,y);
            radius *= lerp(1.01,0.88,neck);
            return float3(radial.x*radius-0.060*neck,y,radial.y*radius*0.96);
        }
        case Flame:
        {
            float curl = ContourBlend(0.50,1,y);
            float lick = ContourBlend(0.61,0.98,radial.x*0.96 + radial.y*0.28)
                * (1-ContourBlend(0.012,0.18,abs(y-0.71)));
            radius *= lerp(1.01,0.88,curl);
            return float3(radial.x*radius-0.070*curl,y+0.085*lick,radial.y*radius*0.95);
        }
        case Boulder:
        {
            float corners = radial.x*radial.y;
            radius *= (0.985+0.24*corners*corners) * (1+0.025*(1-ContourBlend(0.63,0.97,y)));
            return float3(radial.x*radius,y,radial.y*radius*0.95);
        }

        case RoundedParcel:
        {
            radius *= 1 + .23 * ContourBlend(.38,.79,y) * (1-ContourBlend(.86,1,y));
            float2 squared = radial * radial;
            radius *= rsqrt(sqrt(max(.0001,dot(squared,squared))));
            return float3(radial.x*radius,y,radial.y*radius*.91);
        }
        default:
            return rest;
    }
}

float3 DeformSlime(float3 rest, float y, float3 scale, float3 bend, float3 pull)
{
    float low = 1-y;
    float radialScale = scale.x * (1 + scale.z*low*low);
    return float3(rest.x*radialScale,rest.y*scale.y,rest.z*radialScale)
        + bend*y*y + pull*(0.25*y + 0.9*low*low);
}

float3 ContourNormal(float y, float2 radial, float radius, int contour,
    float4 shape, float3 scale, float3 bend, float3 pull)
{
    float lower = max(0,y-0.009), upper = min(1,y+0.009);
    float3 around;
    if (contour == Classic || contour == Pudding || contour == Droplet)
    {
        float depth = contour == Classic ? 1 : (contour == Pudding ? 0.95 : 0.96);
        around = float3(radial.y,0,-radial.x*depth);
    }
    else
    {
        float2 turn = float2(radial.y,-radial.x)*0.033;
        around = DeformSlime(ContourRest(y,normalize(radial+turn),radius,contour),y,scale,bend,pull)
            - DeformSlime(ContourRest(y,normalize(radial-turn),radius,contour),y,scale,bend,pull);
    }
    float3 along = DeformSlime(ContourRest(upper,radial,SlimeRadius(upper,shape),contour),upper,scale,bend,pull)
        - DeformSlime(ContourRest(lower,radial,SlimeRadius(lower,shape),contour),lower,scale,bend,pull);
    return normalize(cross(around,along));
}

#endif
