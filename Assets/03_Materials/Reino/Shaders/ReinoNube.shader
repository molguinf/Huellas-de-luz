// Nubes de El Reino de los Perritos, sin volumetría real (barata para la UHD 620):
//  · _Modo 0, el mar de nubes: láminas horizontales con ruido que se mueve despacio. Tapa el vacío bajo las islas,
//    se funde contra la roca (profundidad de escena) y se dora hacia el amanecer.
//  · _Modo 1, los cúmulos: racimos de esferas blandas cuyo borde se deshace con ruido (contorno de algodón). Arriba
//    las dora el sol bajo; abajo, sombra lavanda y rosa. A contraluz, un ribete de plata.
// color.rgb tinte por nube; color.a densidad. ZWrite Off: se dibujan sobre todo lo opaco.
Shader "Huellas/Reino/Nube"
{
    Properties
    {
        [Enum(Mar,0,Cumulo,1)] _Modo ("Modo", Float) = 1
        _Luz ("Lado del sol", Color) = (1.0,0.88,0.72,1)
        _Sombra ("Lado en sombra", Color) = (0.74,0.70,0.86,1)
        _Rosa ("Rosa del amanecer", Color) = (0.98,0.80,0.80,1)
        _Densidad ("Densidad", Range(0,2)) = 1
        _Escala ("Escala del ruido", Float) = 0.012
        _Velocidad ("Deriva", Float) = 1
        _Suave ("Fundido contra la geometría (m)", Float) = 18
        _Cerca ("Desvanecer cerca de la cámara (m)", Float) = 20
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardNube"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ReinoComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Luz, _Sombra, _Rosa;
                half _Modo, _Densidad, _Escala, _Velocidad, _Suave, _Cerca;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 sp : TEXCOORD2; half4 c : COLOR; float3 o : TEXCOORD3; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.o = TransformObjectToWorld(float3(0, 0, 0));
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.sp = ComputeScreenPos(o.cs);
                o.c = v.c;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float t = _Time.y * _Velocidad;
                float3 v = i.w - _WorldSpaceCameraPos;
                float d = length(v);
                float3 vista = -v / max(d, 1e-3);
                half3 sol = normalize(_MainLightPosition.xyz);
                half haciaSol = saturate(dot(-vista, sol));
                float2 suv = i.sp.xy / i.sp.w;
                float escena = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float propia = LinearEyeDepth(i.cs.z, _ZBufferParams);
                half suave = saturate((escena - propia) / max(_Suave, 0.01));
                half cerca = smoothstep(_Cerca * 0.3, _Cerca, d);
                half alfa;
                half3 color;
                if (_Modo < 0.5)
                {
                    // Mar de nubes: dos escalas de ruido que derivan; los claros dejan ver capas más hondas.
                    float2 p = i.w.xz * _Escala + float2(t * 0.004, t * 0.0025);
                    half r = RE_Fbm2(p) * 0.7 + RE_Fbm2(p * 2.3 + 5.1 - t * 0.003) * 0.3;
                    half cuerpo = smoothstep(0.28, 0.62, r);
                    alfa = cuerpo * _Densidad * i.c.a;
                    // La cima de cada bulto se dora; los valles, lavanda. Hacia el sol, todo se enciende.
                    half cima = smoothstep(0.45, 0.85, r);
                    // Relieve: el lado de cada bulto que mira al sol se ilumina y el contrario queda en sombra lavanda
                    // (diferencia del ruido desplazado hacia el sol), para que el mar no se vea plano.
                    float2 haciaLuz = normalize(_MainLightPosition.xz + 1e-4) * 0.06;
                    half r2 = RE_Fbm2(p + haciaLuz) * 0.7 + RE_Fbm2((p + haciaLuz) * 2.3 + 5.1 - t * 0.003) * 0.3;
                    half relieve = saturate(0.5 + (r2 - r) * 6.0);
                    color = lerp(_Sombra.rgb * 0.88, _Luz.rgb, saturate(cima * 0.65 + relieve * 0.55));
                    color = lerp(color, _Rosa.rgb, (1.0 - haciaSol) * 0.35 * (1.0 - cima));
                    color += _RE_Dispersion.rgb * pow(haciaSol, 6.0) * 0.55 * _RE_Dispersion.w;
                    // Muy lejos se funde con el horizonte del cielo.
                    half lejos = smoothstep(900.0, 2600.0, d);
                    color = lerp(color, _RE_NieblaLejos.rgb, lejos * 0.7);
                    alfa = lerp(alfa, 1.0, lejos * 0.85) * i.c.a;
                }
                else
                {
                    // Cúmulo: el borde (rasante a la vista) se deshace con ruido; el centro es denso.
                    float3 n = normalize(i.n);
                    half nv = saturate(dot(n, vista));
                    half ruido = RE_Ruido3(i.w * _Escala * 8.0 + float3(t * 0.02, 0, t * 0.013)) * 0.6
                               + RE_Ruido3(i.w * _Escala * 22.0 - float3(0, t * 0.03, 0)) * 0.4;
                    half borde = smoothstep(0.08, 0.55, nv + (ruido - 0.5) * 0.55);
                    alfa = borde * _Densidad * i.c.a;
                    half arriba = saturate(n.y * 0.5 + 0.5);
                    half ladoSol = saturate(dot(n, sol) * 0.5 + 0.5);
                    half luz = saturate(ladoSol * 0.65 + arriba * 0.45);
                    color = lerp(_Sombra.rgb, _Luz.rgb, luz) * i.c.rgb;
                    color = lerp(color, _Rosa.rgb * i.c.rgb, (1.0 - ladoSol) * (1.0 - arriba) * 0.4);
                    // Ribete de plata a contraluz.
                    color += _Luz.rgb * pow(1.0 - nv, 2.0) * pow(haciaSol, 3.0) * 1.1;
                    color += _RE_Dispersion.rgb * pow(haciaSol, 8.0) * 0.4;
                    half lejos = smoothstep(700.0, 2400.0, d);
                    color = lerp(color, _RE_NieblaLejos.rgb, lejos * 0.55);
                }
                half k = suave * cerca;
                alfa = saturate(alfa) * k;
                return half4(color * alfa, alfa);
            }
            ENDHLSL
        }
    }
}
