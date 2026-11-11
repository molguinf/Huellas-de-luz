#ifndef HUELLAS_ATMOSFERA_INCLUDED
#define HUELLAS_ATMOSFERA_INCLUDED

// Atmósfera común de la bahía. Todo material la aplica: es lo que crea las capas de profundidad del paisaje.
// Los valores los publica MareaDeNubes, para que la marea cambie a la vez el mar, la niebla y la luz.
float4 _OR_Sol;      // xyz: dirección hacia el sol
float4 _OR_Marea;    // x: nivel de las nubes, y: tiempo, z: frente de la marea (0-1), w: hora de la noche (0-2)
float4 _OR_Aire;     // x: densidad, y: caída con la altura, z: fuerza del resplandor, w: bruma baja (m)
float4 _OR_Lejos;    // rgb: color del aire
float4 _OR_Brillo;   // rgb: color del aire hacia el sol
float4 _OR_Luz;      // rgb: color del sol
float4 _OR_Cenit;    // rgb: luz ambiental desde arriba
float4 _OR_Suelo;    // rgb: luz ambiental desde abajo
float4 _OR_Foco;     // xyz: posición de la luz que lleva la protagonista, w: radio
float4 _OR_FocoColor;

// Luz pequeña y cálida que camina con la protagonista: en las Galerías es la única que hay.
half3 OR_Foco(float3 w, half3 n)
{
    float3 v = _OR_Foco.xyz - w;
    float d2 = dot(v, v);
    half atenua = saturate(1.0 - d2 / max(_OR_Foco.w * _OR_Foco.w, 0.01));
    atenua *= atenua;
    half cara = saturate(dot(n, v * rsqrt(max(d2, 0.001))) * 0.8 + 0.2);
    return _OR_FocoColor.rgb * atenua * cara;
}

half3 OR_ColorAire(float3 vista)
{
    half haciaSol = saturate(dot(normalize(float3(vista.x, 0.0, vista.z)), normalize(float3(_OR_Sol.x, 0.0, _OR_Sol.z))));
    return lerp(_OR_Lejos.rgb, _OR_Brillo.rgb, pow(haciaSol, 14.0) * _OR_Aire.z);
}

// Perspectiva aérea: lo lejano se aclara hacia el color del aire y el aire pesa más abajo.
half3 OR_Aerea(half3 color, float3 w)
{
    float3 v = w - _WorldSpaceCameraPos;
    float d = length(v);
    float altura = max(w.y - _OR_Marea.x, 0.0);
    float cuanto = 1.0 - exp(-d * _OR_Aire.x * exp(-altura * _OR_Aire.y));
    return lerp(color, OR_ColorAire(v / max(d, 0.001)), saturate(cuanto));
}

// Bruma que la marea arrastra pegada a la roca: sube y baja con las nubes.
half OR_BrumaBaja(float3 w)
{
    return 1.0 - smoothstep(0.0, _OR_Aire.w, w.y - _OR_Marea.x);
}

#endif
