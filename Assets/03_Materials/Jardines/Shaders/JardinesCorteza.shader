// Corteza de los gigantes: surcos verticales que se ondulan, grietas, musgo en la base y en la cara en sombra.
// uv0 en metros (u alrededor del tronco, v a lo largo). _Venas/_Encendido: savia de luz que sube por los surcos
// (solo el Árbol Antiguo del Corazón; la anima A2). Las ramas finas se mecen con uv1.y.
Shader "Huellas/Jardines/Corteza"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Surcos ("Profundidad de los surcos", Range(0,1)) = 0.6
        _Musgo ("Musgo", Range(0,1)) = 0.7
        _Venas ("Venas de luz", Range(0,1)) = 0
        _Encendido ("Encendido de las venas", Range(0,1)) = 0
        _ColorVenas ("Color de las venas", Color) = (1.0,0.86,0.52,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tinte, _ColorVenas;
            half _Surcos, _Musgo, _Venas, _Encendido;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "JardinesComun.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float2 uv : TEXCOORD2; float4 e : TEXCOORD3; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                w = JA_Viento(w, v.uv1.y, 0);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.uv = v.uv;
                o.e = v.uv1;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 w = i.w;
                float2 uv = i.uv;
                half ondula = JA_Ruido2(float2(uv.x * 0.6, uv.y * 0.12)) * 0.9;
                half surco = abs(frac(uv.x * 0.85 + ondula) - 0.5) * 2.0;
                surco = smoothstep(0.0, 0.35, surco);
                half grieta = smoothstep(0.75, 0.9, JA_Ruido2(float2(uv.x * 2.2, uv.y * 0.9)));
                half3 albedo = i.c.rgb * _Tinte.rgb;
                albedo *= lerp(1.0 - _Surcos * 0.55, 1.0 + _Surcos * 0.08, surco) * (1.0 - grieta * 0.25);
                albedo *= lerp(0.9, 1.1, JA_Ruido2(uv * float2(3.0, 0.7)));
                // Musgo: en la base, en los surcos y en la cara que no mira al sol.
                half3 sol = normalize(_MainLightPosition.xyz);
                half sombra = saturate(-dot(n.xz, normalize(sol.xz + 1e-4)) * 0.5 + 0.5);
                half base = 1.0 - smoothstep(1.0, 9.0, uv.y);
                half musgo = saturate(base * 0.9 + sombra * 0.55 * (1.0 - surco * 0.5) + smoothstep(0.6, 0.95, n.y) * 0.8);
                musgo *= smoothstep(0.35, 0.65, JA_Ruido2(float2(uv.x * 1.3, uv.y * 0.35)) + musgo * 0.3) * _Musgo;
                albedo = lerp(albedo, half3(0.21, 0.34, 0.13) * lerp(0.75, 1.2, JA_Ruido2(uv * 4.0)), musgo);

                half vida = JA_Vida(w, i.e.z);
                albedo = JA_Dormido(albedo, vida);
                half solLlega = JA_Moteado(w, i.c.a);
                half3 color = JA_Iluminar(albedo, n, w, i.cs, solLlega, lerp(0.74, 1.0, i.c.a), 0.15);
                // Savia de luz que sube por los surcos del Árbol Antiguo.
                half pulso = 0.55 + 0.45 * sin(uv.y * 0.35 - _Time.y * 1.6 + uv.x * 0.4);
                half vena = (1.0 - surco) * _Venas * _Encendido * pulso;
                color += _ColorVenas.rgb * vena * 2.2;
                color = JA_Niebla(color, w);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "JardinesComun.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v)
            {
                V o;
                float3 w = JA_Viento(TransformObjectToWorld(v.p.xyz), v.uv1.y, 0);
                float3 nw = TransformObjectToWorldNormal(v.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir = normalize(_LightPosition - w);
                #else
                    float3 dir = _LightDirection;
                #endif
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, nw, dir)));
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
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "JardinesComun.hlsl"
            struct A { float4 p : POSITION; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v) { V o; o.cs = TransformWorldToHClip(JA_Viento(TransformObjectToWorld(v.p.xyz), v.uv1.y, 0)); return o; }
            half Frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "JardinesComun.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V Vert(A v) { V o; o.cs = TransformWorldToHClip(JA_Viento(TransformObjectToWorld(v.p.xyz), v.uv1.y, 0)); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0.0);
                #else
                    return half4(n, 0.0);
                #endif
            }
            ENDHLSL
        }
    }
}
