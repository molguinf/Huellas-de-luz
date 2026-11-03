using HuellasDeLuz.Audio;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Interaction
{
    /// <summary>
    /// Pista, página u objeto del mundo. Muestra su texto y activa su bandera. Si es consumible desaparece
    /// al usarse y no vuelve a aparecer al cargar; si no, se puede volver a leer.
    /// </summary>
    public class ClueObject : Interactable
    {
        [SerializeField] string readableKey = "";
        [SerializeField] bool consumed = false;
        [SerializeField] string sound = "pista";
        [SerializeField] GameObject visual = null;
        [SerializeField] Material particleMaterial = null;

        Readable data;

        Readable Data => data ??= Mundo1Guion.Readables[readableKey];

        public override string Prompt => Data.Prompt;

        public override bool CanInteract => base.CanInteract && !(consumed && GameState.Has(Data.Flag));

        void Start()
        {
            if (consumed && GameState.Has(Data.Flag))
                SetVisible(false);
        }

        void Update()
        {
            // Las condiciones pueden cumplirse mientras se juega: el objeto solo se ve cuando se puede usar.
            if (visual != null && !string.IsNullOrEmpty(requiresFlag))
                SetVisible(CanInteract);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            AudioDirector.Sfx(sound);
            if (Data.Lines.Length == 0 || interactor.Hud == null)
                Finish();
            else
                interactor.Hud.ShowDialogue(Data.Title, Data.Lines, Finish);
        }

        void Finish()
        {
            GameState.Set(Data.Flag);
            if (!consumed)
                return;
            LightBurst.Spawn(transform.position + Vector3.up * 0.4f, new Color(1f, 0.86f, 0.6f), particleMaterial,
                burstCount: 26, speed: 1.8f, size: 0.16f, lifetime: 1f);
            SetVisible(false);
        }

        void SetVisible(bool visible)
        {
            if (visual != null && visual.activeSelf != visible)
                visual.SetActive(visible);
        }
    }
}
