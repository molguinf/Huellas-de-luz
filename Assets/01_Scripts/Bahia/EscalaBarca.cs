using HuellasDeLuz.Interaction;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Escala de la dársena: nadie se queda atrapado en la barca cuando bajan las nubes.</summary>
    public class EscalaBarca : Interactable
    {
        [SerializeField] PlataformaMarea barca = null;
        [SerializeField] Transform arriba = null;

        public override string Prompt => "Subir por la escala";
        public override bool CanInteract => base.CanInteract && barca.JugadorEncima && MareaDeNubes.Instancia != null && MareaDeNubes.Instancia.Nivel < -2f;

        public override void Interact(PlayerInteractor interactor) => interactor.Player.Teleport(arriba.position, arriba.rotation);
    }
}
