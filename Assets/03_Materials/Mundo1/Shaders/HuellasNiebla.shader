// Capas de niebla y mar de nubes: ruido que se desplaza, con desvanecimiento en bordes y junto a la cámara.
Shader "Huellas/Niebla"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Color ("Color", Color) = (1,1,1,1)
        _UseFogColor ("Usar color de niebla", Range(0,1)) = 1
        _Scale ("Escala", Float) = 0.012
        _Speed ("Velocidad", Float) = 0.01
        _Density ("Densidad", Range(0,2)) = 0.8
        _NearFade ("Desvanecer cerca", Float) = 30
        _EdgeFade ("Desvanecer bordes (UV)", Range(0,0.5)) = 0.3
        _Glow ("Resplandor de las crestas", Range(0,4)) = 0
        _Crest ("Color de las crestas", Color) = (0.8,0.7,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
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
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Crest;
                half _UseFogColor, _Scale, _Speed, _Density, _NearFade, _EdgeFade, _Glow;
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
                float2 p = i.w.xz * _Scale;
                float t = _Time.y * _Speed;
                half a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p + float2(t, t * 0.6)).r;
                half b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 2.3 - float2(t * 0.7, t)).r;
                half d = smoothstep(0.32, 0.78, a * 0.65 + b * 0.45);
                float2 e = min(i.uv, 1.0 - i.uv);
                half edge = _EdgeFade > 0 ? saturate(min(e.x, e.y) / _EdgeFade) : 1;
                half near = saturate(distance(i.w, _WorldSpaceCameraPos) / _NearFade - 0.2);
                half3 col = lerp(_Color.rgb, unity_FogColor.rgb * 1.25 + 0.015, _UseFogColor);
                // Volumen barato: compara el ruido con el de un punto desplazado hacia la luz.
                half shifted = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p + float2(t, t * 0.6) + float2(0.012, 0.007)).r;
                half lit = saturate(0.5 + (a - shifted) * 7.0);
                col *= lerp(0.62, 1.2, lit);
                col += _Crest.rgb * pow(lit, 3.0) * d * _Glow;
                // A lo lejos se funde con el horizonte: no debe leerse como un suelo plano.
                half far = saturate(distance(i.w, _WorldSpaceCameraPos) / 900.0);
                col = lerp(col, unity_FogColor.rgb * 1.4, far * far);
                return half4(col, saturate(d * _Density * edge * near));
            }
            ENDHLSL
        }
    }
}
