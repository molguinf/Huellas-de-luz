using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// A0 — la Senda de Amparo como curva medida (RescoldoMapa.Senda_Amparo, en planta): distancia recorrida desde el Ojo,
    /// punto, dirección y proyección. La usan las costras, Amparo, la señal Q, el límite del recorrido y el final de A0.
    /// Además lleva el registro de las zonas donde no se puede guardar una huella segura (las costras y sus huecos).
    /// </summary>
    public static class SendaRescoldo
    {
        /// <summary>Ancho barrido de la senda (diseño §4: 4,8 m).</summary>
        public const float Ancho = 4.8f;
        /// <summary>Amparo barre alrededor de este punto de la senda.</summary>
        public const float DistanciaAmparo = 50f;
        /// <summary>Umbral del Llano: fin de A0 (la senda deja atrás el campo de costras y entra en el Llano).</summary>
        public const float DistanciaUmbral = 96f;
        /// <summary>Pie de las Celdas: el talud que sube a la terraza (z 6) empieza unos metros después. Futuro inicio de A1.</summary>
        public const float DistanciaPieCeldas = 357f;

        static float[] acumulado;
        static readonly List<(Vector2 centro, float radio)> sinHuella = new List<(Vector2, float)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => sinHuella.Clear();

        static Vector3[] P => RescoldoMapa.Senda_Amparo;

        static float[] Acumulado
        {
            get
            {
                if (acumulado != null) return acumulado;
                acumulado = new float[P.Length];
                for (int i = 1; i < P.Length; i++) acumulado[i] = acumulado[i - 1] + Plano(P[i] - P[i - 1]).magnitude;
                return acumulado;
            }
        }

        public static float Largo => Acumulado[P.Length - 1];
        static Vector2 Plano(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>Punto de la senda (y = 0, sin apoyar en el suelo) a <paramref name="d"/> metros del Ojo.</summary>
        public static Vector3 Punto(float d)
        {
            d = Mathf.Clamp(d, 0f, Largo);
            for (int i = 0; i < P.Length - 1; i++)
                if (d <= Acumulado[i + 1] || i == P.Length - 2)
                {
                    float t = Mathf.InverseLerp(Acumulado[i], Acumulado[i + 1], d);
                    Vector3 a = P[i], b = P[i + 1];
                    return new Vector3(Mathf.Lerp(a.x, b.x, t), 0f, Mathf.Lerp(a.z, b.z, t));
                }
            return P[0];
        }

        /// <summary>Dirección horizontal de avance (hacia las Celdas).</summary>
        public static Vector3 Direccion(float d)
        {
            Vector3 a = Punto(d - 0.75f), b = Punto(d + 0.75f);
            Vector3 t = b - a; t.y = 0f;
            return t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.forward;
        }

        /// <summary>Lado norte (derecha según se avanza hacia el oeste).</summary>
        public static Vector3 Lateral(float d) { Vector3 t = Direccion(d); return new Vector3(t.z, 0f, -t.x); }

        /// <summary>Proyecta en planta: devuelve la distancia a lo largo de la senda y la distancia lateral al eje.</summary>
        public static float Proyectar(Vector3 p, out float lateral, float hasta = float.MaxValue)
        {
            Vector2 q = Plano(p);
            float mejor = float.MaxValue, dMejor = 0f;
            for (int i = 0; i < P.Length - 1; i++)
            {
                if (Acumulado[i] > hasta) break;
                Vector2 a = Plano(P[i]), b = Plano(P[i + 1]), ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                float dd = Mathf.Min(Acumulado[i] + t * ab.magnitude, hasta);
                Vector2 c = Plano(Punto(dd));
                float dist = (q - c).magnitude;
                if (dist < mejor) { mejor = dist; dMejor = dd; }
            }
            lateral = mejor;
            return dMejor;
        }

        /// <summary>Altura del suelo pisable en (x, z), ignorando a <paramref name="ignorar"/> y las placas de costra.</summary>
        public static bool Suelo(Vector3 p, Transform ignorar, out Vector3 apoyo, float desde = 6f)
        {
            apoyo = p;
            float mejor = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, p.y + desde, p.z), Vector3.down, desde + 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y < 0.6f || hit.distance >= mejor) continue;
                if (ignorar != null && hit.transform.IsChildOf(ignorar)) continue;
                MarcaSueloRescoldo marca = hit.collider.GetComponentInParent<MarcaSueloRescoldo>();
                if (marca != null && !marca.PermiteHuella) continue;
                mejor = hit.distance; apoyo = hit.point;
            }
            return mejor < float.MaxValue;
        }

        public static Vector3 PuntoApoyado(float d, Transform ignorar, float lateral = 0f)
        {
            Vector3 p = Punto(d) + Lateral(d) * lateral;
            return Suelo(p, ignorar, out Vector3 apoyo) ? apoyo : p;
        }

        // ------------------------------------------------------------ zonas sin huella segura

        public static void RegistrarSinHuella(Vector3 centro, float radio) => sinHuella.Add((Plano(centro), radio));

        /// <summary>True si el punto cae sobre una costra o su hueco: ahí nunca se guarda una posición de regreso.</summary>
        public static bool EnZonaSinHuella(Vector3 p)
        {
            Vector2 q = Plano(p);
            foreach ((Vector2 c, float r) in sinHuella) if ((q - c).sqrMagnitude < r * r) return true;
            return false;
        }
    }
}
