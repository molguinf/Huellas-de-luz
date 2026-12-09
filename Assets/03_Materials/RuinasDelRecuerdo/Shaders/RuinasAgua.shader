// Agua de los canales, depósitos, cascadas y fuentes. uv0.x = ancho (0..1), uv0.y = recorrido (0..1) a lo largo del
// segmento. Parámetros que Codex anima (sin lógica aquí):
//   _Llenado  0..1  hasta dónde ha llegado el agua a lo largo del segmento (frente con espuma)
//   _Espectral 0..1 0 = agua viva, 1 = agua de eco (cian, luminosa)
Shader "Huellas/Ruinas/Agua"
{
    Properties
    {
        _ColorHondo ("Color hondo", Color) = (0.08,0.22,0.33,1)
        _ColorClaro ("Color claro", Color) = (0.45,0.72,0.82,1)
        _Llenado ("Llenado a lo largo del recorrido", Range(0,1)) = 1
        _Espectral ("Agua de eco", Range(0,1)) = 0
        _Velocidad ("Velocidad del flujo", Float) = 0.6
        _Repeticion ("Repeticiones a lo largo", Float) = 12
        _Opacidad ("Opacidad", Range(0,1)) = 0.78
        _Cascada ("Es cascada (más espuma)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Name "ForwardAgua"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "RuinasComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ColorHondo, _ColorClaro;
                half _Llenado, _Espectral, _Velocidad, _Repeticion, _Opacidad, _Cascada;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                w.y += sin(_Time.y * 2.0 + w.x * 0.8 + w.z * 0.6) * 0.015 * (1.0 - _Cascada);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float t = _Time.y * _Velocidad;
                float2 uv = i.uv;
                clip(_Llenado - uv.y);
                half frente = 1.0 - smoothstep(0.0, 0.05, _Llenado - uv.y);
                frente *= step(_Llenado, 0.999);

                float y = uv.y * _Repeticion;
                half r1 = RR_Ruido3(float3(uv.x * 4.0, y * 3.0 - t * 3.0, 0.5));
                half r2 = RR_Ruido3(float3(uv.x * 9.0, y * 7.0 - t * 5.5, 2.5));
                half orilla = pow(1.0 - saturate(min(uv.x, 1.0 - uv.x) * 6.0), 2.0);
                half espuma = saturate(smoothstep(0.62, 0.8, r1 * 0.6 + r2 * 0.4) + orilla * 0.5 + frente + _Cascada * smoothstep(0.45, 0.75, r2));

                float3 n = normalize(i.n + float3(r1 - 0.5, 0, r2 - 0.5) * 0.35);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                Light sol = GetMainLight();
                half brillo = pow(saturate(dot(reflect(-vista, n), sol.direction)), 48.0);
                half fres = pow(1.0 - saturate(dot(n, vista)), 3.0);

                half3 viva = lerp(_ColorHondo.rgb, _ColorClaro.rgb, r1 * 0.5 + fres * 0.5);
                viva += SampleSH(n) * 0.25 + sol.color * brillo * 0.8 + _RR_LuzBlanca.rgb * espuma * 0.55;
                half3 eco = _RR_Eco.rgb * (0.55 + 0.8 * r2 + fres) + _RR_LuzBlanca.rgb * espuma * 0.9;
                half3 color = lerp(viva, eco, _Espectral);
                half alfa = saturate(_Opacidad + espuma * 0.25 + fres * 0.15);
                return half4(RR_Niebla(color, i.w), alfa);
            }
            ENDHLSL
        }
    }
}
