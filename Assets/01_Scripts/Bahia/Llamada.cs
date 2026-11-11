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

        /// <summary>Solo para las pruebas: lanza la llamada sin teclado.</summary>
        public bool Pedida { get; set; }
        public int UltimasEstelas { get; private set; }
        public float UltimoRecorrido { get; private set; }

        void Start()
        {
            jugador = FindAnyObjectByType<PlayerController>();
            interactor = jugador.GetComponent<PlayerInteractor>();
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
            for (int i = 0; i < nodos.Count; i++)
                for (int j = i + 1; j < nodos.Count; j++)
                    if (!enlaces[i].Contains(j) && Vector3.Distance(nodos[i], nodos[j]) < distancia)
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
            AudioDirector.Sfx("pista", 0.5f);
            List<Vector3> destinos = BahiaGrafo.Destinos();
            UltimasEstelas = destinos.Count;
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
        public static IEnumerable<Vector3[]> Tramos()
        {
            yield return new[] { BahiaMapa.Despertar, BahiaMapa.Guardian_Inicio, BahiaMapa.Piedra_Orilla, BahiaMapa.Paso[0] };
            yield return BahiaMapa.Paso;
            yield return new[] { BahiaMapa.Paso[BahiaMapa.Paso.Length - 1], BahiaMapa.Marisma_Entrada, BahiaMapa.Marisma_Salida, BahiaMapa.Subida_Villa[0] };
            yield return BahiaMapa.Subida_Villa;
            yield return new[] { BahiaMapa.Subida_Villa[BahiaMapa.Subida_Villa.Length - 1], BahiaMapa.Eloy, BahiaMapa.Fuente, BahiaMapa.Bajada_Puerto[0], BahiaMapa.Ronda_Sur[0] };
            yield return BahiaMapa.Ronda_Sur;
            yield return BahiaMapa.Subida_Jardines;
            yield return new[] { BahiaMapa.Subida_Jardines[BahiaMapa.Subida_Jardines.Length - 1], BahiaMapa.Piedra_Jardines, BahiaMapa.Alba };
            yield return new[] { BahiaMapa.Ronda_Sur[BahiaMapa.Ronda_Sur.Length - 1], BahiaMapa.Piedra_Campanario, BahiaMapa.Noa };
            yield return BahiaMapa.Bajada_Puerto;
            yield return new[] { BahiaMapa.Bajada_Puerto[BahiaMapa.Bajada_Puerto.Length - 1], BahiaMapa.Bajamar[0] };
            yield return BahiaMapa.Bajamar;
            yield return new[] { BahiaMapa.Bajamar[BahiaMapa.Bajamar.Length - 1], BahiaMapa.Reja };
            yield return BahiaMapa.Galeria;
            yield return BahiaMapa.Cabo;
            yield return new[] { BahiaMapa.Rampa_Pie, BahiaMapa.Rampa_Inicio };
            yield return new[] { BahiaMapa.Rampa_Inicio, BahiaMapa.Terraza };
        }

        public static List<Vector3> Destinos()
        {
            var r = new List<Vector3>();
            bool Has(string f) => Save.GameState.Has(f);
            if (Has(BahiaIds.GuardianFinal)) r.Add(BahiaMapa.Guardian_Final);
            else if (Has(Quests.Ids.FaroEncendido)) r.Add(BahiaMapa.Guardian_Final);
            else if (Has(BahiaIds.CaboLlegada)) r.Add(BahiaMapa.Terraza);
            else if (Has(BahiaIds.GrietaEncendida)) r.Add(BahiaMapa.Piedra_Cabo);
            else if (Has(BahiaIds.AscuaTomada)) r.Add(BahiaMapa.Grieta);
            else if (Has(BahiaIds.RejaAbierta)) r.Add(BahiaMapa.Reja);
            else if (Has(BahiaIds.RelojMarcha)) r.Add(BahiaMapa.Mural);
            else if (Has(BahiaIds.AguaLlega) && Has(BahiaIds.Cancion)) r.Add(BahiaMapa.Eloy);
            else if (Has(BahiaIds.EloyMet))
            {
                // El medallón apunta a lo que toca ahora, no solo a la persona.
                if (!Has(BahiaIds.AguaLlega))
                    r.Add(!Has(BahiaIds.AlbaMet) ? BahiaMapa.Alba : !Has("alba.cuenta") ? BahiaMapa.Arbol_Rocio : BahiaMapa.Partidor_P1);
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
                    else r.Add(BahiaMapa.Cuerdas);
                }
            }
            else if (Has(BahiaIds.PasoCruzado)) r.Add(BahiaMapa.Eloy);
            else if (Has(BahiaIds.TadeoMet)) r.Add(BahiaMapa.Marisma_Entrada);
            else r.Add(BahiaMapa.Tadeo);
            return r;
        }
    }
}
