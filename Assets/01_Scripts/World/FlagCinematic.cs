using System.Collections;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Secuencia de cámara que muestra una consecuencia cuando se activa una bandera
    /// (por ejemplo, el tramo del puente del faro que se reconstruye). Solo se reproduce una vez.
    /// </summary>
    public class FlagCinematic : FlagReaction
    {
        [SerializeField] CameraShot[] shots = null;
        [SerializeField] float delay = 1f;
        [SerializeField] string banner = "";

        protected override void ApplyFinal() { }

        protected override void Play()
        {
            if (CinematicDirector.Instance != null && !Mundo1Sequences.SkipPresentation)
                CinematicDirector.Instance.Enqueue(Run);
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(delay);
            if (!string.IsNullOrEmpty(banner))
                CinematicDirector.Instance.Hud.ShowBanner(banner);
            yield return CinematicDirector.Instance.Shots(shots);
        }
    }
}
