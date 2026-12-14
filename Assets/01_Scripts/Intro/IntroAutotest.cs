using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.UI;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HuellasDeLuz.Intro
{
    /// <summary>
    /// Prueba de la introducción en Play Mode, con el menú de verdad. Dos procesos, para que «cerrar y volver a abrir»
    /// sea real (Tools/Intro/probar_intro.sh):
    ///   -introtest -fase uno : primera ejecución sin partida → Nueva partida → nombres (vacíos, con cifras, con tildes) →
    ///                          introducción completa a tiempo real (capturas, textos, nada en negro por accidente) →
    ///                          Bahía: el despertar bloquea el movimiento y después se recupera el control → se guarda.
    ///   -introtest -fase dos : el menú ofrece Continuar → Continuar va a la Bahía sin introducción y con los nombres →
    ///                          menú → Nueva partida desde cero (confirmación) → nombres largos → la introducción vuelve →
    ///                          se omite manteniendo el botón → Bahía, control, una sola partida con los nombres nuevos.
    /// Usa su propia partida (intro_test.json): no toca la del jugador. Lee los nombres guardados para comprobar que
    /// persisten, por eso figura en la lista de NombresDeLaHistoriaUso.
    /// </summary>
    public class IntroAutotest : MonoBehaviour
    {
        const string Archivo = "intro_test.json";
        static string fase = "uno", carpeta, informe;

        readonly StringBuilder log = new StringBuilder();
        readonly List<string> fallos = new List<string>();
        bool terminado;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-introtest") < 0) return;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-fase") fase = args[i + 1];
                if (args[i] == "-capturas") carpeta = args[i + 1];
                if (args[i] == "-report") informe = args[i + 1];
            }
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            SaveSystem.FileName = Archivo;
            if (fase == "uno") SaveSystem.Delete();
            var go = new GameObject("IntroAutotest");
            DontDestroyOnLoad(go);
            go.AddComponent<IntroAutotest>();
        }

        void OnEnable() => Application.logMessageReceived += AlRegistrar;
        void OnDisable() => Application.logMessageReceived -= AlRegistrar;

        void AlRegistrar(string texto, string pila, LogType tipo)
        {
            if ((tipo == LogType.Exception || tipo == LogType.Error) && !terminado && !texto.StartsWith("INTROTEST"))
                Fallo($"{tipo}: {texto} | {pila.Replace("\n", " / ")}");
        }

        void Say(string s)
        {
            log.AppendLine(s);
            Debug.Log("INTROTEST " + s);
        }

        void Ok(bool condicion, string que)
        {
            if (condicion) Say("OK    " + que);
            else Fallo(que);
        }

        void Fallo(string que)
        {
            fallos.Add(que);
            log.AppendLine("FALLO " + que);
            Debug.LogWarning("INTROTEST FALLO " + que);
        }

        IEnumerator Start()
        {
            Say($"Fase {fase} · partida de prueba {SaveSystem.FilePath}");
            yield return fase == "dos" ? FaseDos() : FaseUno();
            Terminar();
        }

        // ================================================================ fase uno

        IEnumerator FaseUno()
        {
            yield return Esperar(() => FindAnyObjectByType<MainMenu>() != null && Boton("Continuar") != null, 20f, "el menú principal");
            yield return new WaitForSeconds(1f);
            Ok(!SaveSystem.HasValidSave(), "1. primera ejecución: no hay partida guardada");
            Ok(Boton("Continuar") != null && !Boton("Continuar").interactable, "1. «Continuar» está desactivado sin partida");

            Boton("Nueva partida").onClick.Invoke();
            PantallaNombre pantalla = null;
            yield return Esperar(() => (pantalla = FindAnyObjectByType<PantallaNombre>()) != null && pantalla.gameObject.activeInHierarchy, 5f, "la pantalla del nombre");
            yield return new WaitForSeconds(1f);
            // Valores que no valen: se quedan en el primer paso, sin crear partida.
            foreach (string malo in new[] { "", "    ", "- . '", "Ana2", "<b>Eva</b>" })
            {
                pantalla.Escribir(malo);
                pantalla.Confirmar();
                yield return new WaitForSeconds(0.2f);
                Ok(pantalla.Paso == 0 && !SaveSystem.HasValidSave(), $"2. se rechaza el nombre «{malo}»");
            }
            const string jugador = "María José", perrita = "Ñuñi-Lú O'Neill";
            pantalla.Escribir("  María   José ");
            pantalla.Confirmar();
            yield return Esperar(() => pantalla.Paso == 1, 3f, "el paso de la perrita");
            yield return new WaitForSeconds(1f);
            pantalla.Escribir(perrita);
            pantalla.Confirmar();

            yield return Esperar(() => IntroHistoria.Activa != null, 20f, "la introducción");
            Ok(SceneManager.GetActiveScene().name == IntroHistoria.Escena, "3. «Comenzar» abre la introducción");
            Ok(SaveSystem.TryRead(out SaveData d) && d.nombreJugador == jugador && d.nombrePerrita == perrita && d.scene == GameState.DefaultScene,
                "2. los dos nombres ya están en la partida (limpios) y la partida apunta a la Bahía");

            IntroHistoria intro = IntroHistoria.Activa;
            yield return VerIntroCompleta(intro, "uno");
            Ok(!intro || !intro.Omitida, "3. la introducción se reproduce completa");
            var textos = new List<string>(IntroHistoria.Activa != null ? IntroHistoria.Activa.TextosMostrados : ultimosTextos);
            Ok(textos.Count == 10, $"3. se leen las diez frases ({textos.Count})");
            Ok(textos.Count > 0 && textos[0] == $"{jugador} y {perrita} eran inseparables.", $"4. «{(textos.Count > 0 ? textos[0] : "")}»");
            Ok(textos.Exists(t => t == $"Pero un día, {perrita} dejó de correr a su lado."), "4. el nombre de la perrita en «dejó de correr»");
            Ok(textos.Exists(t => t == $"Y ella comenzó a creer que, sin {perrita}, nada volvería a tener sentido."), "4. el nombre de la perrita en «sin …»");
            Ok(!textos.Exists(t => t.Contains("{") || t.Contains("<")), "4. ninguna frase con huecos ni etiquetas");

            yield return LlegarABahia("uno");
            GameState.Save();
            Ok(SaveSystem.TryRead(out SaveData d2) && d2.nombreJugador == jugador && d2.flags.Contains(BahiaIds.Intro), "7. se guarda en la Bahía con los nombres y el despertar visto");
        }

        // ================================================================ fase dos (después de cerrar y abrir)

        IEnumerator FaseDos()
        {
            yield return Esperar(() => FindAnyObjectByType<MainMenu>() != null && Boton("Continuar") != null, 20f, "el menú principal");
            yield return new WaitForSeconds(1f);
            Ok(Boton("Continuar").interactable, "7. al volver a abrir, «Continuar» está disponible");
            Ok(SaveSystem.TryRead(out SaveData d) && d.nombreJugador == "María José" && d.nombrePerrita == "Ñuñi-Lú O'Neill", "10. los nombres siguen en la partida tras cerrar el juego");

            bool introVista = false;
            SceneManager.sceneLoaded += Vigilar;
            void Vigilar(Scene s, LoadSceneMode m) { if (s.name == IntroHistoria.Escena) introVista = true; }
            Boton("Continuar").onClick.Invoke();
            yield return Esperar(() => SceneManager.GetActiveScene().name == GameState.DefaultScene, 60f, "la Bahía al continuar");
            yield return new WaitForSeconds(4f);
            SceneManager.sceneLoaded -= Vigilar;
            Ok(!introVista && IntroHistoria.Activa == null, "8. «Continuar» no repite la introducción");
            Ok(NombresDeLaHistoria.Jugador == "María José" && NombresDeLaHistoria.Perrita == "Ñuñi-Lú O'Neill", "10. los nombres cargados en la Bahía");
            Ok(CinematicDirector.Instance != null && !CinematicDirector.Instance.IsPlaying, "8. al continuar no se repite el despertar");

            // Nueva partida desde cero, con nombres largos (20 letras, con espacios y tildes).
            SceneManager.LoadScene("Menu_Principal");
            yield return Esperar(() => FindAnyObjectByType<MainMenu>() != null && Boton("Nueva partida") != null, 30f, "el menú otra vez");
            yield return new WaitForSeconds(1f);
            Boton("Nueva partida").onClick.Invoke();
            yield return new WaitForSeconds(0.5f);
            Button empezar = Boton("Empezar de nuevo");
            Ok(empezar != null && empezar.gameObject.activeInHierarchy, "9. hay partida: se pide confirmación para empezar de cero");
            empezar.onClick.Invoke();
            PantallaNombre pantalla = null;
            yield return Esperar(() => (pantalla = FindAnyObjectByType<PantallaNombre>()) != null && pantalla.gameObject.activeInHierarchy, 5f, "la pantalla del nombre");
            yield return new WaitForSeconds(1f);
            const string jugador = "Maximiliana Valentín", perrita = "Pequeña Estrella Sol";
            Ok(jugador.Length == 20 && perrita.Length == 20, "9. nombres de 20 caracteres");
            pantalla.Escribir(jugador);
            pantalla.Confirmar();
            yield return Esperar(() => pantalla.Paso == 1, 3f, "el paso de la perrita");
            yield return new WaitForSeconds(1f);
            pantalla.Escribir(perrita);
            pantalla.Confirmar();
            yield return Esperar(() => IntroHistoria.Activa != null, 20f, "la introducción otra vez");
            IntroHistoria intro = IntroHistoria.Activa;
            Ok(intro != null, "9. una partida nueva vuelve a mostrar la introducción");

            // Primera frase con los nombres largos (captura con el texto) y después: omitir.
            yield return Esperar(() => intro.TextosMostrados.Count > 0, 15f, "la primera frase");
            yield return new WaitForSeconds(2.2f);
            yield return Capturar(intro, "dos_nombres_largos", true);
            Ok(intro.TextosMostrados[0] == $"{jugador} y {perrita} eran inseparables.", $"9. «{intro.TextosMostrados[0]}»");
            intro.PruebaMantener = true;
            float t0 = Time.realtimeSinceStartup;
            yield return Esperar(() => intro.Saliendo, 3f, "la salida al omitir");
            float tarda = Time.realtimeSinceStartup - t0;
            intro.PruebaMantener = false;
            Ok(intro.Omitida && tarda >= 0.9f && tarda < 1.6f, $"5. mantener el botón un segundo omite la introducción ({tarda:0.00} s)");
            yield return LlegarABahia("dos");
            string dir = Path.GetDirectoryName(SaveSystem.FilePath);
            int partidas = Directory.GetFiles(dir, "intro_test.json*").Length;
            Ok(SaveSystem.TryRead(out SaveData d3) && d3.nombreJugador == jugador && d3.nombrePerrita == perrita, "5. tras omitir, la partida tiene los nombres nuevos");
            Ok(partidas <= 2, $"5. una sola partida (y su copia de seguridad): {partidas} archivos");
        }

        // ================================================================ partes comunes

        readonly List<string> ultimosTextos = new List<string>();

        /// <summary>La introducción entera a tiempo real: capturas de cada escena, nada en negro fuera de los fundidos.</summary>
        IEnumerator VerIntroCompleta(IntroHistoria intro, string etiqueta)
        {
            float inicio = Time.time;
            int escena = 0;
            var vistas = new HashSet<int>();
            while (intro != null && !intro.Saliendo && Time.time - inicio < 140f)
            {
                if (intro.EscenaActual != escena)
                {
                    escena = intro.EscenaActual;
                    Say($"escena {escena} a los {Time.time - inicio:0.0} s");
                    vistas.Add(escena);
                    StartCoroutine(CapturasDeEscena(intro, escena, etiqueta));
                }
                ultimosTextos.Clear();
                ultimosTextos.AddRange(intro.TextosMostrados);
                yield return null;
            }
            float total = Time.time - inicio;
            Say($"la introducción dura {total:0.0} s hasta la salida");
            Ok(vistas.Count == 5, $"3. se ven las cinco escenas ({vistas.Count})");
            Ok(total > 60f && total < 110f, $"3. duración de 60 a 110 s ({total:0.0} s; el negro final y el mar añaden unos 6 s más)");
        }

        IEnumerator CapturasDeEscena(IntroHistoria intro, int escena, string etiqueta)
        {
            // Momentos de cada escena ya fuera de los fundidos: si la imagen sale negra, es un error.
            float[] momentos = escena == 1 ? new[] { 3.5f, 9f, 15f, 19.5f } : escena == 5 ? new[] { 4f, 12f, 18f } : new[] { 3.5f, 9f };
            float t0 = Time.time;
            foreach (float m in momentos)
            {
                while (Time.time - t0 < m) yield return null;
                if (intro == null || intro.Saliendo || intro.EscenaActual != escena) yield break;
                yield return Capturar(intro, $"{etiqueta}_escena{escena}_{m:0.0}s", true, true);
            }
        }

        IEnumerator Capturar(IntroHistoria intro, string nombre, bool conTexto, bool comprobarLuz = false)
        {
            yield return new WaitForEndOfFrame();
            if (intro == null) yield break;
            Camera cam = intro.Camara;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Canvas lienzo = intro.Lienzo;
            RenderMode antes = lienzo.renderMode;
            cam.targetTexture = rt;
            float luz;
            // Primero sin interfaz para medir la luz de la imagen; después, si se pide, con el texto encima.
            cam.Render();
            luz = Luminancia(rt);
            if (conTexto)
            {
                lienzo.renderMode = RenderMode.ScreenSpaceCamera;
                lienzo.worldCamera = cam;
                lienzo.planeDistance = 0.3f;
                Canvas.ForceUpdateCanvases();
                cam.Render();
            }
            if (!string.IsNullOrEmpty(carpeta))
            {
                Directory.CreateDirectory(carpeta);
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(carpeta, nombre + ".png"), tex.EncodeToPNG());
                Destroy(tex);
            }
            lienzo.renderMode = antes;
            cam.targetTexture = null;
            rt.Release();
            Destroy(rt);
            if (comprobarLuz) Ok(luz > 0.05f, $"sin pantalla negra en {nombre} (luminancia {luz:0.00})");
        }

        static float Luminancia(RenderTexture rt)
        {
            RenderTexture.active = rt;
            var tex = new Texture2D(64, 36, TextureFormat.RGB24, false);
            var pequeña = RenderTexture.GetTemporary(64, 36, 0);
            Graphics.Blit(rt, pequeña);
            RenderTexture.active = pequeña;
            tex.ReadPixels(new Rect(0, 0, 64, 36), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(pequeña);
            float s = 0f;
            foreach (Color c in tex.GetPixels()) s += c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            Destroy(tex);
            return s / (64 * 36);
        }

        /// <summary>Bahía: el despertar bloquea el movimiento; al acabar, la protagonista se mueve con el control.</summary>
        IEnumerator LlegarABahia(string etiqueta)
        {
            yield return Esperar(() => SceneManager.GetActiveScene().name == GameState.DefaultScene, 60f, "la Bahía");
            Ok(SceneManager.GetActiveScene().name == GameState.DefaultScene, "6. se llega a la Bahía");
            PlayerController jugador = null;
            yield return Esperar(() => (jugador = FindAnyObjectByType<PlayerController>()) != null && CinematicDirector.Instance != null, 20f, "la protagonista en la Bahía");
            Ok(GameObject.Find("Intro_Mar") != null, "6. el mar de la introducción suena al llegar");
            yield return new WaitForSeconds(2f);
            Ok(CinematicDirector.Instance.IsPlaying && !jugador.InputEnabled, "6. durante el despertar no se puede mover");
            yield return Esperar(() => !CinematicDirector.Instance.IsPlaying, 70f, "el final del despertar");
            yield return new WaitForSeconds(2.5f);
            Ok(GameState.Has(BahiaIds.Intro), "6. el despertar de la Bahía ha terminado");
            Ok(jugador.InputEnabled, "6. se recupera el control");
            Ok(GameObject.Find("Intro_Mar") == null, "el mar se ha apagado y no queda nada de la introducción");
            Vector3 antes = jugador.transform.position;
            jugador.AutomationActive = true;
            jugador.AutomationMove = new Vector2(0f, 1f);
            yield return new WaitForSeconds(1.5f);
            jugador.AutomationMove = Vector2.zero;
            jugador.AutomationActive = false;
            float movido = Vector3.Distance(antes, jugador.transform.position);
            Ok(movido > 1f, $"6. la protagonista anda ({movido:0.0} m en 1,5 s)");
            Ok(jugador.transform.position.y > -5f, "6. sin caídas al salir del despertar");
            if (!string.IsNullOrEmpty(carpeta))
            {
                yield return new WaitForEndOfFrame();
                var cam = Camera.main;
                if (cam != null)
                {
                    var rt = new RenderTexture(1280, 720, 24);
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    RenderTexture.active = null;
                    cam.targetTexture = null;
                    File.WriteAllBytes(Path.Combine(carpeta, etiqueta + "_bahia_control.png"), tex.EncodeToPNG());
                    Destroy(tex);
                    rt.Release();
                }
            }
        }

        static Button Boton(string texto)
        {
            GameObject go = GameObject.Find("Boton_" + texto);
            return go != null ? go.GetComponent<Button>() : null;
        }

        IEnumerator Esperar(Func<bool> condicion, float maximo, string que)
        {
            float t = 0f;
            while (!condicion() && t < maximo)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (!condicion()) Fallo("no llega " + que + $" en {maximo:0} s");
        }

        void Terminar()
        {
            if (terminado) return;
            terminado = true;
            Say(fallos.Count == 0 ? "RESULTADO: todo correcto" : $"RESULTADO: {fallos.Count} fallos");
            foreach (string f in fallos) Say(" - " + f);
            if (!string.IsNullOrEmpty(informe)) File.WriteAllText(informe, log.ToString());
            if (fase == "dos" || fallos.Count > 0) SaveSystem.Delete();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(fallos.Count == 0 ? 0 : 3);
#else
            Application.Quit(fallos.Count == 0 ? 0 : 3);
#endif
        }
    }
}
