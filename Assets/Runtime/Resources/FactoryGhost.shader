Shader "SlimeRancher/FactoryGhost"
{
    Properties { _Color ("Tint", Color) = (0,1,1,.5) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+80" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            struct Output { float4 pos : SV_POSITION; half light : TEXCOORD0; };
            Output vert(float3 p : POSITION, float3 n : NORMAL)
            {
                Output o;
                o.pos = TransformObjectToHClip(p);
                o.light = .65h + .35h * saturate(dot(TransformObjectToWorldNormal(n), normalize(float3(.4,.8,.3))));
                return o;
            }
            half4 frag(Output i) : SV_Target { return half4(_Color.rgb * i.light, _Color.a); }
            ENDHLSL
        }
    }
}
