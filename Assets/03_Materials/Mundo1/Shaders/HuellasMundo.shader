// Shader único del mundo: color por vértice, detalle de ruido triplanar, viento y restauración por esferas.
Shader "Huellas/Mundo"
{
    Properties
    {
        _Noise ("Ruido (R grande, G fino)", 2D) = "gray" {}
        _Tint ("Tinte", Color) = (1,1,1,1)
        _DeadTint ("Tinte apagado", Color) = (0.76,0.8,0.88,1)
        _Saturation ("Color en estado apagado", Range(0,1)) = 0.24
        _EmissionScale ("Emisión", Float) = 1
        _EmissionDead ("Emisión apagada", Range(0,1)) = 0.3
        _SwayScale ("Viento", Float) = 1
        _Smoothness ("Suavidad", Range(0,1)) = 0.12
        _Rim ("Luz de contorno", Range(0,1)) = 0.22
        _IgnoreRestore ("Siempre restaurado", Range(0,1)) = 0
        _Nacre ("Nacar iridiscente", Range(0,2)) = 0
        _Sparkle ("Destellos", Range(0,4)) = 0
        _Veins ("Vetas de luz del suelo", Range(0,4)) = 0
        _Under ("Resplandor inferior", Range(0,2)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HuellasCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Noise_ST;
            half4 _Tint;
            half4 _DeadTint;
            half _Saturation;
            half _EmissionScale;
            half _EmissionDead;
            half _SwayScale;
            half _Smoothness;
            half _Rim;
            half _IgnoreRestore;
            half _Nacre;
            half _Sparkle;
            half _Veins;
            half _Under;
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float emission : TEXCOORD2;
                half fogCoord : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                posWS = HL_Deform(posWS, 1.0h - v.color.a, v.uv1, _SwayScale);
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.emission = v.uv0.x;
                o.fogCoord = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half2 TriNoise(float3 p, float3 w, float scale)
            {
                half2 a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p.zy * scale).rg;
                half2 b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p.xz * scale).rg;
                half2 c = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p.xy * scale).rg;
                return a * w.x + b * w.y + c * w.z;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 w = pow(abs(n), 4.0);
                w /= (w.x + w.y + w.z);
                float3 p = i.positionWS;

                half big = TriNoise(p, w, 0.11).r;
                half fine = TriNoise(p, w, 0.9).g;
                half3 albedo = i.color.rgb * _Tint.rgb * (0.84 + 0.32 * big) * (0.92 + 0.16 * fine);

                float3 view = GetWorldSpaceNormalizeViewDir(p);
                half nv = saturate(dot(n, view));
                half3 iris = HL_Iris(nv * 0.7 + big * 0.18 + p.y * 0.006 + _Time.y * 0.008);

                // Estado apagado: frío y sin vida, pero de noche de ensueño, no gris.
                // El borde de la restauración lleva ruido para que avance de forma orgánica.
                float restore = max(HL_Restore(p + (big - 0.5) * 7.0), _IgnoreRestore);
                half luma = dot(albedo, half3(0.3, 0.59, 0.11));
                half3 dead = lerp(luma.xxx, albedo, _Saturation) * _DeadTint.rgb;
                half3 finalAlbedo = lerp(dead, albedo, restore);

                half3 emission = i.color.rgb * i.emission * _EmissionScale * lerp(_EmissionDead, 1.0, restore);
                half front = saturate(1.0 - abs(restore - 0.5) * 2.0);
                emission += half3(1.0, 0.72, 0.38) * front * front * 0.45 * (1.0 - _IgnoreRestore);

                // Lo que hace que este lugar no sea la Tierra: la materia guarda luz.
                half life = lerp(0.6, 1.0, restore);
                emission += iris * pow(1.0 - nv, 3.5) * _Nacre * life * 0.6;
                emission += lerp(half3(0.36, 0.2, 0.75), half3(1.0, 0.5, 0.55), restore) * pow(saturate(0.15 - n.y * 0.85), 1.5) * _Under;

                float t = _Time.y;
                half up = smoothstep(0.55, 0.92, n.y);
                half field = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p.xz * 0.019 + t * 0.0016).r;
                half vein = saturate(1.0 - abs(field - 0.5) * 70.0);
                half flow = 0.45 + 0.55 * sin(field * 70.0 - t * 1.3 + p.x * 0.06);
                emission += lerp(half3(0.3, 0.8, 1.0), half3(1.0, 0.76, 0.42), restore) * vein * vein * flow * up * _Veins;

                // Destellos solo en el suelo: brillan al moverse la cámara, como polvo de luz.
                half glint = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p.xz * 1.3 + view.xz * 0.12).g;
                half nearCam = saturate(1.0 - distance(p, _WorldSpaceCameraPos) / 34.0);
                emission += lerp(half3(0.7, 0.85, 1.0), half3(1, 0.9, 0.7), restore) * smoothstep(0.87, 0.89, glint) * nearCam * up * _Sparkle;

                InputData input = (InputData)0;
                input.positionWS = p;
                input.positionCS = i.positionCS;
                input.normalWS = n;
                input.viewDirectionWS = view;
                input.shadowCoord = TransformWorldToShadowCoord(p);
                input.fogCoord = i.fogCoord;
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = finalAlbedo;
                surface.specular = half3(0.04, 0.04, 0.04);
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.emission = emission;
                surface.alpha = 1;
                half4 color = UniversalFragmentBlinnPhong(input, surface);

                // Contorno con el color del cielo: separa las siluetas del fondo.
                half rim = pow(1.0 - saturate(dot(n, input.viewDirectionWS)), 3.0) * _Rim;
                color.rgb += unity_FogColor.rgb * rim;

                color.rgb = MixFog(color.rgb, i.fogCoord);
                // Mar de nubes: todo se funde hacia abajo.
                half h = saturate((_HL_HeightFog.x - p.y) / max(_HL_HeightFog.x - _HL_HeightFog.y, 0.01)) * _HL_HeightFog.z;
                color.rgb = lerp(color.rgb, unity_FogColor.rgb, h);
                return half4(color.rgb, 1);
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
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float4 uv1 : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; };
            V Vert(A v)
            {
                V o;
                float3 posWS = HL_Deform(TransformObjectToWorld(v.positionOS.xyz), 1.0h - v.color.a, v.uv1, _SwayScale);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir = normalize(_LightPosition - posWS);
                #else
                    float3 dir = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, dir));
                o.positionCS = ApplyShadowClamping(cs);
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
            struct A { float4 positionOS : POSITION; half4 color : COLOR; float4 uv1 : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; };
            V Vert(A v)
            {
                V o;
                float3 posWS = HL_Deform(TransformObjectToWorld(v.positionOS.xyz), 1.0h - v.color.a, v.uv1, _SwayScale);
                o.positionCS = TransformWorldToHClip(posWS);
                return o;
            }
            half Frag(V i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
}
