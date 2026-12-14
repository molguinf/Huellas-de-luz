using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// La Llamada (Q): la mano al medallón y una estela de estrellas doradas por el camino real, nunca en línea recta
    /// sobre el vacío. Señala adónde ir, jamás cómo resolver nada. El camino es un grafo trazado a mano sobre el mapa.
    /// </summary>
    public class Llamada : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;
        [SerializeField] ParticleSystem estrellas = null;
        [SerializeField] float recarga = 6f;
        [SerializeField] float alcance = 30f;
        [SerializeField] float velocidad = 9f;

        readonly List<Vector3> nodos = new List<Vector3>();
        readonly List<List<int>> enlaces = new List<List<int>>();
        PlayerController jugador;
        PlayerInteractor interactor;
        float listo;

        /// <summary>Material de las estrellas doradas, para reutilizarlo en otros destellos.</summary>
        public Material MaterialEstrellas => estrellas != null ? estrellas.GetComponent<ParticleSystemRenderer>().sharedMaterial : null;

        /// <summary>Solo para las pruebas: lanza la llamada sin teclado.</summary>
        public bool Pedida { get; set; }
        public int UltimasEstelas { get; private set; }
        /// <summary>Veces que se ha pedido el camino (para la ayuda progresiva).</summary>
        public int Usos { get; private set; }
        public float UltimoRecorrido { get; private set; }

        void Start()
        {
            jugador = FindAnyObjectByType<PlayerController>();
            interactor = jugador.GetComponent<PlayerInteractor>();
            // La estela llegaba solo 30 m y en los tramos largos se quedaba a medio camino (junto al checkpoint):
            // ahora acompaña hasta mucho más cerca del destino.
            alcance = Mathf.Max(alcance, 80f);
            velocidad = Mathf.Max(velocidad, 14f);
            foreach (Vector3[] tramo in BahiaGrafo.Tramos())
                Anadir(tramo);
            Unir(18f);
        }

        void Anadir(Vector3[] tramo)
        {
            int previo = -1;
            foreach (Vector3 p in tramo)
            {
                nodos.Add(p);
                enlaces.Add(new List<int>());
                int i = nodos.Count - 1;
                if (previo >= 0)
                {
                    enlaces[i].Add(previo);
                    enlaces[previo].Add(i);
                }
                previo = i;
            }
        }

        void Unir(float distancia)
        {
            // En la costa los atajos geométricos cortan la dársena, los quiebros y la pared del túnel.
            var trazados = new HashSet<Vector3>(AccesoGalerias.VueltaDarsena);
            trazados.Remove(BahiaMapa.Piedra_Puerto);
            trazados.UnionWith(BahiaMapa.Bajamar);
            trazados.UnionWith(BahiaMapa.Galeria);
            trazados.Add(AccesoGalerias.PieDeReja);
            trazados.UnionWith(BahiaGrafo.RamalBruma);
            // Peñascos de las campanas, escalera del campanario y rampa del faro: solo se recorren por su trazado, nunca
            // por un atajo sobre el vacío.
            trazados.UnionWith(BahiaGrafo.Trazados());
            for (int i = 0; i < nodos.Count; i++)
                for (int j = i + 1; j < nodos.Count; j++)
                    if (!enlaces[i].Contains(j) && (nodos[i] == nodos[j]
                        || !trazados.Contains(nodos[i]) && !trazados.Contains(nodos[j])
                        && Vector3.Distance(nodos[i], nodos[j]) < distancia))
                    {
                        enlaces[i].Add(j);
                        enlaces[j].Add(i);
                    }
        }

        int Cercano(Vector3 p)
        {
            int mejor = 0;
            float d = float.MaxValue;
            for (int i = 0; i < nodos.Count; i++)
            {
                float e = (nodos[i] - p).sqrMagnitude;
                if (e < d)
                {
                    d = e;
                    mejor = i;
                }
            }
            return mejor;
        }

        /// <summary>Camino más corto por el grafo. Vacío si no hay conexión.</summary>
        public List<Vector3> Camino(Vector3 desde, Vector3 hasta)
        {
            int a = Cercano(desde), b = Cercano(hasta);
            var dist = new float[nodos.Count];
            var prev = new int[nodos.Count];
            var hecho = new bool[nodos.Count];
            for (int i = 0; i < dist.Length; i++)
            {
                dist[i] = float.MaxValue;
                prev[i] = -1;
            }
            dist[a] = 0f;
            for (int n = 0; n < nodos.Count; n++)
            {
                int u = -1;
                float d = float.MaxValue;
                for (int i = 0; i < dist.Length; i++)
                    if (!hecho[i] && dist[i] < d)
                    {
                        d = dist[i];
                        u = i;
                    }
                if (u < 0 || u == b)
                    break;
                hecho[u] = true;
                foreach (int v in enlaces[u])
                {
                    float c = dist[u] + Vector3.Distance(nodos[u], nodos[v]);
                    if (c < dist[v])
                    {
                        dist[v] = c;
                        prev[v] = u;
                    }
                }
            }
            var ruta = new List<Vector3>();
            if (dist[b] == float.MaxValue)
                return ruta;
            for (int i = b; i >= 0; i = prev[i])
                ruta.Insert(0, nodos[i]);
            ruta.Add(hasta);
            return ruta;
        }

        void Update()
        {
            Keyboard teclado = Keyboard.current;
            bool pulsada = Pedida || (teclado != null && teclado.qKey.wasPressedThisFrame);
            Pedida = false;
            if (!pulsada || Time.time < listo || hud.IsDialogueOpen || interactor.Suspended || !Save.GameState.Has(BahiaIds.GuardianInicio))
                return;
            listo = Time.time + recarga;
            Usos++;
            AudioDirector.Sfx("pista", 0.5f);
            List<Vector3> destinos = BahiaGrafo.Destinos(jugador.transform.position.y < -40f);
            UltimasEstelas = destinos.Count;
            if (destinos.Count > 0) hud.ShowToast(BahiaGrafo.PistaActual(), 4.5f);
            foreach (Vector3 d in destinos)
                StartCoroutine(Estela(Camino(jugador.transform.position, d)));
        }

        IEnumerator Estela(List<Vector3> ruta)
        {
            if (ruta.Count == 0)
                yield break;
            Vector3 p = jugador.transform.position;
            float recorrido = 0f;
            int i = 0;
            while (recorrido < alcance && i < ruta.Count)
            {
                Vector3 meta = ruta[i];
                if ((meta - p).sqrMagnitude < 1f)
                {
                    i++;
                    continue;
                }
                float paso = velocidad * Time.deltaTime;
                p = Vector3.MoveTowards(p, meta, paso);
                recorrido += paso;
                Vector3 suelo = p;
                if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f))
                    suelo = hit.point;
                var emision = new ParticleSystem.EmitParams { position = suelo + Vector3.up * 0.35f + Random.insideUnitSphere * 0.25f, applyShapeToPosition = false };
                estrellas.Emit(emision, 2);
                yield return null;
            }
            UltimoRecorrido = recorrido;
        }
    }

    /// <summary>La red de caminos y lo que el guion pide en cada momento.</summary>
    public static class BahiaGrafo
    {
        public static readonly Vector3[] RamalBruma =
        {
            BahiaMapa.Galeria[9], new Vector3(701f, -56f, 184f), new Vector3(690f, -56f, 188f),
            new Vector3(678f, -56f, 192f), BahiaMapa.Cueva_Bruma + Vector3.down * 2f
        };

        public static IEnumerable<Vector3[]> Tramos()
        {
            // Rodea las dos rocas grandes de la playa, que ahora son sólidas (pulido 2026-11-27).
            yield return new[] { BahiaMapa.Despertar, BahiaMapa.Guardian_Inicio, new Vector3(3.5f, 2.2f, 17f), new Vector3(2.5f, 2.4f, 24f), new Vector3(-1f, 2.8f, 42f), BahiaMapa.Piedra_Orilla, BahiaMapa.Paso[0] };
            yield return BahiaMapa.Paso;
            yield return new[] { BahiaMapa.Paso[BahiaMapa.Paso.Length - 1], BahiaMapa.Marisma_Entrada, BahiaMapa.Marisma_Salida, BahiaMapa.Subida_Villa[0] };
            yield return BahiaMapa.Subida_Villa;
            yield return new[] { BahiaMapa.Subida_Villa[BahiaMapa.Subida_Villa.Length - 1], BahiaMapa.Cerradura, BahiaMapa.Eloy, BahiaMapa.Fuente, BahiaMapa.Bajada_Puerto[0], BahiaMapa.Ronda_Sur[0] };
            yield return BahiaMapa.Ronda_Sur;
            yield return BahiaMapa.Subida_Jardines;
            yield return new[] { BahiaMapa.Subida_Jardines[BahiaMapa.Subida_Jardines.Length - 1], BahiaMapa.Piedra_Jardines, BahiaMapa.Alba };
            yield return new[] { BahiaMapa.Piedra_Jardines, BahiaMapa.Arbol_Rocio };
            yield return new[] { BahiaMapa.Arbol_Rocio + new Vector3(3f, 0f, -3f), BahiaMapa.Partidor_P4 };
            // El recorrido del eco enlaza la orilla de los canales con los mandos.
            yield return new[] { BahiaMapa.Arbol_Rocio, BahiaMapa.Arbol_Rocio + new Vector3(3f, 0f, -3f),
                BahiaMapa.Partidor_P3 + new Vector3(2f, .2f, 2f), BahiaMapa.Partidor_P2 + new Vector3(2f, .2f, 2f),
                new Vector3(590f, 108.4f, 328f), BahiaMapa.Partidor_P1 + new Vector3(2f, 0f, -2f), BahiaMapa.Alba };
            yield return new[] { BahiaMapa.Partidor_P1 + new Vector3(2f, 0f, -2f), BahiaMapa.Partidor_P1 };
            yield return new[] { BahiaMapa.Partidor_P2 + new Vector3(2f, .2f, 2f), BahiaMapa.Partidor_P2 };
            yield return new[] { BahiaMapa.Partidor_P3 + new Vector3(2f, .2f, 2f), BahiaMapa.Partidor_P3 };
            // Al campanario se sube por la escalera (antes la estela iba en línea recta por el aire, de 88 m a 96 m).
            yield return new[] { BahiaMapa.Ronda_Sur[BahiaMapa.Ronda_Sur.Length - 1], BahiaMapa.Escala_Pie, BahiaMapa.Escala_Cima, BahiaMapa.Piedra_Campanario, BahiaMapa.Noa };
            yield return new[] { BahiaMapa.Piedra_Campanario, BahiaMapa.Cuerdas };
            // Las campanas: de peñasco en peñasco, como se llega de verdad.
            yield return Une(BahiaMapa.Isla_Noa, BahiaMapa.Cadena_Uno, BahiaMapa.Campana_1);
            yield return Une(BahiaMapa.Isla_Noa, BahiaMapa.Cadena_Dos, BahiaMapa.Campana_2);
            yield return Une(BahiaMapa.Campana_2, BahiaMapa.Cadena_Tres, BahiaMapa.Campana_3);
            yield return Une(BahiaMapa.Campana_3, BahiaMapa.Cadena_Cuatro, BahiaMapa.Campana_4);
            yield return new[] { BahiaMapa.Isla_Noa, BahiaMapa.Noa };
            yield return new[] { BahiaMapa.Isla_Noa, BahiaMapa.Piedra_Campanario };
            yield return BahiaMapa.Bajada_Puerto;
            yield return new[] { BahiaMapa.Bajada_Puerto[BahiaMapa.Bajada_Puerto.Length - 1], AccesoGalerias.VueltaDarsena[1] };
            yield return AccesoGalerias.VueltaDarsena;
            yield return new[] { BahiaMapa.Piedra_Puerto, AccesoGalerias.FrenteMural };
            yield return new[] { AccesoGalerias.VueltaDarsena[2], AccesoGalerias.Eco, AccesoGalerias.Embarque };
            yield return BahiaMapa.Bajamar;
            yield return new[] { BahiaMapa.Bajamar[BahiaMapa.Bajamar.Length - 1], AccesoGalerias.PieDeReja, BahiaMapa.Reja, BahiaMapa.Galeria[0] };
            yield return new[] { BahiaMapa.Galeria[5], BahiaMapa.Nicho_Ascua, BahiaMapa.Galeria[6] };
            yield return new[] { BahiaMapa.Galeria[BahiaMapa.Galeria.Length - 1], BahiaMapa.Grieta + Vector3.down * 2f };
            yield return BahiaMapa.Galeria;
            yield return RamalBruma;
            yield return new[] { BahiaMapa.Galeria[8], new Vector3(704.6f, -55.9f, 214f) };
            yield return new[] { BahiaMapa.Galeria[10], new Vector3(708.6f, -55.9f, 150f) };
            yield return new[] { BahiaMapa.Galeria[13], new Vector3(709.6f, -55.9f, 100f) };
            yield return BahiaMapa.Cabo;
            yield return new[] { BahiaMapa.Rampa_Pie, BahiaMapa.Rampa_Inicio };
            // La rampa en espiral alrededor de la torre (antes: línea recta a través de la torre).
            yield return RampaFaro();
        }

        static Vector3[] Une(Vector3 a, Vector3[] medio, Vector3 b)
        {
            var r = new List<Vector3> { a };
            r.AddRange(medio);
            r.Add(b);
            return r.ToArray();
        }

        static Vector3[] rampa;

        /// <summary>Centro de la rampa del faro (bahia_hitos.faro y bahia_zonas.zona_cabo), del arranque a la terraza.</summary>
        public static Vector3[] RampaFaro()
        {
            if (rampa != null)
                return rampa;
            var r = new List<Vector3> { BahiaMapa.Rampa_Inicio };
            for (float t = 0.04f; t <= 1.001f; t += 0.025f)
            {
                float a = t * Mathf.PI * 2f * 2.6f + 0.6f;
                float rr = 31f - 16f * Mathf.Pow(t, 0.75f) + 3f;
                r.Add(new Vector3(722f + Mathf.Cos(a) * rr, 139f + 106f * t, -58f + Mathf.Sin(a) * rr));
            }
            const float entrada = 5.6f;
            float a0 = Mathf.PI * 2f * 2.6f + 0.6f, a1 = entrada + Mathf.PI * 4f;
            for (int i = 1; i <= 18; i++)
            {
                float t = i / 18f, a = a0 + t * (a1 - a0);
                float rr = 18.8f + 12f * Mathf.Min(1f, t * 2.6f);
                float y = 245f + 13f * Mathf.Clamp01((t - 0.1f) / 0.78f);
                r.Add(new Vector3(722f + Mathf.Cos(a) * rr, y, -58f + Mathf.Sin(a) * rr));
            }
            foreach (float rr in new[] { 27f, 22f })
                r.Add(new Vector3(722f + Mathf.Cos(entrada) * rr, 258f, -58f + Mathf.Sin(entrada) * rr));
            r.Add(BahiaMapa.Terraza + new Vector3(Mathf.Cos(entrada), 0f, Mathf.Sin(entrada)) * 18f);
            return rampa = r.ToArray();
        }

        /// <summary>Nodos que no se unen por cercanía: solo con sus vecinos de trazado.</summary>
        public static IEnumerable<Vector3> Trazados()
        {
            foreach (Vector3[] c in new[] { BahiaMapa.Cadena_Uno, BahiaMapa.Cadena_Dos, BahiaMapa.Cadena_Tres, BahiaMapa.Cadena_Cuatro, RampaFaro() })
                foreach (Vector3 p in c)
                    yield return p;
            yield return BahiaMapa.Campana_1;
            yield return BahiaMapa.Campana_2;
            yield return BahiaMapa.Campana_3;
            yield return BahiaMapa.Campana_4;
            yield return BahiaMapa.Escala_Pie;
            yield return BahiaMapa.Escala_Cima;
        }

        static Vector3 PartidorPendiente()
        {
            var mando = Object.FindAnyObjectByType<RedDeAgua>()?.SiguientePartidor;
            return mando != null ? mando.transform.position : BahiaMapa.Partidor_P1;
        }

        public static string PistaActual()
        {
            bool Has(string f) => Save.GameState.Has(f);
            if (Has(BahiaIds.EloyCede) && !Has(BahiaIds.RelojMarcha))
                return "La llave va en la cerradura al pie del reloj. Pulsa E junto al brillo.";
            if (Has("alba.cuenta") && !Has(BahiaIds.AguaLlega))
                return "Sigue la luz hasta el partidor de piedra. Usa E para cambiar el curso del agua.";
            return BahiaGuion.Objective();
        }

        public static List<Vector3> Destinos(bool jugadoraEnGalerias = false)
        {
            var r = new List<Vector3>();
            bool Has(string f) => Save.GameState.Has(f);
            if (Has(BahiaIds.GuardianFinal)) r.Add(BahiaMapa.Guardian_Final);
            else if (Has(Quests.Ids.FaroEncendido)) r.Add(BahiaMapa.Guardian_Final);
            else if (Has(BahiaIds.CaboLlegada)) r.Add(RampaFaro()[RampaFaro().Length - 1]); // la terraza, no el eje de la torre
            else if (Has(BahiaIds.GrietaEncendida)) r.Add(jugadoraEnGalerias ? BahiaMapa.Grieta + Vector3.down * 2f : BahiaMapa.Piedra_Cabo);
            else if (Has(BahiaIds.AscuaTomada)) r.Add(Ascua.DestinoActual);
            else if (Has(BahiaIds.BarcaAmarrada) || Has(BahiaIds.RejaAbierta)) r.Add(AccesoGalerias.Destino);
            else if (Has(BahiaIds.RelojMarcha))
            {
                if (!Has(BahiaIds.PuertoLlegada)) r.Add(BahiaMapa.Bajada_Puerto[0]);
                else if (!Has(BahiaIds.MuralMarea)) r.Add(AccesoGalerias.FrenteMural);
                else if (!Has(BahiaIds.EcoEstibadores)) r.Add(AccesoGalerias.Eco);
                else r.Add(AccesoGalerias.Embarque);
            }
            else if (Has(BahiaIds.EloyCede)) r.Add(BahiaMapa.Cerradura);
            else if (Has(BahiaIds.AguaLlega) && Has(BahiaIds.Cancion))
                r.Add(!Has(BahiaIds.AlbaFlor) ? BahiaMapa.Arbol_Rocio : !Has(BahiaIds.NoaCinta) ? BahiaMapa.Noa : BahiaMapa.Eloy);
            else if (Has(BahiaIds.EloyMet))
            {
                // El medallón apunta a lo que toca ahora, no solo a la persona.
                if (!Has(BahiaIds.AguaLlega))
                    r.Add(!Has(BahiaIds.AlbaMet) ? BahiaMapa.Alba : !Has("alba.cuenta") ? BahiaMapa.Arbol_Rocio : PartidorPendiente());
                else if (!Has(BahiaIds.AlbaFlor))
                    r.Add(BahiaMapa.Arbol_Rocio);
                if (!Has(BahiaIds.Cancion))
                {
                    if (!Has(BahiaIds.NoaMet)) r.Add(BahiaMapa.Noa);
                    else if (!Has(BahiaIds.CampanasLibres))
                    {
                        string[] f = { BahiaIds.Campana1, BahiaIds.Campana2, BahiaIds.Campana3, BahiaIds.Campana4 };
                        Vector3[] p = { BahiaMapa.Campana_1, BahiaMapa.Campana_2, BahiaMapa.Campana_3, BahiaMapa.Campana_4 };
                        for (int i = 0; i < 4; i++)
                            if (!Has(f[i])) { r.Add(p[i]); break; }
                    }
                    else if (!Has(BahiaIds.Carillon)) r.Add(BahiaMapa.Carillon);
                    else r.Add(BahiaMapa.Cuerdas);
                }
                else if (!Has(BahiaIds.NoaCinta))
                    r.Add(BahiaMapa.Noa);
            }
            else if (Has(BahiaIds.PasoCruzado)) r.Add(BahiaMapa.Eloy);
            else if (Has(BahiaIds.TadeoMet)) r.Add(BahiaMapa.Marisma_Entrada);
            else r.Add(BahiaMapa.Tadeo);
            return r;
        }
    }
}
