// Flores pequeñas de la Bahía: de tonos apagados mientras el mundo está seco; cuando vuelve el agua crecen un poco y
// ganan color, en una ola que sale del árbol de Rocío. Todo en el vértice: una sola malla por trozo de mundo.
// COLOR: color apagado. TEXCOORD0.xyz: raíz de la flor (mundo), .w: retraso de la ola (0-1).
// TEXCOORD1.rgb: color vivo, .w: azar por flor. _FloresVida (global): avance de la ola (0-1).
Shader "Huellas/Flor"
{
    Properties { }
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
            #include "../../../03_Materials/Orilla/HuellasAtmosfera.hlsl"
            float _FloresVida;
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 raiz : TEXCOORD0; float4 vivo : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half3 c : TEXCOORD2; half brillo : TEXCOORD3; };
            V Vert(A v)
            {
                V o;
                float3 raiz = v.raiz.xyz;
                float3 local = v.p.xyz - raiz;
                // La ola: cada flor despierta según su distancia al árbol, y crece con un pequeño rebote.
                float k = saturate((_FloresVida * 1.6 - v.raiz.w) * 2.2);
                float rebote = 1.0 + 0.08 * sin(k * 3.14159);
                float escala = lerp(1.0, 1.35, k) * rebote;
                // A lo lejos se recogen hasta desaparecer: no se dibujan cientos de flores diminutas en el horizonte.
                float d = distance(raiz, _WorldSpaceCameraPos);
                escala *= 1.0 - smoothstep(55.0, 80.0, d);
                // Un poco de viento, más arriba que abajo.
                float alto = saturate(local.y / 0.3);
                float t = _Time.y * (1.1 + v.vivo.w * 0.6) + raiz.x * 0.37 + raiz.z * 0.23;
                local.xz += float2(sin(t), cos(t * 0.8)) * 0.025 * alto;
                float3 w = raiz + local * escala;
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = normalize(lerp(float3(0, 1, 0), v.n, 0.5));
                o.c = lerp(v.c.rgb, v.vivo.rgb, k);
                o.brillo = k;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                half luz = saturate(dot(n, _OR_Sol.xyz) * 0.7 + 0.35);
                half3 ambiente = lerp(_OR_Suelo.rgb, _OR_Cenit.rgb, 0.75);
                half3 color = i.c * (ambiente + _OR_Luz.rgb * luz * 0.8 + OR_Foco(i.w, n));
                // Con el agua, un brillo muy leve: no son lámparas, solo están vivas.
                color += i.c * i.brillo * 0.12;
                return half4(OR_Aerea(color, i.w), 1.0);
            }
            ENDHLSL
        }
    }
}
