using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// La canción que orientaba a los recién llegados. Noa recuerda el principio y el carillón de la plaza guarda el final.
    /// Todo se nombra igual en todas partes: cuatro campanas por tamaño (grande, mediana, pequeña, diminuta). La grande
    /// suena grave y la diminuta aguda, y cada nota se ve como una onda de su tamaño: se puede resolver sin sonido.
    /// La partitura del puesto muestra lo que ya se sabe y se enciende nota a nota mientras se toca bien.
    /// </summary>
    public class CancionDeNoa : MonoBehaviour
    {
        public static readonly int[] Melodia = { 0, 1, 2, 3, 0, 1 };
        /// <summary>Lo que recuerda Noa y lo que guarda el carillón.</summary>
        public const int Principio = 3;
        static readonly float[] Tonos = { 0.6f, 0.8f, 1.05f, 1.4f };
        /// <summary>Tamaño relativo de cada campana: el mismo en los peñascos, las cuerdas, el carillón y la partitura.</summary>
        public static readonly float[] Tamanos = { 1f, 0.8f, 0.6f, 0.42f };
        public static readonly string[] Nombres = { "grande", "mediana", "pequeña", "diminuta" };

        public static string Campana(int nota) => "la campana " + Nombres[nota];

        [SerializeField] GameHUD hud = null;
        [SerializeField] Material particulas = null;
        [Tooltip("Las seis marcas de la partitura del puesto, en el orden de la canción.")]
        [SerializeField] Renderer[] partitura = null;
        [Tooltip("Hilos de luz de cada campana, por nota: laten cuando suena su cuerda.")]
        [SerializeField] CuerdaDeLuz[] hilos = null;
        [SerializeField] Transform noa = null;

        static readonly Color Oculta = new Color(0.10f, 0.12f, 0.17f);
        static readonly Color Recordada = new Color(0.42f, 0.56f, 0.86f);
        static readonly Color Sonada = new Color(2.4f, 1.7f, 0.85f);
        static readonly Color Fallo = new Color(0.55f, 0.32f, 0.30f);

        readonly List<int> oidas = new List<int>();
        float ultima;
        int intentosFallidos;
        MaterialPropertyBlock bloque;
        Color[] actual, meta;

        public int Progreso => oidas.Count;
        public int IntentosFallidos => intentosFallidos;

        public static void Sonar(int nota, Vector3 donde, Material material, float volumen = 0.9f)
        {
            AudioDirector.SfxTono("campana", Tonos[nota], volumen);
            Onda(nota, donde, material);
        }

        /// <summary>La onda visible de una nota: cuanto mayor la campana, más ancha y lenta.</summary>
        public static void Onda(int nota, Vector3 donde, Material material, float escala = 1f)
        {
            float radio = (0.9f + Tamanos[nota] * 2.2f) * escala;
            LightBurst.Spawn(donde, new Color(0.7f, 0.82f, 1f), material, burstCount: 18 + nota * 4, speed: radio * 1.5f, size: 0.10f + Tamanos[nota] * 0.08f, lifetime: 0.7f + Tamanos[nota] * 0.5f, radius: 0.2f);
        }

        void Start()
        {
            bloque = new MaterialPropertyBlock();
            int n = partitura != null ? partitura.Length : 0;
            actual = new Color[n];
            meta = new Color[n];
            for (int i = 0; i < n; i++)
                actual[i] = meta[i] = Reposo(i);
            Pintar(true);
        }

        /// <summary>Cómo se ve la marca cuando nadie toca: el principio lo recuerda Noa; el final, solo tras oír el carillón.</summary>
        static Color Reposo(int i)
        {
            if (GameState.Has(BahiaIds.Cancion)) return Sonada * 0.7f;
            if (i < Principio) return GameState.Has(BahiaIds.NoaMet) ? Recordada : Oculta;
            return GameState.Has(BahiaIds.Carillon) ? Recordada : Oculta;
        }

        void Update()
        {
            if (partitura == null)
                return;
            if (oidas.Count > 0 && Time.time - ultima > 9f)
                oidas.Clear();
            for (int i = 0; i < partitura.Length; i++)
            {
                if (i >= oidas.Count && Time.time - ultimoFallo > 0.9f)
                    meta[i] = Reposo(i);
                actual[i] = Color.Lerp(actual[i], meta[i], 1f - Mathf.Exp(-6f * Time.deltaTime));
            }
            Pintar(false);
        }

        float ultimoFallo = -10f;

        void Pintar(bool todo)
        {
            if (partitura == null)
                return;
            for (int i = 0; i < partitura.Length; i++)
            {
                if (partitura[i] == null)
                    continue;
                partitura[i].GetPropertyBlock(bloque);
                bloque.SetColor("_BaseColor", actual[i]);
                bloque.SetColor("_Color", actual[i]);
                partitura[i].SetPropertyBlock(bloque);
            }
        }

        public void Tocar(int nota, Vector3 donde)
        {
            if (GameState.Has(BahiaIds.Cancion))
            {
                // Ya resuelta: se puede seguir tocando por gusto.
                Sonar(nota, donde, particulas);
                return;
            }
            Sonar(nota, donde, particulas);
            if (hilos != null && nota < hilos.Length && hilos[nota] != null)
                hilos[nota].Latir();
            if (Time.time - ultima > 9f)
                oidas.Clear();
            ultima = Time.time;
            oidas.Add(nota);
            for (int i = 0; i < oidas.Count; i++)
                if (oidas[i] != Melodia[i])
                {
                    Equivocada(oidas.Count);
                    oidas.Clear();
                    if (nota == Melodia[0])
                        oidas.Add(nota);
                    break;
                }
            for (int i = 0; i < oidas.Count && partitura != null && i < partitura.Length; i++)
                meta[i] = Sonada;
            if (oidas.Count == Melodia.Length)
                StartCoroutine(Fin());
        }

        /// <summary>Una nota que no toca: la partitura se apaga con un tono mate y, si se repite, Noa ayuda sin dar la solución.</summary>
        void Equivocada(int largo)
        {
            ultimoFallo = Time.time;
            AudioDirector.SfxTono("campana", 0.42f, 0.35f);
            if (partitura != null)
                for (int i = 0; i < partitura.Length; i++)
                    meta[i] = i < largo ? Fallo : Reposo(i);
            if (largo < 2)
                return;
            intentosFallidos++;
            if (noa == null || hud == null || !noa.gameObject.activeInHierarchy)
                return;
            string consejo = null;
            if (intentosFallidos == 2)
                consejo = "Noa: «Despacio. Empieza por la grande, la más grave, y ve subiendo: mediana, pequeña...»";
            else if (intentosFallidos == 3 && !GameState.Has(BahiaIds.Carillon))
                consejo = "Noa: «El final no lo recuerdo. El carillón de la plaza, junto al reloj, lo tocaba cada hora.»";
            else if (intentosFallidos >= 4 && intentosFallidos % 2 == 0)
                consejo = GameState.Has(BahiaIds.Carillon)
                    ? "Noa: «Mira la piedra sobre las cuerdas: el principio es mío, el final es del carillón. Seis notas.»"
                    : "Noa: «Lo que yo recuerdo son tres notas. Las otras tres las guarda el carillón de la plaza.»";
            if (consejo != null)
                hud.ShowToast(consejo, 6f);
        }

        IEnumerator Fin()
        {
            yield return new WaitForSeconds(1.2f);
            AudioDirector.Sfx("restauracion");
            if (hilos != null)
                foreach (CuerdaDeLuz h in hilos)
                    if (h != null)
                        h.Latir();
            GameState.Set(BahiaIds.Cancion);
        }
    }
}
