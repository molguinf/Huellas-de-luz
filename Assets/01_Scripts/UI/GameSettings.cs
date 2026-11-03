using System;
using UnityEngine;

namespace HuellasDeLuz.UI
{
    /// <summary>Opciones del jugador, conservadas entre sesiones.</summary>
    public static class GameSettings
    {
        const string MusicKey = "opciones.musica", EffectsKey = "opciones.efectos", SensitivityKey = "opciones.sensibilidad";

        public static event Action Changed;

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, 0.6f);
            set => Store(MusicKey, value);
        }

        public static float EffectsVolume
        {
            get => PlayerPrefs.GetFloat(EffectsKey, 0.85f);
            set => Store(EffectsKey, value);
        }

        /// <summary>Multiplicador de la sensibilidad del ratón (1 = valor por defecto).</summary>
        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
            set => Store(SensitivityKey, value);
        }

        static void Store(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
