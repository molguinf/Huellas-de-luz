// Hilos de luz: cuerdas que vuelven a su campana y estelas del viento. Aditivo, suave en los bordes,
// con un pulso que recorre el hilo (uv.x a lo largo, uv.y a lo ancho, como los da LineRenderer y TrailRenderer).
Shader "Huellas/Hilo"
{
    Properties
    {
        _Color ("Color", Color) = (0.7,0.82,1,1)
        _Brillo ("Brillo", Float) = 1.4
        _Pulso ("Velocidad del pulso", Float) = 1.2
    }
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Brillo, _Pulso;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float3 w : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                o.c = v.c;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half ancho = abs(i.uv.y * 2.0 - 1.0);
                half borde = pow(saturate(1.0 - ancho), 2.0);
                half pulso = 0.75 + 0.25 * sin(i.uv.x * 18.0 - _OR_Marea.y * _Pulso * 6.0);
                float d = distance(i.w, _WorldSpaceCameraPos);
                half aire = exp(-d * _OR_Aire.x * 0.6);
                half3 c = _Color.rgb * i.c.rgb * i.c.a * borde * pulso * _Brillo * lerp(0.35, 1.0, aire);
                return half4(c, 0.0);
            }
            ENDHLSL
        }
    }
}
