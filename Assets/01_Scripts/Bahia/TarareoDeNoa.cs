using System.Collections;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Noa tararea de verdad el principio de la canción al terminar de hablar con ella: se oyen las tres notas
    /// (grande, mediana, pequeña) y se ven sus ondas sobre ella. Así «grave, media, aguda» no es solo una palabra.
    /// </summary>
    public class TarareoDeNoa : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;
        [SerializeField] Material particulas = null;
        [SerializeField] float distancia = 6f;

        Transform jugador;
        bool hablando;

        public int Tarareos { get; private set; }

        void Start() => jugador = GameObject.FindWithTag("Player")?.transform;

        void Update()
        {
            if (hud == null || jugador == null)
                return;
            bool abierto = hud.IsDialogueOpen && (jugador.position - transform.position).sqrMagnitude < distancia * distancia;
            if (hablando && !hud.IsDialogueOpen && GameState.Has(BahiaIds.NoaMet) && !GameState.Has(BahiaIds.Cancion))
                StartCoroutine(Tararear());
            hablando = abierto;
        }

        IEnumerator Tararear()
        {
            Tarareos++;
            yield return new WaitForSeconds(0.5f);
            hud.ShowToast("Noa tararea el principio: la grande, la mediana, la pequeña.", 4f);
            for (int i = 0; i < CancionDeNoa.Principio; i++)
            {
                CancionDeNoa.Sonar(CancionDeNoa.Melodia[i], transform.position + Vector3.up * 2.2f, particulas, 0.45f);
                yield return new WaitForSeconds(0.9f);
            }
        }
    }
}
