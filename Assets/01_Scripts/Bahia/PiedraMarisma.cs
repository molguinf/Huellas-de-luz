using System.Collections;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Piedra falsa de la marisma: no tiene musgo porque nadie la pisó nunca. Cede bajo el peso y vuelve despacio. Tras cruzar ya no engaña.</summary>
    public class PiedraMarisma : MonoBehaviour
    {
        [SerializeField] float radio = 1.3f;
        [SerializeField] float hundir = 5f;

        Transform jugador;
        PlayerController control;
        Vector3 origen;
        bool cayendo;

        void Start()
        {
            control = FindAnyObjectByType<PlayerController>();
            jugador = control.transform;
            origen = transform.position;
        }

        void Update()
        {
            if (cayendo || GameState.Has(BahiaIds.PasoCruzado))
                return;
            Vector3 d = jugador.position - origen;
            if (d.y < -0.2f || d.y > 0.6f || d.x * d.x + d.z * d.z > radio * radio || !control.IsGrounded)
                return;
            StartCoroutine(Ceder());
        }

        IEnumerator Ceder()
        {
            cayendo = true;
            Audio.AudioDirector.Sfx("error", 0.25f);
            yield return new WaitForSeconds(0.28f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                transform.position = origen + Vector3.down * (hundir * t / 0.8f);
                yield return null;
            }
            yield return new WaitForSeconds(3f);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                transform.position = origen + Vector3.down * (hundir * (1f - t / 3f));
                yield return null;
            }
            transform.position = origen;
            cayendo = false;
        }
    }
}
