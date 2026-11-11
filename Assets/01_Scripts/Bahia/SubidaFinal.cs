using System.Collections;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>La Escalera de luz: al pisarla, la protagonista sube sola hacia el Umbral. El mundo se queda abajo, encendido.</summary>
    public class SubidaFinal : Interactable
    {
        [SerializeField] Vector3[] peldanos = null;
        [SerializeField] float duracion = 16f;

        public override string Prompt => "Subir por la Escalera de luz";

        public override void Interact(PlayerInteractor interactor) => StartCoroutine(Subir(interactor));

        IEnumerator Subir(PlayerInteractor interactor)
        {
            interactor.Suspended = true;
            PlayerController p = interactor.Player;
            float largo = 0f;
            for (int i = 0; i + 1 < peldanos.Length; i++)
                largo += Vector3.Distance(peldanos[i], peldanos[i + 1]);
            float hecho = 0f;
            for (int i = 0; i + 1 < peldanos.Length; i++)
            {
                float tramo = Vector3.Distance(peldanos[i], peldanos[i + 1]);
                for (float t = 0f; t < tramo; t += largo / duracion * Time.deltaTime)
                {
                    p.Teleport(Vector3.Lerp(peldanos[i], peldanos[i + 1], t / tramo), Quaternion.LookRotation(peldanos[i + 1] - peldanos[i], Vector3.up));
                    yield return null;
                }
                hecho += tramo;
            }
            GameState.Set(Ids.Completo);
            GameState.Save();
        }
    }
}
