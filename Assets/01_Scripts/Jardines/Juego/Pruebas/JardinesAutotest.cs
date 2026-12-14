#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using C = HuellasDeLuz.Jardines.ContenidoJardines;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Recorrido automático de Los Jardines con teclado virtual (mismo método que RuinasAutotest). Solo en el editor y solo
    /// con «-jardines-autotest», que además aísla el guardado en jardines_autotest.json. Dos pasadas:
    ///  · completa: A0 (Olmo, tres brotes, muro) → A1 (Abril, lirio 1, recarga a mitad, lirio 2, nenúfares) →
    ///    A2 (Celia, tres semillas, despertar del Árbol, Olmo en el promontorio) → guardado en disco;
    ///  · «-jardines-recarga»: abre la partida que dejó la anterior y comprueba que todo vuelve resuelto, sin cinemáticas.
    /// Se camina de verdad por las rutas de la guía (Q); la prueba no teletransporta a la protagonista.
    /// Informe: Docs/Revisiones/Jardines/{recorrido|recarga}.txt y capturas .jpg.
    /// </summary>
    public sealed class JardinesAutotest : MonoBehaviour
    {
        const string Carpeta = "Docs/Revisiones/Jardines";
        static bool Recarga => Array.IndexOf(Environment.GetCommandLineArgs(), "-jardines-recarga") >= 0;
        static bool DesdeA1 => Array.IndexOf(Environment.GetCommandLineArgs(), "-jardines-desde-a1") >= 0;
        static string Informe => Path.Combine(Carpeta, Recarga ? "recarga.txt" : DesdeA1 ? "desde_a1.txt" : "recorrido.txt");

        SesionJardines sesion;
        Keyboard teclado;
        bool fallo, terminada;
        int pasos;
        float inicio;
        readonly List<float> fps = new List<float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), ProgresoJardines.ArgumentoPrueba) < 0) return;
            InputSystem.settings = Instantiate(InputSystem.settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            var raiz = new GameObject("Recorrido de los Jardines por teclado");
            DontDestroyOnLoad(raiz);
            raiz.AddComponent<JardinesAutotest>();
        }

        void OnEnable() => Application.logMessageReceived += RegistrarError;
        void OnDisable() => Application.logMessageReceived -= RegistrarError;
        void RegistrarError(string mensaje, string pila, LogType tipo)
        {
            if (!terminada && (tipo == LogType.Error || tipo == LogType.Exception))
                Comprobar(false, "Error en consola: " + mensaje + " " + pila.Split('\n')[0]);
        }

        void Comprobar(bool valor, string paso)
        {
            if (terminada) return;
            pasos++;
            Directory.CreateDirectory(Carpeta);
            string texto = $"{(valor ? "OK   " : "FALLO")} [{Time.time - inicio,6:F1}s] {paso}";
            File.AppendAllText(Informe, texto + Environment.NewLine);
            Debug.Log("JARDINES_PRUEBA " + texto);
            if (!valor) fallo = true;
        }

        void Nota(string texto)
        {
            File.AppendAllText(Informe, "      " + texto + Environment.NewLine);
            Debug.Log("JARDINES_PRUEBA · " + texto);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Carpeta);
            File.WriteAllText(Informe, $"Prueba de Los Jardines ({(Recarga ? "recarga" : "recorrido completo")}) · {DateTime.Now:yyyy-MM-dd HH:mm} · guardado {ProgresoJardines.Ruta}{Environment.NewLine}");
            teclado = InputSystem.AddDevice<Keyboard>();
            yield return EsperarSesion();
            inicio = Time.time;
            if (sesion == null) { Comprobar(false, "La sesión de los Jardines se instala al abrir la escena"); Finalizar(); yield break; }
            StartCoroutine(MedirFps());
            if (Recarga) yield return ComprobarRecarga();
            else
            {
                if (!DesdeA1) yield return ProbarA0();
                if (!fallo) yield return ProbarA1();
                if (!fallo) yield return ProbarA2();
                if (!fallo) yield return ProbarGuardado();
            }
            Finalizar();
        }

        IEnumerator EsperarSesion()
        {
            sesion = null;
            float limite = Time.realtimeSinceStartup + 90f;
            while ((sesion == null || !sesion.Lista) && Time.realtimeSinceStartup < limite)
            {
                sesion = FindAnyObjectByType<SesionJardines>();
                yield return null;
            }
            if (sesion != null && !sesion.Lista) sesion = null;
            yield return new WaitForSeconds(1f);
            yield return Presentacion();
        }

        /// <summary>
        /// La presentación común del mundo (la primera vez): nombre, paisaje y el Guardián con su frase. Se espera entera,
        /// se captura al Guardián y se avanza su diálogo con E, como haría quien juega.
        /// </summary>
        IEnumerator Presentacion()
        {
            if (sesion == null) yield break;
            yield return null;
            if (!Viaje.PresentacionMundo.EnCurso) yield break;
            float limite = Time.realtimeSinceStartup + 45f;
            bool capturado = false;
            while (Viaje.PresentacionMundo.EnCurso && Time.realtimeSinceStartup < limite)
            {
                if (sesion.Hud.DialogoAbierto)
                {
                    if (!capturado)
                    {
                        capturado = true;
                        GameObject g = Viaje.PresentacionMundo.UltimoGuardian;
                        Comprobar(g != null && g.GetComponentInChildren<Renderer>() != null && g.GetComponentInChildren<HuellasDeLuz.World.SoulMotion>() != null,
                            "Presentación: aparece el Guardián de la Bahía (mismo modelo y movimiento) junto a la protagonista");
                        Comprobar(sesion.Hud.HablanteActual == "El Guardián", "Presentación: el Guardián dice su frase");
                        yield return new WaitForSeconds(2.2f);
                        yield return Captura("00_presentacion_guardian");
                    }
                    yield return Tecla(Key.E);
                    yield return new WaitForSeconds(0.3f);
                }
                yield return null;
            }
            Comprobar(!Viaje.PresentacionMundo.EnCurso && !sesion.EnCinematica, "Presentación del mundo completa: el control vuelve");
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator MedirFps()
        {
            while (!terminada)
            {
                yield return new WaitForSecondsRealtime(1f);
                fps.Add(1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f));
            }
        }

        Vector3 Pos => sesion.Protagonista.transform.position;
        ProgresoJardines Estado => sesion.Progreso;
        Transform Personaje(string zona, string nombre) => sesion.Zona(zona).Find("Personajes/" + nombre);

        // ================================================================ A0

        IEnumerator ProbarA0()
        {
            A0SenderoDeLuz a0 = sesion.A0;
            Comprobar(Estado.Tiene(C.Llegada) && Vector3.Distance(Pos, sesion.Llegada) < 2f, $"Llegada al bosque con partida nueva ({Pos})");
            Comprobar(sesion.Hud.TextoObjetivo.Contains("jardinero"), "Objetivo inicial: «" + sesion.Hud.TextoObjetivo + "»");
            yield return Captura("A0_01_llegada");

            yield return Tecla(Key.Q);
            Comprobar(sesion.Guia.Solicitudes == 1 && sesion.Guia.UltimaRuta.Count >= 2, $"Q traza una estela hacia Olmo ({sesion.Guia.UltimaRuta.Count} puntos)");
            yield return Tecla(Key.M);
            Comprobar(sesion.Hud.MapaAbierto && Time.timeScale == 0f, "M abre el mapa y detiene el tiempo");
            yield return Captura("A0_02_mapa");
            yield return Tecla(Key.M);
            Comprobar(!sesion.Hud.Modal && Time.timeScale == 1f, "M vuelve a cerrar el mapa");
            yield return Tecla(Key.Tab);
            Comprobar(sesion.Hud.DiarioAbierto && sesion.Hud.NotasVisibles >= 1, $"Tab abre el Cuaderno ({sesion.Hud.NotasVisibles} notas en Pistas)");
            yield return Captura("A0_03_cuaderno");
            yield return Tecla(Key.Tab);

            yield return Ruta(Personaje("Z1_Bosque", "Olmo").Find("PuntoDialogo").position);
            yield return Interactuar("Hablar con Olmo");
            Comprobar(sesion.Hud.DialogoAbierto, "Conversación con Olmo");
            yield return Captura("A0_04_olmo");
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A0Olmo), "Olmo queda anotado en el Cuaderno");
            Comprobar(sesion.Hud.TextoObjetivo.Contains("brotes") && sesion.Hud.TextoObjetivo.Contains("0/3"), "Objetivo: «" + sesion.Hud.TextoObjetivo + "»");
            Vector3 trasMuro = MundoJardines.Suelo(0f, 224f);
            Comprobar(sesion.Guia.Camino(Pos, trasMuro).Count == 0, "Con el muro cerrado, la guía no encuentra paso al desfiladero");

            // Los tres brotes, en el orden del recorrido (camino, mirador, orilla). En el mirador, Bruno (opcional).
            for (int n = 1; n <= 3; n++)
            {
                Transform b = sesion.Zona("Z2_Sendero").Find("Acertijos/A0_Brote" + n);
                yield return Ruta(b.Find("PuntoInteraccion").position, true);
                if (n == 2)
                {
                    Transform pdBruno = Personaje("Z2_Sendero", "Bruno").Find("PuntoDialogo");
                    yield return Ruta(pdBruno.position);
                    yield return Interactuar("Hablar con Bruno");
                    yield return Captura("A0_06_bruno");
                    yield return Dialogo();
                    Comprobar(Estado.Tiene(C.Bruno), "Bruno, en el mirador (opcional)");
                    yield return Captura("A0_07_mirador_vista");
                    yield return Ruta(b.Find("PuntoInteraccion").position);
                }
                yield return Interactuar("Despertar el brote");
                yield return Esperar(() => sesion.EnCinematica, "Brote " + n + ": encuadre del despertar", 2f);
                if (n == 1) { yield return new WaitForSeconds(1.8f); yield return Captura("A0_05_brote_creciendo"); }
                yield return Esperar(() => !sesion.EnCinematica && Estado.Tiene(C.A0Brote(n)), "Brote " + n + " despierto", 8f);
                Comprobar(a0.Despiertos == n, $"Progreso del objetivo: «{sesion.Hud.TextoObjetivo}»");
                yield return Captura($"A0_0{7 + n}_brote{n}");
            }
            yield return Esperar(() => Estado.Tiene(C.A0) && !sesion.EnCinematica && !a0.Abriendo, "Con los tres brotes, las raíces se recogen y el sendero se abre", 30f);
            Comprobar(a0.MuroAbierto, "El bloqueo del muro desaparece");
            Comprobar(sesion.AcertijoActual == sesion.A1, "El objetivo pasa al cañón: «" + sesion.Hud.TextoObjetivo + "»");
            yield return Ruta(MundoJardines.Suelo(0f, 208f), true);
            yield return Captura("A0_11_sendero_abierto");
            Comprobar(sesion.Guia.Camino(Pos, trasMuro).Count > 0, "Con el muro abierto, la guía cruza el desfiladero");
        }

        // ================================================================ A1

        IEnumerator ProbarA1()
        {
            A1AguaQueVuelve a1 = sesion.A1;
            Transform pdAbril = Personaje("Z3_Canon", "Abril").Find("PuntoDialogo");
            yield return Ruta(pdAbril.position, true);
            yield return Captura("A1_01_poza_seca");
            yield return Interactuar("Hablar con Abril");
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A1Abril), "Abril cuenta de dónde venía el agua");
            Comprobar(sesion.Hud.TextoObjetivo.Contains("manantial"), "Objetivo: «" + sesion.Hud.TextoObjetivo + "»");
            Comprobar(sesion.Guia.Camino(Pos, MundoJardines.Suelo(0f, 450f)).Count == 0, "Sin agua, la guía no cruza la Poza");

            Transform l1 = sesion.Zona("Z3_Canon").Find("Acertijos/A1_Lirio1/PuntoInteraccion");
            yield return Ruta(l1.position, true);
            Comprobar(Mathf.Abs(Pos.y - MundoJardines.CotaManantial) < 1.5f, $"Subida por la cornisa este hasta el manantial (y = {Pos.y:F1})");
            yield return Captura("A1_02_manantial");
            yield return Interactuar("Abrir el lirio de piedra");
            yield return Esperar(() => sesion.EnCinematica, "El lirio del manantial se abre (encuadre)", 2f);
            yield return new WaitForSeconds(6f);
            yield return Captura("A1_03_agua_arco");
            yield return Esperar(() => !a1.EnCurso && Estado.Tiene(C.A1Lirio1), "El agua cruza el arco y llena la balsa alta", 25f);
            Comprobar(sesion.Hud.TextoObjetivo.Contains("labio"), "Objetivo: «" + sesion.Hud.TextoObjetivo + "»");

            // Recarga a mitad del acertijo: el agua de la primera etapa debe seguir ahí, sin repetir nada.
            yield return Ruta(sesion.Checkpoints[C.PuntoSeguro("CP_Manantial")].position);
            yield return new WaitForSeconds(0.5f);
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Manantial"), "Punto seguro: manantial");
            yield return RecargarEscena();
            if (fallo) yield break;
            a1 = sesion.A1;
            Comprobar(Estado.Tiene(C.A1Lirio1) && !Estado.Tiene(C.A1), "Tras recargar: lirio 1 abierto, A1 todavía pendiente");
            Comprobar(Vector3.Distance(Pos, sesion.Checkpoints[C.PuntoSeguro("CP_Manantial")].position) < 1.5f, $"Reaparece en el manantial ({Pos})");
            Transform balsa = sesion.Zona("Z3_Canon").Find("Agua/A1/A1_Balsa");
            Comprobar(balsa != null && balsa.gameObject.activeInHierarchy, "La balsa alta sigue llena tras recargar");
            Comprobar(!sesion.EnCinematica, "Ninguna cinemática se repite al cargar");
            yield return Captura("A1_04_recarga_manantial");

            Transform l2 = sesion.Zona("Z3_Canon").Find("Acertijos/A1_Lirio2/PuntoInteraccion");
            yield return Ruta(l2.position);
            Comprobar(Mathf.Abs(Pos.y - MundoJardines.CotaBalsa) < 1.5f, $"Cruce del arco de piedra hasta el labio de la balsa (y = {Pos.y:F1})");
            yield return Captura("A1_05_labio");
            yield return Interactuar("Abrir el lirio del labio");
            yield return new WaitForSeconds(5f);
            yield return Captura("A1_06_cascada_madre");
            yield return new WaitForSeconds(5f);
            yield return Captura("A1_07_poza_llenandose");
            yield return Esperar(() => Estado.Tiene(C.A1) && !a1.EnCurso && !sesion.EnCinematica, "La cascada madre cae, la Poza se llena y el cauce corre", 30f);
            Comprobar(Mathf.Abs(a1.NivelPoza - MundoJardines.CotaPoza) < 0.05f, $"Nivel de la Poza: {a1.NivelPoza:F2}");
            bool flotan = a1.Nenufares.Count == MundoJardines.Nenufares.Length;
            foreach (Transform n in a1.Nenufares) flotan &= n.gameObject.activeInHierarchy;
            Comprobar(flotan, $"Los {a1.Nenufares.Count} nenúfares flotan");

            // Bajada por la pared oeste (detrás del Velo), Abril de nuevo y cruce por los nenúfares.
            // (Tras la recarga la escena es otra: se vuelve a buscar a Abril.)
            pdAbril = Personaje("Z3_Canon", "Abril").Find("PuntoDialogo");
            yield return Ruta(pdAbril.position, true);
            yield return Interactuar("Hablar con Abril");
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A1Abrazo), "Abril, después del agua");
            yield return Captura("A1_08_poza_llena");
            yield return Ruta(MundoJardines.Suelo(0f, 450f), true);
            Comprobar(Pos.z > 445f && Pos.y > 12f, $"Cruce por los nenúfares y la grieta hasta el Corazón ({Pos})");
            Comprobar(sesion.Regreso.Devoluciones == 0, "Sin caídas en todo el recorrido");
            yield return Captura("A2_01_corazon_dormido");
        }

        // ================================================================ A2

        IEnumerator ProbarA2()
        {
            A2CorazonDelJardin a2 = sesion.A2;
            Transform pdCelia = Personaje("Z4_Corazon", "Celia").Find("PuntoDialogo");
            yield return Ruta(pdCelia.position);
            yield return Interactuar("Hablar con Celia");
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A2Celia), "Celia cuenta la historia de las tres semillas");
            for (int n = 1; n <= 3; n++)
            {
                Transform s = sesion.Zona("Z4_Corazon").Find("Acertijos/A2_Semilla" + n + "/PuntoInteraccion");
                yield return Ruta(s.position, true);
                yield return Interactuar("Despertar la semilla");
                yield return Esperar(() => !sesion.EnCinematica && Estado.Tiene(C.A2Semilla(n)), "Semilla " + n + " despierta", 10f);
                yield return Captura($"A2_0{1 + n}_semilla{n}");
            }
            yield return Esperar(() => sesion.EnCinematica, "Despertar del Árbol (cinemática)", 4f);
            yield return new WaitForSeconds(4.5f);
            yield return Captura("A2_05_despertar_tronco");
            yield return new WaitForSeconds(5f);
            yield return Captura("A2_06_despertar_ola");
            yield return Esperar(() => Estado.Tiene(C.A2) && !sesion.EnCinematica && !a2.Despertando, "El Árbol despierta y el jardín crece", 30f);
            Comprobar(sesion.Atmosfera != null && sesion.Atmosfera.radioVida >= A2CorazonDelJardin.RadioDespierto - 1f && sesion.Atmosfera.corazonDespierto > 0.99f,
                "El color ha vuelto a todo el valle (frente del Corazón)");
            Comprobar(a2.OlmoFinal.gameObject.activeInHierarchy, "Olmo aparece en el promontorio");
            yield return new WaitForSeconds(1f);
            yield return Captura("A2_07_arbol_despierto");

            yield return Ruta(a2.OlmoFinal.Find("PuntoDialogo").position, true);
            yield return Interactuar("Hablar con Olmo");
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.Final), "Última conversación con Olmo");
            yield return new WaitForSeconds(2.5f);
            yield return Captura("A2_08_fin_del_cuarto_mundo");
            yield return Esperar(() => !sesion.EnCinematica, "Fin del encuadre final", 8f);
            Comprobar(sesion.Hud.TextoObjetivo.Contains("Contempla"), "Objetivo final: «" + sesion.Hud.TextoObjetivo + "»");
            yield return Captura("A2_09_contemplacion");
        }

        // ================================================================ guardado y recarga

        IEnumerator ProbarGuardado()
        {
            yield return null;
            string json = File.Exists(ProgresoJardines.Ruta) ? File.ReadAllText(ProgresoJardines.Ruta) : "";
            foreach (string id in new[] { C.A0, C.A0Brote(1), C.A0Brote(2), C.A0Brote(3), C.A1Lirio1, C.A1, C.A2Semilla(1), C.A2Semilla(2), C.A2Semilla(3), C.A2, C.Final })
                Comprobar(json.Contains("\"" + id + "\""), "Guardado en disco: " + id);
            Comprobar(!json.Contains("ruinas.") && !json.Contains("rescoldo.") && Path.GetFileName(ProgresoJardines.Ruta) == "jardines_autotest.json",
                "El guardado de los Jardines es propio y no toca el de otros mundos");
            Nota($"Duración del recorrido: {Time.time - inicio:F0} s de juego.");
        }

        IEnumerator ComprobarRecarga()
        {
            A1AguaQueVuelve a1 = sesion.A1;
            A2CorazonDelJardin a2 = sesion.A2;
            Comprobar(Estado.Tiene(C.A0) && Estado.Tiene(C.A1) && Estado.Tiene(C.A2) && Estado.Tiene(C.Final), "La partida vuelve con los tres acertijos y el final");
            Comprobar(Vector3.Distance(Pos, sesion.Checkpoints[C.PuntoSeguro("CP_Contemplacion")].position) < 1.5f, $"Reaparece en el promontorio ({Pos})");
            Comprobar(sesion.A0.MuroAbierto, "A0: el muro de raíces sigue abierto");
            Comprobar(Mathf.Abs(a1.NivelPoza - MundoJardines.CotaPoza) < 0.05f, "A1: la Poza sigue llena");
            bool flotan = true;
            foreach (Transform n in a1.Nenufares) flotan &= n.gameObject.activeInHierarchy;
            Comprobar(flotan, "A1: los nenúfares siguen a flote");
            Comprobar(sesion.Atmosfera.radioVida >= A2CorazonDelJardin.RadioDespierto - 1f && sesion.Atmosfera.corazonDespierto > 0.99f, "A2: el jardín sigue despierto (color y aire)");
            Comprobar(a2.OlmoFinal.gameObject.activeInHierarchy, "A2: Olmo sigue en el promontorio");
            Comprobar(!sesion.EnCinematica && !sesion.Hud.DialogoAbierto, "Ninguna cinemática se repite al cargar");
            Comprobar(sesion.Hud.TextoObjetivo.Contains("Contempla"), "Objetivo tras el final: «" + sesion.Hud.TextoObjetivo + "»");
            yield return Captura("R_01_promontorio");
            // Volver andando desde el Corazón hasta el cañón, por los nenúfares.
            yield return Ruta(MundoJardines.Suelo(-3f, 360f), true);
            Comprobar(Pos.z < 368f && sesion.Regreso.Devoluciones == 0, $"De vuelta al cañón por los nenúfares, sin caídas ({Pos})");
            yield return Captura("R_02_canon_lleno");
            Comprobar(sesion.Guia.Camino(Pos, MundoJardines.Suelo(0f, 200f)).Count > 0, "La guía encuentra el camino de vuelta por el desfiladero abierto");
        }

        IEnumerator RecargarEscena()
        {
            Teclas();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            yield return EsperarSesion();
            Comprobar(sesion != null, "La escena se recarga con la partida guardada");
        }

        // ================================================================ movimiento e interacción

        IEnumerator Ruta(Vector3 destino, bool correr = false)
        {
            if (fallo) yield break;
            List<Vector3> camino = sesion.Guia.Camino(Pos, destino);
            if (camino.Count == 0) { Comprobar(false, $"La guía no encuentra camino de {Pos} a {destino}"); yield break; }
            Nota($"Ruta de {Pos} a {destino}: {camino.Count} puntos");
            for (int i = 1; i < camino.Count && !fallo; i++)
                yield return Caminar(camino[i], correr, i == camino.Count - 1 ? 0.34f : 0.9f);
        }

        IEnumerator Interactuar(string indicacion)
        {
            if (fallo) yield break;
            float limite = Time.time + 6f;
            string actual = "";
            while (Time.time < limite)
            {
                actual = sesion.Enfocado != null ? sesion.Enfocado.Indicacion : "sin indicación";
                if (actual.StartsWith(indicacion, StringComparison.Ordinal)) break;
                yield return null;
            }
            if (!actual.StartsWith(indicacion, StringComparison.Ordinal))
            {
                Comprobar(false, $"«{indicacion}» en {Pos}: se ve «{actual}»");
                foreach (InteractuableJardines c in InteractuableJardines.Activos)
                    if (c != null && Vector3.Distance(c.Punto, Pos) < 8f)
                        Nota($"{c.name}: punto {c.Punto} a {Vector3.Distance(c.Punto, Pos):F2} m, radio {c.Radio}, disponible {c.Disponible(sesion)}");
                yield break;
            }
            yield return Tecla(Key.E);
        }

        IEnumerator Dialogo()
        {
            if (fallo) yield break;
            for (int i = 0; i < 60 && sesion.Hud.DialogoAbierto; i++) { yield return Tecla(Key.E); yield return new WaitForSeconds(0.08f); }
            Comprobar(!sesion.Hud.DialogoAbierto, "Diálogo avanzado con E hasta el final");
        }

        IEnumerator Esperar(Func<bool> condicion, string paso, float segundos = 10f)
        {
            if (fallo) yield break;
            float fin = Time.time + segundos;
            while (!fallo && !condicion() && Time.time < fin) yield return null;
            if (!fallo) Comprobar(condicion(), paso);
        }

        IEnumerator Tecla(Key k)
        {
            InputSystem.QueueStateEvent(teclado, new KeyboardState(k));
            yield return null;
            InputSystem.QueueStateEvent(teclado, new KeyboardState());
            yield return null;
            yield return null;
        }

        void Teclas(params Key[] teclas) => InputSystem.QueueStateEvent(teclado, new KeyboardState(teclas));

        Key[] Relativo(Vector3 delta, bool correr = false)
        {
            delta.y = 0f;
            Transform cam = Camera.main.transform;
            Vector3 frente = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            Vector3 derecha = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
            Vector2 r = new Vector2(Vector3.Dot(delta, derecha), Vector3.Dot(delta, frente)).normalized;
            var teclas = new List<Key>(3);
            if (correr && delta.magnitude > 2.5f) teclas.Add(Key.LeftShift);
            if (Mathf.Abs(r.x) > 0.39f) teclas.Add(r.x > 0 ? Key.D : Key.A);
            if (Mathf.Abs(r.y) > 0.39f) teclas.Add(r.y > 0 ? Key.W : Key.S);
            return teclas.ToArray();
        }

        Collider SueloBajo()
        {
            return Physics.Raycast(Pos + Vector3.up * 0.5f, Vector3.down, out RaycastHit h, 3f, ~0, QueryTriggerInteraction.Ignore) ? h.collider : null;
        }

        IEnumerator Caminar(Vector3 destino, bool correr = false, float tolerancia = 0.34f)
        {
            if (fallo) yield break;
            float fin = Time.time + 25f;
            int devoluciones = sesion.Regreso.Devoluciones;
            Vector3 ultima = Pos, marca = Pos;
            float revision = Time.time + 3f;
            int atascos = 0;
            while (!fallo && Time.time < fin)
            {
                Vector3 delta = destino - Pos;
                delta.y = 0f;
                if (delta.magnitude < tolerancia) break;
                if (sesion.Regreso.Devoluciones != devoluciones)
                { Teclas(); Comprobar(false, $"Caída inesperada camino de {destino}, desde {ultima}: {sesion.Regreso.UltimaCausa}"); yield break; }
                if (Time.time > revision)
                {
                    if (Vector3.Distance(Pos, marca) < 0.5f)
                    {
                        Nota($"Sin avanzar hacia {destino}: en {Pos}, suelo «{SueloBajo()?.name}», teclas {string.Join("+", Relativo(delta, correr))}");
                        // Un salto corto si un escalón o una raíz detiene el paso (como haría quien juega).
                        if (++atascos <= 3) { Teclas(Relativo(delta, correr)); yield return Tecla(Key.Space); }
                    }
                    marca = Pos; revision = Time.time + 3f;
                }
                ultima = Pos;
                Teclas(Relativo(delta, correr));
                yield return null;
            }
            Teclas();
            yield return new WaitForSeconds(0.12f);
            if (!fallo && Time.time >= fin) Comprobar(false, $"Caminar a {destino}: atascada en {Pos}");
        }

        // ================================================================ capturas

        IEnumerator Captura(string nombre)
        {
            var camara = Camera.main;
            var canvas = sesion != null ? sesion.Hud.Canvas : null;
            if (camara == null || canvas == null) yield break;
            yield return new WaitForEndOfFrame();
            var scaler = canvas.GetComponent<CanvasScaler>();
            RenderMode modo = canvas.renderMode;
            Camera anterior = canvas.worldCamera;
            RenderTexture salida = camara.targetTexture, activa = RenderTexture.active;
            float factor = canvas.scaleFactor, distancia = canvas.planeDistance;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            if (scaler != null) scaler.enabled = false;
            camara.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camara;
            canvas.scaleFactor = 1280f / 1920f;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            camara.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Carpeta, nombre + ".jpg"), tex.EncodeToJPG(86));
            RenderTexture.active = activa;
            camara.targetTexture = salida;
            canvas.renderMode = modo;
            canvas.worldCamera = anterior;
            canvas.scaleFactor = factor;
            canvas.planeDistance = distancia;
            if (scaler != null) scaler.enabled = true;
            rt.Release();
            Destroy(rt);
            Destroy(tex);
            yield return null;
        }

        void Finalizar()
        {
            if (terminada) return;
            if (fps.Count > 0)
            {
                fps.Sort();
                Nota($"FPS en el editor (orientativo, no es la GPU objetivo): mediana {fps[fps.Count / 2]:F0}, mínimo {fps[0]:F0}, muestras {fps.Count}.");
            }
            Comprobar(!fallo, $"FIN · {pasos} comprobaciones");
            terminada = true;
            Teclas();
            InputSystem.RemoveDevice(teclado);
            UnityEditor.EditorApplication.Exit(fallo ? 4 : 0);
        }
    }
}
#endif
