using System.Collections.Generic;
using HuellasDeLuz.UI;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Mapa de Los Jardines de las Almas en la pestaña «Mapa» del Cuaderno (M), con el mapa común de todos los mundos (UI/PlanoMundoUI,
    /// el diseño de El Rescoldo). Planta con el norte arriba: los senderos reales como tierra, pasos abiertos en ámbar y cerrados en violeta
    /// discontinuo, el nombre de cada zona (la actual en ámbar), la protagonista y el destino del objetivo.
    /// </summary>
    public class MapaJardinesUI : MonoBehaviour
    {
        SesionJardines sesion;
        PlanoMundoUI plano;

        public void Inicializar(SesionJardines s, Font f) { sesion = s; }

        public void Redibujar()
        {
            if (sesion == null) return;
            if (plano == null)
            {
                plano = gameObject.AddComponent<PlanoMundoUI>();
                plano.Configurar(Datos, () => sesion.Protagonista != null ? sesion.Protagonista.transform : null, Destinos,
                    () => sesion.Hud != null ? sesion.Hud.TextoObjetivo : "");
            }
            plano.Redibujar();
        }

        IEnumerable<Vector3> Destinos()
        {
            Vector3? meta = sesion.AcertijoActual?.Destino();
            if (meta.HasValue) yield return meta.Value;
        }

        static string Requisito(string r) => !string.IsNullOrEmpty(r) && r.Length > 6 ? r : null;

        PlanoMundoUI.Datos Datos()
        {
            ProgresoJardines p = sesion.Progreso;
            var d = new PlanoMundoUI.Datos { Titulo = Viaje.Mundos.Jardines.Nombre };
            var todos = new List<Vector3>();
            foreach (ZonaJardines z in ContenidoJardines.Zonas)
            {
                todos.Add(new Vector3(z.Area.xMin, 0f, z.Area.yMin));
                todos.Add(new Vector3(z.Area.xMax, 0f, z.Area.yMax));
            }
            d.Limites = PlanoMundoUI.Abarcar(todos, 10f);
            // Tierra: todos los senderos, en bandas anchas. Caminos: ámbar en las zonas ya descubiertas, tenues en las demás;
            // los nenúfares en violeta discontinuo mientras no se abre.
            foreach (Sendero s in MundoJardines.Senderos)
            {
                d.Tierra.Add(s.P);
                bool especial = s.Id == "Nenufares";
                if (especial && !p.Tiene(ContenidoJardines.A1))
                {
                    d.Rutas.Add((s.P, PlanoMundoUI.Estado.Cerrada));
                    continue;
                }
                for (int i = 0; i + 1 < s.P.Length; i++)
                {
                    bool visto = p.Tiene(ContenidoJardines.Zona(s.P[i]).Bandera) || p.Tiene(ContenidoJardines.Zona(s.P[i + 1]).Bandera);
                    d.Rutas.Add((new[] { s.P[i], s.P[i + 1] }, visto ? PlanoMundoUI.Estado.Abierta : PlanoMundoUI.Estado.Tenue));
                }
            }
            // Pasos cerrados: el rombo apagado en el sendero, entre las dos zonas, con lo que los abre.
            foreach (ConexionJardines c in ContenidoJardines.Conexiones)
            {
                if (c.Abierta(p)) continue;
                Vector3 m = (ContenidoJardines.ZonaPorId(c.Desde).Centro + ContenidoJardines.ZonaPorId(c.Hasta).Centro) * 0.5f;
                d.Cierres.Add((CercaDeSendero(m), Requisito(c.Requisito)));
            }

            ZonaJardines actual = ContenidoJardines.Zona(sesion.Protagonista.transform.position);
            foreach (ZonaJardines z in ContenidoJardines.Zonas)
                d.Lugares.Add((PlanoMundoUI.ComoTitulo(z.Nombre), z.Centro, z == actual));
            return d;
        }

        static Vector3 CercaDeSendero(Vector3 m)
        {
            Vector3 mejor = m;
            float d = float.MaxValue;
            foreach (Sendero s in MundoJardines.Senderos)
                foreach (Vector3 q in s.P)
                {
                    float e = new Vector2(q.x - m.x, q.z - m.z).sqrMagnitude;
                    if (e < d) { d = e; mejor = q; }
                }
            return mejor;
        }
    }
}
