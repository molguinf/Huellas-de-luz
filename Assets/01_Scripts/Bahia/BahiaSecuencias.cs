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
        [Tooltip("Pulido: lo que cambia al volver la canción, al abrirse la reja y adónde lleva el reloj en marcha.")]
        [SerializeField] CameraShot[] cancion = null;
        [SerializeField] CameraShot[] reja = null;
        [SerializeField] CameraShot[] puerta = null;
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
                case BahiaIds.Cancion: CinematicDirector.Instance.Enqueue(Cancion); break;
                case BahiaIds.RejaAbierta: CinematicDirector.Instance.Enqueue(Reja); break;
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
            // Primer uso reservado del nombre (NombresDeLaHistoria): solo, en el negro, antes de todo lo demás.
            // Las partidas sin nombre empiezan como siempre.
            if (NombresDeLaHistoria.HayJugador)
            {
                yield return NombreEnElNegro(NombresDeLaHistoria.Jugador);
                yield return new WaitForSeconds(0.8f);
            }
            // El nombre del mundo, como al llegar a cada uno de los otros (misma placa y tipografía). El título del HUD
            // quedaba debajo del fundido negro y no se veía (correcciones 2026-12-14).
            StartCoroutine(TituloDelMundo(Viaje.Mundos.Bahia.Nombre, "MUNDO 1"));
            yield return new WaitForSeconds(3.2f);
            StartCoroutine(hud.FadeTo(0f, 3f));
            yield return new WaitForSeconds(1.2f);
            yield return CinematicDirector.Instance.Shots(intro, true);
            GameState.Set(BahiaIds.Intro);
        }

        /// <summary>Placa del título del mundo: la misma de El Rescoldo, Las Ruinas, Los Jardines y El Reino.</summary>
        IEnumerator TituloDelMundo(string nombre, string capitulo)
        {
            RectTransform lienzo = UI.UiKit.Canvas(transform, "Titulo_Mundo", 45);
            RectTransform placa = UI.UiKit.Box(lienzo, "Título del mundo", new Vector2(0.5f, 0.5f), new Vector2(0f, 145f), new Vector2(820f, 162f),
                new Color(0.02f, 0.03f, 0.07f, 0.86f));
            placa.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            var grupo = placa.gameObject.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            grupo.alpha = 0f;
            UI.UiKit.Label(placa, "Capítulo", capitulo, 26, UI.EstiloHuellas.Oro, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(800f, 44f));
            UnityEngine.UI.Text n = UI.UiKit.Label(placa, "Nombre", nombre, 60, UI.EstiloHuellas.Perla, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(800f, 90f));
            n.font = UI.EstiloHuellas.Nombres;
            UI.UiKit.Box(placa, "Línea", new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(180f, 2f), UI.EstiloHuellas.Oro)
                .GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            for (float t = 0f; t < 6f; t += Time.unscaledDeltaTime)
            {
                grupo.alpha = Mathf.Min(Mathf.Clamp01(t / 0.8f), Mathf.Clamp01((6f - t) / 1.2f));
                yield return null;
            }
            Destroy(lienzo.gameObject);
        }

        /// <summary>
        /// El nombre, solo y en cursiva de oro, como alguien que te llama mientras despiertas. Va en un lienzo propio
        /// por encima del fundido del HUD (que tapa su título de zona) y desaparece sin dejar rastro.
        /// </summary>
        IEnumerator NombreEnElNegro(string nombre)
        {
            RectTransform lienzo = UI.UiKit.Canvas(transform, "Nombre_Despertar", 40);
            var grupo = lienzo.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = 0f;
            grupo.blocksRaycasts = false;
            UnityEngine.UI.Text texto = UI.UiKit.Label(lienzo, "Nombre", nombre + "…", 46, UI.EstiloHuellas.Oro, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1400f, 90f));
            texto.font = UI.EstiloHuellas.Cursiva;
            texto.supportRichText = false;
            for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
            {
                grupo.alpha = Mathf.SmoothStep(0f, 1f, t / 1.8f);
                yield return null;
            }
            grupo.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.8f);
            for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
            {
                grupo.alpha = Mathf.SmoothStep(1f, 0f, t / 1.8f);
                yield return null;
            }
            Destroy(lienzo.gameObject);
        }

        IEnumerator Marcha()
        {
            MareaDeNubes.Instancia.AvanzarHora();
            AudioDirector.Music("restaurado");
            yield return Plano(marea);
            hud.ShowBanner("La marea vuelve a moverse", 3.5f);
            // Y adónde lleva: el viento ya sopla por la bajada al puerto.
            if (puerta != null && puerta.Length > 0 && !Mundo1Sequences.SkipPresentation)
            {
                yield return new WaitForSeconds(1.2f);
                hud.ShowToast("El viento ha despertado en la bajada del puerto.", 4.5f);
                yield return CinematicDirector.Instance.Shots(puerta);
            }
        }

        IEnumerator Cancion()
        {
            hud.ShowBanner("La canción vuelve a oírse en toda la bahía", 4f);
            if (cancion != null && cancion.Length > 0 && !Mundo1Sequences.SkipPresentation)
            {
                yield return new WaitForSeconds(0.6f);
                yield return CinematicDirector.Instance.Shots(cancion);
                hud.ShowToast("Noa te mira desde su puesto. Quiere decirte algo.", 4f);
            }
        }

        IEnumerator Reja()
        {
            if (reja != null && reja.Length > 0 && !Mundo1Sequences.SkipPresentation)
            {
                yield return new WaitForSeconds(1.5f);
                yield return CinematicDirector.Instance.Shots(reja);
                hud.ShowToast("Con la marea baja, el fondo de la bahía se puede caminar hasta la reja.", 5f);
            }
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
            const string rescoldo = "Mundo2_Rescoldo";
            SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded(rescoldo) ? rescoldo : escenaMenu);
        }
    }
}
