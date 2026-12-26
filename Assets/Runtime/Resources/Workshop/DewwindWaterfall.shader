Shader "SlimeRancher/Dewwind Waterfall"
{
    Properties
    {
        _Tint ("Water tint", Color) = (.56, .78, .76, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-12" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 mode : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float mode : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.mode = input.mode.x;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float Cell(float2 p)
            {
                float3 seed = frac(p.xyx * .1031);
                seed += dot(seed, seed.yzx + 33.33);
                return frac((seed.x + seed.y) * seed.z);
            }

            float Ripples(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Cell(i), Cell(i + float2(1, 0)), f.x),
                            lerp(Cell(i + float2(0, 1)), Cell(i + 1), f.x), f.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float time = _Time.y;
                half3 whitewater = half3(.88, .98, .95);
                half3 color;
                half alpha;
                if (input.mode > .5)
                {
                    float2 p = input.uv * 2.0 - 1.0;
                    float radius = length(p);
                    float grain = Ripples(p * 10.0 - float2(0, time * 1.9));
                    float froth = smoothstep(.30, .68, grain);
                    float expanding = smoothstep(.64, .94, sin((radius - time * .42) * 27.0 + grain * 2.7));
                    float ring = expanding * smoothstep(.22, .51, radius);
                    color = lerp(_Tint.rgb, whitewater, .46 + froth * .48);
                    alpha = (1.0 - smoothstep(.56, 1.0, radius)) * (.43 * froth + .39 * ring);
                }
                else
                {
                    float x = input.uv.x;
                    float y = input.uv.y;
                    float drift = y * 12.0 - time * (4.1 + .45 * sin(x * 11.0));
                    float wobble = sin(y * 12.0 - time * 1.3) * .38;
                    float bands = Ripples(float2(x * 17.0 + wobble, drift * .64));
                    float filaments = Ripples(float2(x * 42.0 - wobble, drift * 1.48));
                    float froth = smoothstep(.49, .87, bands * .76 + filaments * .35);
                    float farEnd = smoothstep(.63, 1.0, y);
                    float edges = smoothstep(0.0, .065, x) * (1.0 - smoothstep(.935, 1.0, x));
                    float ends = smoothstep(0.0, .13, y) * (1.0 - smoothstep(.965, 1.0, y));
                    color = lerp(_Tint.rgb * .90, whitewater, .17 + froth * .57 + farEnd * .20);
                    alpha = edges * ends * (.62 + bands * .14 + froth * .14);
                }
                return half4(MixFogColor(color, unity_FogColor.rgb, input.fog), alpha);
            }
            ENDHLSL
        }
    }
}
