Shader "Workshop/Emberglass Heat Veil"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Inputs { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Inputs input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float t = _Time.y;
                float ripples = sin(uv.x * 39 + sin(uv.y * 10 - t * 2.6) * 1.8 - t * 2.2) * .5 + .5;
                float swells = sin(uv.x * 19 - uv.y * 15 + t * 2.7) * .5 + .5;
                float strands = pow(ripples, 5) * (.3 + .7 * swells);
                float edge = smoothstep(0, .07, uv.x) * smoothstep(0, .07, 1 - uv.x);
                float crest = .35 + .65 * smoothstep(1, .30, uv.y);
                half3 color = lerp(half3(.91, .23, .08), half3(1.2, .77, .36), strands);
                return half4(color, edge * crest * (.22 + .62 * strands));
            }
            ENDHLSL
        }
    }
}
