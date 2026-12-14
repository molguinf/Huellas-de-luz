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
using C = HuellasDeLuz.Reino.ContenidoReino;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// Recorrido automático de El Reino de los Perritos con teclado virtual (mismo método que las pruebas de los otros
    /// mundos). Solo en el editor y solo con «-reino-autotest», que además aísla el guardado en reino_autotest.json:
    ///  · completa: A0 (tres luces del puente, portal) → A1 (tres fragmentos, tres soportes, puente reconstruido) →
    ///    A2 (tres flores, árbol y arco) → reencuentro entero hasta los créditos → guardado en disco;
    ///  · «-reino-desde-a1», «-reino-desde-a2», «-reino-desde-final»: empiezan con la partida sembrada;
    ///  · «-reino-recarga»: abre la partida que dejó la anterior y comprueba que todo vuelve resuelto, sin cinemáticas.
    /// Se camina de verdad por las rutas de la guía; la prueba no teletransporta a la protagonista.
    /// Informe: Docs/Revisiones/Reino/{recorrido|recarga|desde_*}.txt y capturas .jpg.
    /// </summary>
    public sealed class ReinoAutotest : MonoBehaviour
    {
        const string Carpeta = "Docs/Revisiones/Reino";
        static bool Recarga => Array.IndexOf(Environment.GetCommandLineArgs(), "-reino-recarga") >= 0;
        static bool DesdeA1 => Array.IndexOf(Environment.GetCommandLineArgs(), "-reino-desde-a1") >= 0;
        static bool DesdeA2 => Array.IndexOf(Environment.GetCommandLineArgs(), "-reino-desde-a2") >= 0;
        static bool DesdeFinal => Array.IndexOf(Environment.GetCommandLineArgs(), "-reino-desde-final") >= 0;
        static string Informe => Path.Combine(Carpeta, Recarga ? "recarga.txt" : DesdeA1 ? "desde_a1.txt" : DesdeA2 ? "desde_a2.txt" : DesdeFinal ? "desde_final.txt" : "recorrido.txt");

        SesionReino sesion;
        Keyboard teclado;
        bool fallo, terminada;
        int pasos;
        float inicio;
        readonly List<float> fps = new List<float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), ProgresoReino.ArgumentoPrueba) < 0) return;
            InputSystem.settings = Instantiate(InputSystem.settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            var raiz = new GameObject("Recorrido de El Reino por teclado");
            DontDestroyOnLoad(raiz);
            raiz.AddComponent<ReinoAutotest>();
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
            Debug.Log("REINO_PRUEBA " + texto);
            if (!valor) fallo = true;
        }

        void Nota(string texto)
        {
            File.AppendAllText(Informe, "      " + texto + Environment.NewLine);
            Debug.Log("REINO_PRUEBA · " + texto);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Carpeta);
            File.WriteAllText(Informe, $"Prueba de El Reino ({(Recarga ? "recarga" : "recorrido completo")}) · {DateTime.Now:yyyy-MM-dd HH:mm} · guardado {ProgresoReino.Ruta}{Environment.NewLine}");
            teclado = InputSystem.AddDevice<Keyboard>();
            yield return EsperarSesion();
            inicio = Time.time;
            if (sesion == null) { Comprobar(false, "La sesión de El Reino se instala al abrir la escena"); Finalizar(); yield break; }
            StartCoroutine(MedirFps());
            if (Recarga) yield return ComprobarRecarga();
            else
            {
                bool a0 = !DesdeA1 && !DesdeA2 && !DesdeFinal, a1 = !DesdeA2 && !DesdeFinal, a2 = !DesdeFinal;
                if (a0) yield return ProbarA0();
                if (!fallo && a1) yield return ProbarA1();
                if (!fallo && a2) yield return ProbarA2();
                if (!fallo) yield return ProbarFinal();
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
                sesion = FindAnyObjectByType<SesionReino>();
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
        ProgresoReino Estado => sesion.Progreso;
        Transform Acertijo(string zona, string ruta) => sesion.Zona(zona).Find("Acertijos/" + ruta);

        // ================================================================ A0 · las luces del camino

        IEnumerator ProbarA0()
        {
            A0LucesDelCamino a0 = sesion.A0;
            Comprobar(Estado.Tiene(C.Llegada) && Vector3.Distance(Pos, sesion.Llegada) < 2f, $"Llegada a la plaza del Gran Puente con partida nueva ({Pos})");
            Comprobar(sesion.Hud.TextoObjetivo.Contains("luces"), "Objetivo inicial: «" + sesion.Hud.TextoObjetivo + "»");
            yield return Captura("A0_01_llegada");
            yield return Tecla(Key.Q);
            Comprobar(sesion.Guia.Solicitudes == 1 && sesion.Guia.UltimaRuta.Count >= 2, $"Q traza una estela hacia la primera luz ({sesion.Guia.UltimaRuta.Count} puntos)");
            yield return Tecla(Key.M);
            Comprobar(sesion.Hud.MapaAbierto && Time.timeScale == 0f, "M abre el mapa y detiene el tiempo");
            yield return Captura("A0_02_mapa");
            yield return Tecla(Key.M);
            Comprobar(!sesion.Hud.Modal && Time.timeScale == 1f, "M vuelve a cerrar el mapa");
            yield return Tecla(Key.Tab);
            Comprobar(sesion.Hud.DiarioAbierto, $"Tab abre el Cuaderno ({sesion.Hud.NotasVisibles} notas)");
            yield return Captura("A0_03_cuaderno");
            yield return Tecla(Key.Tab);
            Comprobar(sesion.Guia.Camino(Pos, MundoReino.Suelo(0f, 300f)).Count == 0, "Con el velo cerrado, la guía no encuentra paso a las praderas");

            for (int n = 1; n <= 3; n++)
            {
                int k = n;
                Transform l = Acertijo("Z1_Puente", "A0_Luz" + n);
                yield return Ruta(l.Find("PuntoInteraccion").position, true);
                yield return Interactuar("Encender la luz");
                yield return Esperar(() => Estado.Tiene(C.A0Luz(k)) && !sesion.EnCinematica, $"Luz {k} encendida ({a0.Encendidas}/3)", 30f);
                yield return Captura($"A0_0{3 + n}_luz{n}");
            }
            yield return Esperar(() => a0.Completado && a0.PortalAbierto && !sesion.EnCinematica, "Las tres luces abren el portal", 40f);
            yield return Captura("A0_07_portal_abierto");
            yield return Ruta(MundoReino.Suelo(0f, 278f), true);
            Comprobar(Pos.z > 262f && sesion.Regreso.Devoluciones == 0, $"Cruza el portal a Las Praderas Eternas sin caídas ({Pos})");
            yield return Captura("A0_08_praderas");
        }

        // ================================================================ A1 · el puente de las estrellas

        IEnumerator ProbarA1()
        {
            A1PuenteDeLasEstrellas a1 = sesion.A1;
            yield return Ruta(MundoReino.Suelo(0f, 625f), true);
            yield return Esperar(() => Estado.Tiene(C.A1Visto) && !sesion.EnCinematica, "Ve el puente incompleto (A1 presentado)", 25f);
            yield return Captura("A1_01_puente_roto");
            Comprobar(sesion.Guia.Camino(Pos, MundoReino.Suelo(0f, 700f)).Count == 0, "Con el puente roto, la guía no encuentra paso al jardín");
            for (int n = 1; n <= 3; n++)
            {
                int k = n;
                Transform f = Acertijo("Z3_Valle", "A1_Fragmento" + n);
                yield return Ruta(f.Find("PuntoInteraccion").position, true);
                yield return Interactuar("Recoger el fragmento de luz");
                yield return Esperar(() => Estado.Tiene(C.A1Fragmento(k)) && !sesion.EnCinematica, $"Fragmento {k} recogido (lleva {a1.Llevando})", 20f);
                yield return Captura($"A1_0{1 + n}_fragmento{n}");
            }
            for (int n = 1; n <= 3; n++)
            {
                int k = n;
                Transform so = Acertijo("Z3_Valle", "A1_Soporte" + n);
                yield return Ruta(so.Find("PuntoInteraccion").position);
                yield return Interactuar("Colocar un fragmento de luz");
                yield return Esperar(() => Estado.Tiene(C.A1Soporte(k)) && (k == 3 || !sesion.EnCinematica), $"Fragmento colocado en el soporte {k}", 20f);
            }
            yield return Esperar(() => a1.Completado && a1.PasoAbierto && !sesion.EnCinematica, "El puente de las estrellas se reconstruye y la cascada despierta", 60f);
            yield return Captura("A1_05_puente_entero");
            yield return Ruta(MundoReino.Suelo(0f, 692f), true);
            Comprobar(Pos.z > 682f && sesion.Regreso.Devoluciones == 0, $"Cruza el puente de las estrellas sin caídas ({Pos})");
        }

        // ================================================================ A2 · el jardín del amor

        IEnumerator ProbarA2()
        {
            A2JardinDelAmor a2 = sesion.A2;
            yield return Ruta(MundoReino.Suelo(0f, 704f), true);
            yield return Captura("A2_01_jardin_dormido");
            Comprobar(sesion.Guia.Camino(Pos, MundoReino.Suelo(0f, 860f)).Count == 0, "Con el arco cerrado, la guía no encuentra paso al prado");
            for (int n = 1; n <= 3; n++)
            {
                int k = n;
                Transform f = Acertijo("Z4_Jardin", "A2_Flor" + n);
                yield return Ruta(f.Find("PuntoInteraccion").position, true);
                yield return Interactuar("Despertar la flor antigua");
                yield return Esperar(() => Estado.Tiene(C.A2Flor(k)) && (k == 3 || !sesion.EnCinematica), $"Flor {k} despierta", 25f);
                yield return Captura($"A2_0{1 + n}_flor{n}");
            }
            yield return Esperar(() => a2.Completado && a2.ArcoAbierto && !sesion.EnCinematica, "El jardín despierta y el arco se abre", 80f);
            Comprobar(sesion.Atmosfera.radioVida >= A2JardinDelAmor.RadioDespierto - 1f && sesion.Atmosfera.jardinDespierto > 0.99f, "El color vuelve a todo el jardín");
            yield return Captura("A2_05_jardin_despierto");
            yield return Ruta(MundoReino.Suelo(0f, 812f), true);
            Comprobar(Pos.z > 804f && sesion.Regreso.Devoluciones == 0, $"Cruza el arco de glicinas ({Pos})");
        }

        // ================================================================ el reencuentro

        IEnumerator ProbarFinal()
        {
            ReencuentroFinal fin = sesion.Final;
            yield return Ruta(MundoReino.Suelo(MundoReino.Reencuentro.x, MundoReino.Reencuentro.y - 1f));
            yield return Esperar(() => fin.EnCurso, "Empieza el reencuentro al llegar al claro", 20f);
            string visto = "";
            var capturados = new HashSet<string>();
            float limite = Time.time + 420f;
            float distAbrazoMin = 99f, distAbrazoMax = 0f;
            while (!fallo && Time.time < limite && (fin.EnCurso || !Estado.Tiene(C.Final)))
            {
                if (fin.Paso != visto)
                {
                    visto = fin.Paso;
                    Nota($"Reencuentro: paso «{visto}» a los {Time.time - inicio:F0} s");
                }
                if (visto == "abrazo" && fin.PerritaVisible)
                {
                    float d = Vector2.Distance(new Vector2(fin.Perrita.transform.position.x, fin.Perrita.transform.position.z), new Vector2(Pos.x, Pos.z));
                    distAbrazoMin = Mathf.Min(distAbrazoMin, d);
                    distAbrazoMax = Mathf.Max(distAbrazoMax, d);
                }
                if (!capturados.Contains(visto) && visto != "")
                {
                    capturados.Add(visto);
                    yield return new WaitForSeconds(visto == "figura" ? 2.5f : visto == "abrazo" ? 2f : 1f);
                    yield return Captura("F_" + capturados.Count.ToString("00") + "_" + visto);
                }
                yield return null;
            }
            foreach (string paso in new[] { "llegada", "horizonte", "figura", "reconoce", "carrera", "abrazo", "caricia", "juego", "paseo", "creditos", "fin" })
                Comprobar(capturados.Contains(paso), "Paso del reencuentro: " + paso);
            if (distAbrazoMax > 0f)
                Comprobar(distAbrazoMin > 0.25f && distAbrazoMax < 1.3f, $"Abrazo: la perrita está junto a ella sin atravesarla (distancia {distAbrazoMin:F2}–{distAbrazoMax:F2} m)");
            Comprobar(Estado.Tiene(C.Reencuentro) && Estado.Tiene(C.Final) && !sesion.EnCinematica, "El reencuentro termina y devuelve el control");
            Comprobar(fin.PerritaVisible, "La perrita se queda con ella después de los créditos");
            yield return Captura("F_99_juntas");
            // Pasear un poco: la perrita la sigue.
            Vector3 destino = MundoReino.Suelo(Pos.x + 12f, Pos.z + 6f);
            yield return Ruta(destino);
            yield return new WaitForSeconds(2.5f);
            float sigue = Vector3.Distance(fin.Perrita.transform.position, Pos);
            Comprobar(sigue < 5f, $"La perrita la acompaña al caminar ({sigue:F1} m)");
        }

        // ================================================================ guardado y recarga

        IEnumerator ProbarGuardado()
        {
            yield return null;
            string json = File.Exists(ProgresoReino.Ruta) ? File.ReadAllText(ProgresoReino.Ruta) : "";
            foreach (string id in new[] { C.A0, C.A0Luz(1), C.A0Luz(2), C.A0Luz(3), C.A1Fragmento(1), C.A1Soporte(3), C.A1, C.A2Flor(1), C.A2Flor(2), C.A2Flor(3), C.A2, C.Reencuentro, C.Final })
                Comprobar(json.Contains("\"" + id + "\""), "Guardado en disco: " + id);
            Comprobar(!json.Contains("jardines.") && !json.Contains("ruinas.") && !json.Contains("rescoldo.") && Path.GetFileName(ProgresoReino.Ruta) == "reino_autotest.json",
                "El guardado de El Reino es propio y no toca el de otros mundos");
            Nota($"Duración del recorrido: {Time.time - inicio:F0} s de juego.");
        }

        IEnumerator ComprobarRecarga()
        {
            Comprobar(Estado.Tiene(C.A0) && Estado.Tiene(C.A1) && Estado.Tiene(C.A2) && Estado.Tiene(C.Final), "La partida vuelve con los tres acertijos y el final");
            Comprobar(sesion.A0.PortalAbierto, "A0: el portal sigue abierto");
            Comprobar(sesion.A1.PasoAbierto, "A1: el puente de las estrellas sigue entero");
            Comprobar(sesion.A2.ArcoAbierto && sesion.Atmosfera.radioVida >= A2JardinDelAmor.RadioDespierto - 1f, "A2: el jardín sigue despierto y el arco abierto");
            Comprobar(sesion.Final.PerritaVisible, "La perrita sigue con ella");
            Comprobar(!sesion.EnCinematica && !sesion.Hud.DialogoAbierto, "Ninguna cinemática se repite al cargar");
            yield return Captura("R_01_vuelta");
            yield return Ruta(MundoReino.Suelo(0f, 690f), true);
            Comprobar(Pos.z < 700f && sesion.Regreso.Devoluciones == 0, $"De vuelta al jardín por el arco, sin caídas ({Pos})");
            yield return Ruta(MundoReino.Suelo(0f, 628f), true);
            Comprobar(Pos.z < 640f && sesion.Regreso.Devoluciones == 0, $"De vuelta al valle por el puente de las estrellas ({Pos})");
            yield return Captura("R_02_valle");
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
                foreach (InteractuableReino c in InteractuableReino.Activos)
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
