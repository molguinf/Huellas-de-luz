using System.Collections.Generic;
using HuellasDeLuz.UI;
using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Mapa de Las Ruinas del Recuerdo en la pestaña «Mapa» del Cuaderno (M), con el mapa común de todos los mundos (UI/PlanoMundoUI,
    /// el diseño de El Rescoldo). Planta con el norte arriba: las zonas como parcelas de tierra, pasos abiertos en ámbar y cerrados en violeta
    /// discontinuo, el nombre de cada zona (la actual en ámbar), la protagonista y el destino del objetivo.
    /// </summary>
    public class MapaRuinasUI : MonoBehaviour
    {
        SesionRuinas sesion;
        PlanoMundoUI plano;

        public void Inicializar(SesionRuinas s, Font f) { sesion = s; }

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
            ProgresoRuinas p = sesion.Progreso;
            var d = new PlanoMundoUI.Datos { Titulo = Viaje.Mundos.Ruinas.Nombre };
            var todos = new List<Vector3>();
            foreach (ZonaRuinas z in ContenidoRuinas.Zonas)
            {
                todos.Add(new Vector3(z.Area.xMin, 0f, z.Area.yMin));
                todos.Add(new Vector3(z.Area.xMax, 0f, z.Area.yMax));
            }
            d.Limites = PlanoMundoUI.Abarcar(todos, 10f);
            // Tierra: cada zona como una parcela y los pasos entre ellas en bandas anchas.
            foreach (ZonaRuinas z in ContenidoRuinas.Zonas)
                d.Parcelas.Add(new Rect(z.Area.x + z.Area.width * 0.1f, z.Area.y + z.Area.height * 0.1f, z.Area.width * 0.8f, z.Area.height * 0.8f));
            foreach (ConexionRuinas c in ContenidoRuinas.Conexiones)
            {
                Vector3 a = ContenidoRuinas.ZonaPorId(c.Desde).Centro, b = ContenidoRuinas.ZonaPorId(c.Hasta).Centro;
                d.Tierra.Add(new[] { a, b });
                bool abierta = c.Abierta(p);
                d.Rutas.Add((new[] { a, b }, abierta ? PlanoMundoUI.Estado.Abierta : PlanoMundoUI.Estado.Cerrada));
                if (!abierta) d.Cierres.Add(((a + b) * 0.5f, Requisito(c.Requisito)));
            }

            ZonaRuinas actual = ContenidoRuinas.Zona(sesion.Protagonista.transform.position);
            foreach (ZonaRuinas z in ContenidoRuinas.Zonas)
                d.Lugares.Add((PlanoMundoUI.ComoTitulo(z.Nombre), z.Centro, z == actual));
            return d;
        }
    }
}
