using System.Collections;
using HuellasDeLuz.Interaction;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Acertijo de las tres luces: los pedestales deben despertarse en el orden indicado.
    /// Un error apaga los símbolos encendidos y permite reintentar. Al resolverse se activa la
    /// restauración del mundo una sola vez; después los pedestales ya no aceptan interacción.
    /// </summary>
    public class LightOrderPuzzle : MonoBehaviour
    {
        [SerializeField] SymbolPedestal[] correctOrder = null;
        [SerializeField] WorldRestoration restoration = null;
        [SerializeField] GameHUD hud = null;
        [SerializeField] AudioSource audioSource = null;
        [SerializeField] Material particleMaterial = null;
        [Tooltip("Secuencia opcional tras la restauración (cámara y cambio de las islas).")]
        [SerializeField] RouteShiftCinematic followUp = null;

        [Header("Textos")]
        [SerializeField] string solvedMessage = "La luz ha regresado a este lugar";
        [SerializeField] string solvedObjective = "Cruza el puente de luz y sigue el camino";
        [SerializeField] string hintAfterFailures = "Pista: primero la noche, después el calor y al final el camino.";

        int progress;
        int failures;
        bool busy;

        public bool IsSolved { get; private set; }
        public bool AcceptsInput => !IsSolved && !busy;

        public void Activate(SymbolPedestal pedestal)
        {
            if (!AcceptsInput || pedestal == null || pedestal.IsLit || correctOrder == null || correctOrder.Length == 0)
                return;

            if (pedestal == correctOrder[progress])
            {
                pedestal.SetLit(true);
                progress++;
                PlaySound(ProceduralSfx.Chime(progress - 1));
                LightBurst.Spawn(pedestal.GlowPosition, pedestal.GlowColor, particleMaterial,
                    burstCount: 45, speed: 2.5f, size: 0.22f, lifetime: 1.4f);
                hud?.ShowToast($"La {pedestal.DisplayName} despierta   ({progress}/{correctOrder.Length})");

                if (progress == correctOrder.Length)
                    StartCoroutine(Solve());
            }
            else
            {
                StartCoroutine(Fail(pedestal));
            }
        }

        IEnumerator Fail(SymbolPedestal wrong)
        {
            busy = true;
            failures++;
            wrong.FlashError();
            PlaySound(ProceduralSfx.Error());

            string message = progress == 0
                ? "El símbolo no responde… Recuerda las palabras del guardián."
                : "Ese no era el orden. Las luces vuelven a apagarse.";
            if (failures >= 2)
                message += "\n" + hintAfterFailures;
            hud?.ShowToast(message, 3.2f);

            yield return new WaitForSeconds(0.9f);
            foreach (SymbolPedestal pedestal in correctOrder)
                pedestal.SetLit(false);
            progress = 0;
            busy = false;
        }

        IEnumerator Solve()
        {
            IsSolved = true;
            if (followUp != null)
                followUp.LockPlayer();
            yield return new WaitForSeconds(0.9f);
            if (restoration != null)
                restoration.Play();
            yield return new WaitForSeconds(1.6f);
            hud?.ShowBanner(solvedMessage, 3.5f);

            if (followUp != null)
            {
                yield return new WaitForSeconds(2f);
                yield return followUp.Play(); // la secuencia fija el objetivo siguiente
                yield break;
            }
            yield return new WaitForSeconds(4.5f);
            hud?.SetObjective(solvedObjective);
        }

        void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }
    }
}
