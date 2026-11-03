using System.Collections;
using HuellasDeLuz.Audio;
using UnityEngine;

namespace HuellasDeLuz.Interaction
{
    /// <summary>Corriente de viento: lleva al protagonista a otro punto sin repetir un recorrido ya superado.</summary>
    public class WindCurrent : Interactable
    {
        [SerializeField] string prompt = "Dejarte llevar por el viento";
        [SerializeField] Transform destination = null;

        public override string Prompt => prompt;

        public override void Interact(PlayerInteractor interactor) => StartCoroutine(Travel(interactor));

        IEnumerator Travel(PlayerInteractor interactor)
        {
            interactor.Suspended = true;
            AudioDirector.Sfx("muros", 0.5f);
            yield return interactor.Hud.FadeTo(1f, 0.6f);
            interactor.Player.Teleport(destination.position, destination.rotation);
            yield return new WaitForSeconds(0.2f);
            yield return interactor.Hud.FadeTo(0f, 0.8f);
            interactor.Suspended = false;
        }
    }
}
