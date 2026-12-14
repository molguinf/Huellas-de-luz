// Cielo de Los Jardines de las Almas: el más claro y cálido del viaje hasta ahora. Azul limpio arriba, horizonte
// perlado y verde muy suave, un sol dorado al norte con su halo y nubes altas que se doran a contraluz.
Shader "Huellas/Jardines/Cielo"
{
    Properties
    {
        _Cenit ("Cenit", Color) = (0.30,0.52,0.78,1)
        _Medio ("Cielo medio", Color) = (0.52,0.70,0.86,1)
        _Horizonte ("Horizonte", Color) = (0.82,0.88,0.84,1)
        _Sol ("Sol", Color) = (1.0,0.88,0.62,1)
        _FuerzaSol ("Fuerza del sol", Range(0,3)) = 1.2
        _Nubes ("Nubes", Range(0,1)) = 0.5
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
            #include "JardinesComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cenit, _Medio, _Horizonte, _Sol;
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
                half3 c = lerp(_Horizonte.rgb, _Medio.rgb, smoothstep(0.0, 0.3, h));
                c = lerp(c, _Cenit.rgb, smoothstep(0.25, 0.9, h));
                half3 sol = normalize(_MainLightPosition.xyz);
                half haciaSol = saturate(dot(d, sol));
                // Nubes altas, lentas, doradas a contraluz y blancas lejos del sol.
                float t = _Time.y * 0.005;
                float2 p = d.xz / max(h + 0.2, 0.06);
                half n1 = JA_Ruido3(float3(p * 1.1 + float2(t, t * 0.3), t));
                half n2 = JA_Ruido3(float3(p * 3.3 - float2(t * 1.4, 0), 4.0));
                half nube = smoothstep(0.5, 0.86, n1 * 0.7 + n2 * 0.3) * smoothstep(0.03, 0.22, h) * (1.0 - smoothstep(0.75, 1.0, h));
                half3 colorNube = lerp(half3(0.97, 0.97, 0.95), _Sol.rgb * 1.2, pow(haciaSol, 4.0));
                c = lerp(c, colorNube, nube * _Nubes * 0.7);
                c += _Sol.rgb * (pow(haciaSol, 900.0) * 18.0 + pow(haciaSol, 48.0) * 0.9 + pow(haciaSol, 6.0) * 0.28 + pow(haciaSol, 2.0) * 0.06) * _FuerzaSol;
                // Bajo el horizonte: el aire del valle.
                c = lerp(_JA_NieblaLejos.rgb + _Sol.rgb * pow(haciaSol, 5.0) * 0.25, c, smoothstep(-0.1, 0.02, h));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
