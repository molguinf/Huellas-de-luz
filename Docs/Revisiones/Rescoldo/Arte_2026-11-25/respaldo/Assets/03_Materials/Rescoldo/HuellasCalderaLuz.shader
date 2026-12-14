// Luz que se suma: la columna que queda sobre el Ojo, las cascadas de ceniza que caen desde el borde y los haces de
// la franja. El alfa del vértice dice cuánta luz; la segunda capa UV (x) dice cuánto «cae» (cascadas de ceniza).
//
// E1: más volumen que cortina, se desvanece cuando la cámara está dentro o muy cerca y nace suave del suelo.
// E4: cascadas de ceniza: velos que caen despacio, con ruido que baja por la malla (UV0.y = metros de caída).
// E5: cierre de la columna, por bloque de propiedades (solo en su renderer): se estrecha hacia su eje y se apaga.
Shader "Huellas/CalderaLuz"
{
    Properties
    {
        _Color ("Color", Color) = (1,0.85,0.6,1)
        _Fuerza ("Fuerza", Range(0,4)) = 1
        _Bordes ("Más luz en los bordes (volumen)", Range(0,4)) = 1.5
        _Noise ("Ruido de la ceniza que cae", 2D) = "gray" {}
        _VelocidadCaida ("Velocidad de caída (m/s)", Float) = 1.6
        _Cierre ("Cierre de la columna (0-1)", Range(0,1)) = 0
        _CentroXZ ("Eje de la columna (xz de mundo)", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "RescoldoAtmosfera.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Fuerza, _Bordes, _VelocidadCaida, _Cierre;
                float4 _CentroXZ;
                float4 _Noise_ST;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float2 uv : TEXCOORD2; half caida : TEXCOORD3; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                // E5: la columna se cierra hacia su eje (solo cuando su renderer recibe _Cierre).
                w.xz = lerp(w.xz, _CentroXZ.xy, _Cierre * 0.94);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.uv = v.uv;
                o.caida = v.uv1.x;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 vista = normalize(i.w - _WorldSpaceCameraPos);
                half bordes = pow(1.0 - abs(dot(normalize(i.n), vista)), _Bordes);
                half parpadeo = 0.92 + 0.08 * sin(_RC_Herida.w * 2.3 + i.w.y * 0.4);
                half volumen = lerp(lerp(0.12, 1.0, bordes), 1.0, i.caida);
                half3 c = _Color.rgb * i.c.rgb * i.c.a * _Fuerza * volumen * parpadeo;

                // Cascadas de ceniza: hebras verticales que bajan despacio y se deshacen.
                if (i.caida > 0.001)
                {
                    float t = _RC_Herida.w * _VelocidadCaida;
                    half hebras = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * 0.09, (i.uv.y - t) * 0.012)).r;
                    half grumos = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * 0.031 + 0.4, (i.uv.y - t * 0.7) * 0.004)).g;
                    half velo = smoothstep(0.35, 0.85, hebras * 0.65 + grumos * 0.55);
                    // Color propio de la ceniza: perla con la luz fría de la franja.
                    c = i.c.rgb * i.c.a * _Fuerza * (0.25 + 1.1 * velo) * (_RC_AltoColor.rgb * 0.8 + 0.25);
                }

                float d = distance(i.w, _WorldSpaceCameraPos);
                c *= smoothstep(3.0, 14.0, d);
                c *= lerp(smoothstep(-0.5, 2.5, i.w.y), 1.0, i.caida);
                // E5: al cerrarse queda primero un hilo y después nada.
                c *= 1.0 - smoothstep(0.55, 1.0, _Cierre);
                c *= exp(-d * _RC_Aire.x * 0.6);
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
