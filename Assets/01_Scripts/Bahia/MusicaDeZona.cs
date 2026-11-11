using HuellasDeLuz.Audio;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Cada zona tiene su música. En las Galerías hay silencio real.</summary>
    public class MusicaDeZona : MonoBehaviour
    {
        [SerializeField] Vector3[] centros = null;
        [SerializeField] float[] radios = null;
        [SerializeField] string[] temas = null;

        Transform jugador;
        float siguiente;

        /// <summary>Un momento con música propia (el descenso en el viento) la deja sonar hasta que termina.</summary>
        public static bool Pausada;

        void Start() => jugador = GameObject.FindWithTag("Player").transform;

        void Update()
        {
            if (Time.time < siguiente || Pausada)
                return;
            siguiente = Time.time + 1f;
            if (jugador.position.y < -20f)
            {
                AudioDirector.Music("");
                return;
            }
            for (int i = 0; i < centros.Length; i++)
                if ((jugador.position - centros[i]).sqrMagnitude < radios[i] * radios[i])
                {
                    AudioDirector.Music(temas[i]);
                    return;
                }
        }
    }
}
