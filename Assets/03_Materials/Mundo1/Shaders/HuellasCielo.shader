// Cielo del reino de los espíritus: degradado, nebulosa, auroras, estrellas y un astro anillado.
// _Warm mezcla hacia el cielo restaurado.
Shader "Huellas/Cielo"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Top ("Cenit", Color) = (0.03,0.02,0.12,1)
        _Mid ("Medio", Color) = (0.12,0.07,0.32,1)
        _Horizon ("Horizonte", Color) = (0.3,0.42,0.62,1)
        _Bottom ("Abajo", Color) = (0.14,0.12,0.34,1)
        _TopW ("Cenit restaurado", Color) = (0.16,0.2,0.52,1)
        _MidW ("Medio restaurado", Color) = (0.75,0.42,0.62,1)
        _HorizonW ("Horizonte restaurado", Color) = (1.0,0.72,0.46,1)
        _BottomW ("Abajo restaurado", Color) = (0.7,0.42,0.5,1)
        _AuroraA ("Aurora A", Color) = (0.2,1.0,0.8,1)
        _AuroraB ("Aurora B", Color) = (0.65,0.3,1.0,1)
        _AuroraW ("Aurora restaurada", Color) = (1.0,0.7,0.5,1)
        _Warm ("Restauracion", Range(0,1)) = 0
        _MoonDir ("Direccion de la luz", Vector) = (0.4,0.42,-0.8,0)
        _MoonColor ("Luz", Color) = (0.8,0.86,1,1)
        _PlanetDir ("Direccion del astro", Vector) = (0.34,0.34,0.88,0)
        _PlanetSize ("Radio del astro", Float) = 0.115
        _Stars ("Estrellas", Range(0,3)) = 1.2
        _Aurora ("Fuerza de la aurora", Range(0,3)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            half4 _Top, _Mid, _Horizon, _Bottom, _TopW, _MidW, _HorizonW, _BottomW, _MoonColor, _AuroraA, _AuroraB, _AuroraW;
            float4 _MoonDir, _PlanetDir;
            half _Warm, _Stars, _Aurora, _PlanetSize;
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 dir : TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                o.cs = TransformObjectToHClip(v.p.xyz);
                o.dir = v.p.xyz;
                return o;
            }

            half Tex(float2 uv, int channel)
            {
                half4 n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv, 0);
                return channel == 0 ? n.r : n.g;
            }

            // Cortinas de luz proyectadas sobre un plano alto.
            half3 Auroras(float3 d, float t)
            {
                if (d.y < 0.01)
                    return 0;
                half3 sum = 0;
                for (int k = 0; k < 3; k++)
                {
                    float h = 0.16 + k * 0.1;
                    float2 q = d.xz / (d.y + h);
                    half wave = Tex(q * float2(0.05, 0.13) + float2(t * 0.004, k * 0.37), 0);
                    half curtain = saturate(1.0 - abs(wave - 0.5) * 9.0);
                    half rays = 0.55 + 0.75 * Tex(float2(q.x * 0.9 + q.y * 0.5, t * 0.01 + k), 1);
                    half3 col = lerp(_AuroraA.rgb, _AuroraB.rgb, saturate(d.y * 2.2 + k * 0.28));
                    sum += col * curtain * curtain * rays;
                }
                half fade = saturate(d.y * 7.0) * saturate(1.25 - d.y * 1.15);
                return lerp(sum, _AuroraW.rgb * dot(sum, 0.45), _Warm) * fade;
            }

            half3 Stars(float3 d, float t)
            {
                float3 g = d * 150.0;
                float3 cell = floor(g);
                float h = frac(sin(dot(cell, float3(12.989, 78.233, 37.719))) * 43758.5453);
                half r = length(frac(g) - 0.5);
                half tw = 0.6 + 0.4 * sin(t * (1.0 + h * 3.0) + h * 40.0);
                half s = step(0.988, h) * smoothstep(0.34, 0.03, r) * tw;
                half3 tint = lerp(half3(0.75, 0.85, 1.0), half3(1.0, 0.8, 0.95), frac(h * 91.0));
                return tint * s * 1.6 * saturate(d.y * 6.0);
            }

            // Luna espectral: un creciente fino cuyo cuerpo deja ver el cielo, dentro de un halo. Devuelve color y opacidad.
            half4 Planet(float3 d, float3 glow)
            {
                float3 P = normalize(_PlanetDir.xyz);
                float along = dot(d, P);
                if (along <= 0.05)
                    return 0;
                float3 u = normalize(cross(float3(0, 1, 0), P));
                float3 v = cross(P, u);
                float2 q = float2(dot(d, u), dot(d, v)) / along;
                float r = length(q) / _PlanetSize;

                half3 pale = lerp(half3(0.8, 0.86, 1.0), half3(1.0, 0.88, 0.76), _Warm);
                half4 result = 0;
                if (r < 1.0)
                {
                    float z = sqrt(1.0 - r * r);
                    float3 n = float3(q / _PlanetSize, z);
                    half lit = smoothstep(0.42, 0.86, dot(n, normalize(float3(-0.84, 0.46, 0.26))));
                    half body = 0.1 + 0.05 * Tex(q * 3.0, 0);
                    result = half4(pale * (lit * 1.5 + body), smoothstep(1.0, 0.98, r) * max(lit, 0.05));
                }
                // Halo doble, como el que rodea a la luna tras un velo muy alto.
                half ringA = exp(-pow((r - 1.9) * 7.0, 2.0)) * 0.1;
                half ringB = exp(-pow((r - 3.0) * 9.0, 2.0)) * 0.05;
                half bloom = exp(-max(r - 1.0, 0.0) * 3.2) * step(1.0, r) * 0.1;
                result.rgb += glow * (ringA + ringB + bloom);
                return result;
            }

            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = _Time.y;
                half3 cTop = lerp(_Top.rgb, _TopW.rgb, _Warm);
                half3 cMid = lerp(_Mid.rgb, _MidW.rgb, _Warm);
                half3 cHor = lerp(_Horizon.rgb, _HorizonW.rgb, _Warm);
                half3 cBot = lerp(_Bottom.rgb, _BottomW.rgb, _Warm);
                half3 c = d.y > 0 ? lerp(cHor, cMid, saturate(d.y * 3.2)) : lerp(cHor, cBot, saturate(-d.y * 5.0));
                c = lerp(c, cTop, smoothstep(0.2, 0.8, d.y));

                // Nebulosa.
                float2 nuv = d.xz / (abs(d.y) + 0.5);
                half n1 = Tex(nuv * 0.2 + t * 0.0012, 0);
                half n2 = Tex(nuv * 0.47 + n1 * 0.3 - t * 0.0009, 0);
                half neb = smoothstep(0.42, 0.74, n1 * 0.62 + n2 * 0.5) * saturate(d.y * 3.0 + 0.2);
                half3 nebCol = lerp(half3(0.42, 0.2, 0.62), half3(0.1, 0.42, 0.62), n2);
                c += lerp(nebCol, half3(1.0, 0.55, 0.5), _Warm) * neb * 0.2;

                c += Stars(d, t) * _Stars * (1.0 - _Warm * 0.75);
                c += Auroras(d, t) * _Aurora;

                // Nubes altas que recogen la luz del horizonte.
                float2 cuv = d.xz / (abs(d.y) + 0.16) * 0.08 + t * 0.0006;
                half clouds = smoothstep(0.48, 0.8, Tex(cuv, 0)) * saturate(1.0 - abs(d.y) * 1.8);
                c = lerp(c, cHor * 1.3 + lerp(half3(0.05, 0.02, 0.12), half3(0.2, 0.1, 0.08), _Warm), clouds * 0.5);

                half3 glow = lerp(half3(0.55, 0.5, 1.0), half3(1.0, 0.7, 0.55), _Warm);
                half4 planet = Planet(d, glow);
                c = lerp(c, planet.rgb, planet.a) + (planet.a <= 0.001 ? planet.rgb : 0);

                float3 md = normalize(_MoonDir.xyz);
                float m = dot(d, md);
                c += _MoonColor.rgb * (smoothstep(0.9985, 0.999, m) * 2.5 + pow(saturate(m), 120.0) * 0.5 + pow(saturate(m), 8.0) * 0.1);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
