// Piedra azul tallada de Las Ruinas del Recuerdo: sillería procedural con juntas, bordes gastados y variación por
// bloque (nunca bloques lisos repetidos), un brillo de nácar muy contenido y, en lo restaurado, vetas cian discretas.
// Iluminación URP (sol con sombras, faroles con Forward+, SSAO) y la niebla propia del mundo (RuinasComun.hlsl).
Shader "Huellas/Ruinas/Piedra"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Juntas ("Fuerza de las juntas", Range(0,1)) = 0.55
        _Largo ("Largo del sillar (m)", Float) = 1.6
        _Alto ("Alto de la hilada (m)", Float) = 0.62
        _Variacion ("Variación entre bloques", Range(0,1)) = 0.35
        _Detalle ("Grano de la piedra", Range(0,1)) = 0.5
        _Nacar ("Nácar en los bordes", Range(0,1)) = 0.18
        _Musgo ("Musgo azulado al pie", Range(0,1)) = 0.35
        _Emision ("Emisión", Range(0,8)) = 2.2
        _Vetas ("Vetas cian (restaurado)", Range(0,2)) = 0
        _Contorno ("Contorno contra el cielo", Range(0,1)) = 0.25
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tinte;
            half _Juntas, _Largo, _Alto, _Variacion, _Detalle, _Nacar, _Musgo, _Emision, _Vetas, _Contorno;
        CBUFFER_END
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "RuinasComun.hlsl"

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
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                if (dot(n, vista) < 0) n = -n;
                float d = distance(i.w, _WorldSpaceCameraPos);
                half cerca = saturate(1.25 - d / 140.0);

                // Sillería y grano.
                float3 s = RR_Sillar(i.w, n, _Largo, _Alto);
                half grano = RR_Ruido3(i.w * 2.3) * 0.6 + RR_Ruido3(i.w * 7.1) * 0.4;
                half macro = RR_Ruido3(i.w * 0.045);
                half3 albedo = i.c.rgb * _Tinte.rgb;
                albedo *= lerp(1.0, 0.82 + 0.36 * s.y, _Variacion * cerca);
                albedo *= 1.0 + (grano - 0.5) * _Detalle * 0.5 * cerca;
                albedo *= 0.9 + 0.2 * macro;
                // Juntas y bordes gastados: más oscuros y algo violáceos.
                half junta = s.x * _Juntas * cerca;
                albedo = lerp(albedo, albedo * half3(0.45, 0.45, 0.6), junta);
                albedo *= 1.0 - s.z * 0.12 * _Juntas * cerca;
                // Musgo azulado en lo bajo y en la piedra en sombra.
                half bajo = (1.0 - i.c.a) * smoothstep(0.35, 0.65, RR_Ruido3(i.w * 0.6));
                albedo = lerp(albedo, half3(0.10, 0.20, 0.30), saturate(bajo * _Musgo * 1.4));

                InputData input = (InputData)0;
                input.positionWS = i.w;
                input.positionCS = i.cs;
                input.normalWS = n;
                input.viewDirectionWS = vista;
                input.shadowCoord = TransformWorldToShadowCoord(i.w);
                input.bakedGI = SampleSH(n) * lerp(0.45, 1.0, i.c.a);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                input.shadowMask = half4(1, 1, 1, 1);

                half3 emision = 0;
                half3 colorEmision = lerp(i.c.rgb * 2.2, _RR_Eco.rgb, i.e.y);
                emision += colorEmision * i.e.x * _Emision;
                // Vetas cian de lo restaurado: finas, siguiendo las juntas, con un pulso lento.
                half veta = saturate(1.0 - abs(RR_Ruido3(i.w * 0.35) - 0.5) * 22.0);
                half pulso = 0.75 + 0.25 * sin(_Time.y * 0.8 + i.w.y * 0.4 + i.w.x * 0.05);
                emision += _RR_Eco.rgb * (veta * 0.8 + s.x * 0.35) * _Vetas * pulso;
                // Nácar: un brillo iridiscente apenas visible al rasar.
                half nv = saturate(dot(n, vista));
                emision += RR_Nacar(nv * 0.6 + macro * 0.4 + i.w.y * 0.004) * pow(1.0 - nv, 4.0) * _Nacar * 0.25 * i.c.a;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.specular = half3(0.03, 0.03, 0.035);
                surface.smoothness = 0.25;
                surface.occlusion = 1;
                surface.emission = emision;
                surface.alpha = 1;
                half4 color = UniversalFragmentBlinnPhong(input, surface);

                // Contorno con el color del aire: separa las siluetas monumentales del fondo.
                half borde = pow(1.0 - nv, 4.0);
                color.rgb += RR_ColorAire(-vista, 400.0) * borde * _Contorno * i.c.a;
                return half4(RR_Niebla(color.rgb, i.w), 1);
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
            Cull [_Cull]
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
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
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
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V Vert(A v) { V o; o.cs = TransformObjectToHClip(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); return o; }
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
