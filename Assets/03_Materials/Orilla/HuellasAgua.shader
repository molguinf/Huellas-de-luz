// Agua de los canales, cascadas, estanque y poza. Una cinta que se llena a lo largo (_Llenado) y corre con el tiempo.
// uv0: x de 0 a 1 a lo largo, y metros recorridos. uv1: x posición a lo ancho (-1 a 1; en el agua quieta, radio de 0 a 1),
// y pendiente (0 llano, 1 cascada; -1 agua quieta).
Shader "Huellas/Agua"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Color ("Agua", Color) = (0.20,0.34,0.56,1)
        _Hondo ("Agua honda", Color) = (0.05,0.10,0.22,1)
        _Espuma ("Espuma", Color) = (0.82,0.88,1,1)
        _Velocidad ("Velocidad", Float) = 0.6
        _Escala ("Escala a lo largo", Float) = 0.12
        _Llenado ("Llenado", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-30" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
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
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Hondo, _Espuma;
                float _Velocidad, _Escala, _Llenado;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float2 q : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float2 q : TEXCOORD1; float3 w : TEXCOORD2; };

            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                // Un leve vaivén de la superficie: en los canales corre con el agua, en lo quieto respira.
                float t = _OR_Marea.y;
                float quieta = step(v.q.y, -0.5);
                o.w.y += lerp(sin(v.uv.y * 1.7 - t * 3.1) * 0.02 * (1.0 - abs(v.q.x)), sin(o.w.x * 0.6 + t * 0.8) * sin(o.w.z * 0.5 - t * 0.7) * 0.025, quieta);
                o.cs = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                o.q = v.q;
                return o;
            }

            half Ruido(float2 p, int canal)
            {
                half4 s = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p);
                return canal == 0 ? s.r : s.g;
            }

            half4 Frag(V i) : SV_Target
            {
                clip(_Llenado - i.uv.x);
                float t = _OR_Marea.y;
                bool quieta = i.q.y < -0.5;
                half pendiente = quieta ? 0.0 : saturate(i.q.y);
                half ancho = quieta ? i.q.x : abs(i.q.x);

                // Dos capas de ondas que bajan con la corriente (o derivan despacio en el agua quieta).
                float vel = _Velocidad * (1.0 + pendiente * 5.0);
                float2 base = quieta ? i.w.xz * 0.045 : float2(i.uv.y * _Escala, i.q.x * 0.22 + i.w.x * 0.004);
                float2 o1 = quieta ? base + t * float2(0.012, 0.008) : base - float2(t * vel * 0.35, 0.0);
                float2 o2 = quieta ? base * 1.7 - t * float2(0.006, 0.014) : base * float2(2.1, 1.6) - float2(t * vel * 0.55, -0.31);
                const float e = 0.015;
                half a = Ruido(o1, 0), ax = Ruido(o1 + float2(e, 0), 0), ay = Ruido(o1 + float2(0, e), 0);
                half b = Ruido(o2, 1), bx = Ruido(o2 + float2(e, 0), 1), by = Ruido(o2 + float2(0, e), 1);
                float2 grad = float2(ax - a, ay - a) + float2(bx - b, by - b) * 0.8;
                half fuerza = quieta ? 3.0 : 6.0;
                half3 n = normalize(half3(-grad.x * fuerza, 1.0, -grad.y * fuerza));

                float3 haciaOjo = normalize(_WorldSpaceCameraPos - i.w);
                half fresnel = pow(1.0 - saturate(dot(n, haciaOjo)), 4.0);
                half3 cielo = lerp(_OR_Suelo.rgb, _OR_Cenit.rgb * 1.8, saturate(reflect(-haciaOjo, n).y * 0.5 + 0.5)) + _OR_Brillo.rgb * 0.25;

                // Cuerpo del agua: más hondo y oscuro hacia el centro, claro en la orilla.
                half hondo = quieta ? saturate(1.0 - ancho * 1.05) : saturate(1.0 - ancho);
                half3 cuerpo = lerp(_Color.rgb, _Hondo.rgb, hondo * (quieta ? 0.9 : 0.55));
                cuerpo *= 0.55 + _OR_Cenit.rgb * 1.3;
                half3 c = lerp(cuerpo, cielo, saturate(fresnel * 0.85 + 0.08));

                // Destellos de la luna y de la luz de la protagonista.
                half3 r = reflect(-haciaOjo, n);
                half brillo = pow(saturate(dot(r, normalize(_OR_Sol.xyz))), 90.0);
                c += _OR_Luz.rgb * brillo * 2.2 + OR_Foco(i.w, n) * 0.6;
                half chispa = smoothstep(0.9, 0.97, a * b * 1.8) * (quieta ? 0.25 : 0.6);
                c += _OR_Brillo.rgb * chispa * 0.6;

                // Espuma: en las orillas, donde cae el agua y en el frente que avanza.
                half orilla = smoothstep(quieta ? 0.9 : 0.72, 1.0, ancho) * (0.45 + 0.4 * a);
                half caida = pendiente * smoothstep(0.35, 0.75, a * 0.7 + b * 0.6);
                half frente = _Llenado < 0.999 ? smoothstep(0.05, 0.0, abs(_Llenado - i.uv.x) * 6.0) : 0.0;
                half corriente = quieta ? 0.0 : smoothstep(0.7, 0.9, a * 0.6 + b * 0.55) * 0.22;
                half espuma = saturate(orilla + caida + frente + corriente);
                c = lerp(c, _Espuma.rgb * (0.6 + _OR_Cenit.rgb * 1.2), espuma);

                half alfa = lerp(0.78, 0.95, max(espuma, fresnel)) * lerp(1.0, smoothstep(1.0, 0.9, ancho), quieta ? 0.0 : 1.0);
                alfa = max(alfa, pendiente * 0.9);
                return half4(OR_Aerea(c, i.w), alfa);
            }
            ENDHLSL
        }
    }
}
