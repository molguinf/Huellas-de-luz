// Habitantes de las Ruinas (Iriel, Elian, Mara, Nerea, Silas): almas humanas con el mismo lenguaje que las de la Bahía
// (rostro oscuro y sencillo, ojos de luz, telas suaves), iluminadas por la escena y con un contorno de luz propia.
// Las telas pueden balancearse (uv1.z). _Presencia (0..1) lo puede animar Codex para aparecer o desvanecerse.
Shader "Huellas/Ruinas/Alma"
{
    Properties
    {
        _Contorno ("Contorno de luz", Range(0,3)) = 0.9
        _ColorContorno ("Color del contorno", Color) = (0.70,0.86,0.95,1)
        _Emision ("Emisión (ojos, objetos)", Range(0,6)) = 2.5
        _Presencia ("Presencia", Range(0,1)) = 1
        _Balanceo ("Balanceo de las telas", Range(0,2)) = 0.5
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
            #include "RuinasComun.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float4 e : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                w = RR_Viento(w, v.uv1.z * _Balanceo * 0.5);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.e = v.uv1;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half ruido = RR_Ruido3(i.w * 3.0 + _Time.y * 0.3);
                clip(_Presencia * 1.02 - ruido * 0.999 - 0.001);
                float3 n = normalize(i.n);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                InputData input = (InputData)0;
                input.positionWS = i.w;
                input.positionCS = i.cs;
                input.normalWS = n;
                input.viewDirectionWS = vista;
                input.shadowCoord = TransformWorldToShadowCoord(i.w);
                input.bakedGI = SampleSH(n) * lerp(0.6, 1.0, i.c.a) * 1.2;
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                input.shadowMask = half4(1, 1, 1, 1);
                half nv = saturate(dot(n, vista));
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = i.c.rgb;
                surface.specular = half3(0.03, 0.03, 0.03);
                surface.smoothness = 0.3;
                surface.occlusion = 1;
                surface.emission = lerp(i.c.rgb * 2.0, _RR_Eco.rgb, i.e.y) * i.e.x * _Emision
                                 + _ColorContorno.rgb * pow(1.0 - nv, 3.0) * _Contorno;
                surface.alpha = 1;
                half4 color = UniversalFragmentBlinnPhong(input, surface);
                return half4(RR_Niebla(color.rgb, i.w), 1);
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
