Shader "Workshop/Slime Skill Burst"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+15" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off
            ZWrite Off
            Blend One One
            ColorMask RGB

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radius = length(p);
                float edge = 1.0 - smoothstep(0.74, 0.99, radius);
                float aura = exp2(-3.8 * radius * radius);
                float rim = 1.0 - smoothstep(0.015, 0.18, abs(radius - 0.59));
                float axis = abs(p.x * p.y) / max(0.001, dot(p, p));
                float ray = (1.0 - smoothstep(0.015, 0.12, axis)) * smoothstep(0.26, 0.52, radius);
                float intensity = (aura * 0.48 + rim * 0.28 + ray * 0.20) * edge * input.color.a;
                return half4(input.color.rgb * intensity * 1.42, 0);
            }
            ENDHLSL
        }
    }
}
