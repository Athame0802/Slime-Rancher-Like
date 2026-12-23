Shader "Workshop/Ink Footprints"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }
            float Oval(float2 p, float2 center, float2 scale)
            {
                return 1.0 - smoothstep(0.71, 1.0, length((p-center) / scale));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv;
                float print = max(Oval(p,float2(.5,.33),float2(.25,.24)), Oval(p,float2(.50,.60),float2(.29,.16)));
                print = max(print, Oval(p,float2(.35,.82),float2(.105,.106)));
                print = max(print, Oval(p,float2(.56,.86),float2(.094,.089)));
                print = max(print, Oval(p,float2(.73,.78),float2(.072,.082)));
                return half4(input.color.rgb, input.color.a * print);
            }
            ENDHLSL
        }
    }
}
