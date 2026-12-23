Shader "SlimeRancher/Windmill Rune"
{
    Properties
    {
        _Progress ("Aligned vanes", Range(0,3)) = 0
        _Ready ("Windmill ready", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Progress;
            float _Ready;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radius = length(p);
                float angle = atan2(p.y, p.x) - _Time.y * lerp(.15, .85, _Ready) + radius * 1.75;
                float phase = frac(angle / 6.2831853 + 1.0);
                float blade = 1.0 - smoothstep(.07, .10, abs(frac(phase * 3.0) - .5));
                blade *= smoothstep(.11, .19, radius) * (1.0 - smoothstep(.64, .70, radius));
                float lit = floor(phase * 3.0) + .5 < _Progress ? 1.0 : .24;
                float hub = 1.0 - smoothstep(.06, .11, radius);
                float ring = (1.0 - smoothstep(.009, .026, abs(radius - .82))) * lerp(.16, .72, _Ready);
                float glimmer = .69 + .22 * sin(_Time.y * 3.7 + radius * 5.0);
                half3 color = lerp(half3(.31, .88, .70), half3(.91, 1.0, .68), _Ready);
                return half4(color, saturate((blade * lit + hub * .75 + ring) * glimmer));
            }
            ENDHLSL
        }
    }
}
