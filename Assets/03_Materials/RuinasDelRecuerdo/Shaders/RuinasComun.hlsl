#ifndef RUINAS_COMUN_INCLUDED
#define RUINAS_COMUN_INCLUDED

// Las Ruinas del Recuerdo (Mundo 3): atmósfera y piedra comunes. Los valores los publica AtmosferaRuinas.
// Convención de las mallas (RuinasMalla.cs):
//   color.rgb  albedo;           color.a  oclusión horneada (1 = al aire libre)
//   uv1.x      emisión;          uv1.y    0 = emite su propio color, 1 = emite cian de eco
//   uv1.z      balanceo (vegetación, enredaderas, telas);  uv1.w  libre
//   uv0        coordenadas de la pieza (agua: x = ancho 0..1, y = recorrido 0..1)

float4 _RR_NieblaCerca;
float4 _RR_NieblaLejos;   // rgb, w: distancia lejana (m)
float4 _RR_Niebla;        // x: densidad, y: opacidad máxima
float4 _RR_Dispersion;    // rgb, w: fuerza
float4 _RR_Abismo;        // x: techo (m), y: espesor (m)
float4 _RR_AbismoColor;
float4 _RR_Eco;
float4 _RR_LuzBlanca;
float4 _RR_Viento;        // xyz: dirección, w: fuerza

float RR_Hash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float RR_Hash3(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float RR_Ruido3(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(RR_Hash3(i), RR_Hash3(i + float3(1, 0, 0)), f.x), lerp(RR_Hash3(i + float3(0, 1, 0)), RR_Hash3(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(RR_Hash3(i + float3(0, 0, 1)), RR_Hash3(i + float3(1, 0, 1)), f.x), lerp(RR_Hash3(i + float3(0, 1, 1)), RR_Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// Color del aire en una dirección: frío y azul cerca, pálido lejos, blanco hacia la luz.
half3 RR_ColorAire(float3 vista, float d)
{
    half lejos = saturate(d / max(_RR_NieblaLejos.w, 1.0));
    lejos = lejos * (2.0 - lejos);
    half3 c = lerp(_RR_NieblaCerca.rgb, _RR_NieblaLejos.rgb, lejos);
    half3 sol = normalize(_MainLightPosition.xyz + float3(0, 1e-4, 0));
    half haciaLuz = saturate(dot(vista, sol));
    c += _RR_Dispersion.rgb * (pow(haciaLuz, 10.0) * 0.8 + pow(haciaLuz, 3.0) * 0.18) * _RR_Dispersion.w * lejos;
    return c;
}

// Niebla por distancia más el mar de niebla del abismo (se espesa al bajar). Nunca tapa del todo.
half3 RR_Niebla(half3 color, float3 w)
{
    float3 v = w - _WorldSpaceCameraPos;
    float d = length(v);
    float3 vista = v / max(d, 1e-3);
    half f = 1.0 - exp(-d * _RR_Niebla.x);
    f = min(f, _RR_Niebla.y);
    half3 aire = RR_ColorAire(vista, d);
    color = lerp(color, aire, f);
    // Mar de niebla: todo lo que baja hacia el abismo se funde con él.
    half abajo = saturate((_RR_Abismo.x - w.y) / max(_RR_Abismo.y, 1.0));
    abajo = abajo * (2.0 - abajo) * saturate(d / 40.0 + 0.25);
    color = lerp(color, _RR_AbismoColor.rgb + aire * 0.15, abajo * 0.97);
    return color;
}

// Sillería tallada procedural: hiladas en los muros, losas en los suelos. Devuelve:
//   x: junta (1 en la junta), y: variación por bloque (0..1), z: borde gastado del bloque (0..1)
float3 RR_Sillar(float3 w, half3 n, float largo, float alto)
{
    half3 an = abs(n);
    float3 r;
    if (an.y > 0.7)
    {
        // Losas del suelo: filas desplazadas, tamaño algo irregular.
        float2 p = w.xz / float2(largo * 1.1, largo * 0.85);
        float fila = floor(p.y);
        p.x += fila * 0.5 + RR_Hash(float2(fila, 3.1)) * 0.3;
        float2 id = floor(p);
        float2 f = frac(p);
        float2 e = min(f, 1.0 - f) * float2(largo * 1.1, largo * 0.85);
        float borde = min(e.x, e.y);
        r = float3(1.0 - smoothstep(0.015, 0.05, borde), RR_Hash(id), 1.0 - smoothstep(0.04, 0.22, borde));
    }
    else
    {
        float u = an.x > an.z ? w.z : w.x;
        float hilada = floor(w.y / alto);
        float desplaza = hilada * 0.5 + RR_Hash(float2(hilada, 7.7)) * 0.4;
        float largoFila = largo * (0.8 + 0.5 * RR_Hash(float2(hilada, 1.3)));
        float pu = u / largoFila + desplaza;
        float2 id = float2(floor(pu), hilada);
        float fu = frac(pu), fv = frac(w.y / alto);
        float eu = min(fu, 1.0 - fu) * largoFila;
        float ev = min(fv, 1.0 - fv) * alto;
        float borde = min(eu, ev);
        r = float3(1.0 - smoothstep(0.012, 0.045, borde), RR_Hash(id + 0.37), 1.0 - smoothstep(0.03, 0.16, borde));
    }
    return r;
}

// Iridiscencia de nácar: la materia de este mundo guarda luz.
half3 RR_Nacar(half t)
{
    return 0.5 + 0.5 * cos(6.28318 * (t + half3(0.0, 0.33, 0.67)));
}

// Viento para vegetación y enredaderas: desplaza según el peso de balanceo (uv1.z).
float3 RR_Viento(float3 w, half peso)
{
    float t = _Time.y;
    float fase = dot(w.xz, float2(0.11, 0.07));
    float3 dir = _RR_Viento.xyz;
    float onda = sin(t * 1.3 + fase) * 0.6 + sin(t * 2.7 + fase * 2.3) * 0.25;
    float3 d = dir * onda * 0.12 * _RR_Viento.w * peso;
    d.y -= abs(onda) * 0.02 * peso;
    return w + d;
}

#endif
