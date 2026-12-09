// Hierba azul, flores violetas, enredaderas malva y hojas de Las Ruinas del Recuerdo. Geometría sin texturas:
// color de vértice, balanceo con el viento (uv1.z), luz que atraviesa las hojas y brillo propio muy suave (uv1.x).
Shader "Huellas/Ruinas/Follaje"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Translucidez ("Luz a través de las hojas", Range(0,2)) = 0.6
        _Emision ("Brillo propio", Range(0,4)) = 1.2
        _Balanceo ("Balanceo", Range(0,3)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tinte;
            half _Translucidez, _Emision, _Balanceo;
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "RuinasComun.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float4 e : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                float3 w = RR_Viento(TransformObjectToWorld(v.p.xyz), v.uv1.z * _Balanceo);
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
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                // Las briznas se iluminan como si su normal mirara hacia arriba: sin caras negras.
                n = normalize(lerp(n, float3(0, 1, 0), 0.55));
                InputData input = (InputData)0;
                input.positionWS = i.w;
                input.positionCS = i.cs;
                input.normalWS = n;
                input.viewDirectionWS = vista;
                input.shadowCoord = TransformWorldToShadowCoord(i.w);
                input.bakedGI = SampleSH(n) * lerp(0.55, 1.0, i.c.a);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                input.shadowMask = half4(1, 1, 1, 1);

                half3 albedo = i.c.rgb * _Tinte.rgb;
                Light sol = GetMainLight(input.shadowCoord);
                half atraviesa = pow(saturate(dot(-vista, sol.direction)), 3.0) * sol.shadowAttenuation;
                half3 emision = albedo * sol.color * atraviesa * _Translucidez * i.c.a;
                emision += lerp(albedo * 2.0, _RR_Eco.rgb, i.e.y) * i.e.x * _Emision;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.specular = half3(0.02, 0.02, 0.02);
                surface.smoothness = 0.2;
                surface.occlusion = 1;
                surface.emission = emision;
                surface.alpha = 1;
                half4 color = UniversalFragmentBlinnPhong(input, surface);
                return half4(RR_Niebla(color.rgb, i.w), 1);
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
            #include "RuinasComun.hlsl"
            struct A { float4 p : POSITION; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v) { V o; o.cs = TransformWorldToHClip(RR_Viento(TransformObjectToWorld(v.p.xyz), v.uv1.z * _Balanceo)); return o; }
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
            #include "RuinasComun.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                o.cs = TransformWorldToHClip(RR_Viento(TransformObjectToWorld(v.p.xyz), v.uv1.z * _Balanceo));
                o.n = TransformObjectToWorldNormal(v.n);
                return o;
            }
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
