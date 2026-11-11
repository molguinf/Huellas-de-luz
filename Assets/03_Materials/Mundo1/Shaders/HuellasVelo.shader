// Velos de luz que caen de las islas: aditivo, con hebras que descienden sin parar.
Shader "Huellas/Velo"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Color ("Color apagado", Color) = (0.35,0.6,1,1)
        _ColorLive ("Color restaurado", Color) = (1,0.7,0.5,1)
        _Speed ("Velocidad", Float) = 0.05
        _Strands ("Hebras", Float) = 0.5
        _Alpha ("Intensidad", Range(0,2)) = 0.5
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
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HuellasCommon.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _ColorLive;
                half _Speed, _Strands, _Alpha;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float y = 1.0 - i.uv.y;
                half a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * _Strands, y * 0.3 - t)).r;
                half b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * _Strands * 2.4 + 0.3, y * 0.55 - t * 1.7)).g;
                half strands = smoothstep(0.38, 0.8, a * 0.6 + b * 0.5);
                half fade = smoothstep(0.0, 0.05, y) * pow(1.0 - y, 1.7);
                half sides = pow(sin(i.uv.x * 3.14159), 1.4);
                half3 col = lerp(_Color.rgb, _ColorLive.rgb, HL_Restore(i.w));
                return half4(col * strands * fade * sides * _Alpha, 1);
            }
            ENDHLSL
        }
    }
}
