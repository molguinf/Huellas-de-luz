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
                musicA.volume = usingA ? musicLevel : 0f;
                musicB.volume = usingA ? 0f : musicLevel;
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
            if (Instance != null)
                Instance.SwitchMusic(name);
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
                to.volume = musicLevel * k;
                yield return null;
            }
            from.Stop();
            to.volume = musicLevel;
            fade = null;
        }
    }
}
