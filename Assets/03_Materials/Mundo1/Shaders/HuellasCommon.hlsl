#ifndef HUELLAS_COMMON_INCLUDED
#define HUELLAS_COMMON_INCLUDED

// Restauración: esferas globales (xyz centro, w radio) publicadas por RestorationField.
#define HL_MAX_SPHERES 12
float4 _HL_Spheres[HL_MAX_SPHERES];
float _HL_SphereCount;
float4 _HL_HeightFog; // x: altura superior, y: altura inferior, z: fuerza
float4 _HL_Wind;      // xy: dirección, z: fuerza

// Paleta iridiscente del nácar: recorre aguamarina, lila y rosa sin pasar por tonos apagados.
half3 HL_Iris(float t)
{
    return 0.62 + 0.38 * cos(6.2831 * (t + float3(0.55, 0.78, 0.98)));
}

// Devuelve 0 (apagado) a 1 (restaurado) en un punto del mundo.
float HL_Restore(float3 p)
{
    float r = 0;
    int n = (int)_HL_SphereCount;
    for (int i = 0; i < HL_MAX_SPHERES; i++)
    {
        if (i >= n) break;
        float4 s = _HL_Spheres[i];
        float soft = 3.0 + s.w * 0.1;
        r = max(r, saturate((s.w - distance(p, s.xyz)) / soft));
    }
    return r;
}

// Balanceo por viento y crecimiento de la capa restaurada.
// pivot.xyz: base de la planta (mundo); pivot.w: 2 crece al restaurar, 3 desaparece.
// Una malla sin este canal recibe (0,0,0,1), por eso los códigos empiezan en 2.
float3 HL_Deform(float3 posWS, half sway, float4 pivot, float swayScale)
{
    if (pivot.w > 1.5)
    {
        float r = HL_Restore(pivot.xyz);
        float k = pivot.w < 2.5 ? smoothstep(0.25, 0.95, r) : 1.0 - smoothstep(0.1, 0.7, r);
        posWS = pivot.xyz + (posWS - pivot.xyz) * k;
    }
    float t = _Time.y;
    float2 w = float2(sin(t * 1.3 + posWS.x * 0.35 + posWS.z * 0.2), cos(t * 1.05 + posWS.z * 0.4 + posWS.y * 0.3));
    w += 0.4 * float2(sin(t * 3.1 + posWS.z * 1.3), cos(t * 2.7 + posWS.x * 1.1));
    posWS.xz += w * sway * swayScale * (0.05 + 0.1 * _HL_Wind.z);
    return posWS;
}

#endif
