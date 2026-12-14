// Cielo de El Reino de los Perritos: el amanecer. Azul cielo arriba, lavanda en el medio, melocotón y oro hacia el
// sol (al norte, detrás del santuario) y rosa pálido en el horizonte opuesto. Nubes altas doradas a contraluz.
Shader "Huellas/Reino/Cielo"
{
    Properties
    {
        _Cenit ("Cenit", Color) = (0.30,0.52,0.78,1)
        _Medio ("Cielo medio", Color) = (0.52,0.70,0.86,1)
        _Horizonte ("Horizonte", Color) = (0.82,0.88,0.84,1)
        _Sol ("Sol", Color) = (1.0,0.88,0.62,1)
        _FuerzaSol ("Fuerza del sol", Range(0,3)) = 1.2
        _Nubes ("Nubes", Range(0,1)) = 0.5
        _Opuesto ("Horizonte opuesto al sol", Color) = (0.93,0.80,0.84,1)
        _Lavanda ("Lavanda del cielo medio", Color) = (0.74,0.72,0.90,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ReinoComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cenit, _Medio, _Horizonte, _Sol, _Opuesto, _Lavanda;
                half _FuerzaSol, _Nubes;
            CBUFFER_END
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                o.cs = TransformObjectToHClip(v.p.xyz);
                o.d = v.p.xyz;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float h = d.y;
                half3 sol = normalize(_MainLightPosition.xyz);
                half haciaSol = saturate(dot(d, sol));
                half plano = saturate(dot(normalize(float3(d.x, 0, d.z) + 1e-4), normalize(float3(sol.x, 0, sol.z) + 1e-4)) * 0.5 + 0.5);
                // Horizonte: melocotón hacia el sol, rosa pálido al lado contrario; medio lavanda; cenit azul.
                half3 horiz = lerp(_Opuesto.rgb, _Horizonte.rgb, smoothstep(0.15, 0.95, plano));
                half3 medio = lerp(_Lavanda.rgb, _Medio.rgb, smoothstep(0.3, 1.0, plano) * 0.6 + 0.2);
                half3 c = lerp(horiz, medio, smoothstep(0.0, 0.28, h));
                c = lerp(c, _Cenit.rgb, smoothstep(0.22, 0.85, h));
                // Nubes altas, lentas, doradas a contraluz y blancas lejos del sol.
                float t = _Time.y * 0.005;
                float2 p = d.xz / max(h + 0.2, 0.06);
                half n1 = RE_Ruido3(float3(p * 1.1 + float2(t, t * 0.3), t));
                half n2 = RE_Ruido3(float3(p * 3.3 - float2(t * 1.4, 0), 4.0));
                half nube = smoothstep(0.5, 0.86, n1 * 0.7 + n2 * 0.3) * smoothstep(0.03, 0.22, h) * (1.0 - smoothstep(0.75, 1.0, h));
                half3 colorNube = lerp(half3(0.97, 0.97, 0.95), _Sol.rgb * 1.2, pow(haciaSol, 4.0));
                c = lerp(c, colorNube, nube * _Nubes * 0.7);
                c += _Sol.rgb * (pow(haciaSol, 1400.0) * 5.0 + pow(haciaSol, 160.0) * 0.55 + pow(haciaSol, 48.0) * 0.5 + pow(haciaSol, 6.0) * 0.28 + pow(haciaSol, 2.0) * 0.06) * _FuerzaSol;
                // Bajo el horizonte: el aire del valle.
                c = lerp(_RE_NieblaLejos.rgb + _Sol.rgb * pow(haciaSol, 5.0) * 0.25, c, smoothstep(-0.1, 0.02, h));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
