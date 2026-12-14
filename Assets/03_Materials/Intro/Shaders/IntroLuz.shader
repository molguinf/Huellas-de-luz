// Luz que se ve en el aire de la introducción: el haz que entra por las ventanas (_Modo 0: uv.y a lo largo del haz,
// uv.x a lo ancho) y las motas de polvo y polen (_Modo 1: partículas, color del sistema y círculo suave). Aditivo.
Shader "Huellas/Intro/Luz"
{
    Properties
    {
        _Color ("Color", Color) = (1,0.85,0.65,1)
        _Fuerza ("Fuerza", Range(0,4)) = 0.35
        _Modo ("Modo (0 haz, 1 mota)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Luz"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Fuerza, _Modo;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float3 w : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                o.c = v.c;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half a;
                if (_Modo < 0.5)
                {
                    half largo = pow(saturate(1.0 - i.uv.y), 1.6);
                    half borde = smoothstep(0.0, 0.22, i.uv.x) * smoothstep(1.0, 0.78, i.uv.x);
                    half ondas = 0.85 + 0.15 * sin(i.w.x * 3.1 + i.w.y * 2.3 + _Time.y * 0.4);
                    a = largo * borde * ondas;
                    return half4(_Color.rgb * a * _Fuerza, 0);
                }
                float2 d = i.uv * 2.0 - 1.0;
                a = saturate(1.0 - dot(d, d));
                a *= a;
                return half4(_Color.rgb * i.c.rgb * a * i.c.a * _Fuerza, 0);
            }
            ENDHLSL
        }
    }
}
