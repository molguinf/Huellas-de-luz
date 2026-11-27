// Rediseño artístico de El Rescoldo (2026-11-25): piedra labrada, basalto, obsidiana, hierro, follaje carmesí y telas.
// Color de vértice = albedo; alfa = oclusión horneada; UV1.x = emisión. Misma luz que el resto de El Rescoldo
// (RescoldoAtmosfera.hlsl): franja pálida desde arriba, Herida desde abajo, faroles cálidos cercanos y aire de ceniza.
Shader "Huellas/CalderaArte"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Sillares ("Sillería (juntas entre bloques)", Range(0,1)) = 0
        _TamSillar ("Tamaño del sillar (ancho, alto) en m", Vector) = (1.4, 0.7, 0, 0)
        _Estratos ("Estratos de roca", Range(0,1)) = 0
        _Detalle ("Grano", Range(0,1)) = 0.5
        _Ceniza ("Ceniza en las caras de arriba", Range(0,1)) = 0.6
        _CenizaColor ("Color de la ceniza", Color) = (0.46,0.41,0.47,1)
        _Brillo ("Brillo especular", Range(0,2)) = 0
        _Fresnel ("Reflejo de borde (obsidiana)", Color) = (0,0,0,1)
        _Envolver ("Luz que atraviesa (follaje, telas)", Range(0,1)) = 0
        _Emision ("Emisión", Range(0,8)) = 2
        _Contorno ("Luz de contorno", Range(0,3)) = 0.4
        _Claridad ("Claridad general", Range(0.2,3)) = 1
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
            #include "RescoldoAtmosfera.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Noise_ST;
                float4 _TamSillar;
                half _Sillares, _Estratos, _Detalle, _Ceniza, _Brillo, _Envolver, _Emision, _Contorno, _Claridad;
                half4 _CenizaColor, _Fresnel;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; half e : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.e = v.uv1.x;
                return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            // Sillería: hiladas horizontales con juntas desplazadas en las caras verticales; losas en las de arriba.
            half Sillar(float3 w, half3 n, float d, out half tinte)
            {
                half3 an = abs(n);
                float2 uv;
                float2 tam = _TamSillar.xy;
                if (an.y > max(an.x, an.z)) { uv = w.xz / float2(tam.x, tam.x * 0.8); }
                else if (an.x > an.z) { uv = float2(w.z / tam.x, w.y / tam.y); }
                else { uv = float2(w.x / tam.x, w.y / tam.y); }
                float fila = floor(uv.y);
                uv.x += Hash(float2(fila, 7.0)) * 0.9 + fmod(abs(fila), 2.0) * 0.5;
                float2 celda = floor(uv);
                float2 f = frac(uv);
                tinte = Hash(celda);
                float junta = min(min(f.x, 1.0 - f.x) * tam.x, min(f.y, 1.0 - f.y) * tam.y);
                half fino = saturate(1.6 - d / (90.0 * tam.x));
                return lerp(1.0, smoothstep(0.02, 0.09, junta), fino);
            }

            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                float3 vista = normalize(i.w - _WorldSpaceCameraPos);
                n = dot(n, vista) > 0.0 ? -n : n;
                float d = distance(i.w, _WorldSpaceCameraPos);
                half3 albedo = i.c.rgb;

                // Grano de la piedra, proyectado por eje.
                half3 an = abs(n) / (abs(n).x + abs(n).y + abs(n).z + 1e-4);
                half gx = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.zy * 0.31).g;
                half gy = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * 0.31).g;
                half gz = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xy * 0.31).g;
                half grano = gx * an.x + gy * an.y + gz * an.z;
                half grueso = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, (i.w.xz + i.w.yy) * 0.035).r;
                albedo *= 1.0 + ((grano - 0.5) * 0.8 + (grueso - 0.5) * 0.6) * _Detalle * saturate(1.4 - d / 400.0);

                // Sillares: cada bloque con su tono y juntas oscuras.
                if (_Sillares > 0.001)
                {
                    half tinte;
                    half junta = Sillar(i.w, n, d, tinte);
                    albedo *= lerp(1.0, (0.82 + 0.34 * tinte) * lerp(0.62, 1.0, junta), _Sillares);
                }
                // Estratos de basalto: bandas finas e inclinadas.
                if (_Estratos > 0.001)
                {
                    half e = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2((i.w.x + i.w.z) * 0.004, i.w.y * 0.09)).r;
                    albedo *= lerp(1.0, 0.78 + 0.45 * e, _Estratos);
                }
                // Ceniza posada en lo que mira hacia arriba.
                half arriba = smoothstep(0.45, 0.85, n.y + (grueso - 0.5) * 0.6);
                albedo = lerp(albedo, _CenizaColor.rgb * (0.85 + 0.3 * grano), arriba * _Ceniza * step(i.e, 0.05));

                half vis = i.c.a;
                half3 alto = normalize(_RC_Alto.xyz);
                half ndl = dot(n, alto);
                half luzAlta = saturate(lerp(ndl, ndl * 0.5 + 0.5, _Envolver) * 0.9 + 0.1) * vis * _RC_Alto.w;
                half3 ambiente = lerp(_RC_Suelo.rgb, _RC_Cenit.rgb, n.y * 0.5 + 0.5) * lerp(0.45, 1.0, vis);
                half subir = saturate((i.w.y + 10.0) / 320.0);
                ambiente *= lerp(0.9, 1.3, subir);
                half3 luz = ambiente + _RC_AltoColor.rgb * luzAlta + RC_LuzHerida(i.w, n) + RC_LuzFaroles(i.w, n);
                // A contraluz, hojas y telas dejan pasar un poco de luz.
                luz += _RC_AltoColor.rgb * pow(saturate(dot(vista, alto)), 3.0) * _Envolver * 0.6 * vis;
                half3 color = albedo * luz * _Claridad;

                half borde = pow(1.0 - saturate(dot(n, -vista)), 4.0);
                half contra = pow(saturate(dot(vista, alto) * 0.5 + 0.5), 2.5);
                color += _RC_AltoColor.rgb * borde * contra * _Contorno * lerp(0.3, 1.0, vis);
                // Obsidiana y metal: reflejo del cielo pálido, de la Herida y un borde violeta.
                half3 refl = reflect(vista, n);
                color += _Brillo * (_RC_AltoColor.rgb * pow(saturate(dot(refl, alto)), 18.0) * 1.4
                                    + _RC_AireLejos.rgb * 0.6 * saturate(refl.y * 0.5 + 0.5)
                                    + _RC_Brasa.rgb * 0.18 * pow(saturate(-refl.y), 5.0));
                color += _Fresnel.rgb * pow(1.0 - saturate(dot(n, -vista)), 3.0);

                half pulso = 0.9 + 0.1 * sin(_RC_Herida.w * 1.3 + i.w.x * 0.21 + i.w.z * 0.13);
                color += i.c.rgb * i.e * _Emision * pulso;
                return half4(RC_Aerea(color, i.w), 1.0);
            }
            ENDHLSL
        }
    }
}
