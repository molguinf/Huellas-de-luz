using HuellasDeLuz.Interaction;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Una de las cuatro cuerdas del puesto de Noa. Vuelve cuando se suelta su campana en el peñasco.
    /// Se nombra por su campana (grande, mediana, pequeña, diminuta), igual que en el guion, el carillón y la partitura,
    /// y lleva colgando una campanita del mismo tamaño para reconocerla de un vistazo.
    /// </summary>
    public class CuerdaCampana : Interactable
    {
        [SerializeField] CancionDeNoa cancion = null;
        [SerializeField] int nota = 0;
        [SerializeField] GameObject visual = null;
        [Tooltip("Campanita del extremo de la cuerda: se balancea al tirar.")]
        [SerializeField] Transform campanita = null;

        float tirada = -10f;
        Quaternion campanita0;

        /// <summary>La cuerda viene de camino desde su campana: aún no está en el puesto.</summary>
        public bool Esperando { get; set; }
        public int Nota => nota;

        public override string Prompt => $"Tirar de la cuerda de {CancionDeNoa.Campana(nota)}";
        public override bool CanInteract => base.CanInteract && !Esperando;

        void Start()
        {
            if (campanita != null)
                campanita0 = campanita.localRotation;
        }

        void Update()
        {
            if (visual != null && !Esperando && visual.activeSelf != CanInteract)
                visual.SetActive(CanInteract);
            if (campanita != null)
            {
                float t = Time.time - tirada;
                float a = t < 2.5f ? Mathf.Sin(t * 9f) * 25f * Mathf.Exp(-t * 1.6f) : 0f;
                campanita.localRotation = campanita0 * Quaternion.Euler(a, 0f, 0f);
                if (campanita.gameObject.activeSelf != CanInteract)
                    campanita.gameObject.SetActive(CanInteract);
            }
        }

        public override void Interact(PlayerInteractor interactor)
        {
            tirada = Time.time;
            cancion.Tocar(nota, transform.position + Vector3.up * 2f);
        }
    }
}
