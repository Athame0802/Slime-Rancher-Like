Shader "SlimeRancher/Meadow Dew Ground"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Ground Color", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5
        _Metallic ("Metallic", Range(0, 1)) = 0
        _DewStrength ("Dew Glints", Range(0, 2)) = 0.72
        [HideInInspector] _Surface ("Surface", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "MeadowGround"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment MeadowPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "Assets/00.Main/07.Shader/RanchClouds.hlsl"
            #include "Assets/00.Main/07.Shader/RanchDewGlints.hlsl"
            half _DewStrength;

            void MeadowPassFragment(Varyings input, out half4 color : SV_Target0)
            {
                LitPassFragment(input, color);

                InputData ground;
                InitializeInputData(input, half3(0, 0, 1), ground);
                Light sun = GetMainLight(ground.shadowCoord);
                half incline = smoothstep(0.25h, 0.9h, ground.normalWS.y);
                half facing = smoothstep(0.03h, 0.32h, dot(ground.normalWS, sun.direction));
                half daylight = facing * saturate(Luminance(sun.color)) * sun.distanceAttenuation;
                half sheltered = lerp(0.22h, 1.0h, sun.shadowAttenuation);
                half3 sparkle = DewGlints(ground.positionWS, ground.viewDirectionWS, daylight * sheltered * incline, _DewStrength);
                color.rgb += MixFogColor(sparkle, half3(0, 0, 0), ground.fogCoord);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
