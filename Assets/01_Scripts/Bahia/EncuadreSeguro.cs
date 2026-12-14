using System.Collections.Generic;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Busca dónde poner la cámara de una escena de la Bahía sin que se meta en la roca, en una campana o detrás
    /// de una pared: prueba alrededor de lo que hay que ver hasta encontrar un sitio libre desde el que se vea todo.
    /// </summary>
    public static class EncuadreSeguro
    {
        const float Radio = 0.55f;

        static int Mascara => ~((1 << 2) | (1 << 31));

        /// <summary>Hay sitio para la cámara y se ve cada punto pedido.</summary>
        public static bool Libre(Vector3 camara, IList<Vector3> ver)
        {
            if (Physics.CheckSphere(camara, Radio, Mascara, QueryTriggerInteraction.Ignore))
                return false;
            foreach (Vector3 v in ver)
                if (Physics.Linecast(camara, v, out RaycastHit h, Mascara, QueryTriggerInteraction.Ignore) && (h.point - v).sqrMagnitude > 1.5f)
                    return false;
            return true;
        }

        /// <summary>
        /// Un punto a <paramref name="distancia"/> de <paramref name="centro"/>, empezando por la dirección preferida y
        /// girando a ambos lados; si nada sirve, sube y se aleja. Siempre devuelve algo.
        /// </summary>
        public static Vector3 Buscar(Vector3 centro, Vector3 preferida, float distancia, float altura, params Vector3[] ver)
        {
            preferida.y = 0f;
            if (preferida.sqrMagnitude < 0.01f)
                preferida = Vector3.forward;
            preferida.Normalize();
            var mirar = new List<Vector3>(ver);
            if (mirar.Count == 0)
                mirar.Add(centro);
            foreach (float escala in new[] { 1f, 1.35f, 0.75f, 1.8f })
                foreach (float alto in new[] { altura, altura + 3f, altura + 7f })
                    for (int k = 0; k < 24; k++)
                    {
                        float giro = (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 15f;
                        Vector3 p = centro + Quaternion.Euler(0f, giro, 0f) * preferida * distancia * escala + Vector3.up * alto;
                        if (Libre(p, mirar))
                            return p;
                    }
            return centro + preferida * distancia + Vector3.up * (altura + 12f);
        }

        /// <summary>Un plano que se mueve de a hasta b: comprueba también el camino entre ambos.</summary>
        public static bool PlanoLibre(CameraShot s, int muestras = 10)
        {
            for (int i = 0; i <= muestras; i++)
            {
                float k = i / (float)muestras;
                Vector3 p = Vector3.Lerp(s.from, s.to, k);
                Vector3 m = Vector3.Lerp(s.lookFrom, s.lookTo, k);
                if (!Libre(p, new[] { m }))
                    return false;
            }
            return true;
        }

        public static CameraShot Plano(Vector3 desde, Vector3 hasta, Vector3 mirarDesde, Vector3 mirarHasta, float segundos) =>
            new CameraShot { from = desde, to = hasta, lookFrom = mirarDesde, lookTo = mirarHasta, seconds = segundos };
    }
}
