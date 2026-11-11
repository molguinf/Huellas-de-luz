// Niebla espesa de la marisma: una lámina blanda que se mueve despacio. Las piedras asoman por encima.
Shader "Huellas/Bruma"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Color ("Color", Color) = (0.42,0.47,0.66,1)
        _Densidad ("Densidad", Range(0,1)) = 0.86
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-25" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HuellasAtmosfera.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Densidad;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float t = _OR_Marea.y;
                half a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * 0.018 + t * float2(0.004, 0.002)).r;
                half b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.zx * 0.05 - t * float2(0.006, 0.003)).g;
                half h = a * 0.6 + b * 0.4;
                half2 borde = saturate(min(i.uv, 1.0 - i.uv) * 7.0);
                half alfa = _Densidad * smoothstep(0.22, 0.62, h) * borde.x * borde.y;
                half3 c = _Color.rgb * (0.7 + h * 0.6);
                return half4(OR_Aerea(c, i.w), alfa);
            }
            ENDHLSL
        }
    }
}
