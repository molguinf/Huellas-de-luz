// Roca, ceniza y hierro de El Rescoldo. La sombra viene horneada en el alfa del color de vértice; la emisión, en la
// segunda capa UV (grietas de la Herida, costras, el escalón roto). Sin mapas de sombras: la vista es enorme.
//
// E1 (2026-11-23), sin tocar mallas ni colisiones:
//  - las paredes dejan de verse en bandas: se aplana la variación horizontal horneada y el detalle pasa a ser vertical
//    (columnas y regueros de basalto), con proyección por eje para que no haya costura;
//  - variación de color a gran escala (carbón violáceo, pizarra azulada, sombra tostada) para romper la uniformidad;
//  - ceniza acumulada en repisas y salientes de roca;
//  - la caldera se aclara al subir hacia el borde y se oscurece en el fondo;
//  - las costras dejan de ser fichas naranjas: una costra oscura con venas finas que laten.
Shader "Huellas/Caldera"
{
    Properties
    {
        _Noise ("Ruido", 2D) = "gray" {}
        _Detalle ("Fuerza del detalle", Range(0,1)) = 0.7
        _Escala ("Escala del detalle", Float) = 0.12
        _Contorno ("Luz de contorno", Range(0,3)) = 0.35
        _Emision ("Emisión", Range(0,8)) = 3
        _Brillo ("Brillo especular (obsidiana, hierro)", Range(0,1)) = 0
        _Aplanar ("Aplanar las bandas horneadas de la pared", Range(0,1)) = 0
        _LumPared ("Luminancia media de la pared", Range(0,0.3)) = 0.05
        _Columnas ("Fuerza de las columnas de basalto", Range(0,1)) = 0
        _Variacion ("Variación de color a gran escala", Range(0,1)) = 0
        _Acumulacion ("Ceniza acumulada en repisas", Range(0,1)) = 0
        _CenizaColor ("Color de la ceniza acumulada", Color) = (0.36,0.34,0.35,1)
        _Altura ("Más luz hacia el borde", Range(0,1)) = 0
        _Grietas ("Emisión en venas finas", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "RescoldoAtmosfera.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Noise_ST;
                half _Detalle, _Escala, _Contorno, _Emision, _Brillo;
                half _Aplanar, _LumPared, _Columnas, _Variacion, _Acumulacion, _Altura, _Grietas;
                half4 _CenizaColor;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv1 : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; half e : TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.e = v.uv1.x;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                float3 vista = normalize(i.w - _WorldSpaceCameraPos);
                n = dot(n, vista) > 0.0 ? -n : n;
                float d = distance(i.w, _WorldSpaceCameraPos);
                float s = _Escala;
                half cerca = saturate(1.3 - d / 900.0);
                half cercaFino = saturate(1.2 - d / 260.0);
                half pendiente = 1.0 - saturate(n.y * n.y * 1.5);   // 1 en paredes, 0 en suelos

                // Detalle original (suelo) y columnas verticales de basalto (pared), proyectadas por eje.
                half suelo = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * s * 0.55).g;
                half pared = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2((i.w.x + i.w.z) * s * 0.3, i.w.y * s * 1.8)).r;
                float2 escCol = float2(s * 0.28, s * 0.018);
                half colX = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.w.z, i.w.y) * escCol).r;
                half colZ = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.w.x, i.w.y) * escCol).r;
                half pesoX = abs(n.x) / (abs(n.x) + abs(n.z) + 1e-3);
                half columnas = lerp(colZ, colX, pesoX);
                half regueros = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.w.x + i.w.z, i.w.y * 0.25) * s * 0.35).b;
                half vertical = lerp(columnas, columnas * 0.6 + regueros * 0.4, 0.5);
                half detallePared = lerp(pared, vertical, _Columnas);
                half detalle = lerp(detallePared, suelo, saturate(n.y * n.y));
                detalle = (detalle - 0.5) * _Detalle * lerp(cercaFino, cerca, saturate(n.y * n.y));

                // Color base: se aplanan las bandas horneadas de la pared conservando el tono.
                half lum = max(dot(i.c.rgb, half3(0.3, 0.59, 0.11)), 1e-4);
                half lumPlana = lerp(lum, _LumPared, _Aplanar * pendiente * 0.75);
                half3 albedo = i.c.rgb * (lumPlana / lum);

                // Variación de color a gran escala: pizarra azulada, carbón violáceo y sombra tostada.
                half macro = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * 0.0021 + float2(0.0, i.w.y * 0.0013)).b;
                half macro2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.zx * 0.0047 + 0.37).g;
                half3 tinte = lerp(half3(0.86, 0.92, 1.12), half3(1.12, 0.98, 0.88), smoothstep(0.3, 0.7, macro));
                tinte *= lerp(0.82, 1.18, smoothstep(0.25, 0.75, macro2));
                albedo *= lerp(half3(1, 1, 1), tinte, _Variacion);
                albedo *= 1.0 + detalle * 1.5;

                // Ceniza acumulada sobre la roca, en repisas y salientes (no en el suelo, que ya es ceniza).
                half roca = saturate((0.16 - lum) * 9.0);
                half repisa = smoothstep(0.35, 0.8, n.y + (suelo - 0.5) * 0.5) * pendiente * 2.0;
                half acum = saturate(repisa) * roca * _Acumulacion * cerca;
                albedo = lerp(albedo, _CenizaColor.rgb * (0.85 + 0.3 * suelo), acum);

                // Costras: corteza oscura con venas finas (solo donde hay emisión).
                half veta = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * 0.21).r * 0.6 + SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.w.xz * 0.53).g * 0.4;
                half venas = 1.0 - smoothstep(0.015, 0.075, abs(veta - 0.5));
                half caliente = saturate(i.e * 2.0) * _Grietas;
                albedo = lerp(albedo, albedo * 0.55 + half3(0.03, 0.022, 0.022), caliente);

                half visible = i.c.a;
                half3 alto = normalize(_RC_Alto.xyz);
                half luzAlta = saturate(dot(n, alto) * 0.9 + 0.1) * visible * _RC_Alto.w;
                half3 ambiente = lerp(_RC_Suelo.rgb, _RC_Cenit.rgb, n.y * 0.5 + 0.5) * lerp(0.4, 1.0, visible);
                // El cuenco: más oscuro en el fondo, más claro al subir hacia la luz del borde.
                half subir = saturate((i.w.y + 10.0) / 300.0);
                ambiente *= lerp(1.0, lerp(0.88, 1.35, subir), _Altura);
                half3 color = albedo * (ambiente + _RC_AltoColor.rgb * luzAlta + RC_LuzHerida(i.w, n) + RC_LuzFaroles(i.w, n));
                // Contorno a contraluz contra la franja pálida: separa la pared negra del cielo.
                half borde = pow(1.0 - saturate(dot(n, -vista)), 5.0);
                half contra = pow(saturate(dot(vista, alto) * 0.5 + 0.5), 3.0);
                color += _RC_AltoColor.rgb * borde * contra * _Contorno * lerp(0.3, 1.0, visible);
                // Brillo de la obsidiana y del hierro: refleja la Herida y la franja.
                half3 refl = reflect(vista, n);
                color += _Brillo * (_RC_AltoColor.rgb * pow(saturate(dot(refl, alto)), 24.0) + _RC_Brasa.rgb * 0.25 * pow(saturate(-refl.y), 6.0));

                half pulso = 0.85 + 0.15 * sin(_RC_Herida.w * 1.7 + i.w.x * 0.31 + i.w.z * 0.17);
                half lento = 0.75 + 0.25 * sin(_RC_Herida.w * 0.9 + veta * 12.0);
                // Lo muy caliente (la cicatriz del Ojo) conserva un brillo de fondo bajo las venas: es la costra brillante del diseño.
                half emision = lerp(1.0, venas * 1.5 * lento + 0.06 + 0.45 * saturate((i.e - 0.5) * 2.5), caliente);
                color += i.c.rgb * i.e * _Emision * pulso * emision;
                return half4(RC_Aerea(color, i.w), 1.0);
            }
            ENDHLSL
        }
    }
}
