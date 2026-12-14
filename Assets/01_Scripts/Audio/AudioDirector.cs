using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.UI;
using UnityEngine;

namespace HuellasDeLuz.Audio
{
    /// <summary>
    /// Audio del juego: música con fundido cruzado por zona, viento de fondo y efectos por nombre.
    /// Todo el audio es original, sintetizado con Tools/Audio.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        [Serializable]
        public class NamedClip
        {
            public string name;
            public AudioClip clip;
        }

        public static AudioDirector Instance { get; private set; }

        [SerializeField] NamedClip[] clips = null;
        [SerializeField] float crossfade = 4f;
        [SerializeField] float windVolume = 0.35f;

        AudioSource musicA, musicB, wind, sfx;
        bool usingA;
        string currentMusic;
        Dictionary<string, AudioClip> byName;
        Coroutine fade;
        float musicLevel;
        readonly Dictionary<string, float> factores = new Dictionary<string, float>();
        static string fondo;

        /// <summary>Volumen de la música que suena: el de las opciones por el de la canción (las de fondo, suaves).</summary>
        float Nivel => musicLevel * (currentMusic != null && factores.TryGetValue(currentMusic, out float f) ? f : 1f);

        /// <summary>
        /// La canción de fondo del mundo (Assets/05_Audio/Background songs), si ya suena. Mientras está puesta, los
        /// cambios de música por zona o por momento no la sustituyen: la canción sigue.
        /// </summary>
        public static string Fondo => fondo;

        public static void PonerFondo(string clave, AudioClip clip, float volumen)
        {
            if (Instance == null || clip == null)
                return;
            Instance.byName[clave] = clip;
            Instance.factores[clave] = volumen;
            fondo = clave;
            Instance.SwitchMusic(clave);
        }

        /// <summary>Quita la canción de fondo; con «callar», la música se apaga con un fundido.</summary>
        public static void QuitarFondo(bool callar)
        {
            fondo = null;
            if (callar && Instance != null)
                Instance.Callar();
        }

        void Callar()
        {
            currentMusic = null;
            if (fade != null)
                StopCoroutine(fade);
            AudioSource sonando = usingA ? musicA : musicB;
            AudioSource otra = usingA ? musicB : musicA;
            otra.Stop();
            fade = StartCoroutine(Crossfade(sonando, null));
        }

        void Awake()
        {
            Instance = this;
            byName = new Dictionary<string, AudioClip>();
            if (clips != null)
                foreach (NamedClip c in clips)
                    if (c.clip != null)
                        byName[c.name] = c.clip;

            musicA = NewSource(true);
            musicB = NewSource(true);
            wind = NewSource(true);
            sfx = NewSource(false);
            if (byName.TryGetValue("viento", out AudioClip w))
            {
                wind.clip = w;
                wind.Play();
            }
            ApplyVolumes();
            GameSettings.Changed += ApplyVolumes;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= ApplyVolumes;
            if (Instance == this)
                Instance = null;
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        void ApplyVolumes()
        {
            wind.volume = windVolume * GameSettings.EffectsVolume;
            sfx.volume = GameSettings.EffectsVolume;
            musicLevel = GameSettings.MusicVolume;
            if (fade == null)
            {
                float nivel = currentMusic != null ? Nivel : 0f;
                musicA.volume = usingA ? nivel : 0f;
                musicB.volume = usingA ? 0f : nivel;
            }
        }

        /// <summary>
        /// Efectos comunes de la Bahía (pasos, voces, pistas, checkpoints, errores, Cuaderno) en cualquier escena que no
        /// traiga su propio director de audio: El Rescoldo y los mundos siguientes. Sin música ni viento: cada mundo pone los suyos.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= AlCargar;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += AlCargar;
        }

        static readonly (string nombre, string archivo)[] Comunes =
        {
            ("paso_a", "Sfx_Paso_A"), ("paso_b", "Sfx_Paso_B"), ("voz", "Sfx_Voz"), ("pista", "Sfx_Pista"),
            ("checkpoint", "Sfx_Checkpoint"), ("error", "Sfx_Error"), ("hojas", "Sfx_Hojas"),
        };

        static void AlCargar(UnityEngine.SceneManagement.Scene escena, UnityEngine.SceneManagement.LoadSceneMode modo)
        {
            if (Instance == null)
                new GameObject("Audio_Comun").AddComponent<AudioDirector>();
            foreach (var (nombre, archivo) in Comunes)
                if (!Instance.byName.ContainsKey(nombre))
                {
                    AudioClip clip = Resources.Load<AudioClip>("Huellas/Sonidos/" + archivo);
                    if (clip != null)
                        Instance.byName[nombre] = clip;
                }
        }

        public static void Sfx(string name, float volume = 1f)
        {
            if (Instance != null && Instance.byName.TryGetValue(name, out AudioClip clip))
                Instance.sfx.PlayOneShot(clip, volume);
        }

        /// <summary>Efecto a otro tono: la misma campana da las cuatro notas de la canción.</summary>
        public static void SfxTono(string name, float pitch, float volume = 1f)
        {
            if (Instance == null || !Instance.byName.TryGetValue(name, out AudioClip clip))
                return;
            var go = new GameObject("Nota");
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.pitch = pitch;
            source.volume = volume * GameSettings.EffectsVolume;
            source.Play();
            Destroy(go, clip.length / Mathf.Max(pitch, 0.1f) + 0.2f);
        }

        /// <summary>Nombre de la música que suena ahora, para volver a ella después de un momento especial.</summary>
        public static string MusicaActual => Instance != null ? Instance.currentMusic : null;

        public static void Music(string name)
        {
            if (Instance == null)
                return;
            // Con la canción del mundo puesta, ningún tema de zona la corta.
            Instance.SwitchMusic(fondo ?? name);
        }

        void SwitchMusic(string name)
        {
            if (name == currentMusic || !byName.TryGetValue(name ?? "", out AudioClip clip))
                return;
            currentMusic = name;
            AudioSource next = usingA ? musicB : musicA;
            AudioSource previous = usingA ? musicA : musicB;
            usingA = !usingA;
            next.clip = clip;
            next.volume = 0f;
            next.Play();
            if (fade != null)
                StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(previous, next));
        }

        IEnumerator Crossfade(AudioSource from, AudioSource to)
        {
            float start = from.volume;
            for (float t = 0f; t < crossfade; t += Time.unscaledDeltaTime)
            {
                float k = t / crossfade;
                from.volume = start * (1f - k);
                if (to != null)
                    to.volume = Nivel * k;
                yield return null;
            }
            from.Stop();
            if (to != null)
                to.volume = Nivel;
            fade = null;
        }
    }
}
