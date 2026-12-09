// Cielo de Las Ruinas del Recuerdo: azul profundo arriba, niebla lavanda en el horizonte y la luz blanca que llega
// desde lo alto del norte, detrás del Palacio. Velos de nube lentos. Sigue siendo un plano inferior: no es un cielo
// celestial ni dorado; la luz es pálida, blanca y fría.
Shader "Huellas/Ruinas/Cielo"
{
    Properties
    {
        _Cenit ("Cenit", Color) = (0.055,0.105,0.19,1)
        _Medio ("Cielo medio", Color) = (0.16,0.25,0.39,1)
        _Horizonte ("Horizonte", Color) = (0.42,0.52,0.66,1)
        _Violeta ("Violeta lejano", Color) = (0.42,0.36,0.52,1)
        _Halo ("Halo de la luz", Color) = (0.92,0.92,0.88,1)
        _FuerzaHalo ("Fuerza del halo", Range(0,3)) = 1.1
        _Nubes ("Velos de nube", Range(0,1)) = 0.55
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
            #include "RuinasComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cenit, _Medio, _Horizonte, _Violeta, _Halo;
                half _FuerzaHalo, _Nubes;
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
                half3 c = lerp(_Horizonte.rgb, _Medio.rgb, smoothstep(0.0, 0.35, h));
                c = lerp(c, _Cenit.rgb, smoothstep(0.3, 0.95, h));
                // Violeta suave en el horizonte opuesto a la luz.
                half3 sol = normalize(_MainLightPosition.xyz);
                half opuesto = saturate(-dot(d.xz, normalize(sol.xz + 1e-4)) * 0.5 + 0.5);
                c = lerp(c, _Violeta.rgb, opuesto * (1.0 - smoothstep(0.0, 0.45, abs(h))) * 0.45);
                // Velos de nube altos y lentos.
                float t = _Time.y * 0.006;
                float2 p = d.xz / max(h + 0.25, 0.08);
                half n1 = RR_Ruido3(float3(p * 1.3 + float2(t, t * 0.4), t));
                half n2 = RR_Ruido3(float3(p * 3.7 - float2(t * 1.5, 0), 4.0));
                half nube = smoothstep(0.45, 0.85, n1 * 0.7 + n2 * 0.3) * smoothstep(0.02, 0.25, h) * (1.0 - smoothstep(0.7, 1.0, h));
                half haciaLuz = saturate(dot(d, sol));
                c = lerp(c, lerp(_Horizonte.rgb * 1.15, _Halo.rgb, pow(haciaLuz, 3.0) * 0.7), nube * _Nubes * 0.6);
                // Halo de la luz blanca: amplio y suave, con un núcleo pálido (no un sol dorado).
                c += _Halo.rgb * (pow(haciaLuz, 64.0) * 1.6 + pow(haciaLuz, 8.0) * 0.35 + pow(haciaLuz, 2.0) * 0.08) * _FuerzaHalo;
                // Bajo el horizonte: el mar de niebla.
                c = lerp(_RR_AbismoColor.rgb * 1.05 + _Halo.rgb * pow(haciaLuz, 6.0) * 0.2, c, smoothstep(-0.12, 0.02, h));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
