Shader "Workshop/Magic Farm Sparkle"
{
    Properties
    {
        [HideInInspector] _Star ("Sparkle Shape", Range(0,1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+6" }
        Pass
        {
            Name "Magic Farm Sparkle"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Star;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = abs(input.uv * 2 - 1);
                float radius = length(p);
                float diamond = sqrt(p.x) + sqrt(p.y * 0.86);
                half star = 1 - smoothstep(0.69, 0.88, diamond);
                half core = 1 - smoothstep(0.03, 0.19, radius);
                half aura = (1 - smoothstep(0, 0.98, radius)) * (1 - smoothstep(0.07, 0.85, radius));
                half alpha = saturate(star * (0.80 * _Star) + aura * lerp(0.92, 0.44, _Star)) * input.color.a;
                half3 tint = lerp(input.color.rgb, half3(0.87, 0.98, 1), core * 0.58);
                return half4(MixFog(tint, input.fog) * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
