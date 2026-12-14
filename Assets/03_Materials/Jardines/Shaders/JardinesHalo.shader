// Halos de luz (señales de los brotes, lirios y semillas) y motas de las partículas de Los Jardines. Disco suave
// aditivo. Como halo de malla siempre mira a la cámara (quad centrado en el origen de su objeto).
// Las partículas usan _Billboard = 0 y su propio color de vértice.
Shader "Huellas/Jardines/Halo"
{
    Properties
    {
        _Color ("Color", Color) = (1.0,0.92,0.7,1)
        _Fuerza ("Fuerza", Range(0,4)) = 0.8
        _Billboard ("Mirar a la cámara (mallas)", Float) = 1
        _Encendido ("Encendido", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Name "ForwardHalo"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Fuerza, _Billboard, _Encendido;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float d : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                float3 w;
                if (_Billboard > 0.5)
                {
                    float3 centro = TransformObjectToWorld(float3(0, 0, 0));
                    float escala = length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x));
                    w = centro + (UNITY_MATRIX_V[0].xyz * v.p.x + UNITY_MATRIX_V[1].xyz * v.p.y) * escala;
                }
                else
                    w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(w);
                o.uv = v.uv;
                o.c = v.c;
                o.d = distance(w, _WorldSpaceCameraPos);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                half r = saturate(1.0 - dot(p, p));
                half a = r * r * (0.4 + 0.6 * r * r);
                half cerca = saturate((i.d - 0.8) / 2.5);
                half3 c = _Color.rgb * i.c.rgb * a * _Fuerza * i.c.a * cerca * _Encendido;
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
