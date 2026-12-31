Shader "Ranch/Daybreak Sky"
{
    Properties
    {
        [Header(Sky palette)]
        _Zenith ("Upper sky", Color) = (0.19, 0.53, 0.87, 1)
        _Daylight ("Lower sky", Color) = (0.32, 0.78, 0.98, 1)
        _Horizon ("Rose horizon", Color) = (1, 0.68, 0.80, 1)
        _SunRadius ("Sun radius (degrees)", Range(0.4, 2.5)) = 1.4
        _GlareFadeAngle ("Offscreen glare fade (degrees)", Range(3, 60)) = 22
        [Header(Clouds)]
        _CloudShadow ("Cloud undersides", Color) = (0.79, 0.54, 0.76, 1)
        _CloudLight ("Sunlit cloud", Color) = (1, 0.88, 0.83, 1)
        [NoScaleOffset] _CloudMap ("Cloud banks (mass, billows, cirrus)", 2D) = "gray" {}
        _CloudCoverage ("Cloud coverage", Range(0, 1)) = 0.44
        _CloudFrequency ("Cloud pattern frequency", Range(0.4, 2.5)) = 1
        _WindSpeed ("Wind speed (metres per second)", Range(0, 30)) = 5
        _WindDirection ("Wind direction (0 = east, 90 = north)", Range(0, 360)) = 160
        [Header(Ground glints)]
        _DewCool ("Cool sparkle color", Color) = (0.622, 0.887, 1, 1)
        _DewWarm ("Warm sparkle color", Color) = (1, 0.718, 0.812, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SkyVert
            #pragma fragment SkyFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
            #include "RanchClouds.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Daylight, _Horizon, _CloudShadow, _CloudLight;
                float _SunRadius;
            CBUFFER_END

            float4 _RanchTwilight;
            struct SkyVertex { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct SkyVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            SkyVaryings SkyVert(SkyVertex input)
            {
                SkyVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half3 NightStars(float3 ray)
            {
                // Stereographic projection keeps stars round and continuous across the zenith.
                float2 uv = ray.xz * (128.0 / max(0.8, 1.0 + ray.y));
                float3 h = frac(floor(uv).xyx * float3(.1031, .1030, .0973));
                h += dot(h, h.yzx + 33.33);
                float3 seed = frac((h.xxy + h.yzz) * h.zyx);
                float2 delta = frac(uv) - (.28 + .44 * seed.xy);
                float d = length(delta);
                float bright = smoothstep(.994, 1.0, seed.z);
                float radius = lerp(.052, .118, bright);
                float aa = clamp(fwidth(uv.x) * .5, .012, .14);
                float core = 1.0 - smoothstep(radius - aa, radius + aa, d);
                float halo = bright * .28 * exp2(-80.0 * d * d);
                float pulse = .90 + .10 * sin(_Time.y * (1.1 + seed.x) + seed.y * 25.0);
                half3 tint = lerp(half3(.64,.81,1), half3(1,.89,.68), seed.x);
                return tint * (core * (.63 + bright) + halo) * pulse * step(.968, seed.z);
            }

            half CloudDensity(half2 bank, half height)
            {
                bank.r += (RanchCloudCover() - 0.50h) * 0.95h;
                half cover = smoothstep(0.45h, 0.75h, bank.r);
                half base = 0.24h - 0.11h * cover + 0.13h * (0.55h - bank.g);
                half top = base + cover * (0.55h + 0.28h * bank.g);
                half boundary = min(height - base, top - height);
                return smoothstep(-0.065h, 0.11h, boundary) * smoothstep(0.46h, 0.59h, bank.r);
            }

            half4 SkyFrag(SkyVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 ray = normalize(input.direction);
                float3 sun = GetMainLight().direction;
                half glare = RanchGlareVisibility(sun);
                float altitude = max(ray.y, 0.0);
                float towardSun = saturate(dot(ray, sun));
                float sunDistance = length(ray - sun);
                half3 horizon = lerp(_Daylight.rgb, _Horizon.rgb, 0.24 + 0.76 * exp2(-sunDistance * sunDistance * 2.6));
                half3 sky = lerp(horizon, _Daylight.rgb, smoothstep(-0.012, 0.29, altitude));
                sky = lerp(sky, _Zenith.rgb, smoothstep(0.19, 0.85, altitude));
                sky += half3(0.25, 0.095, 0.08) * exp2(-sunDistance * sunDistance * 7.0) * glare;

                float3 eye = GetCameraPositionWS();
                float2 uv = RanchCloudUV(RanchCloudIntersection(eye, ray));
                // Distant cloud banks dissolve into the horizon haze, leaving open sky over the hills.
                half visibility = smoothstep(0.075, 0.26, ray.y) * smoothstep(0.0h, 0.12h, RanchCloudCover());
                half cirrus = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap, uv).b;
                sky = lerp(sky, lerp(_Daylight.rgb, _CloudLight.rgb, 0.62h),
                    smoothstep(0.49h, 0.77h, cirrus) * visibility * 0.33h);

                float radius = radians(_SunRadius);
                float aa = max(fwidth(sunDistance), 0.0003);
                half disc = 1.0h - smoothstep(radius - aa, radius + aa, sunDistance);
                half corona = 0.52h * exp2(-sunDistance * sunDistance * 96.0) + 0.63h * exp2(-sunDistance * 33.0);
                half sunUp = smoothstep(-0.03, 0.055, sun.y);
                half fan = RanchSunFan(ray, sun, RanchCloudUV(RanchCloudIntersection(eye, sun)));
                half rays = fan * exp2(-sunDistance * 4.5) * smoothstep(0.022, 0.085, sunDistance);
                rays *= smoothstep(0.0h, 0.16h, RanchCloudCover());
                float3 haloOffset = sunDistance - float3(0.368, 0.382, 0.397);
                half3 iceHalo = exp2(-haloOffset * haloOffset * 3100.0) * 0.075h;
                sky += (half3(4.8, 3.7, 2.6) * disc + glare * (half3(1.07, 0.54, 0.32) * corona
                    + half3(0.38, 0.25, 0.21) * rays + iceHalo)) * sunUp;

                half night = _RanchTwilight.x;
                sky = lerp(sky,half3(1,.44,.24),_RanchTwilight.y*.55*(1-saturate(altitude)));
                half3 moonSky = lerp(half3(.12,.19,.36),half3(.012,.025,.095),saturate(altitude*1.4));
                moonSky += disc*.92 + corona*.24;
                if (night > 0.0h)
                    moonSky += NightStars(ray) * smoothstep(.045, .29, altitude) * (1.0h - saturate(disc));
                sky = lerp(sky,moonSky,night);
                if (visibility <= 0.0h) return half4(sky, 1);

                // Intersect a high, horizontal layer with a level base and billowing tops.
                #if defined(SHADER_API_MOBILE)
                    const int steps = 7;
                #else
                    const int steps = 12;
                #endif
                float entry = RanchCloudTravel(eye, ray, -35.0);
                float exitDistance = RanchCloudTravel(eye, ray, 70.0);
                float stride = (exitDistance - entry) / steps;
                float stratum = 0.32 + 0.36 * InterleavedGradientNoise(input.positionCS.xy, 0);
                float2 cloudUV = RanchCloudUV(eye.xz + ray.xz * (entry + stride * stratum));
                float2 uvStep = ray.xz * (stride * RanchCloudScale());
                half transmittance = 1;
                half3 scattering = 0;
                UNITY_UNROLL for (int i = 0; i < steps; i++)
                {
                    half h = (i + stratum) / steps;
                    half2 bank = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, cloudUV, 0.65).rg;
                    half density = CloudDensity(bank, h);
                    half2 sunward = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap,
                        cloudUV + sun.xz * 0.017, 1.2).rg;
                    half shade = CloudDensity(sunward, h + 0.16h);
                    half lighting = saturate(0.18h + 0.19h * h + 0.55h * (1.0h - shade)
                        + 0.43h * (bank.g - sunward.g));
                    half3 cloud = lerp(_CloudShadow.rgb, _CloudLight.rgb * 1.38h, lighting);
                    cloud += half3(0.69, 0.34, 0.23) * lighting * lighting * lighting * towardSun;
                    half opacity = 1.0h - exp2(-density * stride * 0.041h);
                    scattering += transmittance * opacity * cloud;
                    transmittance *= 1.0h - opacity;
                    cloudUV += uvStep;
                }
                half aureole = exp2(-sunDistance * sunDistance * 32.0) * (1.0h - transmittance);
                scattering += half3(0.88, 0.37, 0.23) * aureole * sunUp * glare;
                return half4(lerp(sky, sky * transmittance + scattering * lerp(1.0h,.22h,night), visibility), 1);
            }
            ENDHLSL
        }
    }
}
