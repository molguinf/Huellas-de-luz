// La introducción: el mundo de los vivos, antes de la Bahía. Color por vértice (Malla del Reino: rgb color, a = luz del
// sol que llega; uv1 = emisión, balanceo, -, altura), sol cálido con sombras suaves, cielo por armónicos, luces de las
// lámparas y ventanas, contorno de luz muy discreto y niebla. Hierba, flores y hojas se mecen (uv1.y) y dejan pasar la
// luz por detrás (_Translucidez). Sin los velos ni el brillo espiritual de los mundos: aquí todo es cálido y material.
Shader "Huellas/Intro/Vivo"
{
    Properties
    {
        _Contorno ("Contorno de luz", Range(0,2)) = 0.25
        _ColorContorno ("Color del contorno", Color) = (1.0,0.9,0.78,1)
        _Emision ("Emisión", Range(0,6)) = 1.5
        _Balanceo ("Balanceo con el viento", Range(0,2)) = 0
        _Translucidez ("Luz a través (hojas, telas)", Range(0,2)) = 0
        _Envoltura ("Luz envolvente", Range(0,1)) = 0.35
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Contorno, _Emision, _Balanceo, _Translucidez, _Envoltura;
            half4 _ColorContorno;
        CBUFFER_END

        float3 IV_Viento(float3 w, float peso)
        {
            float t = _Time.y;
            float s = sin(t * 1.3 + w.x * 0.45 + w.z * 0.31) + 0.45 * sin(t * 2.7 + w.x * 1.3 - w.z * 0.9);
            w.x += s * 0.045 * peso * _Balanceo;
            w.z += cos(t * 1.1 + w.z * 0.4) * 0.03 * peso * _Balanceo;
            return w;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float4 e : TEXCOORD2; half niebla : TEXCOORD3; };

            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                w = IV_Viento(w, v.uv1.y);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.e = v.uv1;
                o.niebla = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 Frag(V i, half cara : VFACE) : SV_Target
            {
                float3 n = normalize(i.n) * (cara > 0 ? 1.0 : -1.0);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                half3 albedo = i.c.rgb;
                half luzSol = lerp(0.55, 1.0, i.c.a);

                Light sol = GetMainLight(TransformWorldToShadowCoord(i.w));
                half ndl = dot(n, sol.direction);
                half dif = saturate((ndl + _Envoltura) / (1.0 + _Envoltura));
                half sombra = sol.shadowAttenuation;
                half3 c = albedo * sol.color * dif * sombra * luzSol;
                // Luz que atraviesa hojas, pétalos y telas cuando el sol está detrás.
                half atras = pow(saturate(dot(vista, -sol.direction)), 3.0) * _Translucidez;
                c += albedo * sol.color * atras * sombra * 0.8;
                // Cielo: armónicos que la introducción pone en cada escena.
                c += albedo * SampleSH(n) * lerp(0.7, 1.0, i.c.a);

            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.w;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint cuantas = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(cuantas)
                    Light l = GetAdditionalLight(lightIndex, i.w);
                    c += albedo * l.color * l.distanceAttenuation * saturate(dot(n, l.direction) * 0.65 + 0.35);
                LIGHT_LOOP_END
            #endif

                half nv = saturate(dot(n, vista));
                c += _ColorContorno.rgb * pow(1.0 - nv, 3.0) * _Contorno * (0.4 + 0.6 * sombra);
                c += albedo * 2.0 * i.e.x * _Emision;
                c = MixFog(c, i.niebla);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v)
            {
                V o;
                float3 w = IV_Viento(TransformObjectToWorld(v.p.xyz), v.uv1.y);
                float3 n = TransformObjectToWorldNormal(v.n);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - w);
            #else
                float3 dir = _LightDirection;
            #endif
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, dir)));
                return o;
            }
            half4 Frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 p : POSITION; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v) { V o; o.cs = TransformWorldToHClip(IV_Viento(TransformObjectToWorld(v.p.xyz), v.uv1.y)); return o; }
            half Frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
    }
}
