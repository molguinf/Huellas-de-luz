#ifndef JARDINES_COMUN_INCLUDED
#define JARDINES_COMUN_INCLUDED

// Los Jardines de las Almas (Mundo 4): atmósfera, luz y vida comunes. Los valores globales los publica AtmosferaJardines.
// Convención de las mallas (JardinesMalla.cs):
//   color.rgb  albedo;           color.a  luz que llega bajo las copas × oclusión (1 = a pleno sol)
//   uv0        coordenadas de la pieza (corteza: u alrededor, v altura; agua: x ancho, y recorrido)
//   uv1.x      emisión propia;   uv1.y balanceo con el viento;   uv1.z  1 = pertenece al jardín del Corazón;  uv1.w altura 0..1
//   uv2.xyz    pivote de la planta (espacio del objeto); uv2.w retraso de crecimiento 0..1 (solo grupos que crecen)

float4 _JA_NieblaCerca;   // rgb
float4 _JA_NieblaLejos;   // rgb, w: distancia a la que el aire es del todo lejano (m)
float4 _JA_Niebla;        // x: densidad (1/m), y: opacidad máxima, z: caída con la altura (1/m), w: cota de la niebla baja
float4 _JA_Dispersion;    // rgb: color hacia el sol, w: fuerza
float4 _JA_Viento;        // xyz: dirección, w: fuerza
float4 _JA_Jugador;       // xyz: pies de la protagonista, w: radio de reacción (m)
float4 _JA_Corazon;       // x, y: centro del Corazón (x, z), z: radio vivo (m), w: anchura del frente de vida (m)
float4 _JA_Apagado;       // rgb: tinte del jardín dormido, w: saturación que conserva (0..1)
float4 _JA_Cielo;         // rgb: cenit (reflejos del agua)
float4 _JA_Horizonte;     // rgb: horizonte
float4 _JA_Ambiente;      // x: moteado de la luz (0..1), y: brillo de las flores, z: tiempo propio, w: libre

float JA_Hash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float JA_Hash3(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float JA_Ruido3(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(JA_Hash3(i), JA_Hash3(i + float3(1, 0, 0)), f.x), lerp(JA_Hash3(i + float3(0, 1, 0)), JA_Hash3(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(JA_Hash3(i + float3(0, 0, 1)), JA_Hash3(i + float3(1, 0, 1)), f.x), lerp(JA_Hash3(i + float3(0, 1, 1)), JA_Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

float JA_Ruido2(float2 p) { return JA_Ruido3(float3(p, 0.37)); }

float JA_Fbm2(float2 p)
{
    float a = JA_Ruido2(p) * 0.55;
    a += JA_Ruido2(p * 2.07 + 3.1) * 0.28;
    a += JA_Ruido2(p * 4.13 + 7.7) * 0.17;
    return a;
}

half3 JA_Desaturar(half3 c, half s)
{
    half l = dot(c, half3(0.3, 0.59, 0.11));
    return lerp(half3(l, l, l), c, s);
}

// Vida del jardín del Corazón: 1 donde ya llegó el frente que sale del Árbol.
half JA_Vida(float3 w, half marca)
{
    if (marca < 0.5) return 1.0;
    float d = distance(w.xz, _JA_Corazon.xy);
    half borde = JA_Ruido2(w.xz * 0.15) * 0.5 * _JA_Corazon.w;
    return saturate((_JA_Corazon.z - d + borde) / max(_JA_Corazon.w, 0.01));
}

// El jardín dormido: verdes apagados y grises de musgo seco, sin negro.
half3 JA_Dormido(half3 c, half vida)
{
    half3 apagado = JA_Desaturar(c, _JA_Apagado.w) * 0.78 + _JA_Apagado.rgb * 0.14;
    return lerp(apagado, c, vida);
}

// Color del aire: verde húmedo cerca, perla lejos, dorado hacia el sol.
half3 JA_ColorAire(float3 vista, float d)
{
    half lejos = saturate(d / max(_JA_NieblaLejos.w, 1.0));
    lejos = lejos * (2.0 - lejos);
    half3 c = lerp(_JA_NieblaCerca.rgb, _JA_NieblaLejos.rgb, lejos);
    half3 sol = normalize(_MainLightPosition.xyz + float3(0, 1e-4, 0));
    half haciaSol = saturate(dot(vista, sol));
    c += _JA_Dispersion.rgb * (pow(haciaSol, 8.0) * 0.9 + pow(haciaSol, 2.5) * 0.25) * _JA_Dispersion.w * (0.35 + 0.65 * lejos);
    return c;
}

// Niebla por distancia, más espesa en lo hondo (bosque y fondo del cañón). Nunca tapa del todo.
half3 JA_Niebla(half3 color, float3 w)
{
    float3 v = w - _WorldSpaceCameraPos;
    float d = length(v);
    float3 vista = v / max(d, 1e-3);
    half baja = exp(-max(0.0, w.y - _JA_Niebla.w) * _JA_Niebla.z);
    half f = 1.0 - exp(-d * _JA_Niebla.x * (0.45 + 0.8 * baja));
    f = min(f, _JA_Niebla.y);
    return lerp(color, JA_ColorAire(vista, d), f);
}

// Viento: oscilación lenta con ráfagas que recorren el bosque.
float3 JA_Viento(float3 w, half peso, half fase)
{
    float t = _Time.y;
    float2 p = w.xz * 0.045;
    half rafaga = JA_Ruido2(p - _JA_Viento.xz * t * 0.08) * 1.4;
    float onda = sin(t * 1.15 + fase + dot(w.xz, float2(0.09, 0.06))) * 0.55 + sin(t * 2.6 + fase * 1.7 + w.x * 0.2) * 0.22;
    float3 d = _JA_Viento.xyz * (onda * (0.5 + rafaga) + rafaga * 0.6) * 0.11 * _JA_Viento.w * peso;
    d.y -= abs(onda) * 0.02 * peso;
    return w + d;
}

// Las plantas bajas se apartan a su paso.
float3 JA_Apartar(float3 w, half peso)
{
    float3 d = w - _JA_Jugador.xyz;
    d.y = 0;
    float r = length(d);
    half k = saturate(1.0 - r / max(_JA_Jugador.w, 0.01));
    k = k * k * peso;
    w.xz += (d.xz / max(r, 0.05)) * k * 0.45;
    w.y -= k * 0.18;
    return w;
}

// Cercanía de la protagonista (0..1): las flores se encienden un poco cuando pasa.
half JA_Cerca(float3 w)
{
    float r = distance(w.xz, _JA_Jugador.xz);
    return saturate(1.0 - r / max(_JA_Jugador.w * 1.6, 0.01)) * step(abs(w.y - _JA_Jugador.y), 3.0);
}

// Luz directa del sol con la luz moteada que se cuela entre las hojas (color.a = cuánto sol llega).
half JA_Moteado(float3 w, half claro)
{
    half mancha = JA_Fbm2(w.xz * 0.32 + _JA_Viento.xz * _Time.y * 0.12);
    half parcial = 4.0 * claro * (1.0 - claro);
    half k = claro * lerp(1.0, smoothstep(0.32, 0.62, mancha) * 1.6, parcial * _JA_Ambiente.x);
    return saturate(k);
}

// Luces puntuales (Forward+ o Forward): solo difusa, suave.
half3 JA_LucesAdicionales(float3 w, half3 n, float4 cs, half3 albedo)
{
    half3 c = 0;
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = w;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light l = GetAdditionalLight(lightIndex, w);
        c += albedo * l.color * (l.distanceAttenuation * saturate(dot(n, l.direction) * 0.6 + 0.4));
    LIGHT_LOOP_END
#endif
    return c;
}

// Iluminación común: sol con sombras y moteado, cielo (armónicos) y luces puntuales.
half3 JA_Iluminar(half3 albedo, half3 n, float3 w, float4 cs, half sol, half ambienteAo, half envolver)
{
    float4 sombraCoord = TransformWorldToShadowCoord(w);
    Light luz = GetMainLight(sombraCoord);
    half ndl = saturate((dot(n, luz.direction) + envolver) / (1.0 + envolver));
    half3 directa = albedo * luz.color * ndl * luz.shadowAttenuation * sol;
    half3 cielo = albedo * SampleSH(n) * ambienteAo;
    return directa + cielo + JA_LucesAdicionales(w, n, cs, albedo);
}

#endif
