// Almas de Los Jardines (Olmo, Bruno, Abril, Celia): el mismo lenguaje que las almas de los mundos anteriores
// (rostro oscuro y sencillo, ojos de luz, telas suaves con contorno de luz propia), iluminadas por la escena.
// Las telas se mecen con el viento (uv1.y). _Presencia (0..1) las hace aparecer o desvanecerse.
Shader "Huellas/Jardines/Alma"
{
    Properties
    {
        _Contorno ("Contorno de luz", Range(0,3)) = 0.8
        _ColorContorno ("Color del contorno", Color) = (1.0,0.93,0.76,1)
        _Emision ("Emisión (ojos, objetos)", Range(0,6)) = 2.5
        _Presencia ("Presencia", Range(0,1)) = 1
        _Balanceo ("Balanceo de las telas", Range(0,2)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Contorno, _Emision, _Presencia, _Balanceo;
            half4 _ColorContorno;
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
                float3 w = TransformObjectToWorld(v.p.xyz);
                w = JA_Viento(w, v.uv1.y * _Balanceo * 0.5, 0);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.e = v.uv1;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half ruido = JA_Ruido3(i.w * 3.0 + _Time.y * 0.3);
                clip(_Presencia * 1.02 - ruido * 0.999 - 0.001);
                float3 n = normalize(i.n);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                half3 albedo = i.c.rgb;
                half3 color = JA_Iluminar(albedo, n, i.w, i.cs, 1.0, lerp(0.6, 1.0, i.c.a) * 1.2, 0.3);
                half nv = saturate(dot(n, vista));
                color += albedo * 2.0 * i.e.x * _Emision + _ColorContorno.rgb * pow(1.0 - nv, 3.0) * _Contorno;
                return half4(JA_Niebla(color, i.w), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(v.n), _LightDirection)));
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
    }
}
