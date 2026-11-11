using HuellasDeLuz.Audio;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// El árbol de Rocío vuelve a la vida cuando su poza se llena y desborda hacia el resto del jardín.
    /// Las hojas brotan rama por rama, en el orden en que crecieron las ramas, al ritmo con que sube el agua.
    /// Si el agua se retira antes de llegar a su destino, las hojas vuelven a recogerse.
    /// </summary>
    public class ArbolQueRevive : MonoBehaviour
    {
        [SerializeField] RedDeAgua red = null;
        [Tooltip("Ramilletes de hojas, en el orden en que brotan.")]
        [SerializeField] Transform[] ramilletes = null;
        [SerializeField] float duracion = 9f;
        [Tooltip("Parte del tiempo que tarda cada ramillete en abrirse.")]
        [SerializeField] float apertura = 0.18f;

        Vector3[] escalas;
        float progreso;
        int abiertos;

        public float Progreso => progreso;

        void Start()
        {
            escalas = new Vector3[ramilletes.Length];
            for (int i = 0; i < ramilletes.Length; i++)
                escalas[i] = ramilletes[i].localScale;
            progreso = GameState.Has(BahiaIds.AguaLlega) ? 1f : 0f;
            Aplicar();
        }

        void Update()
        {
            bool vivo = red.Resuelto || (red.RutaCompleta && red.Nivel(RedDeAgua.Poza) > 0.97f);
            float objetivo = vivo ? 1f : 0f;
            if (Mathf.Approximately(progreso, objetivo))
                return;
            progreso = Mathf.MoveTowards(progreso, objetivo, Time.deltaTime / (vivo ? duracion : duracion * 0.5f));
            Aplicar();
        }

        void Aplicar()
        {
            int n = ramilletes.Length;
            int ahora = 0;
            for (int i = 0; i < n; i++)
            {
                float inicio = n > 1 ? i / (float)(n - 1) * (1f - apertura) : 0f;
                float k = Mathf.Clamp01((progreso - inicio) / apertura);
                bool visible = k > 0f;
                if (ramilletes[i].gameObject.activeSelf != visible)
                    ramilletes[i].gameObject.SetActive(visible);
                if (!visible)
                    continue;
                ahora++;
                // Brote con un pequeño rebote: crece, se pasa un poco y se asienta.
                float e = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f);
                ramilletes[i].localScale = escalas[i] * e;
            }
            // Un susurro de hojas cada pocas ramas que se abren.
            if (ahora > abiertos && ahora % 6 == 1 && Time.timeSinceLevelLoad > 1f)
                AudioDirector.Sfx("hojas", 0.5f);
            abiertos = ahora;
        }
    }
}
