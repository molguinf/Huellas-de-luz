using System.Collections;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.Interaction;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Espejo del rito: gira en 8 direcciones. Su haz, tenue mientras está apagado, muestra adónde apunta.
    /// Cada dirección se nombra si hay un lugar reconocible en ella, para que el acierto dependa de deducir, no de la puntería.
    /// </summary>
    public class RitualMirror : Interactable
    {
        [SerializeField] LighthouseRitual ritual = null;
        [SerializeField] string displayName = "";
        [SerializeField] int correctStep = 0;
        [SerializeField] int step = 0;
        [SerializeField] Transform head = null;
        [SerializeField] Renderer beam = null;
        [SerializeField] Light beamLight = null;
        [Tooltip("Inclinación del haz (el cuarto espejo apunta al cielo).")]
        [SerializeField] float pitch = 0f;
        [Tooltip("Si tiene puntos, cada paso apunta a ese lugar exacto y no a los ocho rumbos.")]
        [SerializeField] Vector3[] destinos = null;

        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        MaterialPropertyBlock block;
        bool rotating;
        float strength;

        public string DisplayName => displayName;
        public bool Aligned => step == correctStep;
        public int Step => step;
        public int CorrectStep => correctStep;

        string DestinoActual => pitch > 0f
            ? (ritual.EnBahia && ritual.EsHuella(this) && Aligned ? "la constelación del este" : ritual.DescribeSky(step))
            : ritual.DescribeStep(step);

        public override string Prompt => ritual != null && ritual.EnBahia
            ? $"Girar el {displayName} · {DestinoActual}" : $"Girar el {displayName}";
        public override bool CanInteract => base.CanInteract && !rotating && ritual != null && ritual.MirrorsUnlocked(this);

        void Start()
        {
            ApplyRotation(step);
            SetStrength(0.12f);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            step = (step + 1) % Pasos;
            AudioDirector.Sfx("espejo");
            StartCoroutine(Turn());
            interactor.Hud?.ShowToast($"El {displayName} mira hacia {DestinoActual}.", 3f);
            ritual.OnMirrorTurned(this);
        }

        IEnumerator Turn()
        {
            rotating = true;
            Quaternion from = head.rotation;
            Quaternion to = RotationFor(step);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                head.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / 0.5f));
                yield return null;
            }
            head.rotation = to;
            rotating = false;
        }

        int Pasos => destinos != null && destinos.Length > 0 ? destinos.Length : 8;

        Quaternion RotationFor(int s)
        {
            if (ritual != null && ritual.EnBahia && ritual.EsHuella(this) && s == correctStep)
                return Quaternion.LookRotation(IndicacionesFaro.Constelacion - head.position);
            if (destinos != null && destinos.Length > 0)
                return Quaternion.LookRotation(destinos[s] - head.position);
            return Quaternion.Euler(-pitch, s * 45f, 0f);
        }

        void ApplyRotation(int s) => head.rotation = RotationFor(s);

        /// <summary>Fija el espejo en su solución (al cargar una partida con el rito resuelto).</summary>
        public void SnapToSolution()
        {
            step = correctStep;
            ApplyRotation(step);
        }

        public void SetStrength(float value)
        {
            strength = value;
            block ??= new MaterialPropertyBlock();
            if (beam != null)
            {
                beam.GetPropertyBlock(block);
                block.SetFloat(AlphaId, value);
                beam.SetPropertyBlock(block);
            }
            if (beamLight != null)
                beamLight.enabled = value > 0.5f;
        }
    }
}
