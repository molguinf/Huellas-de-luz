#ifndef RESCOLDO_ATMOSFERA_INCLUDED
#define RESCOLDO_ATMOSFERA_INCLUDED

// Atmósfera de El Rescoldo. La publica AtmosferaRescoldo; no depende de nada de la Bahía.
// Dos fuentes de luz: la franja pálida del borde norte, desde arriba, y el resplandor de la Herida, desde abajo.
//
// E1 (2026-11-23): la niebla se separa en capas para dar profundidad de pintura sin tapar el paisaje:
//  - aire cercano frío y transparente; aire lejano más pálido (cada plano de distancia es más claro que el anterior);
//  - un mar bajo de ceniza que se acumula en la distancia a ras de suelo, del que salen las paredes;
//  - dispersión de la franja: el aire brilla un poco al mirar hacia la salida;
//  - el calor de la Herida solo tiñe la bruma baja cerca del centro.
float4 _RC_Alto;       // xyz: dirección hacia la franja pálida del norte; w: fuerza
float4 _RC_AltoColor;
float4 _RC_Cenit;      // luz ambiente desde arriba
float4 _RC_Suelo;      // luz ambiente desde abajo
float4 _RC_Brasa;      // rgb: color del resplandor de la Herida; w: fuerza
float4 _RC_Herida;     // x: radio exterior de la Herida, y: altura de su boca, z: alcance de su luz (m), w: tiempo
float4 _RC_Aire;       // x: densidad, y: caída con la altura (1/m), z: altura de referencia, w: calidez de la niebla baja
float4 _RC_AireColor;  // color del aire cercano
float4 _RC_AireAlto;   // color del aire hacia la franja pálida
float4 _RC_AireLejos;  // rgb: color del aire lejano; w: distancia (m) a la que ya es del todo lejano
float4 _RC_Bruma;      // x: densidad del mar bajo de ceniza; y: su altura característica (m); z: dispersión de la franja
float4 _RC_BrumaColor; // color del mar bajo de ceniza

// Rediseño 2026-11-25: los faroles cálidos más cercanos a la cámara (los publica FarolesRescoldo). xyz: posición; w: fuerza.
float4 _RC_Faroles[16];
float4 _RC_FarolColor;  // rgb: color; w: alcance (m)

half3 RC_LuzFaroles(float3 w, half3 n)
{
    half3 suma = 0;
    [loop] for (int k = 0; k < 16; k++)
    {
        float4 f = _RC_Faroles[k];
        if (f.w <= 0.0) continue;
        float3 v = f.xyz - w;
        float d = length(v);
        float r = d / max(_RC_FarolColor.w, 0.1);
        half caida = saturate(1.0 - r * r);
        caida *= caida;
        half cara = saturate(dot(n, v / max(d, 0.001)) * 0.7 + 0.3);
        suma += f.w * caida * cara;
    }
    return _RC_FarolColor.rgb * suma;
}

// Luz de la Herida: llega desde el punto más cercano de la grieta, casi siempre desde abajo y de lado.
half3 RC_LuzHerida(float3 w, half3 n)
{
    float2 h = w.xz;
    float r = length(h);
    float2 dir = h / max(r, 0.001);
    float3 p = r > _RC_Herida.x ? float3(dir.x * _RC_Herida.x, _RC_Herida.y, dir.y * _RC_Herida.x) : float3(h.x, _RC_Herida.y - 12.0, h.y);
    float3 v = p - w;
    float d = length(v);
    half caida = 1.0 / (1.0 + (d / _RC_Herida.z) * (d / _RC_Herida.z));
    half cara = saturate(dot(n, v / max(d, 0.001)) * 0.8 + 0.2);
    half pulso = 0.9 + 0.1 * sin(_RC_Herida.w * 0.7 + r * 0.05);
    return _RC_Brasa.rgb * _RC_Brasa.w * caida * cara * pulso;
}

// Color del aire en una dirección y a una distancia: frío cerca, pálido lejos, luminoso hacia la salida.
half3 RC_ColorAire(float3 vista, float3 w, float d)
{
    half lejos = saturate(d / max(_RC_AireLejos.w, 1.0));
    lejos = lejos * (2.0 - lejos);
    half3 c = lerp(_RC_AireColor.rgb, _RC_AireLejos.rgb, lejos);
    half norte = saturate(vista.z * 0.5 + 0.5);
    half alto = saturate(vista.y * 1.4 + 0.15);
    c = lerp(c, _RC_AireAlto.rgb, norte * norte * alto * lejos);
    // Dispersión hacia la franja: el aire mismo se ilumina al mirar a la salida.
    half haciaLuz = saturate(dot(vista, normalize(_RC_Alto.xyz)));
    c += _RC_AltoColor.rgb * (pow(haciaLuz, 8.0) * 0.7 + pow(haciaLuz, 2.0) * 0.12) * _RC_Bruma.z;
    // El calor de la Herida solo vive en la bruma baja, cerca del centro.
    half calido = exp(-length(w.xz) / 150.0) * exp(-max(w.y, 0.0) / 45.0) * _RC_Aire.w;
    return c + _RC_Brasa.rgb * calido * 0.3;
}

// Perspectiva aérea de ceniza en dos capas: el aire general, que se aclara al subir, y el mar bajo de ceniza.
half3 RC_Aerea(half3 color, float3 w)
{
    float3 v = w - _WorldSpaceCameraPos;
    float d = length(v);
    float3 vista = v / max(d, 0.001);
    float altura = max(w.y - _RC_Aire.z, 0.0);
    float cuanto = 1.0 - exp(-d * _RC_Aire.x * exp(-altura * _RC_Aire.y));
    half3 c = lerp(color, RC_ColorAire(vista, w, d), saturate(cuanto));

    // Mar bajo: niebla de altura exponencial integrada a lo largo del rayo (no se ve cerca, llena la distancia).
    float k = 1.0 / max(_RC_Bruma.y, 0.1);
    float h0 = max(_WorldSpaceCameraPos.y - _RC_Aire.z, 0.0);
    float dy = v.y * k;
    float integral = abs(dy) > 1e-3 ? (1.0 - exp(-dy)) / dy : 1.0;
    float capa = 1.0 - exp(-_RC_Bruma.x * d * exp(-h0 * k) * max(integral, 0.0));
    half3 bruma = _RC_BrumaColor.rgb + _RC_AltoColor.rgb * pow(saturate(dot(vista, normalize(_RC_Alto.xyz))), 4.0) * 0.25 * _RC_Bruma.z;
    half calido = exp(-length(w.xz) / 150.0) * _RC_Aire.w;
    bruma += _RC_Brasa.rgb * calido * 0.18;
    return lerp(c, bruma, saturate(capa) * 0.9);
}

#endif
