// Luz propia de Los Jardines: capullos y brotes, núcleos de los lirios de piedra, semillas antiguas, hilos de luz que
// recorren el suelo y las venas del Árbol. Sin iluminar (solo emite), con un latido lento.
//  · _Encendido 0..1: de apagado (un rescoldo tenue, para que se vea qué tocar) a encendido.
//  · _Avance 0..1: la luz recorre la pieza a lo largo de uv0.y (un hilo que viaja del brote al muro de raíces).
//  · _Latido: cuánto respira la luz (las señales que esperan a la protagonista laten más).
Shader "Huellas/Jardines/Luz"
{
    Properties
    {
        _Color ("Color", Color) = (1.0,0.9,0.6,1)
        _Intensidad ("Intensidad", Range(0,8)) = 2.5
        _Encendido ("Encendido", Range(0,1)) = 1
        _Apagado ("Brillo apagado", Range(0,1)) = 0.12
        _Avance ("Avance a lo largo de la pieza", Range(0,1)) = 1
        _Latido ("Latido", Range(0,1)) = 0.3
        _Base ("Color sin luz (raíz dormida)", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color, _Base;
            half _Intensidad, _Encendido, _Apagado, _Avance, _Latido;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ForwardLuz"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "JardinesComun.hlsl"
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half4 c : COLOR; float2 uv : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                w = JA_Viento(w, v.uv1.y, 0);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.c = v.c;
                o.uv = v.uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half latido = 1.0 - _Latido * 0.5 + _Latido * 0.5 * sin(_Time.y * 2.2 + i.w.x * 0.3 + i.w.z * 0.2);
                half recorrido = 1.0 - smoothstep(_Avance - 0.06, _Avance, i.uv.y);
                half frente = smoothstep(_Avance - 0.12, _Avance, i.uv.y) * recorrido * step(_Avance, 0.995) * 2.0;
                half k = lerp(_Apagado, 1.0, _Encendido * recorrido) + frente * _Encendido;
                half3 c = i.c.rgb * _Color.rgb * _Intensidad * k * latido + _Base.rgb * (SampleSH(half3(0, 1, 0)) + 0.3) * (1.0 - saturate(k * 3.0));
                // La niebla la funde a lo lejos, pero menos que a la geometría: la luz se sigue viendo.
                half3 conNiebla = JA_Niebla(c, i.w);
                return half4(lerp(c, conNiebla, 0.6), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v) { V o; o.cs = TransformObjectToHClip(v.p.xyz); return o; }
            half Frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
    }
}
