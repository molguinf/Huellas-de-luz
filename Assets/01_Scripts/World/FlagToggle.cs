using System.Collections;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Muestra u oculta objetos al activarse una bandera; lo que aparece crece con un ligero rebote.</summary>
    public class FlagToggle : FlagReaction
    {
        [SerializeField] GameObject[] show = null;
        [SerializeField] GameObject[] hide = null;
        [SerializeField] float delay = 0f;
        [SerializeField] bool animate = true;

        protected override void ApplyInitial()
        {
            SetAll(show, false);
            SetAll(hide, true);
        }

        protected override void ApplyFinal()
        {
            SetAll(show, true);
            SetAll(hide, false);
        }

        protected override void Play()
        {
            if (animate)
                StartCoroutine(Reveal());
            else
                ApplyFinal();
        }

        IEnumerator Reveal()
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);
            SetAll(hide, false);
            if (show == null)
                yield break;
            var scales = new Vector3[show.Length];
            for (int i = 0; i < show.Length; i++)
            {
                if (show[i] == null)
                    continue;
                scales[i] = show[i].transform.localScale;
                show[i].transform.localScale = Vector3.zero;
                show[i].SetActive(true);
            }
            const float time = 0.9f;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                float e = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f);
                for (int i = 0; i < show.Length; i++)
                    if (show[i] != null)
                        show[i].transform.localScale = scales[i] * e;
                yield return null;
            }
            for (int i = 0; i < show.Length; i++)
                if (show[i] != null)
                    show[i].transform.localScale = scales[i];
        }

        static void SetAll(GameObject[] objects, bool active)
        {
            if (objects == null)
                return;
            foreach (GameObject go in objects)
                if (go != null)
                    go.SetActive(active);
        }
    }
}
