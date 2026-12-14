using UnityEngine;

namespace HuellasDeLuz.Audio
{
    /// <summary>
    /// Las canciones de fondo del viaje (Assets/05_Audio/Background songs), una por mundo, y la del reencuentro.
    /// El recurso vive en Resources/Huellas/CancionesDelViaje para poder cargarlo desde el juego; las canciones se
    /// importan en «Streaming» y solo se leen cuando suenan.
    /// </summary>
    [CreateAssetMenu(menuName = "Huellas de Luz/Canciones del viaje")]
    public class CancionesDelViaje : ScriptableObject
    {
        public const string Recurso = "Huellas/CancionesDelViaje";

        public AudioClip mundo1, mundo2, mundo3, mundo4, mundo5, reencuentro;
        [Tooltip("Volumen de las canciones de fondo respecto al volumen de música (suaves).")]
        [Range(0f, 1f)] public float volumenFondo = 0.45f;
        [Tooltip("Volumen máximo del reencuentro respecto al volumen de música.")]
        [Range(0f, 1f)] public float volumenReencuentro = 0.7f;

        static CancionesDelViaje cargadas;

        public static CancionesDelViaje Cargar()
        {
            if (cargadas == null)
                cargadas = Resources.Load<CancionesDelViaje>(Recurso);
            return cargadas;
        }

        /// <summary>La canción del mundo n (1 a 5).</summary>
        public AudioClip DelMundo(int n)
        {
            switch (n)
            {
                case 1: return mundo1;
                case 2: return mundo2;
                case 3: return mundo3;
                case 4: return mundo4;
                case 5: return mundo5;
                default: return null;
            }
        }
    }
}
