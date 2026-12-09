// Cristal de los faroles cian, símbolos encendidos y núcleos de las anclas: luz propia, con un latido muy lento.
// El color sale del vértice (uv1.y = 1 lo sustituye por el cian de eco). _Encendido lo puede animar Codex.
Shader "Huellas/Ruinas/Luz"
{
    Properties
    {
        _Intensidad ("Intensidad", Range(0,10)) = 3
        _Encendido ("Encendido", Range(0,1)) = 1
        _Latido ("Latido", Range(0,1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLuz"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "RuinasComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Intensidad, _Encendido, _Latido;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half4 c : COLOR; float4 e : TEXCOORD1; float3 n : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.c = v.c;
                o.e = v.uv1;
                o.n = TransformObjectToWorldNormal(v.n);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 base = lerp(i.c.rgb, _RR_Eco.rgb, i.e.y);
                half latido = 1.0 - _Latido + _Latido * sin(_Time.y * 1.1 + i.w.x * 0.3 + i.w.z * 0.2);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                half centro = saturate(abs(dot(normalize(i.n), vista)));
                half3 color = base * _Intensidad * latido * (0.65 + 0.35 * centro) * max(i.e.x, 0.35);
                half3 apagado = base * 0.12;
                color = lerp(apagado, color, _Encendido);
                // La luz atraviesa la niebla mejor que la piedra.
                float d = distance(i.w, _WorldSpaceCameraPos);
                half f = min(1.0 - exp(-d * _RR_Niebla.x * 0.55), _RR_Niebla.y);
                color = lerp(color, RR_ColorAire(-vista, d), f * 0.8);
                return half4(color, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; };
            V Vert(A v) { V o; o.cs = TransformObjectToHClip(v.p.xyz); return o; }
            half Frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
    }
}
