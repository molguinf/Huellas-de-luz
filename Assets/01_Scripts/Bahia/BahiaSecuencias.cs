using System.Collections;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Momentos narrativos de la Bahía: despertar, cascadas, reloj, faro y cierre.
    /// Los cambios persistentes los aplican las reacciones a banderas; aquí solo va la puesta en escena.
    /// </summary>
    public class BahiaSecuencias : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;
        [SerializeField] CameraShot[] intro = null;
        [SerializeField] CameraShot[] cascadas = null;
        [SerializeField] CameraShot[] marea = null;
        [SerializeField] CameraShot[] faro = null;
        [SerializeField] CameraShot[] escalera = null;
        [SerializeField] GameObject haz = null;
        [SerializeField] string escenaMenu = "Menu_Principal";
        [SerializeField] PlayerInteractor interactor = null;

        void Start()
        {
            bool encendido = GameState.Has(Ids.FaroEncendido);
            if (haz != null)
                haz.SetActive(encendido);
            if (encendido)
                MareaDeNubes.Instancia.EncenderFaro(true);
            GameState.FlagSet += AlMarcar;
            if (!GameState.Has(BahiaIds.Intro))
                CinematicDirector.Instance.Enqueue(Despertar);
            AudioDirector.Music(MusicaInicial());
        }

        static string MusicaInicial()
        {
            if (GameState.Has(Ids.FaroEncendido)) return "faro";
            if (GameState.Has(BahiaIds.RelojMarcha)) return "restaurado";
            return "despertar";
        }

        void OnDestroy() => GameState.FlagSet -= AlMarcar;

        void AlMarcar(string bandera)
        {
            switch (bandera)
            {
                case BahiaIds.AguaLlega: CinematicDirector.Instance.Enqueue(() => Plano(cascadas)); break;
                case BahiaIds.RelojMarcha: CinematicDirector.Instance.Enqueue(Marcha); break;
                case Ids.FaroEncendido: CinematicDirector.Instance.Enqueue(Encender); break;
                case BahiaIds.EscaleraAbierta: CinematicDirector.Instance.Enqueue(() => Plano(escalera)); break;
                case Ids.Completo: StartCoroutine(Creditos()); break;
            }
        }

        IEnumerator Plano(CameraShot[] planos)
        {
            if (!Mundo1Sequences.SkipPresentation)
                yield return CinematicDirector.Instance.Shots(planos);
        }

        IEnumerator Despertar()
        {
            if (Mundo1Sequences.SkipPresentation)
            {
                GameState.Set(BahiaIds.Intro);
                yield break;
            }
            hud.SetFadeInstant(1f);
            yield return new WaitForSeconds(1f);
            StartCoroutine(hud.ShowTitle("Huellas de luz", "La Bahía del Faro", 3f));
            yield return new WaitForSeconds(5.5f);
            StartCoroutine(hud.FadeTo(0f, 3f));
            yield return CinematicDirector.Instance.Shots(intro, true);
            GameState.Set(BahiaIds.Intro);
        }

        IEnumerator Marcha()
        {
            MareaDeNubes.Instancia.AvanzarHora();
            AudioDirector.Music("restaurado");
            yield return Plano(marea);
            hud.ShowBanner("La marea vuelve a moverse", 3.5f);
        }

        IEnumerator Encender()
        {
            if (haz != null)
                haz.SetActive(true);
            MareaDeNubes.Instancia.EncenderFaro(false);
            AudioDirector.Music("faro");
            AudioDirector.Sfx("restauracion");
            if (!Mundo1Sequences.SkipPresentation)
            {
                hud.ShowBanner("El faro ha vuelto a arder", 4f);
                yield return CinematicDirector.Instance.Shots(faro);
            }
            GameState.Set(Ids.Despedidas);
        }

        IEnumerator Creditos()
        {
            AudioDirector.Sfx("restauracion");
            yield return hud.FadeTo(1f, 3f, new Color(1f, 0.96f, 0.86f));
            if (Mundo1Sequences.SkipPresentation)
                yield break;
            hud.SetObjective("");
            yield return hud.ShowTitle("Fin del primer mundo", GameState.Has(BahiaIds.Paginas)
                ? "«Querer a alguien es encender la luz por donde se va.»"
                : "¿Quién espera arriba?", 6f);
            GameState.Save();
            SceneManager.LoadScene(escenaMenu);
        }
    }
}
