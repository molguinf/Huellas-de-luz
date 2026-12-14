#ifndef JARDINES_PLANTA_INCLUDED
#define JARDINES_PLANTA_INCLUDED

// Deformación de vértices de las plantas (Follaje): crecimiento por grupos, recogida a lo lejos, viento y paso.
// Requiere el CBUFFER del material con _Balanceo, _Apartar, _Crece, _Crecimiento y _Lejania.

struct APlanta
{
    float4 p : POSITION;
    float3 n : NORMAL;
    half4 c : COLOR;
    float4 uv1 : TEXCOORD1;
    float4 uv2 : TEXCOORD2;
};

float3 JA_PosPlanta(APlanta v)
{
    float3 w = TransformObjectToWorld(v.p.xyz);
    float3 pivote = TransformObjectToWorld(v.uv2.xyz);
    bool conPivote = v.uv2.w > -0.5;   // uv2.w = −1: sin pivote
    float escala = 1.0;
    // Crecimiento: cada planta empieza con su retraso y brota con un pequeño rebote.
    if (_Crece > 0.5)
    {
        float g = saturate(_Crecimiento * 1.6 - max(v.uv2.w, 0.0) * 0.6);
        float s = g * g * (3.0 - 2.0 * g);
        escala *= s + sin(s * 3.14159) * 0.12;
    }
    // A lo lejos las plantas pequeñas se recogen hacia su pie (la niebla ya las había fundido).
    if (_Lejania > 0.5 && conPivote)
    {
        float d = distance(pivote, _WorldSpaceCameraPos);
        escala *= 1.0 - smoothstep(_Lejania * 0.75, _Lejania, d);
    }
    if (conPivote) w = pivote + (w - pivote) * escala;
    half fase = JA_Hash(floor(pivote.xz * 3.0)) * 6.28;
    w = JA_Viento(w, v.uv1.y * _Balanceo, fase);
    if (_Apartar > 0.001) w = JA_Apartar(w, v.uv1.y * _Apartar);
    return w;
}

#endif
