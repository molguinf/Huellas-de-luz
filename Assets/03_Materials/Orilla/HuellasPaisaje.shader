// Roca y arquitectura de la bahía. La sombra y la oclusión vienen horneadas en el alfa del color de vértice:
// sin mapas de sombras en la distancia, lo que permite una vista tan amplia en gráficos integrados.
Shader "Huellas/Paisaje"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Detalle ("Fuerza del detalle", Range(0,1)) = 0.8
        _Escala ("Escala del detalle", Float) = 0.11
        _Contorno ("Luz de contorno", Range(0,3)) = 0.28
        _Emision ("Emisión", Range(0,4)) = 0
        _TonoArena ("Tono de la arena", Color) = (1,1,1,1)
        _Interior ("Luz exterior que llega", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HuellasAtmosfera.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Noise_ST;
                half _Detalle, _Escala, _Contorno, _Emision;
                half4 _TonoArena;
                half _Interior;
            CBUFFER_END
            float _BahiaBocaSeca, _BahiaVeloPuerto;
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                float3 vista = normalize(i.w - _WorldSpaceCameraPos);
                n = dot(n, vista) > 0.0 ? -n : n; // piezas de una sola cara: se iluminan por el lado visible
                float d = distance(i.w, _WorldSpaceCameraPos);

                // Detalle en dos planos: la roca se lee por estratos horizontales, el suelo por manchas.
                float s = _Escala;
                half pared = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2((i.w.x + i.w.z) * s * 0.35, i.w.y * s * 1.6)).r;
                half suelo = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * s * 0.6).g;
                half detalle = lerp(pared, suelo, saturate(n.y * n.y));
                detalle = (detalle - 0.5) * _Detalle * saturate(1.3 - d / 1100.0);
                half3 albedo = i.c.rgb * (1.0 + detalle * 1.6);

                // Arena: ondulaciones que deja la marea al retirarse, y la franja húmeda oscura junto a las nubes.
                half arena = saturate(n.y * 3.0 - 2.0) * saturate(1.0 - (i.w.y - _OR_Marea.x) / 16.0);
                float rizo = sin(i.w.x * 2.1 + i.w.z * 0.5 + SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * 0.03).b * 22.0);
                half cerca = saturate(1.0 - d / 90.0);
                albedo *= 1.0 + arena * cerca * rizo * 0.11;
                half manchas = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * 0.012).b;
                albedo *= lerp(1.0, 0.72 + 0.56 * manchas, arena);
                albedo *= 1.0 - arena * (1.0 - smoothstep(0.6, 5.0, i.w.y - _OR_Marea.x)) * 0.5;

                // La playa no debe ser lo más claro de la vista: la gama de este mundo la lleva hacia el azul.
                albedo *= lerp(half3(1.0, 1.0, 1.0), _TonoArena.rgb, saturate(n.y * 3.0 - 2.0) * (1.0 - smoothstep(8.0, 30.0, i.w.y)));

                half visible = i.c.a;
                half luzDirecta = saturate(dot(n, _OR_Sol.xyz) * 1.05 + 0.05) * visible;
                half3 ambiente = lerp(_OR_Suelo.rgb, _OR_Cenit.rgb, n.y * 0.5 + 0.5) * lerp(0.45, 1.0, visible);
                half3 color = albedo * (ambiente * _Interior + _OR_Luz.rgb * luzDirecta * _Interior + OR_Foco(i.w, n));

                // Contorno a contraluz: separa las masas oscuras del cielo, como en las láminas de referencia.
                half borde = pow(1.0 - saturate(dot(n, -vista)), 6.0);
                half contra = pow(saturate(dot(vista, _OR_Sol.xyz) * 0.5 + 0.5), 4.0);
                color += _OR_Luz.rgb * borde * contra * _Contorno * lerp(0.4, 1.0, visible);

                // Humedad: la roca queda oscura y brillante justo por encima de donde llegan las nubes.
                half humedad = 1.0 - smoothstep(0.5, 14.0, i.w.y - _OR_Marea.x);
                color *= 1.0 - humedad * 0.22;
                // Luz difusa y localizada en la cantería del puerto y la primera galería.
                float mural = 1.0 - smoothstep(2.0, 8.0, distance(i.w, float3(384, 6.5, 192.0)));
                float portal = 1.0 - smoothstep(2.0, 8.5, distance(i.w, float3(630, -11.5, 257.0)));
                float sala = 1.0 - smoothstep(3.0, 19.0, distance(i.w, float3(689, -39.0, 263.0)));
                float ejeGaleria = 630.0 + 0.2 * clamp(i.w.z - 258.0, 0.0, 10.0) + 0.82 * max(i.w.z - 268.0, 0.0);
                float corredor = 1.0 - smoothstep(3.0, 6.5, abs(i.w.x - ejeGaleria));
                corredor *= smoothstep(255.0, 259.0, i.w.z) * (1.0 - smoothstep(282.0, 286.0, i.w.z));
                corredor *= 1.0 - smoothstep(-12.0, -7.0, i.w.y);
                color += i.c.rgb * _BahiaBocaSeca * (mural * half3(0.42,0.38,0.36) +
                    portal * half3(0.42,0.41,0.52) + corredor * half3(0.46,0.49,0.68) + sala * half3(0.49,0.40,0.35));
                float brumaRamal = 1.0 - smoothstep(3.0, 8.5, distance(i.w, float3(695, -54, 187)));
                float brumaSala = 1.0 - smoothstep(3.0, 9.0, distance(i.w, float3(663, -54, 197)));
                float brasero = 1.0 - smoothstep(1.3, 12.0, distance(i.w, float3(712, -50.8, 60)));
                color += i.c.rgb * _BahiaBocaSeca * (brumaRamal * half3(0.30,0.40,0.58) +
                    brumaSala * half3(0.41,0.52,0.68) + brasero * half3(0.79,0.56,0.39));
                color += _Emision * i.c.rgb;
                color = lerp(color, OR_ColorAire(vista) * 1.06, OR_BrumaBaja(i.w) * 0.5 * saturate((d - 70.0) / 260.0));
                float puertoDormido = (1.0 - smoothstep(33.0, 95.0, distance(i.w.xz, float2(393, 196))))
                    * (1.0 - smoothstep(18.0, 47.0, i.w.y));
                color = lerp(color, OR_ColorAire(vista), puertoDormido * _BahiaVeloPuerto * 0.94);
                return half4(OR_Aerea(color, i.w), 1.0);
            }
            ENDHLSL
        }
    }
}
