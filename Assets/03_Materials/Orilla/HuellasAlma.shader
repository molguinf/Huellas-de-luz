// Almas y protagonista: tela suave iluminada por la hora, con un contorno frío. Lo muy claro brilla: son los ojos de luz.
Shader "Huellas/Alma"
{
    Properties
    {
        _Base ("Textura", 2D) = "white" {}
        _Emision ("Emisión", 2D) = "black" {}
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Levantar ("Luz propia", Range(0,1)) = 0.22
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
            #include "HuellasAtmosfera.hlsl"
            TEXTURE2D(_Base); SAMPLER(sampler_Base);
            TEXTURE2D(_Emision); SAMPLER(sampler_Emision);
            CBUFFER_START(UnityPerMaterial)
                float4 _Base_ST;
                half4 _Tinte;
                half _Levantar, _UsarVertice;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float2 uv : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.uv = TRANSFORM_TEX(v.uv, _Base);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                float3 vista = normalize(i.w - _WorldSpaceCameraPos);
                n = dot(n, vista) > 0.0 ? -n : n;
                half3 albedo = lerp(SAMPLE_TEXTURE2D(_Base, sampler_Base, i.uv).rgb, i.c.rgb, _UsarVertice) * _Tinte.rgb;
                half luz = saturate(dot(n, _OR_Sol.xyz) * 0.6 + 0.4);
                half3 amb = lerp(_OR_Suelo.rgb, _OR_Cenit.rgb, n.y * 0.5 + 0.5);
                half3 color = albedo * (amb * 1.3 + _OR_Luz.rgb * luz * 0.55 + _Levantar + OR_Foco(i.w, n));
                half borde = pow(1.0 - saturate(dot(n, -vista)), 3.5);
                color += _OR_Brillo.rgb * borde * 0.5;
                half claro = smoothstep(0.82, 0.92, min(min(i.c.r, i.c.g), i.c.b)) * _UsarVertice;
                color += i.c.rgb * claro * 1.8;
                color += SAMPLE_TEXTURE2D(_Emision, sampler_Emision, i.uv).rgb;
                return half4(OR_Aerea(color, i.w), 1.0);
            }
            ENDHLSL
        }
    }
}
