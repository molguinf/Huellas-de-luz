using System.Collections;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Carillón de la plaza: cuatro campanillas con los mismos tamaños que las campanas de Noa. Guarda el final de la
    /// canción. Mientras Noa busca ese final, el carillón brilla un poco y deja escapar una nota de vez en cuando,
    /// para que se le oiga desde la plaza. Al tocarlo, cada campanilla se ilumina y suena en su orden.
    /// </summary>
    public class Carillon : Interactable
    {
        [SerializeField] Material particulas = null;
        [SerializeField] Transform[] campanillas = null;
        [Tooltip("Brillo que lo señala mientras hace falta.")]
        [SerializeField] GameObject brillo = null;
        [SerializeField] AudioSource voz = null;
        [SerializeField] float cadaCuanto = 11f;

        bool sonando;
        float siguiente;

        public override string Prompt => "Tocar el carillón";
        public override bool CanInteract => base.CanInteract && !sonando;

        /// <summary>Hace falta su final: Noa ya lo ha pedido y aún no se ha oído.</summary>
        public bool Llama => GameState.Has(BahiaIds.NoaMet) && !GameState.Has(BahiaIds.Carillon) && !GameState.Has(BahiaIds.Cancion);

        void Update()
        {
            bool llama = Llama;
            if (brillo != null && brillo.activeSelf != llama)
                brillo.SetActive(llama);
            if (!llama || sonando || voz == null || voz.clip == null || Time.time < siguiente)
                return;
            // Una nota suelta, de una campanilla al azar: se oye antes de verse.
            siguiente = Time.time + cadaCuanto;
            int n = Random.Range(0, 4);
            voz.pitch = new[] { 0.6f, 0.8f, 1.05f, 1.4f }[n];
            voz.volume = 0.55f * UI.GameSettings.EffectsVolume;
            voz.Play();
            if (campanillas != null && n < campanillas.Length)
                CancionDeNoa.Onda(n, campanillas[n].position, particulas, 0.5f);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (!sonando)
                StartCoroutine(Sonar(interactor));
        }

        IEnumerator Sonar(PlayerInteractor interactor)
        {
            sonando = true;
            bool primera = !GameState.Has(BahiaIds.Carillon);
            int[] m = CancionDeNoa.Melodia;
            yield return new WaitForSeconds(0.3f);
            for (int i = CancionDeNoa.Principio; i < m.Length; i++)
            {
                Transform c = campanillas[m[i]];
                CancionDeNoa.Sonar(m[i], c.position, particulas, 0.7f);
                StartCoroutine(Mecer(c));
                yield return new WaitForSeconds(0.95f);
            }
            GameState.Set(BahiaIds.Carillon);
            if (primera && interactor != null && interactor.Hud != null)
                interactor.Hud.ShowToast(GameState.Has(BahiaIds.NoaMet)
                    ? "Es el final de la canción de Noa. Lo has apuntado en el cuaderno."
                    : "Tres notas que suenan a final de algo. Lo has apuntado en el cuaderno.", 5f);
            sonando = false;
        }

        static IEnumerator Mecer(Transform c)
        {
            Quaternion r0 = c.localRotation;
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                c.localRotation = r0 * Quaternion.Euler(Mathf.Sin(t * 10f) * 18f * Mathf.Exp(-t * 2f), 0f, 0f);
                yield return null;
            }
            c.localRotation = r0;
        }
    }
}
