// Cielo: degradado, resplandor del horizonte, luna y estrellas. _Warm mezcla hacia el cielo restaurado.
Shader "Huellas/Cielo"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Top ("Cenit", Color) = (0.02,0.03,0.07,1)
        _Mid ("Medio", Color) = (0.06,0.09,0.17,1)
        _Horizon ("Horizonte", Color) = (0.20,0.27,0.38,1)
        _Bottom ("Abajo", Color) = (0.05,0.07,0.12,1)
        _TopW ("Cenit restaurado", Color) = (0.10,0.17,0.36,1)
        _MidW ("Medio restaurado", Color) = (0.42,0.36,0.50,1)
        _HorizonW ("Horizonte restaurado", Color) = (1.0,0.66,0.40,1)
        _BottomW ("Abajo restaurado", Color) = (0.42,0.32,0.36,1)
        _Warm ("Restauracion", Range(0,1)) = 0
        _MoonDir ("Direccion de la luna", Vector) = (0.4,0.42,-0.8,0)
        _MoonColor ("Luna", Color) = (0.8,0.86,1,1)
        _Stars ("Estrellas", Range(0,3)) = 1.2
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            half4 _Top, _Mid, _Horizon, _Bottom, _TopW, _MidW, _HorizonW, _BottomW, _MoonColor;
            float4 _MoonDir;
            half _Warm, _Stars;
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 dir : TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                o.cs = TransformObjectToHClip(v.p.xyz);
                o.dir = v.p.xyz;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 cTop = lerp(_Top.rgb, _TopW.rgb, _Warm);
                half3 cMid = lerp(_Mid.rgb, _MidW.rgb, _Warm);
                half3 cHor = lerp(_Horizon.rgb, _HorizonW.rgb, _Warm);
                half3 cBot = lerp(_Bottom.rgb, _BottomW.rgb, _Warm);
                half3 c = d.y > 0 ? lerp(cHor, cMid, saturate(d.y * 4.0)) : lerp(cHor, cBot, saturate(-d.y * 5.0));
                c = lerp(c, cTop, saturate((d.y - 0.22) * 1.6));

                // Bandas de nubes altas.
                float2 cuv = d.xz / (abs(d.y) + 0.18) * 0.09 + _Time.x * 0.02;
                half clouds = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, cuv, 0).r;
                clouds = smoothstep(0.45, 0.8, clouds) * saturate(1.0 - abs(d.y) * 1.4);
                c = lerp(c, cHor * 1.2 + 0.02, clouds * 0.45);

                // Estrellas: se apagan con la luz restaurada.
                float2 suv = float2(atan2(d.z, d.x) / 6.2831, asin(d.y) / 3.1416) * 3.0;
                half s = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, suv, 0).b;
                half star = smoothstep(0.42, 0.62, s) * saturate(d.y * 5.0) * _Stars * (1.0 - _Warm * 0.8);
                c += star;

                float3 md = normalize(_MoonDir.xyz);
                float m = dot(d, md);
                c += _MoonColor.rgb * (smoothstep(0.9988, 0.9992, m) * 2.0 + pow(saturate(m), 180.0) * 0.5);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
