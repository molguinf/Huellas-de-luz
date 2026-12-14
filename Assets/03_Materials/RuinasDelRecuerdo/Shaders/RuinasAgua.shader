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
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "IgnoreProjector"="True" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "RuinasComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ColorHondo, _ColorClaro;
                half _Llenado, _Espectral, _Velocidad, _Repeticion, _Opacidad, _Cascada;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 sp : TEXCOORD3; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                // Oleaje suave en dos trenes cruzados (nada en las cascadas).
                float ola = sin(_Time.y * 1.9 + w.x * 0.8 + w.z * 0.6) * 0.012 + sin(_Time.y * 1.3 - w.x * 0.35 + w.z * 1.1) * 0.008;
                w.y += ola * (1.0 - _Cascada);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv;
                o.sp = ComputeScreenPos(o.cs);
                return o;
            }
            half4 Frag(V i, bool cara : SV_IsFrontFace) : SV_Target
            {
                float t = _Time.y * _Velocidad;
                float2 uv = i.uv;
                clip(_Llenado - uv.y);
                half frente = (1.0 - smoothstep(0.0, 0.05, _Llenado - uv.y)) * step(_Llenado, 0.999);

                // Flujo en dos fases que se cruzan: el agua corre sin que el dibujo "patine".
                float y = uv.y * _Repeticion;
                float fa = frac(t * 0.35), fb = frac(t * 0.35 + 0.5);
                half pesoA = 1.0 - abs(fa * 2.0 - 1.0);
                half r1 = lerp(RR_Ruido3(float3(uv.x * 4.0, y * 3.0 - fb * 3.0, 0.5)), RR_Ruido3(float3(uv.x * 4.0 + 0.37, y * 3.0 - fa * 3.0, 1.5)), pesoA);
                half r2 = RR_Ruido3(float3(uv.x * 9.0, y * 7.0 - t * 5.5, 2.5));
                half r3 = RR_Ruido3(float3(i.w.xz * 0.9 + t * 0.15, t * 0.25));
                half hebra = RR_Ruido3(float3(uv.x * 24.0, y * 1.2 - t * 7.0, 5.0));

                float3 n = normalize(i.n * (cara ? 1.0 : -1.0) + float3(r1 - 0.5, 0, r2 - 0.5) * 0.3 + float3(r3 - 0.5, 0, 0.5 - r3) * 0.12);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                Light sol = GetMainLight();
                float3 refl = reflect(-vista, n);
                half brillo = pow(saturate(dot(refl, sol.direction)), 80.0) * 2.0 + pow(saturate(dot(refl, sol.direction)), 10.0) * 0.18;
                half fres = 0.04 + 0.96 * pow(1.0 - saturate(dot(n, vista)), 5.0);
                // El agua refleja el mismo aire de las Ruinas (niebla, dispersión de la luz).
                half3 cielo = RR_ColorAire(refl, 400.0);

                // Profundidad: orilla transparente y espuma donde el agua toca la piedra (en lugar de bordes blancos fijos).
                float2 suv = i.sp.xy / i.sp.w;
                float escena = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float propia = LinearEyeDepth(i.cs.z, _ZBufferParams);
                half hondo = saturate((escena - propia) / 1.8);
                half orilla = (1.0 - saturate((escena - propia) / 0.45)) * (1.0 - _Cascada);
                half bordes = pow(1.0 - saturate(min(uv.x, 1.0 - uv.x) * 6.0), 2.0);

                half espuma = saturate(smoothstep(0.66, 0.84, r1 * 0.6 + r2 * 0.4) * 0.45 + orilla * smoothstep(0.3, 0.6, r2) + frente
                                       + _Cascada * (smoothstep(0.42, 0.72, hebra) * 0.8 + smoothstep(0.85, 1.0, uv.y) * 0.8));
                half3 agua = lerp(_ColorClaro.rgb, _ColorHondo.rgb, hondo);
                half3 viva = lerp(agua * (SampleSH(n) * 0.65 + sol.color * 0.35), cielo, fres * (1.0 - _Cascada * 0.6));
                viva += sol.color * brillo * (1.0 - _Cascada * 0.7) + _RR_LuzBlanca.rgb * espuma * 0.6;
                half3 eco = _RR_Eco.rgb * (0.55 + 0.8 * r2 + fres) + _RR_LuzBlanca.rgb * espuma * 0.9;
                half3 color = lerp(viva, eco, _Espectral);
                half alfa = saturate(lerp(_Opacidad * lerp(0.4, 1.0, hondo), 0.94, fres) + espuma * 0.3);
                // Cascada: lámina deshilachada en los bordes y al principio.
                alfa = lerp(alfa, saturate((0.55 + hebra * 0.45 + espuma * 0.3) * (1.0 - bordes) * smoothstep(0.0, 0.05, uv.y)), _Cascada);
                return half4(RR_Niebla(color, i.w), alfa);
            }
            ENDHLSL
        }
    }
}
