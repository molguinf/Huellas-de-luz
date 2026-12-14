// Niebla en capas (_Modo 0) y rayos de sol entre los árboles (_Modo 1) de Los Jardines. Planos y láminas suaves que
// se desvanecen al acercarse la cámara, en sus bordes (uv0) y al cortar la geometría (profundidad de escena).
// Los rayos son más visibles mirando hacia el sol, como en un bosque a contraluz. _Presencia los enciende (A2).
Shader "Huellas/Jardines/Velo"
{
    Properties
    {
        [Enum(Niebla,0,Rayo,1)] _Modo ("Modo", Float) = 0
        _Color ("Color", Color) = (0.70,0.80,0.72,1)
        _Fuerza ("Fuerza", Range(0,3)) = 0.5
        _Escala ("Escala del ruido", Float) = 0.03
        _Velocidad ("Deriva", Float) = 0.4
        _Cerca ("Distancia de desvanecimiento cercano (m)", Float) = 12
        _Suave ("Fundido contra la geometría (m)", Float) = 4
        _Presencia ("Presencia", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardVelo"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "JardinesComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Modo, _Fuerza, _Escala, _Velocidad, _Cerca, _Suave, _Presencia;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; float4 sp : TEXCOORD2; float3 n : TEXCOORD3; half4 c : COLOR; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.uv = v.uv;
                o.sp = ComputeScreenPos(o.cs);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float t = _Time.y * _Velocidad;
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                float d = distance(i.w, _WorldSpaceCameraPos);
                half cerca = smoothstep(_Cerca * 0.35, _Cerca, d);
                float2 suv = i.sp.xy / i.sp.w;
                float escena = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float propia = LinearEyeDepth(i.cs.z, _ZBufferParams);
                half suave = saturate((escena - propia) / max(_Suave, 0.01));
                half3 sol = normalize(_MainLightPosition.xyz);
                half haciaSol = saturate(dot(-vista, sol));
                half alfa;
                half3 color;
                if (_Modo < 0.5)
                {
                    half r = JA_Ruido3(float3(i.w.xz * _Escala + float2(t * 0.05, t * 0.03), t * 0.02)) * 0.65
                           + JA_Ruido3(float3(i.w.xz * _Escala * 3.1 - float2(t * 0.04, 0), 3.0)) * 0.35;
                    half bordes = saturate(min(min(i.uv.x, 1.0 - i.uv.x), min(i.uv.y, 1.0 - i.uv.y)) * 5.0);
                    alfa = smoothstep(0.25, 0.85, r) * bordes * _Fuerza * i.c.a;
                    color = (_Color.rgb + _JA_Dispersion.rgb * pow(haciaSol, 4.0) * _JA_Dispersion.w * 0.7) * alfa;
                }
                else
                {
                    // Láminas de luz: hebras que se mueven despacio con el polvo del aire.
                    half rayas = JA_Ruido3(float3(i.uv.x * 7.0, i.uv.y * 0.5 - t * 0.04, t * 0.03));
                    half polvo = JA_Ruido3(float3(i.w * 0.9 + float3(0, t * 0.2, 0)));
                    half lados = pow(saturate(sin(i.uv.x * 3.14159)), 1.6);
                    half largo = smoothstep(0.0, 0.18, i.uv.y) * (1.0 - smoothstep(0.6, 1.0, i.uv.y));
                    half contraluz = 0.35 + 1.3 * pow(haciaSol, 3.0);
                    alfa = lados * largo * (0.4 + 0.6 * rayas) * (0.8 + 0.4 * polvo) * contraluz * _Fuerza * i.c.a * 0.3;
                    color = _Color.rgb * alfa;
                    alfa *= 0.2;
                }
                half k = cerca * suave * _Presencia;
                return half4(color * k, alfa * k);
            }
            ENDHLSL
        }
    }
}
