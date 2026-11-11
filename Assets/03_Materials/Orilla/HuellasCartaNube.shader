// Masas de nube pintadas: tarjetas que miran a la cámara, todas en una sola malla y una sola llamada de dibujo.
// Se elevan con la marea, derivan despacio y su base se funde con el mar.
Shader "Huellas/CartaNube"
{
    Properties
    {
        _Lamina ("Lámina de nubes", 2D) = "white" {}
        _Tono ("Tono", Color) = (0.86,0.87,0.96,1)
        _Sombra ("Tono en sombra", Color) = (0.42,0.47,0.72,1)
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
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HuellasAtmosfera.hlsl"
            TEXTURE2D(_Lamina); SAMPLER(sampler_Lamina);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tono, _Sombra;
            CBUFFER_END
            // uv: coordenada en la lámina. uv1: esquina de la tarjeta en metros. uv2: x fase, y altura relativa (0 base, 1 cima).
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float2 esquina : TEXCOORD1; float2 extra : TEXCOORD2; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; half alto : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                float3 c = v.p.xyz;
                float t = _OR_Marea.y;
                c.x += sin(t * 0.021 + v.extra.x) * 26.0;
                c.z += cos(t * 0.017 + v.extra.x * 1.7) * 18.0;
                c.y += _OR_Marea.x;
                float3 haciaCam = _WorldSpaceCameraPos - c;
                float3 derecha = normalize(float3(haciaCam.z, 0.0, -haciaCam.x));
                float3 w = c + derecha * v.esquina.x + float3(0.0, v.esquina.y, 0.0);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.uv = v.uv;
                o.alto = v.extra.y;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_Lamina, sampler_Lamina, i.uv);
                // La lámina viene iluminada: se lleva a la gama de la hora actual sin perder su modelado.
                half valor = dot(c.rgb, half3(0.3, 0.5, 0.2));
                half3 color = lerp(_Sombra.rgb, _Tono.rgb, smoothstep(0.25, 0.85, valor));
                color += _OR_Luz.rgb * saturate(c.r - c.b + 0.03) * 1.6;
                color = OR_Aerea(color, i.w);
                half base = smoothstep(0.0, 0.2, i.alto);
                return half4(color, c.a * base);
            }
            ENDHLSL
        }
    }
}
