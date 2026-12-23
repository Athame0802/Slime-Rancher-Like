Shader "SlimePrototype/Crowd"
{
    Properties
    {
        [MainColor] _BaseColor("Body color", Color) = (1,0.24,0.07,1)
        _SlimeShape("Width, foot, shoulder and taper", Vector) = (0.59,0.262,0.796,0.039)
        _SlimeScale("Radial scale, height and lower bulge", Vector) = (1,0.95,0,0)
        _SlimeBend("Upper bend", Vector) = (0,0,0,0)
        _SlimePull("Lower body pull", Vector) = (0,0,0,0)
        _SlimeEyes("Eye center and half spacing", Vector) = (0,0.44,0.22,0)
        _SlimeMouth("Mouth center", Vector) = (0,0.344,0,0)
        _SlimeExpression("Face, blink, chew and animation phase", Vector) = (1,1,0,0)
        _SlimeSurface("Jelly finish, gloss, light detail and silhouette", Vector) = (0,0.85,1,1)
        [HideInInspector] _SlimeMarking("Accent color and marking", Color) = (1,1,1,0)
        [Header(Pastel Jelly)]
        [NoScaleOffset] _BrushMap("Brush Texture (R)", 2D) = "gray" {}
        _BrushStrength("Brush Strength", Range(0,1)) = 0.15
        _BrushScale("Brush Tiling", Float) = 1.6
        _SkyTint("Sky Tint", Color) = (0.43,0.74,1,1)
        _BlushTint("Blush Tint", Color) = (1,0.61,0.80,1)
        _PaletteStrength("Pastel Blend", Range(0,1)) = 0.27
        _TransmissionTint("Scatter Tint", Color) = (1,0.56,0.79,1)
        _ScatterStrength("Subsurface Strength", Range(0,2)) = 1.15
        _OpticalDepth("Optical Density", Range(0,4)) = 1.2
        _TransparentShadowStrength("Transparent Shadow Strength", Range(0,1)) = 0.42
        [HideInInspector] _SrcBlend("Source blend", Float) = 1
        [HideInInspector] _DstBlend("Destination blend", Float) = 0
        [HideInInspector] _ZWrite("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "DisableBatching"="True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
        #include "PastelLighting.hlsl"

        TEXTURE2D(_BrushMap);
        SAMPLER(sampler_BrushMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _SkyTint, _BlushTint, _TransmissionTint;
            half _BrushStrength, _PaletteStrength, _ScatterStrength, _OpticalDepth;
            float _BrushScale;
            half _TransparentShadowStrength, _ZWrite;
        CBUFFER_END
        float4x4 _SlimeBodyWorldToLocal;

        // Deliberately use classic GPU instancing, not the SRP Batcher: all slimes share
        // one mesh per LOD and one material, with only these small per-instance values.
        UNITY_INSTANCING_BUFFER_START(Slime)
            UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeShape)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeScale)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeBend)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimePull)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeEyes)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeMouth)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeExpression)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeSurface)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeMarking)
        UNITY_INSTANCING_BUFFER_END(Slime)
        #define SLIME(prop) UNITY_ACCESS_INSTANCED_PROP(Slime, prop)

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 restOS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 positionWS : TEXCOORD2;
            float4 shadowCoord : TEXCOORD3;
            half fog : TEXCOORD4;
            half shadowThickness : TEXCOORD5;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        #include "SlimeSilhouette.hlsl"

        void SlimeVertex(float3 parameter, out float3 rest, out float3 position, out float3 normal)
        {
            float4 shape = SLIME(_SlimeShape);
            float3 scale = SLIME(_SlimeScale).xyz;
            float3 bend = SLIME(_SlimeBend).xyz;
            float3 pull = SLIME(_SlimePull).xyz;
            int contour = (int)SLIME(_SlimeSurface).w;
            float y = saturate(parameter.y);
            float radius = SlimeRadius(y,shape);
            float2 radial = parameter.xz;
            rest = float3(radial.x * radius, y, radial.y * radius);
            position = DeformSlime(ContourRest(y,radial,radius,contour),y,scale,bend,pull);
            if (y > 0.9999) { normal = float3(0,1,0); return; }
            if (y < 0.0001) { normal = float3(0,-1,0); return; }
            normal = ContourNormal(y,radial,radius,contour,shape,scale,bend,pull);
        }

        float3 JellyMeshRest(float3 positionWS)
        {
            float3 bodyPosition = mul(_SlimeBodyWorldToLocal, float4(positionWS,1)).xyz;
            float3 scale = SLIME(_SlimeScale).xyz;
            float3 bend = SLIME(_SlimeBend).xyz;
            float3 pull = SLIME(_SlimePull).xyz;

            // Invert the body's height deformation to keep the pigment aligned across the join.
            float a = bend.y + 0.9 * pull.y;
            float b = scale.y - 1.55 * pull.y;
            float h = bodyPosition.y - 0.9 * pull.y;
            float y = saturate(2 * h / max(0.001, b + sqrt(max(0, b*b + 4*a*h))));
            float low = 1 - y;
            float radialScale = scale.x * (1 + scale.z * low * low);
            float2 radial = (bodyPosition.xz - bend.xz * y*y - pull.xz * (0.25*y + 0.9*low*low)) / radialScale;
            return float3(radial.x, y, radial.y);
        }

        Varyings Vert(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 position, normal;
            bool jellyMesh = SLIME(_SlimeScale).w > 0.5;
            if (jellyMesh)
            {
                position = input.positionOS.xyz;
                normal = input.normalOS;
            }
            else SlimeVertex(input.positionOS.xyz, output.restOS, position, normal);
            VertexPositionInputs positions = GetVertexPositionInputs(position);
            if (jellyMesh) output.restOS = JellyMeshRest(positions.positionWS);
            output.positionCS = positions.positionCS;
            output.positionWS = positions.positionWS;
            output.normalWS = TransformObjectToWorldNormal(normal);
            output.shadowCoord = GetShadowCoord(positions);
            output.fog = ComputeFogFactor(positions.positionCS.z);
            return output;
        }

        #include "SlimeJellySurface.hlsl"
        #include "SlimeFace.hlsl"

        half4 Frag(Varyings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            bool jellyMesh = SLIME(_SlimeScale).w > 0.5;
            half3 normal = normalize(input.normalWS);
            float2 uv = float2(input.restOS.x * (0.6 / SLIME(_SlimeShape).x), input.restOS.y);
            float pixel = clamp(max(length(ddx(uv)),length(ddy(uv)))*0.57,0.0007,0.020);
            half4 baseColor = SLIME(_BaseColor);
            half4 surface = SLIME(_SlimeSurface);
            InputData lighting = PastelInput(input.positionWS, input.positionCS, input.shadowCoord, normal, 0);
            half facing = saturate(dot(normal, lighting.viewDirectionWS));
            half3 restNormal = SafeNormalize(input.restOS - float3(0,0.50,0));
            half brush = PastelBrush(TEXTURE2D_ARGS(_BrushMap, sampler_BrushMap), input.restOS * _BrushScale, restNormal);
            half3 tint = baseColor.rgb;
            if (!jellyMesh)
                tint = MarkedJellyTint(input.restOS, uv, pixel, tint, SLIME(_SlimeMarking));
            half3 pigment = JellyPigment(input.restOS, tint) * (1 + (brush - 0.5h) * _BrushStrength);
            half smoothness = saturate(lerp(0.30h, 0.88h, surface.y) + (brush - 0.5h) * _BrushStrength * 0.42h);

            PastelScattering scatter;
            scatter.tint = lerp(_TransmissionTint.rgb, tint, 0.33h);
            scatter.strength = _ScatterStrength * (surface.x == 4 ? 0.30h : 1.0h);
            scatter.opticalDepth = _OpticalDepth * lerp(0.20h, 1.0h, facing);
            // The deformed body has an approximate chord length proportional to its world-space diameter.
            float3 scaleOS = SLIME(_SlimeScale).xyz;
            float diameterOS = max(SLIME(_SlimeShape).x * 2 * scaleOS.x, scaleOS.y);
            float worldScale = jellyMesh ? rcp(length(_SlimeBodyWorldToLocal[1].xyz))
                : length(TransformObjectToWorldDir(float3(0,1,0), false));
            scatter.shadowTravel = 1.13 * diameterOS * worldScale;
            half3 color = PastelPBR(lighting, pigment, 0, smoothness, scatter, surface.z > 0.5h);
            half opacity;
            float3 paint = input.restOS;
            if (jellyMesh) paint.z = -1;
            PaintJelly(paint,uv,pixel,facing,baseColor,surface.xy,(int)surface.w,color,opacity);
            if (!jellyMesh && SLIME(_SlimeMarking).a == 7)
            {
                half2 lights = FireflyLights(input.restOS,uv,pixel);
                color += SLIME(_SlimeMarking).rgb * (lights.x * .30h + lights.y * .57h);
            }
            if (!jellyMesh) PaintFace(input.restOS,uv,pixel,color,opacity);
            return half4(MixFog(color,input.fog),opacity);
        }

        float3 _LightDirection, _LightPosition;
        Varyings ShadowVert(Attributes input)
        {
            Varyings output = Vert(input);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition-output.positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
            output.shadowThickness = saturate(dot(output.normalWS, lightDirection));
            output.positionCS = ApplyShadowClamping(TransformWorldToHClip(
                ApplyShadowBias(output.positionWS,output.normalWS,lightDirection)));
            return output;
        }

        half4 ShadowFrag(Varyings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            // Spread partial opacity across shadow-map texels so soft filtering can average it.
            [branch] if (_ZWrite < 0.5h)
            {
                half coverage = saturate(SLIME(_BaseColor).a * _TransparentShadowStrength)
                    * lerp(0.35h, 1.0h, input.shadowThickness);
                clip(coverage - max(InterleavedGradientNoise(input.positionCS.xy, 0), 0.0001));
            }
            return 0;
        }

        half4 DepthFrag(Varyings input) : SV_Target { return 0; }
        half4 NormalsFrag(Varyings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            half3 normal = normalize(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(normal);
                return half4(PackFloat2To888(saturate(oct*0.5+0.5)),0);
            #else
                return half4(normal,0);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }
        Pass
        {
            Name "WorkSelectionMask"
            Tags { "LightMode"="WorkSelectionMask" }
            ZTest Always
            ZWrite Off
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment SelectionFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            half4 SelectionFragment(Varyings input) : SV_Target
            {
                float sceneDepth = SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS));
                #if UNITY_REVERSED_Z
                    clip(input.positionCS.z - sceneDepth + 0.000025);
                #else
                    clip(sceneDepth - input.positionCS.z + 0.000025);
                #endif
                return half4(1, 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
