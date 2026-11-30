#ifndef SLIME_PASTEL_LIGHTING_INCLUDED
#define SLIME_PASTEL_LIGHTING_INCLUDED

struct PastelScattering
{
    half3 tint;
    half strength;
    half opticalDepth;
    float shadowTravel;
};

half PastelBrush(TEXTURE2D_PARAM(brushMap, brushSampler), float3 position, half3 normal)
{
    half3 weights = abs(normal);
    weights *= weights;
    weights *= weights;
    weights /= max(dot(weights, half3(1,1,1)), 0.001h);
    half3 paint = half3(SAMPLE_TEXTURE2D(brushMap, brushSampler, position.zy).r,
                       SAMPLE_TEXTURE2D(brushMap, brushSampler, position.xz).r,
                       SAMPLE_TEXTURE2D(brushMap, brushSampler, position.xy).r);
    // A neutral gray brush map leaves the pigment and roughness unchanged.
    return saturate(dot(paint, weights) * 2.5h - 0.75h);
}

half3 PastelPigment(half3 albedo, half3 cool, half3 warm, half warmMask, half strength)
{
    half3 wash = lerp(cool, warm, saturate(warmMask));
    return lerp(albedo, wash * (0.72h + 0.32h * Luminance(albedo)), strength);
}

InputData PastelInput(float3 positionWS, float4 positionCS, float4 vertexShadowCoord,
    half3 normalWS, half3 vertexLighting)
{
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalWS = normalWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    inputData.bakedGI = SampleSH(normalWS);
    inputData.vertexLighting = vertexLighting;
    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
        inputData.shadowCoord = vertexShadowCoord;
    #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        inputData.shadowCoord = TransformWorldToShadowCoord(positionWS);
    #endif
    return inputData;
}

half3 PastelDirect(Light light, BRDFData brdf, InputData inputData, half3 scatterColor,
    half scatterShadow)
{
    #if defined(_LIGHT_LAYERS)
        if (!IsMatchingLightLayer(light.layerMask, GetMeshRenderingLayer()))
            return 0;
    #endif

    half3 normal = inputData.normalWS;
    half3 view = inputData.viewDirectionWS;
    half facing = dot(normal, light.direction);
    half wrap = max(0, saturate((facing + 0.55h) / 1.55h) - saturate(facing));
    half phase = Pow4(saturate(dot(-light.direction, view)));
    half through = saturate(-facing) * (0.30h + 0.70h * phase);
    half3 diffuseScatter = scatterColor * (wrap * 0.45h * light.shadowAttenuation + through * scatterShadow);
    return LightingPhysicallyBased(brdf, light, normal, view)
        + diffuseScatter * light.color * light.distanceAttenuation;
}

half3 PastelPBR(InputData inputData, half3 pigment, half metallic, half smoothness,
    PastelScattering scatter, bool detailedLighting)
{
    BRDFData brdf;
    half alpha = 1;
    InitializeBRDFData(pigment, metallic, half3(0,0,0), smoothness, alpha, brdf);
    half4 shadowMask = CalculateShadowMask(inputData);
    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
    Light mainLight = GetMainLight(inputData, shadowMask, ao);
    MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI);

    // Beer-Lambert extinction gives thicker parts darker, more saturated transmission.
    half3 absorption = lerp(1.85h, 0.35h, scatter.tint);
    half3 transmission = exp2(-1.442695h * absorption * scatter.opticalDepth);
    half3 scatterColor = lerp(pigment, scatter.tint, 0.48h) * transmission
        * (scatter.strength * (1.0h - metallic));
    half mainScatterShadow = mainLight.shadowAttenuation;
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS) && !defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        // Sample near the light-facing surface so the object can transmit light through its own shadow.
        half back = saturate(dot(-inputData.normalWS, mainLight.direction));
        [branch] if (scatter.shadowTravel > 0 && scatter.strength > 0 && back > 0.02h && mainScatterShadow < 0.99h)
        {
            // A conservative chord also clears flatter silhouettes and blade edges.
            float travel = scatter.shadowTravel * lerp(0.55, 1.0, back);
            float3 entryWS = inputData.positionWS + mainLight.direction * travel;
            half entryShadow = MainLightShadow(TransformWorldToShadowCoord(entryWS), entryWS,
                shadowMask, _MainLightOcclusionProbes);
            mainScatterShadow = max(mainScatterShadow, entryShadow * 0.94h);
        }
    #endif

    half3 color = PastelDirect(mainLight, brdf, inputData, scatterColor, mainScatterShadow);

    [branch] if (detailedLighting)
    {
        BRDFData noCoat = (BRDFData)0;
        color += GlobalIllumination(brdf, noCoat, 0, inputData.bakedGI, ao.indirectAmbientOcclusion,
            inputData.positionWS, inputData.normalWS, inputData.viewDirectionWS,
            inputData.normalizedScreenSpaceUV);

        #if defined(_ADDITIONAL_LIGHTS)
            #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, ao);
                    color += PastelDirect(light, brdf, inputData, scatterColor, light.shadowAttenuation);
                }
            #endif

            uint lightCount = GetAdditionalLightsCount();
            LIGHT_LOOP_BEGIN(lightCount)
                Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, ao);
                color += PastelDirect(light, brdf, inputData, scatterColor, light.shadowAttenuation);
            LIGHT_LOOP_END
        #endif
    }
    else
    {
        color += inputData.bakedGI * brdf.diffuse * ao.indirectAmbientOcclusion;
    }
    return color + inputData.vertexLighting * brdf.diffuse;
}

#endif
