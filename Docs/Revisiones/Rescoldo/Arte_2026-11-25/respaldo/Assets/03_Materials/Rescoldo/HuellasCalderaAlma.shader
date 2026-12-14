// Almas de El Rescoldo: tela suave, rostro oscuro y ojos de luz. Lo muy claro brilla (con _TinteLuz: el farol del
// Guardián aquí abajo es ámbar, del color de las brasas). La emisión de la segunda capa UV también cuenta.
Shader "Huellas/CalderaAlma"
{
    Properties
    {
        _Base ("Textura", 2D) = "white" {}
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _TinteLuz ("Tinte de lo que brilla", Color) = (1,1,1,1)
        _Levantar ("Luz propia", Range(0,1)) = 0.18
        _Emision ("Emisión", Range(0,8)) = 3
        [Toggle] _UsarVertice ("Color por vértice", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "RescoldoAtmosfera.hlsl"
            TEXTURE2D(_Base); SAMPLER(sampler_Base);
            CBUFFER_START(UnityPerMaterial)
                float4 _Base_ST;
                half4 _Tinte, _TinteLuz;
                half _Levantar, _UsarVertice, _Emision;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float2 uv : TEXCOORD2; half e : TEXCOORD3; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.uv = TRANSFORM_TEX(v.uv, _Base);
                o.e = v.uv1.x;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                float3 vista = normalize(i.w - _WorldSpaceCameraPos);
                n = dot(n, vista) > 0.0 ? -n : n;
                half3 albedo = lerp(SAMPLE_TEXTURE2D(_Base, sampler_Base, i.uv).rgb, i.c.rgb, _UsarVertice) * _Tinte.rgb;
                half3 alto = normalize(_RC_Alto.xyz);
                half luz = saturate(dot(n, alto) * 0.6 + 0.4) * _RC_Alto.w;
                half3 amb = lerp(_RC_Suelo.rgb, _RC_Cenit.rgb, n.y * 0.5 + 0.5);
                half3 color = albedo * (amb * 1.3 + _RC_AltoColor.rgb * luz * 0.6 + _Levantar + RC_LuzHerida(i.w, n) * 1.2);
                half borde = pow(1.0 - saturate(dot(n, -vista)), 3.5);
                color += _RC_AltoColor.rgb * borde * 0.35;
                half claro = smoothstep(0.82, 0.92, min(min(i.c.r, i.c.g), i.c.b)) * _UsarVertice;
                color += i.c.rgb * _TinteLuz.rgb * claro * 1.8;
                color += i.c.rgb * i.e * _Emision;
                return half4(RC_Aerea(color, i.w), 1.0);
            }
            ENDHLSL
        }
    }
}
