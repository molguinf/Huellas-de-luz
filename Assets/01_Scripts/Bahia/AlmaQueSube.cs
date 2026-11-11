using System.Collections;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Verla partir es la recompensa: el alma se eleva despacio con el viento y se pierde en el cielo.</summary>
    public class AlmaQueSube : FlagReaction
    {
        [SerializeField] float altura = 90f;
        [SerializeField] float duracion = 16f;
        [SerializeField] float espera = 1.5f;

        protected override void ApplyFinal() => gameObject.SetActive(false);

        protected override void Play() => StartCoroutine(Subir());

        IEnumerator Subir()
        {
            yield return new WaitForSeconds(espera);
            Vector3 a = transform.position;
            Audio.AudioDirector.Sfx("restauracion", 0.5f);
            for (float t = 0f; t < duracion; t += Time.deltaTime)
            {
                float k = t / duracion;
                transform.position = a + new Vector3(Mathf.Sin(k * 5f) * 3f, altura * k * k, Mathf.Cos(k * 4f) * 2f);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
