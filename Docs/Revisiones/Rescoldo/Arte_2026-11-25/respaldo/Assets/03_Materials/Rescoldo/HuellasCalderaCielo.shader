// Cielo de El Rescoldo: carbón violáceo y ciruela, con la única luz pálida sobre el borde norte (la salida) y un
// rubor de brasa reflejado en la ceniza alta, sobre la caldera.
Shader "Huellas/CalderaCielo"
{
    Properties
    {
        _Cenit ("Cenit", Color) = (0.020,0.016,0.030,1)
        _Horizonte ("Horizonte", Color) = (0.075,0.045,0.095,1)
        _Franja ("Franja pálida del norte", Color) = (0.62,0.58,0.66,1)
        _FranjaOro ("Oro bajo la franja", Color) = (0.75,0.55,0.38,1)
        _FranjaAltura ("Altura de la franja (grados)", Float) = 34
        _FranjaAncho ("Ancho de la franja (grados)", Float) = 15
        _FranjaFuerza ("Fuerza de la franja", Range(0,3)) = 1
        _Rubor ("Rubor de las brasas", Color) = (0.20,0.055,0.03,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "RescoldoAtmosfera.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cenit, _Horizonte, _Franja, _FranjaOro, _Rubor;
                float _FranjaAltura, _FranjaAncho, _FranjaFuerza;
            CBUFFER_END
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                o.cs = TransformObjectToHClip(v.p.xyz);
                o.d = v.p.xyz;
                return o;
            }
            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }
            float Ruido(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }
            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float elev = degrees(asin(saturate(d.y)));
                half3 c = lerp(_Horizonte.rgb, _Cenit.rgb, pow(saturate(d.y), 0.55));
                // Velos de ceniza alta, muy lentos.
                float t = _RC_Herida.w * 0.004;
                float velo = Ruido(d * 3.0 + float3(t, 0, t * 0.6)) * 0.6 + Ruido(d * 7.5 - float3(0, t, 0)) * 0.4;
                c *= 0.8 + 0.4 * velo;
                // La franja pálida: solo hacia el norte, justo sobre el borde. Es la salida.
                float2 h = normalize(d.xz + 1e-5);
                half norte = pow(saturate(h.y), 5.0);
                half banda = exp(-pow((elev - _FranjaAltura) / _FranjaAncho, 2.0));
                half bajo = exp(-pow((elev - (_FranjaAltura - _FranjaAncho * 0.55)) / (_FranjaAncho * 0.45), 2.0));
                c += (_Franja.rgb * banda + _FranjaOro.rgb * bajo * 0.45) * norte * _FranjaFuerza * (0.75 + 0.25 * velo);
                // Rubor de la Herida sobre la ceniza alta, alrededor del cenit.
                c += _Rubor.rgb * pow(saturate(d.y), 3.0) * (0.6 + 0.6 * velo);
                // E1: bajo el borde, el cielo se funde con el aire lejano (no con el cercano), para que la corona
                // se recorte limpia y el horizonte tenga la misma luz que la distancia.
                half3 lejano = _RC_AireLejos.rgb + _RC_AltoColor.rgb * pow(saturate(dot(d, normalize(_RC_Alto.xyz))), 6.0) * 0.5 * _RC_Bruma.z;
                c = lerp(lejano, c, saturate(d.y * 4.0 + 0.2));
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
