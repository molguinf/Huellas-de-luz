// Mar de nubes. Sabe dónde está la costa por un mapa de alturas: se deshilacha al llegar a la roca, se acumula en
// las ensenadas y su nivel lo mueve la marea. No pide la profundidad de la cámara, por el coste en gráficos integrados.
Shader "Huellas/MarNubes"
{
    Properties
    {
        _Nube ("Cumbres de nube", 2D) = "gray" {}
        _Altura ("Altura del terreno", 2D) = "black" {}
        _Mapa ("Mapa: xy origen, zw tamaño", Vector) = (-200,-300,1200,1000)
        _Valle ("Valle", Color) = (0.20,0.24,0.46,1)
        _Cresta ("Cresta", Color) = (0.62,0.65,0.82,1)
        _Sol ("Cara al sol", Color) = (0.98,0.82,0.66,1)
        _Velocidad ("Velocidad", Float) = 1
        _Fulgor ("Fulgor de la marea en la orilla", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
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
            TEXTURE2D(_Nube); SAMPLER(sampler_Nube);
            TEXTURE2D(_Altura); SAMPLER(sampler_Altura);
            CBUFFER_START(UnityPerMaterial)
                float4 _Mapa;
                half4 _Valle, _Cresta, _Sol, _Fulgor;
                float _Velocidad;
            CBUFFER_END
            float _BahiaBocaSeca;
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; };

            float Terreno(float2 xz)
            {
                float2 uv = (xz - _Mapa.xy) / _Mapa.zw;
                float h = SAMPLE_TEXTURE2D_LOD(_Altura, sampler_Altura, uv, 0).r * 100.0 - 50.0;
                float fuera = max(max(-uv.x, uv.x - 1.0), max(-uv.y, uv.y - 1.0));
                return fuera > 0.0 ? -50.0 : h;
            }

            // Corriente: las nubes entran por la boca de la bahía y se curvan siguiendo la costa.
            float2 Flujo(float2 xz, float t)
            {
                float2 centro = xz - float2(380.0, 70.0);
                float2 giro = normalize(float2(-centro.y, centro.x) + 0.001);
                return (float2(-0.6, 0.8) + giro * 0.5) * t;
            }

            half Bulto(float2 xz, float t)
            {
                float2 f = Flujo(xz, t * 1.1);
                half a = SAMPLE_TEXTURE2D_LOD(_Nube, sampler_Nube, (xz + f) / 620.0, 3).r;
                half b = SAMPLE_TEXTURE2D_LOD(_Nube, sampler_Nube, (xz.yx * 0.8 - f * 0.6) / 260.0, 3).r;
                half c = SAMPLE_TEXTURE2D_LOD(_Nube, sampler_Nube, (xz - f * 0.3) / 96.0, 3).g;
                return a * 0.5 + b * 0.3 + c * 0.2;
            }

            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                float t = _OR_Marea.y * _Velocidad;
                float d = distance(w.xz, _WorldSpaceCameraPos.xz);
                float amplitud = 8.0 + min(d * 0.03, 24.0);
                // Respiración lenta de toda la bahía: oleadas largas que cruzan el mar.
                float oleada = sin(dot(w.xz, float2(0.0072, 0.0049)) - t * 0.11) * 2.2 + sin(dot(w.xz, float2(-0.0031, 0.0108)) - t * 0.07) * 1.6;
                // Las olas mueren al llegar a tierra: en la orilla el mar es una lámina que lame la arena.
                float prof = _OR_Marea.x - Terreno(w.xz);
                // La dársena está protegida por el muelle: su lámina coincide con el nivel físico de la barca.
                float abrigo = smoothstep(12.0, 35.0, distance(w.xz, float2(424.0, 200.0)));
                float mar = smoothstep(1.0, 38.0, prof) * abrigo;
                w.y = _OR_Marea.x + ((Bulto(w.xz, t) - 0.52) * amplitud + oleada) * mar;
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float t = _OR_Marea.y * _Velocidad;
                float2 p = i.w.xz;
                float d = distance(i.w, _WorldSpaceCameraPos);
                float2 f = Flujo(p, t);
                float2 uvA = (p + f) / 170.0;
                float2 uvB = (p.yx - f * 1.5) / 58.0;
                half3 a = SAMPLE_TEXTURE2D(_Nube, sampler_Nube, uvA).rgb;
                half3 b = SAMPLE_TEXTURE2D(_Nube, sampler_Nube, uvB).rgb;
                half h = a.r * 0.62 + b.g * 0.38;

                // Relieve grande: la misma forma de la malla, comparada con un punto hacia el sol. Con el sol tan bajo,
                // cada bulto tiene una cara iluminada y otra en sombra lavanda.
                float2 hacia = normalize(_OR_Sol.xz);
                float paso = 9.0 + d * 0.02;
                half forma = Bulto(p, t);
                half relieve = saturate(0.5 + (forma - Bulto(p + hacia * paso, t)) * (14.0 + d * 0.02));
                half hs = SAMPLE_TEXTURE2D(_Nube, sampler_Nube, uvA + hacia * 0.012).r * 0.62 + SAMPLE_TEXTURE2D(_Nube, sampler_Nube, uvB + hacia.yx * 0.02).g * 0.38;
                half cara = saturate(0.5 + (h - hs) * 5.0);
                half luz = saturate(relieve * 0.7 + cara * 0.3);
                half cumbre = smoothstep(0.3, 0.72, forma * 0.7 + h * 0.3);
                half3 color = lerp(_Valle.rgb, _Cresta.rgb, luz * 0.65 + cumbre * 0.35);
                color = lerp(color, _Sol.rgb, smoothstep(0.72, 1.0, luz) * cumbre * 0.3);

                // Lo lejano no debe leerse como un suelo: se funde con el aire y deja de mostrar el dibujo.
                float3 vista = normalize(i.w - _WorldSpaceCameraPos);
                color = OR_Aerea(color, i.w + float3(0.0, 0.0, 0.0));
                color = lerp(color, OR_ColorAire(vista) * 1.05, saturate(d / 2600.0));

                // Encuentro con la roca: el borde se deshace en jirones que dibuja el ruido.
                float prof = _OR_Marea.x - Terreno(p);
                half jiron = (a.b - 0.5) * 16.0 + (b.g - 0.5) * 10.0;
                half alfa = smoothstep(-3.0, 9.0, prof + jiron);
                alfa *= saturate((d - 1.0) / 8.0);
                // La bóveda contiene el mar exterior. El corte comienza detrás de la reja.
                float eje = 630.0 + 0.2 * min(p.y - 258.0, 10.0) + max(p.y - 268.0, 0.0);
                float boveda = (1.0 - smoothstep(2.8, 4.5, abs(p.x - eje)))
                    * smoothstep(257.5, 259.0, p.y) * (1.0 - smoothstep(279.0, 283.0, p.y));
                alfa *= 1.0 - boveda * _BahiaBocaSeca;
                // Línea de espuma tenue donde la marea toca tierra.
                half orilla = (1.0 - smoothstep(0.0, 7.0, abs(prof + jiron * 0.5 - 2.0))) * 0.35;
                color += _Cresta.rgb * orilla + _Fulgor.rgb * orilla * (0.6 + 0.8 * a.g);
                return half4(color, alfa);
            }
            ENDHLSL
        }
    }
}
