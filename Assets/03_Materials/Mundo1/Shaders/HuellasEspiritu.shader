// Almas y haces de luz: aditivo con brillo de contorno y bandas que suben.
Shader "Huellas/Espiritu"
{
    Properties
    {
        _Color ("Color", Color) = (0.7,0.86,1,1)
        _Core ("Interior", Range(0,1)) = 0.16
        _Rim ("Contorno", Range(0,6)) = 2.2
        _RimPower ("Dureza del contorno", Range(0.5,6)) = 2.2
        _Bands ("Bandas", Range(0,1)) = 0.25
        _HeightFade ("Desvanecer con la altura local", Range(0,1)) = 0
        _Alpha ("Opacidad", Range(0,1)) = 1
        _Beam ("Modo haz: brillo en el centro", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Core, _Rim, _RimPower, _Bands, _HeightFade, _Alpha, _Beam;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float y : TEXCOORD2; float glow : TEXCOORD3; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.y = v.p.y;
                o.glow = v.uv.x;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 view = GetWorldSpaceNormalizeViewDir(i.w);
                half f = pow(1.0 - saturate(abs(dot(n, view))), _RimPower);
                half band = 0.5 + 0.5 * sin(i.w.y * 7.0 - _Time.y * 2.0);
                half a = (_Core + f * _Rim + saturate(i.glow) * 0.5) * (1.0 + (band - 0.5) * _Bands);
                half fade = lerp(1.0, saturate(0.5 - i.y * 0.5), _HeightFade);
                half center = pow(saturate(abs(dot(n, view))), 3.0);
                a = lerp(a, center * (0.75 + 0.25 * band), _Beam);
                return half4(_Color.rgb, saturate(a * _Alpha * fade));
            }
            ENDHLSL
        }
    }
}
