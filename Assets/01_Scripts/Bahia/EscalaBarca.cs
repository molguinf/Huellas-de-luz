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

        // Sobre la cubierta, que es donde está quien la busca. Se construía 8 m por encima de la barca y nunca quedaba a
        // su alcance: con la marea baja no había forma de subir al muelle (pulido 2026-11-30).
        void Start()
        {
            if (barca != null)
                transform.position = barca.transform.position + Vector3.up * AlturaCubierta;
        }

        const float AlturaCubierta = 0.9f;
    }
}
