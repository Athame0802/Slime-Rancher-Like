Shader "SlimePrototype/Crowd"
{
    Properties
    {
        [MainColor] _BaseColor("Body color", Color) = (1,0.24,0.07,1)
        _SlimeShape("Width, bottom, top, normalization", Vector) = (0.58,0.24,0.72,1.7)
        _SlimeScale("Radial and vertical scale", Vector) = (1,1,0,0)
        _SlimeBend("Bend and pull", Vector) = (0,0,0,0)
        _SlimeEyes("Eye center and half spacing", Vector) = (0,0.59,0.18,0)
        _SlimeMouth("Mouth center", Vector) = (0,0.44,0,0)
        _SlimeFaceEyes("Height, tilt, curve, highlight", Vector) = (0.065,0,0,1)
        _SlimeFaceMouth("Width, upper, lower, tongue", Vector) = (0.155,-0.025,-0.18,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "DisableBatching"="True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        // Deliberately use classic GPU instancing, not the SRP Batcher: all slimes share
        // one mesh per LOD and one material, with only these small per-instance values.
        UNITY_INSTANCING_BUFFER_START(Slime)
            UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeShape)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeScale)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeBend)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeEyes)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeMouth)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeFaceEyes)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SlimeFaceMouth)
        UNITY_INSTANCING_BUFFER_END(Slime)
        #define SLIME(prop) UNITY_ACCESS_INSTANCED_PROP(Slime, prop)

        struct Attributes
        {
            float4 positionOS : POSITION;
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
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        void SlimeVertex(float3 parameter, out float3 rest, out float3 position, out float3 normal)
        {
            float4 shape = SLIME(_SlimeShape);
            float2 scale = SLIME(_SlimeScale).xy;
            float3 bend = SLIME(_SlimeBend).xyz;
            float y = saturate(parameter.y);
            float radius = shape.x * pow(y, shape.y) * pow(1-y, shape.z) * shape.w;
            rest = float3(parameter.x * radius, y, parameter.z * radius);
            position = rest * float3(scale.x, scale.y, scale.x) + bend * y*y;
            if (y > 0.9999) normal = float3(0,1,0);
            else if (y < 0.0001) normal = float3(0,-1,0);
            else normal = normalize(float3(parameter.x, -radius * (shape.y/y - shape.z/(1-y)), parameter.z));
            // Inverse-transpose of the squash/stretch/bend Jacobian.
            normal = normalize(float3(normal.x / scale.x,
                (normal.y - 2*y*dot(bend.xz, normal.xz)/scale.x) / (scale.y + 2*y*bend.y), normal.z / scale.x));
        }

        Varyings Vert(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 position, normal;
            SlimeVertex(input.positionOS.xyz, output.restOS, position, normal);
            VertexPositionInputs positions = GetVertexPositionInputs(position);
            output.positionCS = positions.positionCS;
            output.positionWS = positions.positionWS;
            output.normalWS = TransformObjectToWorldNormal(normal);
            output.shadowCoord = GetShadowCoord(positions);
            output.fog = ComputeFogFactor(positions.positionCS.z);
            return output;
        }

        half Disc(float2 uv)
        {
            float edge = dot(uv, uv);
            float aa = max(fwidth(edge), 0.001);
            return 1 - smoothstep(1-aa, 1+aa, edge);
        }

        half3 FaceColor(float3 rest, half3 body)
        {
            // Paint the face on the front surface. No extra meshes/materials or texture memory.
            float2 p = float2(rest.x * (0.58 / SLIME(_SlimeShape).x), rest.y);
            float4 eyes = SLIME(_SlimeEyes), mouth = SLIME(_SlimeMouth);
            float4 e = SLIME(_SlimeFaceEyes), m = SLIME(_SlimeFaceMouth);
            if (rest.z <= 0 || p.y < min(eyes.y-0.10,mouth.y-0.20) || p.y > max(eyes.y+0.10,mouth.y+0.05)) return body;
            half front = step(0.0001, rest.z);
            half eyeMask = 0, highlightMask = 0;
            [unroll] for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float x = p.x - eyes.x - side * eyes.z;
                float u = x / 0.041;
                float y = p.y - eyes.y - e.z*(1-u*u) - side*e.y*x;
                half eye = Disc(float2(u, y / max(e.x,0.004)));
                eyeMask = max(eyeMask, eye);
                float visible = max(e.w, 0.001);
                half shine = Disc(float2((x+0.010)/(0.012*visible),
                    (y - e.x*0.38) / max(e.x*0.22*visible,0.00001)));
                highlightMask = max(highlightMask, shine * eye * e.w);
            }
            float mx = (p.x-mouth.x) / max(m.x,0.001);
            float arc = sqrt(saturate(1-mx*mx));
            float my = p.y-mouth.y;
            float halfHeight = max((m.y-m.z)*0.5,0.001);
            half mouthMask = Disc(float2(mx, (my-(m.y+m.z)*0.5*arc)/halfHeight));
            float tongueVisibility = max(m.w,0.001);
            float tongueY = (my/max(arc,0.001)-m.z) / max(m.y-m.z,0.001);
            half tongue = Disc(float2(mx/(0.62*tongueVisibility),
                (tongueY-0.22)/(0.16*tongueVisibility))) * mouthMask * m.w;
            half3 ink = half3(0.11,0.015,0.035), tongueColor = half3(0.95,0.12,0.25);
            #ifndef UNITY_COLORSPACE_GAMMA
                ink = SRGBToLinear(ink);
                tongueColor = SRGBToLinear(tongueColor);
            #endif
            half3 color = lerp(body, ink, max(eyeMask,mouthMask)*front);
            color = lerp(color, tongueColor, tongue*front);
            return lerp(color, half3(1,1,1), highlightMask*front);
        }

        half4 Frag(Varyings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half3 normal = normalize(input.normalWS);
            Light light = GetMainLight(input.shadowCoord);
            half3 illumination = SampleSH(normal) + light.color * saturate(dot(normal,light.direction)) * light.distanceAttenuation * light.shadowAttenuation;
            half3 body = SLIME(_BaseColor).rgb * illumination;
            return half4(MixFog(FaceColor(input.restOS,body),input.fog),1);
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
            output.positionCS = ApplyShadowClamping(TransformWorldToHClip(
                ApplyShadowBias(output.positionWS,output.normalWS,lightDirection)));
            return output;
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
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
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
            #pragma fragment DepthFrag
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
    }
}
