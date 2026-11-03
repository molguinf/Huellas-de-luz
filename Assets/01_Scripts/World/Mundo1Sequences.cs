using System.Collections;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Momentos narrativos de principio a fin del Mundo 1: despertar, encendido del faro y cierre.
    /// Los cambios persistentes los aplican las reacciones a banderas; aquí solo va la puesta en escena.
    /// </summary>
    public class Mundo1Sequences : MonoBehaviour
    {
        const string IntroFlag = "intro.vista";

        [SerializeField] GameHUD hud = null;
        [SerializeField] CameraShot[] introShots = null;
        [SerializeField] CameraShot[] guardianShots = null;
        [SerializeField] CameraShot[] lighthouseShots = null;
        [SerializeField] GameObject lanternBeam = null;
        [SerializeField] Light lanternLight = null;
        [SerializeField] float creditsHold = 5f;
        [SerializeField] string menuScene = "Menu_Principal";

        /// <summary>Las pruebas automáticas omiten la puesta en escena larga.</summary>
        public static bool SkipPresentation;

        void Start()
        {
            bool lit = GameState.Has(Ids.FaroEncendido);
            if (lanternBeam != null)
                lanternBeam.SetActive(lit);
            if (lanternLight != null)
                lanternLight.enabled = lit;

            GameState.FlagSet += OnFlag;
            if (!GameState.Has(IntroFlag))
                CinematicDirector.Instance.Enqueue(Intro);
        }

        void OnDestroy() => GameState.FlagSet -= OnFlag;

        void OnFlag(string flag)
        {
            if (flag == Ids.GuardianIntro)
                CinematicDirector.Instance.Enqueue(ShowLighthouse);
            else if (flag == Ids.FaroEncendido)
                CinematicDirector.Instance.Enqueue(LightLighthouse);
            else if (flag == Ids.Completo)
                StartCoroutine(Credits());
        }

        IEnumerator Intro()
        {
            if (SkipPresentation)
            {
                GameState.Set(IntroFlag);
                GameState.Set(Ids.PistaHuellaCielo);
                yield break;
            }

            hud.SetFadeInstant(1f);
            yield return new WaitForSeconds(1f);
            StartCoroutine(hud.ShowTitle("Huellas de luz", "El Faro de las Huellas", 3f));
            yield return new WaitForSeconds(5.5f);
            StartCoroutine(hud.FadeTo(0f, 3f));
            yield return CinematicDirector.Instance.Shots(introShots, true);
            GameState.Set(IntroFlag);
            GameState.Set(Ids.PistaHuellaCielo);
        }

        IEnumerator ShowLighthouse()
        {
            if (SkipPresentation)
                yield break;
            yield return CinematicDirector.Instance.Shots(guardianShots);
        }

        IEnumerator LightLighthouse()
        {
            if (lanternLight != null)
                lanternLight.enabled = true;
            if (lanternBeam != null)
                lanternBeam.SetActive(true);
            if (!SkipPresentation)
            {
                hud.ShowBanner("El faro ha vuelto a arder", 4f);
                yield return CinematicDirector.Instance.Shots(lighthouseShots);
            }
            GameState.Set(Ids.Despedidas);
        }

        IEnumerator Credits()
        {
            AudioDirector.Sfx("restauracion");
            yield return hud.FadeTo(1f, 3f, new Color(1f, 0.96f, 0.86f));
            if (SkipPresentation)
                yield break;
            hud.SetObjective("");
            yield return hud.ShowTitle("Fin del primer mundo", GameState.Has(Ids.Paginas)
                ? "«Quien lea esto: ya sabes lo que tienes que hacer.»"
                : "El camino sigue hacia arriba", creditsHold);
            GameState.Save();
            SceneManager.LoadScene(menuScene);
        }
    }
}
