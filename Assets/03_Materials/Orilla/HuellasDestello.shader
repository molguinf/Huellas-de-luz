// Toques de luz de la bahía: tarjetas aditivas que miran a la cámara, todas en una sola malla y una sola llamada de dibujo.
// Son lo único que brilla en este mundo inferior, así que deben ser pocas y estar donde la historia las pide.
Shader "Huellas/Destello"
{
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
            // uv: esquina (-1 a 1). uv1: x radio en metros, y avance hacia la cámara, z fase, w hora que marca (-1: todas).
            // uv2: rgb color lineal, w cuánto parpadea y deriva (0: fijo).
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 datos : TEXCOORD1; float4 tinte : TEXCOORD2; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 color : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                float t = _OR_Marea.y;
                float fase = v.datos.z;
                half vivo = v.tinte.w;
                float3 c = v.p.xyz;
                c += float3(sin(t * 0.13 + fase), sin(t * 0.09 + fase * 2.0) * 0.5, cos(t * 0.11 + fase * 1.3)) * vivo * 5.0;
                float3 haciaCam = normalize(_WorldSpaceCameraPos - c);
                c += haciaCam * v.datos.y;
                float3 derecha = normalize(cross(float3(0.0, 1.0, 0.0), haciaCam));
                float3 arriba = cross(haciaCam, derecha);
                float3 w = c + (derecha * v.uv.x + arriba * v.uv.y) * v.datos.x;
                o.cs = TransformWorldToHClip(w);
                o.uv = v.uv;

                // La atmósfera apaga lo lejano, sin llegar a borrarlo: estas luces son los hitos de la noche.
                float d = distance(w, _WorldSpaceCameraPos);
                float altura = max(w.y - _OR_Marea.x, 0.0);
                half aire = exp(-d * _OR_Aire.x * exp(-altura * _OR_Aire.y));
                half pulso = 1.0 - vivo * 0.5 * (0.5 + 0.5 * sin(t * 0.7 + fase));
                // El reloj enciende la marca de la hora en la que está la marea.
                half hora = v.datos.w < -0.5 ? 1.0 : lerp(0.2, 1.0, saturate(1.0 - abs(v.datos.w - _OR_Marea.w)));
                o.color = v.tinte.rgb * lerp(0.4, 1.0, aire) * pulso * hora;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half r2 = dot(i.uv, i.uv);
                half caida = saturate(1.0 - r2);
                half nucleo = exp(-r2 * 30.0);
                half halo = caida * caida * caida * 0.16;
                return half4(i.color * (nucleo + halo) * step(r2, 1.0), 0.0);
            }
            ENDHLSL
        }
    }
}
