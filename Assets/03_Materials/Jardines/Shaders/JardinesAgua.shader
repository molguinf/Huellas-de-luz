// Agua de Los Jardines: arroyos, cauces, pozas y cascadas. uv0.x = ancho (0..1), uv0.y = recorrido (0..1).
//  · Reflejo del cielo (cenit y horizonte de AtmosferaJardines) con fresnel y el brillo del sol;
//  · transparencia y espuma de orilla según la profundidad de la escena (bordes suaves, se ve el fondo);
//  · _Llenado: hasta dónde ha llegado el agua a lo largo del recorrido, con un frente de espuma (A1);
//  · _Cascada = 1: lámina que cae, con hebras rápidas, espuma y bordes deshilachados.
Shader "Huellas/Jardines/Agua"
{
    Properties
    {
        _ColorHondo ("Color hondo", Color) = (0.05,0.22,0.24,1)
        _ColorClaro ("Color claro", Color) = (0.30,0.62,0.58,1)
        _Llenado ("Llenado a lo largo del recorrido", Range(0,1)) = 1
        _Presencia ("Presencia", Range(0,1)) = 1
        _Velocidad ("Velocidad del flujo", Float) = 0.5
        _Repeticion ("Repeticiones a lo largo", Float) = 10
        _Opacidad ("Opacidad", Range(0,1)) = 0.72
        _Cascada ("Es cascada", Range(0,1)) = 0
        _Orilla ("Espuma de orilla (m)", Float) = 0.6
        _Ondas ("Ondas", Range(0,2)) = 1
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
            #include "JardinesComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ColorHondo, _ColorClaro;
                half _Llenado, _Presencia, _Velocidad, _Repeticion, _Opacidad, _Cascada, _Orilla, _Ondas;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 sp : TEXCOORD3; half4 c : COLOR; };
            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                w.y += (sin(_Time.y * 1.7 + w.x * 0.7 + w.z * 0.5) * 0.016 + sin(_Time.y * 1.15 - w.x * 0.3 + w.z * 1.05) * 0.01) * (1.0 - _Cascada) * _Ondas;
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv;
                o.sp = ComputeScreenPos(o.cs);
                o.c = v.c;
                return o;
            }
            half4 Frag(V i, bool frente : SV_IsFrontFace) : SV_Target
            {
                float t = _Time.y * _Velocidad;
                float2 uv = i.uv;
                clip(_Llenado - uv.y);
                half frenteLlenado = (1.0 - smoothstep(0.0, 0.04, _Llenado - uv.y)) * step(_Llenado, 0.999);
                float y = uv.y * _Repeticion;
                float3 w = i.w;
                // Ondas que corren río abajo y ondas quietas de superficie.
                // Flujo en dos fases que se cruzan: el dibujo avanza sin "patinar" ni repetirse a la vista.
                float fa = frac(t * 0.3), fb = frac(t * 0.3 + 0.5);
                half pesoA = 1.0 - abs(fa * 2.0 - 1.0);
                half r1 = lerp(JA_Ruido3(float3(uv.x * 3.5, y * 2.6 - fb * 2.6, 0.5)), JA_Ruido3(float3(uv.x * 3.5 + 0.41, y * 2.6 - fa * 2.6, 1.7)), pesoA);
                half r2 = JA_Ruido3(float3(uv.x * 9.0, y * 6.5 - t * 5.0, 2.5));
                half r3 = JA_Ruido3(float3(w.xz * 0.8 + t * 0.2, t * 0.3));
                half hebra = JA_Ruido3(float3(uv.x * 26.0, y * 1.2 - t * 7.0, 5.0));

                float3 n = normalize(i.n * (frente ? 1.0 : -1.0) + float3(r1 - 0.5, 0, r2 - 0.5) * 0.28 * _Ondas + float3(r3 - 0.5, 0, 0.5 - r3) * 0.15);
                float3 vista = GetWorldSpaceNormalizeViewDir(w);
                Light sol = GetMainLight();
                float3 refl = reflect(-vista, n);
                half3 cielo = lerp(_JA_Horizonte.rgb, _JA_Cielo.rgb, saturate(refl.y * 1.6));
                half brillo = pow(saturate(dot(refl, sol.direction)), 90.0) * 2.5 + pow(saturate(dot(refl, sol.direction)), 12.0) * 0.25;
                half fres = 0.04 + 0.96 * pow(1.0 - saturate(dot(n, vista)), 5.0);

                // Profundidad de la escena: orilla clara y transparente, espuma donde toca la piedra.
                float2 suv = i.sp.xy / i.sp.w;
                float escena = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float propia = LinearEyeDepth(i.cs.z, _ZBufferParams);
                half hondo = saturate((escena - propia) / 2.5);
                half orilla = (1.0 - saturate((escena - propia) / max(_Orilla, 0.01))) * (1.0 - _Cascada);
                half bordes = pow(1.0 - saturate(min(uv.x, 1.0 - uv.x) * 6.0), 2.0);

                half espuma = saturate(smoothstep(0.66, 0.82, r1 * 0.55 + r2 * 0.45) * 0.5 + orilla * smoothstep(0.35, 0.6, r2) + frenteLlenado
                                       + _Cascada * (smoothstep(0.42, 0.7, hebra) * 0.8 + smoothstep(0.85, 1.0, uv.y) * 0.9));
                half3 agua = lerp(_ColorClaro.rgb, _ColorHondo.rgb, hondo);
                half3 color = lerp(agua * (SampleSH(n) * 0.6 + sol.color * 0.35), cielo, fres * (1.0 - _Cascada * 0.6));
                color += sol.color * brillo * (1.0 - _Cascada * 0.7);
                half3 blanco = half3(0.95, 0.97, 0.95) * (SampleSH(float3(0, 1, 0)) * 0.6 + sol.color * 0.5);
                color = lerp(color, blanco, espuma);
                half alfa = saturate(lerp(_Opacidad * lerp(0.35, 1.0, hondo), 0.94, fres) + espuma * 0.35);
                // Cascada: lámina deshilachada en los bordes y al principio.
                alfa = lerp(alfa, saturate((0.55 + hebra * 0.45 + espuma * 0.3) * (1.0 - bordes) * smoothstep(0.0, 0.05, uv.y)), _Cascada);
                alfa *= _Presencia * i.c.a;
                color = JA_Niebla(color, w);
                return half4(color, alfa);
            }
            ENDHLSL
        }
    }
}
