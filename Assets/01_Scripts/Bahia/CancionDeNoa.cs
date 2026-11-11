using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// La canción que orientaba a los recién llegados. Noa recuerda el principio y el carillón de la plaza guarda el final.
    /// Cada nota también se ve como una onda de tamaño distinto: se puede resolver sin sonido.
    /// </summary>
    public class CancionDeNoa : MonoBehaviour
    {
        public static readonly int[] Melodia = { 0, 1, 2, 3, 0, 1 };
        static readonly float[] Tonos = { 0.6f, 0.8f, 1.05f, 1.4f };

        [SerializeField] GameHUD hud = null;
        [SerializeField] Material particulas = null;

        readonly List<int> oidas = new List<int>();
        float ultima;

        public int Progreso => oidas.Count;

        public static void Sonar(int nota, Vector3 donde, Material material, float volumen = 0.9f)
        {
            AudioDirector.SfxTono("campana", Tonos[nota], volumen);
            float radio = 2.6f - nota * 0.55f;
            LightBurst.Spawn(donde, new Color(0.7f, 0.82f, 1f), material, burstCount: 26, speed: radio * 1.6f, size: 0.13f, lifetime: 0.9f, radius: 0.2f);
        }

        public void Tocar(int nota, Vector3 donde)
        {
            if (GameState.Has(BahiaIds.Cancion))
                return;
            Sonar(nota, donde, particulas);
            if (Time.time - ultima > 9f)
                oidas.Clear();
            ultima = Time.time;
            oidas.Add(nota);
            for (int i = 0; i < oidas.Count; i++)
                if (oidas[i] != Melodia[i])
                {
                    oidas.Clear();
                    if (nota == Melodia[0])
                        oidas.Add(nota);
                    return;
                }
            if (oidas.Count == Melodia.Length)
                StartCoroutine(Fin());
        }

        IEnumerator Fin()
        {
            yield return new WaitForSeconds(1.2f);
            AudioDirector.Sfx("restauracion");
            hud.ShowBanner("La canción vuelve a oírse en toda la bahía", 4f);
            GameState.Set(BahiaIds.Cancion);
        }
    }
}
