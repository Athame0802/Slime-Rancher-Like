Shader "SlimeRancher/World Water"
{
    Properties
    {
        _Tint ("Water tint", Color) = (.18, .53, .68, 1)
        _Waves ("Wave strength", Range(0, 1)) = 1
        _LocalOpacity ("Opacity", Range(0, 1)) = 1
        [HideInInspector] _Tide ("Coast center and tide", Vector) = (0, 0, 0, 0)
        [HideInInspector] _RiverFlow ("River direction and midpoint", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            float4 _Tide;
            float4 _RiverFlow;
            half _Waves;
                half _LocalOpacity;
            CBUFFER_END

            float4 _RanchTwilight;
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float fog : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                float distanceToCoast = distance(output.world.xz, _Tide.xy);
                output.world.y += _Tide.z * (1.0 - smoothstep(66.0, 119.0, distanceToCoast)) * _Tide.w;
                output.positionCS = TransformWorldToHClip(output.world);
                output.eyeDepth = -TransformWorldToView(output.world).z;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams);
                float shallows = max(0.0, sceneDepth - input.eyeDepth);
                float phase = _Time.y;
                float a = dot(input.world.xz, float2(.69, .44)) + phase * .72;
                float b = dot(input.world.xz, float2(-.36, 1.07)) - phase * 1.05;
                float ripple = sin(a) * .6 + sin(b) * .4;
                float fresnel = pow(1.0 - saturate(abs(normalize(_WorldSpaceCameraPos - input.world).y)), 4.0);
                float shore = 1.0 - smoothstep(.05, .85, shallows);
                float crest = smoothstep(.72, .96, ripple) * (.11 + shore * .36) * _Waves;
                half3 color = lerp(_Tint.rgb * .73, _Tint.rgb * 1.18 + half3(.08, .13, .10),
                    saturate(shore * .8 + fresnel * .48 + ripple * .08));
                color = lerp(color, half3(.78, .96, .92), saturate(crest + shore * .38));
                if (_RiverFlow.w > .5)
                {
                    float along = abs(dot(input.world.xz, _RiverFlow.xy) - _RiverFlow.z);
                    float across = dot(input.world.xz, float2(-_RiverFlow.y, _RiverFlow.x));
                    float drift = along - phase * 1.7;
                    float threads = smoothstep(.48, .96, sin(across * 12.4 + sin(drift * .71) * .75));
                    float breaks = smoothstep(-.1, .84, sin(drift * 2.13 + across * 3.1));
                    color = lerp(color, half3(.80, .96, .91), threads * breaks * (.17 + .11 * shore));
                }
                float swash = sin(phase*1.35 + b*.32 + shallows*10.0);
                color += _Waves*(.09*shore*swash + .14*smoothstep(.66,.98,ripple));
                color *= lerp(half3(1,1,1),half3(.29,.44,.68),_RanchTwilight.x);
                return half4(MixFogColor(color, unity_FogColor.rgb, input.fog), lerp(.88, .65, shore) * _LocalOpacity);
            }
            ENDHLSL
        }
    }
}
