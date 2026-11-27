// Chispas y grietas de brasa de El Rescoldo (A0): luz que se suma, con el color y el alfa del vértice.
// En partículas dibuja un punto suave (UV de la partícula); en las grietas, la UV fija (0,5; 0,5) da el hilo entero.
Shader "Huellas/CalderaChispa"
{
    Properties
    {
        _Fuerza ("Fuerza", Range(0,12)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "RescoldoAtmosfera.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Fuerza;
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
                half r = saturate(1.0 - length(i.uv - 0.5) * 2.0);
                half3 c = i.c.rgb * i.c.a * _Fuerza * r * r;
                float d = distance(i.w, _WorldSpaceCameraPos);
                c *= exp(-d * _RC_Aire.x * 0.8);
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
