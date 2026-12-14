// Piedra blanca y marfil de la arquitectura del Reino (el Gran Puente, el santuario, el templete, los bancos).
// Sin texturas: color de vértice con vetas suaves de mármol en coordenadas del mundo, desgaste muy leve en las aristas,
// sol de amanecer que envuelve (la piedra parece guardar luz) y un filo dorado a contraluz. color.a = oclusión.
// uv1.x = emisión propia × _Encendido (runas, vetas de luz). uv1.z = 1: pertenece al jardín (se apaga hasta A2).
Shader "Huellas/Reino/Piedra"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Vetas ("Vetas de mármol", Range(0,1)) = 0.5
        _Filo ("Filo dorado a contraluz", Range(0,2)) = 0.7
        _ColorEmision ("Color de la emisión", Color) = (1.0,0.85,0.6,1)
        _Encendido ("Encendido de la emisión", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tinte, _ColorEmision;
            half _Vetas, _Filo, _Encendido;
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
            #include "ReinoComun.hlsl"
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
                // Vetas: bandas finas que se ondulan, casi invisibles de lejos.
                half onda = RE_Ruido3(w * 0.21) * 6.0 + w.y * 0.9 + w.x * 0.15;
                half veta = pow(saturate(1.0 - abs(sin(onda))), 18.0) * _Vetas;
                half grano = RE_Ruido3(w * 2.7) * 0.06 + RE_Ruido3(w * 0.6) * 0.08;
                albedo *= (0.95 + grano) * (1.0 - veta * 0.18);
                albedo = lerp(albedo, albedo * half3(0.98, 0.93, 0.86), RE_Ruido3(w * 0.09) * 0.5);
                half vida = RE_Vida(w, i.e.z);
                albedo = RE_Dormido(albedo, vida);

                half3 color = RE_Iluminar(albedo, n, w, i.cs, 1.0, lerp(0.7, 1.05, i.c.a), 0.35);
                // Filo de luz a contraluz: la piedra clara se enciende en el borde que mira al amanecer.
                half3 vista = GetWorldSpaceNormalizeViewDir(w);
                Light luz = GetMainLight();
                half contra = saturate(dot(-vista, luz.direction));
                half borde = pow(1.0 - saturate(dot(n, vista)), 3.0);
                color += luz.color * borde * pow(contra, 2.0) * _Filo * 0.55 * albedo;
                color += _ColorEmision.rgb * i.e.x * _Encendido * 2.4;
                color = RE_Niebla(color, w);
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
                float3 n = TransformObjectToWorldNormal(v.n);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - w);
            #else
                float3 dir = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(w, n, dir));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.cs = cs;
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
            half4 Frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
