// Luz del faro: oro y vidrieras que brillan por sí mismos. Una onda lenta sube por la espiral, como una respiración.
// _OR_Faro (0 apagado, 1 encendido) lo publica el mundo cuando el faro vuelve a arder.
Shader "Huellas/LuzViva"
{
    Properties
    {
        _Reposo ("Brillo en reposo", Range(0,4)) = 1.1
        _Onda ("Fuerza de la onda", Range(0,8)) = 3.2
        _Encendido ("Brillo con el faro encendido", Range(0,8)) = 3.4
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
            CBUFFER_START(UnityPerMaterial)
                half _Reposo, _Onda, _Encendido;
            CBUFFER_END
            float _OR_Faro;
            struct A { float4 p : POSITION; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half4 c : COLOR; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.c = v.c;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                // Dos pulsos que trepan a lo largo de la espiral: tardan medio minuto en llegar arriba.
                half fase = frac(i.c.a * 0.9 - _OR_Marea.y * 0.035);
                half onda = pow(saturate(1.0 - abs(fase - 0.5) * 2.0), 7.0);
                half brillo = _Reposo + _Onda * onda;
                brillo = lerp(brillo, _Encendido, saturate(_OR_Faro));
                half3 color = i.c.rgb * brillo;
                // Llega algo velado por la bruma, sin perder del todo su calidez.
                float d = distance(i.w, _WorldSpaceCameraPos);
                float altura = max(i.w.y - _OR_Marea.x, 0.0);
                half aire = exp(-d * _OR_Aire.x * exp(-altura * _OR_Aire.y));
                return half4(lerp(OR_ColorAire(normalize(i.w - _WorldSpaceCameraPos)), color, 0.5 + 0.5 * aire), 1.0);
            }
            ENDHLSL
        }
    }
}
