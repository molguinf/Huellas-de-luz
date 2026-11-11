using HuellasDeLuz.Interaction;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Una de las cuatro cuerdas del puesto de Noa. Vuelve cuando se suelta su campana en el peñasco.</summary>
    public class CuerdaCampana : Interactable
    {
        static readonly string[] Nombres = { "la cuerda gruesa", "la cuerda mediana", "la cuerda fina", "la cuerda más fina" };

        [SerializeField] CancionDeNoa cancion = null;
        [SerializeField] int nota = 0;
        [SerializeField] GameObject visual = null;

        /// <summary>La cuerda viene de camino desde su campana: aún no está en el puesto.</summary>
        public bool Esperando { get; set; }

        public override string Prompt => $"Tirar de {Nombres[nota]}";
        public override bool CanInteract => base.CanInteract && !Esperando;

        void Update()
        {
            if (visual != null && !Esperando && visual.activeSelf != CanInteract)
                visual.SetActive(CanInteract);
        }

        public override void Interact(PlayerInteractor interactor) => cancion.Tocar(nota, transform.position + Vector3.up * 2f);
    }
}
