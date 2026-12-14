// Copos de ceniza: un disco suave por partícula, sin textura. Se tiñen con la luz del lugar y se pierden en la niebla.
Shader "Huellas/CalderaCeniza"
{
    Properties
    {
        _Color ("Color", Color) = (0.78,0.74,0.72,0.7)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "RescoldoAtmosfera.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half4 c : COLOR; float2 uv : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.c = v.c;
                o.uv = v.uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half r = length(i.uv - 0.5) * 2.0;
                half a = saturate(1.0 - r);
                a *= a * _Color.a * i.c.a;
                half3 luz = _RC_Cenit.rgb * 1.5 + _RC_AltoColor.rgb * _RC_Alto.w * 0.6 + RC_LuzHerida(i.w, half3(0, -1, 0)) * 0.8;
                half3 c = _Color.rgb * i.c.rgb * luz;
                return half4(RC_Aerea(c, i.w), a);
            }
            ENDHLSL
        }
    }
}
