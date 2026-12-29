Shader "Workshop/StoryPaper"
{
    Properties
    {
        _BaseMap("Art", 2D) = "white" {}
        _Tint("Tint", Color) = (1,1,1,1)
        _Shape("Shape", Vector) = (0,0,0,0)
        _Sunset("Sunset", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _Tint, _Shape;
            float _Sunset;
        CBUFFER_END
        struct Varyings
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 world : TEXCOORD1;
            float3 normal : TEXCOORD2;
        };
        Varyings vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, float3 normal : NORMAL)
        {
            Varyings o;
            o.world = TransformObjectToWorld(vertex.xyz);
            o.pos = TransformWorldToHClip(o.world);
            o.uv = uv;
            o.normal = TransformObjectToWorldNormal(normal);
            return o;
        }
        float oval(float2 p, float2 size)
        {
            float r = length(p / size);
            return 1 - smoothstep(.93,1.02,r);
        }
        half3 paper(float2 uv)
        {
            float2 q = abs(uv * 2 - 1);
            if (_Shape.z > 0)
                clip(_Shape.z - length(max(0, (q - 1) * _Shape.xy + _Shape.z)));
            half4 art = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(uv, _BaseMap));
            clip(art.a - .52);
            half3 ink = art.rgb * _Tint.rgb;
            // Print directly in the crown's UVs so the ink follows every fold.
            if (_Shape.w >= 4 && _Shape.w <= 6)
            {
                float2 p = uv - .5;
                if (_Shape.w == 6)
                {
                    p.x *= 1.426;
                    p -= float2(round(p.x/.41)*.41, abs(p.x)<.205 ? .13 : -.08);
                    ink = lerp(ink,half3(.97,.19,.075),oval(p,float2(.104,.113)));
                    p -= float2(.056,.125);
                    p.y -= p.x*.53;
                    ink = lerp(ink,half3(.018,.15,.071),oval(p,float2(.074,.033)));
                }
                else
                {
                    p.x = abs(p.x)-.174;
                    p.y -= .166 + p.x*.54;
                    ink = lerp(ink,half3(.62,.81,.25),oval(p,float2(.071,.033)));
                }
            }
            return ink;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half3 base = paper(i.uv);
                if (_Shape.w == 7) return half4(base,1);
                if (_Shape.w == 3)
                {
                    float2 ink = TRANSFORM_TEX(i.uv, _BaseMap);
                    if (_BaseMap_ST.x == 1)
                        ink.x = .5 + IS_FRONT_VFACE(face, .5, -.5) * i.uv.x;
                    half3 field = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, ink).rgb;
                    float edge = min(5*(1-i.uv.x), 6*min(i.uv.y,1-i.uv.y));
                    base = lerp(half3(1,.87,.65), field, smoothstep(.12,.135,edge));
                    base *= .74 + .26*smoothstep(0,.055,i.uv.x);
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float light = abs(dot(normalize(i.normal), sun.direction));
                float2 p = i.uv * _Shape.xy;
                float grain = frac(52.982 * frac(dot(floor(p*68), float2(.06711,.00584)))) - .5;
                float shade = 1;
                if (_Shape.w == 1)
                {
                    float grainY = p.y * 16 + sin(p.x*.59 + sin(p.y)*2) + .35*sin(p.y*22);
                    shade = .92 + .045*sin(grainY) + .04*sin(grainY*3.7);
                }
                if (_Shape.w == 2) shade = 1 - .23 * exp(-abs(i.world.x)*5);
                if (_Shape.z == 1)
                {
                    float2 xy = i.uv * 2 - 1;
                    shade *= .96 + .12*xy.y - .06*xy.x;
                    shade += .12*smoothstep(.92,1.,length(xy));
                }
                half3 ambient = half3(.47,.44,.46);
                half3 key = half3(.69,.675,.61) * (.55 + .45*light) * sun.shadowAttenuation;
                float3 rgb = base * (ambient + key) * (shade + grain*.085);
                float dusk = _Sunset * saturate(.8 + (i.world.y - 1500)*.08);
                return half4(lerp(rgb,rgb*float3(1.15,.58,.49)+float3(.085,.014,.035),dusk),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Offset 1, 1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment shadow
            half4 shadow(Varyings i) : SV_Target { paper(i.uv); return 0; }
            ENDHLSL
        }
    }
}
