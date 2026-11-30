Shader "SlimePrototype/Call Wave"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Call Wave"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fog : TEXCOORD1;
                half alpha : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.alpha = input.color.a;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float angle = atan2(p.y,p.x+0.00001);
                float phase = _Time.y * 16;
                float wobble = 0.061*sin(angle*5-phase) + 0.037*sin(angle*3+phase*0.78);
                float distanceToWave = abs(length(p) - (0.71+wobble));
                float aa = min(0.055,fwidth(distanceToWave)*0.62);
                half band = 1-smoothstep(0.022-aa,0.048+aa,distanceToWave);
                half halo = 1-smoothstep(0.025,0.13,distanceToWave);
                half arc = smoothstep(-0.99,-0.64,sin(angle+0.36+0.25*sin(phase*0.52)));
                half shine = 0.5+0.5*sin(angle*2-phase*0.54);
                half3 color = lerp(half3(0.012,0.48,0.40),half3(0.23,0.93,0.74),shine*band);
                half alpha = saturate(band*0.91 + halo*0.24)*arc*input.alpha;
                return half4(MixFog(color,input.fog),alpha);
            }
            ENDHLSL
        }
    }
}
