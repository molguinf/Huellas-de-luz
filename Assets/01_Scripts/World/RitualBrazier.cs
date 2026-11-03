using HuellasDeLuz.Interaction;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Brasero del rito, unido a un espejo. Encenderlo proyecta la luz de ese espejo.</summary>
    public class RitualBrazier : Interactable
    {
        [SerializeField] LighthouseRitual ritual = null;
        [SerializeField] RitualMirror mirror = null;
        [SerializeField] Light fire = null;
        [SerializeField] GameObject flame = null;

        float intensity;

        public bool IsLit { get; private set; }
        public RitualMirror Mirror => mirror;

        public override string Prompt => $"Encender el brasero del {mirror.DisplayName}";
        public override bool CanInteract => base.CanInteract && !IsLit && ritual != null && ritual.BraziersUnlocked;

        void Awake()
        {
            if (fire != null)
                intensity = fire.intensity;
            SetLit(false);
        }

        void Update()
        {
            if (IsLit && fire != null)
                fire.intensity = intensity * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 5f, transform.position.x));
        }

        public override void Interact(PlayerInteractor interactor) => ritual.OnBrazierLit(this);

        public void SetLit(bool lit)
        {
            IsLit = lit;
            if (fire != null)
                fire.enabled = lit;
            if (flame != null)
                flame.SetActive(lit);
        }
    }
}
