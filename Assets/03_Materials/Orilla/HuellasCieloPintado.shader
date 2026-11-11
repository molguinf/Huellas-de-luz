// Cielo pintado: un panorama de cúmulos renderizado una sola vez en Cycles. En el juego cuesta una sola textura.
Shader "Huellas/CieloPintado"
{
    Properties
    {
        _Panorama ("Panorama", 2D) = "white" {}
        _LatMin ("Latitud mínima", Float) = -6
        _LatMax ("Latitud máxima", Float) = 62
        _Giro ("Giro (grados)", Float) = 0
        _Cenit ("Color del cenit", Color) = (0.08,0.11,0.26,1)
        _Exposicion ("Exposición", Float) = 1
        _Curva ("Hondura: hunde los medios tonos", Range(1,2)) = 1
        _Frio ("Tinte frío", Color) = (1,1,1,1)
        _Enfriar ("Cuánto enfría", Range(0,1)) = 0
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
            #include "HuellasAtmosfera.hlsl"
            TEXTURE2D(_Panorama); SAMPLER(sampler_Panorama);
            CBUFFER_START(UnityPerMaterial)
                float _LatMin, _LatMax, _Giro, _Exposicion, _Curva, _Enfriar;
                half4 _Cenit, _Frio;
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
                float lat = degrees(asin(d.y));
                float lon = degrees(atan2(d.x, d.z)) - _Giro;
                float2 uv = float2(frac(0.5 + lon / 360.0), saturate((lat - _LatMin) / (_LatMax - _LatMin)));
                // Sin mip: atan2 crea un salto de derivadas en la costura.
                half3 c = SAMPLE_TEXTURE2D_LOD(_Panorama, sampler_Panorama, uv, 0).rgb;
                // El panorama horneado se lleva a la gama de este mundo: las nubes conservan su modelado y solo sus cumbres brillan.
                c = lerp(c, dot(c, half3(0.3, 0.5, 0.2)) * _Frio.rgb, _Enfriar);
                c = pow(max(c, 0.0), _Curva) * _Exposicion;
                half alto = smoothstep(_LatMax - 14.0, _LatMax, lat);
                c = lerp(c, _Cenit.rgb, alto);
                // Bajo el horizonte y en la franja baja, el aire común une el cielo con el mar.
                half bajo = 1.0 - smoothstep(-1.0, 3.0, lat);
                c = lerp(c, OR_ColorAire(d), bajo);
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
