using HuellasDeLuz.Interaction;
using UnityEngine;

namespace HuellasDeLuz.World
{
    public enum LightSymbol { Luna, Llama, Estrella }

    /// <summary>
    /// Pedestal con un símbolo que el jugador despierta pulsando E. El orden lo valida LightOrderPuzzle.
    /// Estados visuales: dormido (brillo tenue), enfocado (algo más de brillo), despierto (luz, haz y símbolo flotando)
    /// y error (destello rojizo).
    /// </summary>
    public class SymbolPedestal : Interactable
    {
        [SerializeField] LightSymbol symbol = LightSymbol.Luna;
        [Tooltip("Nombre en minúscula usado en los textos: «luna», «llama», «estrella».")]
        [SerializeField] string displayName = "luna";
        [SerializeField] LightOrderPuzzle puzzle = null;

        [Header("Visual")]
        [SerializeField] Renderer[] glowRenderers = null;
        [SerializeField] Light glowLight = null;
        [SerializeField] Transform beamPivot = null;
        [SerializeField] Transform symbolRoot = null;
        [SerializeField] Color glowColor = Color.white;
        [SerializeField] Color errorColor = new Color(1f, 0.22f, 0.15f);
        [SerializeField] float dormantGlow = 0.15f;
        [SerializeField] float focusedGlow = 0.7f;
        [SerializeField] float litGlow = 4f;
        [SerializeField] float lightIntensity = 3f;
        [SerializeField] float beamHeight = 3.5f;

        Material[] materials;
        Vector3 symbolBasePosition;
        float glow, lightLevel, beam, errorTimer;
        bool focused;

        public bool IsLit { get; private set; }
        public LightSymbol Symbol => symbol;
        public string DisplayName => displayName;
        public Color GlowColor => glowColor;
        public Vector3 GlowPosition => symbolRoot != null ? symbolRoot.position : transform.position + Vector3.up * 1.8f;

        public override string Prompt => $"Despertar el símbolo de la {displayName}";
        public override bool CanInteract => !IsLit && puzzle != null && puzzle.AcceptsInput;
        public override void Interact(PlayerInteractor interactor) => puzzle.Activate(this);
        public override void SetFocused(bool value) => focused = value;

        void Awake()
        {
            int count = glowRenderers != null ? glowRenderers.Length : 0;
            materials = new Material[count];
            for (int i = 0; i < count; i++)
                materials[i] = glowRenderers[i].material; // instancia propia: no modifica el material del proyecto

            if (symbolRoot != null)
                symbolBasePosition = symbolRoot.localPosition;
            if (beamPivot != null)
                beamPivot.localScale = new Vector3(1f, 0f, 1f);
            if (glowLight != null)
                glowLight.intensity = 0f;

            glow = dormantGlow;
            ApplyEmission(glowColor * glow);
        }

        public void SetLit(bool lit) => IsLit = lit;

        public void FlashError() => errorTimer = 0.8f;

        void Update()
        {
            float dt = Time.deltaTime;
            errorTimer = Mathf.Max(0f, errorTimer - dt);
            bool error = errorTimer > 0f;

            float targetGlow = error ? 2.5f : IsLit ? litGlow : focused ? focusedGlow : dormantGlow;
            glow = Mathf.MoveTowards(glow, targetGlow, dt * 8f);
            Color color = error ? errorColor : glowColor;
            ApplyEmission(color * glow);

            float targetLight = IsLit ? 1f : error ? 0.6f : 0f;
            lightLevel = Mathf.MoveTowards(lightLevel, targetLight, dt * 3f);
            if (glowLight != null)
            {
                glowLight.intensity = lightLevel * lightIntensity;
                glowLight.color = color;
            }

            beam = Mathf.MoveTowards(beam, IsLit ? 1f : 0f, dt * 1.5f);
            if (beamPivot != null)
                beamPivot.localScale = new Vector3(1f, beam * beamHeight, 1f);

            if (symbolRoot != null)
            {
                float lift = IsLit ? 0.08f + Mathf.Sin(Time.time * 2f) * 0.05f : 0f;
                symbolRoot.localPosition = Vector3.Lerp(symbolRoot.localPosition, symbolBasePosition + Vector3.up * lift, dt * 4f);
            }
        }

        void ApplyEmission(Color emission)
        {
            for (int i = 0; i < materials.Length; i++)
                materials[i].SetColor("_EmissionColor", emission);
        }
    }
}
