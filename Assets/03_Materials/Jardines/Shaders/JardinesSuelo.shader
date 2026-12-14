// Suelo y roca de Los Jardines de las Almas. Sin texturas: color de vértice (musgo, sendero, cauce, roca) con detalle
// procedural por coordenadas del mundo. _Roca = 1 para peñascos y paredes: estratos húmedos y musgo que corona.
// La luz del sol que llega bajo las copas va en color.a y se mueve con el viento (moteado).
// Las motas luminosas del musgo (_Destellos) son pequeñas y escasas: la naturaleza sigue siendo la protagonista.
Shader "Huellas/Jardines/Suelo"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Roca ("Roca (estratos y musgo de cumbre)", Range(0,1)) = 0
        _Detalle ("Detalle procedural", Range(0,1)) = 1
        _Destellos ("Motas luminosas del musgo", Range(0,2)) = 0.6
        _Humedad ("Humedad (brillo)", Range(0,1)) = 0.15
        _Lejano ("Lejano (montañas: sin detalle, más aire)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tinte;
            half _Roca, _Detalle, _Destellos, _Humedad, _Lejano;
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
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float4 e : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.e = v.uv1;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 w = i.w;
                half3 albedo = i.c.rgb * _Tinte.rgb;
                half detalle = _Detalle * (1.0 - _Lejano);
                // Hojarasca y musgo a dos escalas; en la roca, estratos horizontales que se ondulan.
                half fino = JA_Ruido2(w.xz * 1.9);
                half medio = JA_Fbm2(w.xz * 0.21);
                half empinado = 1.0 - smoothstep(0.45, 0.8, n.y);
                half roca = saturate(max(_Roca, empinado));
                half estrato = JA_Ruido3(float3(w.x * 0.18, w.y * 1.15 + JA_Ruido2(w.xz * 0.05) * 3.0, w.z * 0.18));
                half3 conDetalle = albedo * lerp(0.84, 1.14, fino * 0.45 + medio * 0.55);
                conDetalle *= lerp(1.0, lerp(0.78, 1.16, estrato), roca);
                // El musgo corona las caras que miran arriba y baja en vetas por las paredes.
                half musgo = saturate(smoothstep(0.55, 0.85, n.y + (medio - 0.5) * 0.5) + smoothstep(0.62, 0.8, estrato) * 0.35 * roca) * _Roca;
                half3 verdeMusgo = half3(0.20, 0.36, 0.13) * lerp(0.8, 1.25, fino);
                conDetalle = lerp(conDetalle, verdeMusgo, musgo * 0.85);
                albedo = lerp(albedo, conDetalle, detalle);

                half vida = JA_Vida(w, i.e.z);
                albedo = JA_Dormido(albedo, vida);

                half sol = JA_Moteado(w, i.c.a);
                half3 color = JA_Iluminar(albedo, n, w, i.cs, sol, lerp(0.72, 1.0, i.c.a), 0.05);
                // Brillo húmedo suave hacia el sol (rocas mojadas, orillas).
                half3 vista = GetWorldSpaceNormalizeViewDir(w);
                Light luz = GetMainLight();
                half brillo = pow(saturate(dot(reflect(-vista, n), luz.direction)), 24.0) * _Humedad * sol;
                color += luz.color * brillo * 0.35;
                // Motas luminosas del musgo: en la sombra, una de cada muchas celdas, con un latido lento.
                float2 celda = floor(w.xz * 2.3);
                half h = JA_Hash(celda);
                float2 f = frac(w.xz * 2.3) - 0.5;
                half mota = step(0.985, h) * smoothstep(0.16, 0.0, length(f)) * (0.6 + 0.4 * sin(_Time.y * 1.3 + h * 40.0));
                color += half3(0.75, 1.0, 0.7) * mota * _Destellos * (1.0 - i.c.a) * detalle * smoothstep(0.6, 0.9, n.y) * vida;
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
            float3 _LightDirection;
            float3 _LightPosition;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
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
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v) { V o; o.cs = TransformObjectToHClip(v.p.xyz); return o; }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V Vert(A v) { V o; o.cs = TransformObjectToHClip(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); return o; }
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
