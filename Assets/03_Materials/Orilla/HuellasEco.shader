// Eco: un recuerdo hecho de luz fría. Se ve el borde más que el cuerpo. Los relieves usan el mismo material con el ascua.
Shader "Huellas/Eco"
{
    Properties
    {
        _Color ("Color", Color) = (0.62,0.76,1,1)
        _Alfa ("Alfa", Range(0,1)) = 0.7
        [Toggle] _SoloConFoco ("Solo se ve cerca del ascua", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HuellasAtmosfera.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Alfa, _SoloConFoco;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 vista = normalize(_WorldSpaceCameraPos - i.w);
                half borde = pow(1.0 - abs(dot(normalize(i.n), vista)), 1.8);
                half velo = 0.12 + 0.88 * borde;
                float d = distance(i.w, _OR_Foco.xyz);
                half revelado = lerp(1.0, saturate(1.4 - d / max(_OR_Foco.w, 0.1) * 1.4) * step(9.0, _OR_Foco.w), _SoloConFoco);
                return half4(_Color.rgb * velo * _Alfa * revelado, 0.0);
            }
            ENDHLSL
        }
    }
}
