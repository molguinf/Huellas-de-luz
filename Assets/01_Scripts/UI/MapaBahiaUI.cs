using System.Collections.Generic;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.UI
{
    /// <summary>
    /// Plano de la Bahía en el Cuaderno (M), con el mapa común de todos los mundos (PlanoMundoUI, el diseño de El
    /// Rescoldo): los caminos reales (el mismo grafo que sigue la Llamada) vistos desde arriba, los nombres de las zonas,
    /// dónde está la protagonista y adónde toca ir ahora. Las Galerías, bajo tierra, se dibujan tenues.
    /// </summary>
    public class MapaBahiaUI : MonoBehaviour
    {
        PlanoMundoUI plano;
        PlayerController protagonista;
        GameHUD hud;

        static readonly (string nombre, Vector3 punto)[] Zonas =
        {
            ("La Orilla", BahiaMapa.Despertar), ("La Marisma", BahiaMapa.Marisma_Entrada), ("Villa de las Velas", BahiaMapa.Eloy),
            ("Los Jardines", BahiaMapa.Alba), ("El Campanario", BahiaMapa.Noa), ("El Puerto", BahiaMapa.Barca),
            ("Las Galerías", BahiaMapa.Galeria[6]), ("Cabo del Faro", BahiaMapa.Terraza),
        };

        static bool Bajo(Vector3 p) => p.y < -30f;

        PlanoMundoUI.Datos Datos()
        {
            var d = new PlanoMundoUI.Datos { Titulo = Viaje.Mundos.Bahia.Nombre };
            var todos = new List<Vector3>();
            foreach (Vector3[] t in BahiaGrafo.Tramos())
            {
                todos.AddRange(t);
                // Cada tramo se parte en su parte de superficie y su parte bajo tierra.
                var tramo = new List<Vector3> { t[0] };
                for (int i = 1; i < t.Length; i++)
                {
                    bool bajo = Bajo(t[i - 1]) || Bajo(t[i]);
                    tramo.Add(t[i]);
                    bool siguienteBajo = i + 1 < t.Length && (Bajo(t[i]) || Bajo(t[i + 1]));
                    if (i + 1 >= t.Length || siguienteBajo != bajo)
                    {
                        Vector3[] puntos = tramo.ToArray();
                        if (!bajo)
                            d.Tierra.Add(puntos);
                        d.Rutas.Add((puntos, bajo ? PlanoMundoUI.Estado.Tenue : PlanoMundoUI.Estado.Abierta));
                        tramo = new List<Vector3> { t[i] };
                    }
                }
            }
            d.Limites = PlanoMundoUI.Abarcar(todos, 30f);
            Vector3 yo = protagonista != null ? protagonista.transform.position : Vector3.zero;
            int cerca = 0;
            for (int i = 1; i < Zonas.Length; i++)
                if (Plano(Zonas[i].punto - yo) < Plano(Zonas[cerca].punto - yo)) cerca = i;
            for (int i = 0; i < Zonas.Length; i++)
                d.Lugares.Add((Zonas[i].nombre, Zonas[i].punto, protagonista != null && i == cerca));
            d.Leyenda = "■  Tu posición     <color=#FAB966>◆  Adónde ir ahora</color>\n<color=#FAB966>—  Caminos</color>     <color=#A69CB3>—  Galerías, bajo tierra</color>";
            return d;
        }

        static float Plano(Vector3 v) => new Vector2(v.x, v.z).sqrMagnitude;

        IEnumerable<Vector3> Destinos()
        {
            if (!Save.GameState.Has(BahiaIds.GuardianInicio))
                return System.Array.Empty<Vector3>();
            bool bajo = protagonista != null && protagonista.transform.position.y < -40f;
            return BahiaGrafo.Destinos(bajo);
        }

        public void Refrescar()
        {
            if (protagonista == null)
                protagonista = FindAnyObjectByType<PlayerController>();
            if (hud == null)
                hud = FindAnyObjectByType<GameHUD>();
            if (plano == null)
            {
                plano = gameObject.AddComponent<PlanoMundoUI>();
                plano.Configurar(Datos, () => protagonista != null ? protagonista.transform : null, Destinos,
                    () => hud != null ? hud.ObjectiveText : "");
            }
            plano.Redibujar();
        }
    }
}
