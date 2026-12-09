// Ecos del Pasado: la memoria de una piedra tomando forma. No es una pared transparente: las juntas de la sillería se
// dibujan con luz, el contorno brilla en cian y blanco, y bandas lentas suben por la pieza como si se recordara de abajo
// arriba. _Aparicion (0..1) materializa la pieza desde su base con un borde luminoso: Codex lo anima (sin lógica aquí).
// Altura normalizada de cada vértice dentro de su pieza en uv1.w (la escribe RuinasMalla al cerrar una pieza de eco).
Shader "Huellas/Ruinas/Eco"
{
    Properties
    {
        _Aparicion ("Aparición (0 = no está, 1 = materializado)", Range(0,1)) = 1
        _Relleno ("Relleno del cuerpo", Range(0,1)) = 0.22
        _Contorno ("Contorno luminoso", Range(0,4)) = 1.6
        _Juntas ("Juntas dibujadas con luz", Range(0,2)) = 0.9
        _Bandas ("Bandas que suben", Range(0,2)) = 0.55
        _Intensidad ("Intensidad", Range(0,4)) = 1.25
        _Largo ("Largo del sillar (m)", Float) = 1.6
        _Alto ("Alto de la hilada (m)", Float) = 0.62
        _ColorA ("Color de eco (si no, el global)", Color) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardEco"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite On
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "RuinasComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Aparicion, _Relleno, _Contorno, _Juntas, _Bandas, _Intensidad, _Largo, _Alto;
                half4 _ColorA;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float4 e : TEXCOORD2; };

            V Vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                float3 nw = TransformObjectToWorldNormal(v.n);
                // Al materializarse, la superficie tiembla un instante a lo largo de su normal.
                half frente = saturate(1.0 - abs(v.uv1.w - _Aparicion * 1.15) * 6.0) * (1.0 - _Aparicion);
                w += nw * frente * 0.08 * sin(_Time.y * 9.0 + w.y * 3.0);
                o.w = w;
                o.cs = TransformWorldToHClip(w);
                o.n = nw;
                o.c = v.c;
                o.e = v.uv1;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half3 eco = _ColorA.a > 0 ? _ColorA.rgb : _RR_Eco.rgb;
                half3 blanco = _RR_LuzBlanca.rgb;
                float3 n = normalize(i.n);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.w);
                half nv = abs(dot(n, vista));
                float t = _Time.y;

                // Materialización desde la base, con borde de luz blanca.
                half ruido = RR_Ruido3(i.w * 1.7 + float3(0, t * 0.15, 0));
                half umbral = i.e.w * 0.75 + ruido * 0.25;
                half limite = _Aparicion * 1.05;
                clip(limite - umbral);
                half borde = 1.0 - smoothstep(0.0, 0.07, limite - umbral);
                borde *= step(_Aparicion, 0.999);

                float3 s = RR_Sillar(i.w, n, _Largo, _Alto);
                half rim = pow(1.0 - nv, 2.5);
                half bandas = pow(saturate(sin(i.w.y * 2.2 - t * 1.4 + ruido * 2.0) * 0.5 + 0.5), 6.0);
                half hilos = pow(saturate(sin((i.w.x + i.w.z) * 5.0 + t * 0.6) * 0.5 + 0.5), 24.0) * 0.4;
                half cuerpo = i.c.a * dot(i.c.rgb, half3(0.33, 0.33, 0.33)) * 2.0;

                half3 color = eco * (_Relleno * (0.6 + cuerpo) + rim * _Contorno + s.x * _Juntas * 0.8 + bandas * _Bandas * 0.35 + hilos);
                color += blanco * (pow(rim, 3.0) * 0.6 + borde * 2.5 + s.x * _Juntas * 0.15);
                color += eco * i.e.x * 1.5;
                color *= _Intensidad * (0.92 + 0.08 * sin(t * 2.1 + i.w.y));

                half alfa = saturate(_Relleno + rim * 0.55 + s.x * _Juntas * 0.35 + borde) * 0.85;
                // Lejos, el eco no desaparece en la niebla: se ve como una silueta de luz.
                float d = distance(i.w, _WorldSpaceCameraPos);
                half niebla = saturate(1.0 - exp(-d * _RR_Niebla.x * 0.6));
                color = lerp(color, RR_ColorAire(-vista, d) * alfa + color * 0.35, niebla * 0.6);
                return half4(color * 1.0, alfa);
            }
            ENDHLSL
        }
    }
}
