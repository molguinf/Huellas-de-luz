using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Un punto de la Bahía que llama la atención mientras hace falta: un brillo suave que se ve de lejos y, si tiene voz,
    /// un sonido que sale de ese sitio cada cierto tiempo. Se enciende cuando el guion lo necesita y se apaga al resolverse.
    /// No es un marcador: es la propia campana, rueda o argolla que reluce.
    /// </summary>
    public class SenalDeInteres : MonoBehaviour
    {
        [Tooltip("Banderas necesarias, separadas por '+'. Vacío: ninguna.")]
        [SerializeField] string requiere = "";
        [Tooltip("Si alguna de estas banderas (separadas por '+') está activa, deja de llamar.")]
        [SerializeField] string prohibe = "";
        [SerializeField] GameObject brillo = null;
        [SerializeField] AudioSource voz = null;
        [SerializeField] float cadaCuanto = 9f;
        [SerializeField] float tono = 1f;
        [Tooltip("Solo suena a esta distancia de la protagonista: no se llena el mapa de ruido.")]
        [SerializeField] float alcance = 90f;

        Transform jugador;
        float siguiente;

        public bool Activa { get; private set; }

        void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                jugador = p.transform;
            siguiente = Time.time + Random.Range(1f, cadaCuanto);
            Actualizar();
        }

        static bool Todas(string lista)
        {
            if (string.IsNullOrEmpty(lista)) return true;
            foreach (string f in lista.Split('+'))
                if (!GameState.Has(f)) return false;
            return true;
        }

        static bool Alguna(string lista)
        {
            if (string.IsNullOrEmpty(lista)) return false;
            foreach (string f in lista.Split('+'))
                if (GameState.Has(f)) return true;
            return false;
        }

        void Actualizar()
        {
            Activa = Todas(requiere) && !Alguna(prohibe);
            if (brillo != null && brillo.activeSelf != Activa)
                brillo.SetActive(Activa);
        }

        void Update()
        {
            Actualizar();
            if (!Activa || voz == null || voz.clip == null || Time.time < siguiente)
                return;
            siguiente = Time.time + cadaCuanto * Random.Range(0.85f, 1.15f);
            if (jugador != null && (jugador.position - transform.position).sqrMagnitude > alcance * alcance)
                return;
            voz.pitch = tono;
            voz.volume = 0.6f * UI.GameSettings.EffectsVolume;
            voz.Play();
        }
    }
}
