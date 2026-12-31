Shader "Ranch/PrismGate"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Output { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float2 uv:TEXCOORD1; };
            Output Vert(float3 position:POSITION, float2 uv:TEXCOORD0)
            {
                Output o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.uv = uv;
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                float nearGate = 1-smoothstep(1.8,9.0,distance(i.world,_WorldSpaceCameraPos));
                float2 p = i.uv * float2(8,11);
                float t = _Time.y + dot(unity_ObjectToWorld._m03_m23,float2(.32,.71));
                p += .34*sin(p.yx*1.24+t*float2(.58,-.43));
                float wave = p.x*.72+p.y*.48 + sin(p.y*.92-t*.39) + .38*cos(p.x*1.67+t*.31);
                float arc = length(p-float2(4+sin(t*.28)*3,3+cos(t*.31)*2));
                float strands = pow(saturate(.5+.5*sin(wave*5+t*1.5)),12);
                strands += .6*pow(saturate(.5+.5*sin(arc*6-t*1.8)),18);
                half3 tint = .62+.38*cos(wave*1.5+arc*.65+t*.5+float3(0,2.094,4.189));
                float2 edge = smoothstep(0,.07,min(i.uv,1-i.uv));
                return half4(tint + strands*.18, nearGate*edge.x*edge.y*(.085+.38*strands));
            }
            ENDHLSL
        }
    }
}
