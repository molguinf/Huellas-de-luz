using System.Collections;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Desplaza y gira un objeto entre dos estados (puertas, muros, estructuras que cambian).</summary>
    public class FlagMover : FlagReaction
    {
        [SerializeField] Transform target = null;
        [SerializeField] Vector3 offset = Vector3.zero;
        [SerializeField] Vector3 rotation = Vector3.zero;
        [SerializeField] float duration = 3f;
        [SerializeField] float delay = 0f;
        [SerializeField] string sound = "muros";

        Vector3 startPosition;
        Quaternion startRotation;

        protected override void ApplyInitial()
        {
            if (target == null)
                target = transform;
            startPosition = target.position;
            startRotation = target.rotation;
        }

        protected override void ApplyFinal()
        {
            target.SetPositionAndRotation(startPosition + offset, startRotation * Quaternion.Euler(rotation));
        }

        protected override void Play() => StartCoroutine(Run());

        IEnumerator Run()
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);
            Audio.AudioDirector.Sfx(sound);
            Quaternion end = startRotation * Quaternion.Euler(rotation);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                target.SetPositionAndRotation(Vector3.Lerp(startPosition, startPosition + offset, k), Quaternion.Slerp(startRotation, end, k));
                yield return null;
            }
            ApplyFinal();
        }
    }
}
