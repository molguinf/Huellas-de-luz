using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Acción de un solo uso sobre un objeto del mundo: activa su bandera y lo cuenta.</summary>
    public class AccionSimple : Interactable
    {
        [SerializeField] string texto = "";
        [SerializeField] string bandera = "";
        [SerializeField] string aviso = "";
        [SerializeField] string sonido = "pista";
        [SerializeField] float tono = 1f;

        public override string Prompt => texto;
        public override bool CanInteract => base.CanInteract && !GameState.Has(bandera);

        public override void Interact(PlayerInteractor interactor)
        {
            AudioDirector.SfxTono(sonido, tono, 0.9f);
            GameState.Set(bandera);
            if (!string.IsNullOrEmpty(aviso))
                interactor.Hud.ShowToast(aviso, 3.5f);
        }
    }
}
