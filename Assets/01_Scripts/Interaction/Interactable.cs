using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Interaction
{
    /// <summary>
    /// Base de todo objeto o personaje con el que el protagonista puede interactuar pulsando E.
    /// Los interactuables activos se registran solos para que PlayerInteractor los encuentre sin búsquedas físicas.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> active = new List<Interactable>();
        public static IReadOnlyList<Interactable> Active => active;

        [SerializeField] protected float interactionRadius = 2f;
        [Tooltip("Punto desde el que se mide la distancia. Si está vacío se usa la posición del objeto.")]
        [SerializeField] Transform interactionPoint = null;
        [Tooltip("Bandera necesaria para poder interactuar (vacío: ninguna).")]
        [SerializeField] protected string requiresFlag = "";
        [Tooltip("Si esta bandera está activa ya no se puede interactuar (vacío: ninguna).")]
        [SerializeField] protected string forbidsFlag = "";

        public float InteractionRadius => interactionRadius;
        public Vector3 InteractionPosition => interactionPoint != null ? interactionPoint.position : transform.position;

        /// <summary>Texto de la acción, sin la tecla (por ejemplo «Hablar con el guardián»).</summary>
        public abstract string Prompt { get; }
        public virtual bool CanInteract =>
            (string.IsNullOrEmpty(requiresFlag) || Save.GameState.Has(requiresFlag))
            && (string.IsNullOrEmpty(forbidsFlag) || !Save.GameState.Has(forbidsFlag));
        public abstract void Interact(PlayerInteractor interactor);
        public virtual void SetFocused(bool focused) { }

        protected virtual void OnEnable() => active.Add(this);
        protected virtual void OnDisable() => active.Remove(this);
    }
}
