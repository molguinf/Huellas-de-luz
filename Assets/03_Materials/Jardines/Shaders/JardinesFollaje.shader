// Hojas, copas, helechos, hierba, arbustos y flores de Los Jardines de las Almas. Geometría sin texturas:
//  · viento con ráfagas (uv1.y) y las plantas bajas que se apartan al paso de la protagonista (_Apartar);
//  · luz que atraviesa las hojas a contraluz y la luz moteada de las copas (color.a);
//  · flores con brillo propio (uv1.x) que se encienden un poco cuando ella pasa cerca;
//  · crecimiento por grupos (_Crecimiento 0..1, pivote y retraso en uv2): brotes, raíces que se apartan, floraciones;
//  · las plantas pequeñas se recogen hacia su pivote a lo lejos (_Lejania) para no gastar en lo que no se ve;
//  · el jardín dormido del Corazón (uv1.z) despierta con el frente de vida de AtmosferaJardines.
Shader "Huellas/Jardines/Follaje"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Translucidez ("Luz a través de las hojas", Range(0,2)) = 0.7
        _Emision ("Brillo propio (flores)", Range(0,4)) = 1.0
        _Balanceo ("Balanceo", Range(0,3)) = 1
        _Apartar ("Se aparta al pasar", Range(0,1)) = 0
        _Crece ("Grupo que crece (usa _Crecimiento)", Range(0,1)) = 0
        _Crecimiento ("Crecimiento", Range(0,1)) = 1
        _Lejania ("Se recoge a partir de (m), 0 = nunca", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tinte;
            half _Translucidez, _Emision, _Balanceo, _Apartar, _Crece, _Crecimiento, _Lejania;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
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
            #include "JardinesPlanta.hlsl"
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float4 e : TEXCOORD2; };
            V Vert(APlanta v)
            {
                V o;
                float3 w = JA_PosPlanta(v);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.e = v.uv1;
                return o;
            }
            half4 Frag(V i, bool frente : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (frente ? 1.0 : -1.0);
                float3 w = i.w;
                float3 vista = GetWorldSpaceNormalizeViewDir(w);
                // Las hojas se iluminan como si su normal mirara un poco hacia arriba: sin caras negras.
                n = normalize(lerp(n, float3(0, 1, 0), 0.45));
                half3 albedo = i.c.rgb * _Tinte.rgb;
                half vida = JA_Vida(w, i.e.z);
                albedo = JA_Dormido(albedo, vida);
                half sol = JA_Moteado(w, i.c.a);
                half3 color = JA_Iluminar(albedo, n, w, i.cs, sol, lerp(0.76, 1.0, i.c.a), 0.45);
                Light luz = GetMainLight();
                half atraviesa = pow(saturate(dot(-vista, luz.direction)), 3.0);
                color += albedo * luz.color * atraviesa * _Translucidez * sol;
                // Flores: brillo propio, un poco más vivo cuando la protagonista pasa cerca.
                half cerca = JA_Cerca(w);
                half brillo = i.e.x * _Emision * (1.0 + cerca * 1.6) * (0.35 + 0.65 * vida) * (1.0 + _JA_Ambiente.y);
                color += albedo * brillo;
                color = JA_Niebla(color, w);
                return half4(color, 1);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "JardinesComun.hlsl"
            #include "JardinesPlanta.hlsl"
            struct V { float4 cs : SV_POSITION; };
            V Vert(APlanta v) { V o; o.cs = TransformWorldToHClip(JA_PosPlanta(v)); return o; }
            half Frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "JardinesComun.hlsl"
            #include "JardinesPlanta.hlsl"
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V Vert(APlanta v) { V o; o.cs = TransformWorldToHClip(JA_PosPlanta(v)); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 Frag(V i, bool frente : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (frente ? 1.0 : -1.0);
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
