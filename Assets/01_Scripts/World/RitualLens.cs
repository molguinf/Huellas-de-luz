using HuellasDeLuz.Interaction;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Lente del faro: con las tres luces alineadas, se enciende al reunir la cuarta.</summary>
    public class RitualLens : Interactable
    {
        [SerializeField] LighthouseRitual ritual = null;

        public override string Prompt => "Encender la lente del faro";
        public override bool CanInteract => base.CanInteract && ritual != null;

        public override void Interact(PlayerInteractor interactor) => ritual.TryLightLens();
    }
}
