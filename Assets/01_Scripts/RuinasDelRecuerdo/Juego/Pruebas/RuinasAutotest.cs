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
using C = HuellasDeLuz.Ruinas.ContenidoRuinas;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Recorrido automático de A0–A2 con teclado virtual (mismo método que RescoldoA1Prueba). Solo en el editor y solo con
    /// «-ruinas-autotest», que además aísla el guardado en ruinas_autotest.json. Dos pasadas:
    ///  · completa: A0 → A1 (aviso, sostén, recarga a mitad del puente, caída) → A2 (recuerdos, error, solución);
    ///  · «-ruinas-recarga»: abre la partida que dejó la anterior y comprueba que todo vuelve resuelto.
    /// Se camina de verdad por las rutas de la guía (Q); no hay teletransportes de la prueba.
    /// Informe: Docs/Revisiones/Ruinas/A0_A2/{recorrido|recarga}.txt y capturas .jpg.
    /// </summary>
    public sealed partial class RuinasAutotest : MonoBehaviour
    {
        static string Carpeta => SegundaEtapa ? "Docs/Revisiones/Ruinas/A3_A5" : "Docs/Revisiones/Ruinas/A0_A2";
        static bool Recarga => Array.IndexOf(Environment.GetCommandLineArgs(), "-ruinas-recarga") >= 0;
        static string Informe => Path.Combine(Carpeta, Recarga ? "recarga.txt" : "recorrido.txt");

        SesionRuinas sesion;
        Keyboard teclado;
        bool fallo, terminada;
        int pasos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), ProgresoRuinas.ArgumentoPrueba) < 0) return;
            InputSystem.settings = Instantiate(InputSystem.settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            var raiz = new GameObject("Recorrido de las Ruinas por teclado");
            DontDestroyOnLoad(raiz);
            raiz.AddComponent<RuinasAutotest>();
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
            string texto = $"{(valor ? "OK   " : "FALLO")} [{Time.time,6:F1}s] {paso}";
            File.AppendAllText(Informe, texto + Environment.NewLine);
            Debug.Log("RUINAS_PRUEBA " + texto);
            if (!valor) fallo = true;
        }

        void Nota(string texto)
        {
            File.AppendAllText(Informe, "      " + texto + Environment.NewLine);
            Debug.Log("RUINAS_PRUEBA · " + texto);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Carpeta);
            File.WriteAllText(Informe, $"Prueba de {(SegundaEtapa ? "A3–A5" : "A0–A2")} · {DateTime.Now:yyyy-MM-dd HH:mm} · guardado {ProgresoRuinas.Ruta}{Environment.NewLine}");
            teclado = InputSystem.AddDevice<Keyboard>();
            yield return EsperarSesion();
            if (sesion == null) { Comprobar(false, "La sesión de las Ruinas se instala al abrir la escena"); Finalizar(); yield break; }
            if (SegundaEtapa) yield return (Recarga ? ComprobarRecargaA3A5() : ProbarA3A5());
            else if (Recarga) yield return ComprobarRecarga();
            else
            {
                yield return ProbarA0();
                if (!fallo) yield return ProbarA1();
                if (!fallo) yield return ProbarA2();
                if (!fallo) yield return ProbarGuardado();
            }
            Finalizar();
        }

        IEnumerator EsperarSesion()
        {
            sesion = null;
            float limite = Time.realtimeSinceStartup + 60f;
            while ((sesion == null || !sesion.Lista) && Time.realtimeSinceStartup < limite)
            {
                sesion = FindAnyObjectByType<SesionRuinas>();
                yield return null;
            }
            if (sesion != null && !sesion.Lista) sesion = null;
            // El título del mundo se desvanece solo; se deja pasar para que no tape las capturas.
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

        Vector3 Pos => sesion.Protagonista.transform.position;
        ProgresoRuinas Estado => sesion.Progreso;

        // ================================================================ A0

        IEnumerator ProbarA0()
        {
            A0PrimerEco a0 = sesion.A0;
            Comprobar(Estado.Tiene(C.Llegada) && Vector3.Distance(Pos, sesion.Llegada) < 1.5f, "Llegada al vestíbulo del Atrio con partida nueva");
            Comprobar(sesion.Hud.TextoObjetivo == "Acércate al guardián.", "Objetivo inicial: «" + sesion.Hud.TextoObjetivo + "»");
            yield return Captura("A0_01_llegada");

            yield return Tecla(Key.Q);
            Comprobar(sesion.Guia.Solicitudes == 1 && sesion.Guia.UltimaRuta.Count > 2, $"Q traza una estela hacia Iriel ({sesion.Guia.UltimaRuta.Count} puntos)");
            yield return Tecla(Key.M);
            Comprobar(sesion.Hud.MapaAbierto && Time.timeScale == 0f, "M abre el mapa y detiene el tiempo");
            yield return Captura("A0_02_mapa");
            yield return Tecla(Key.M);
            Comprobar(!sesion.Hud.Modal && Time.timeScale == 1f, "M vuelve a cerrar el mapa");

            // Tocar la estela antes de hablar con Iriel: no despierta el eco, se explica por qué.
            yield return Ruta(a0.Ancla.Punto);
            yield return Interactuar("Tocar la estela");
            Comprobar(!a0.Arcada.Recordado && sesion.Hud.TextoAviso.Contains("guardián"), "La estela no responde antes de hablar con Iriel");

            Transform pdIriel = sesion.Zona("Z01_Atrio").Find("Personajes/Iriel/PuntoDialogo");
            yield return Ruta(pdIriel.position);
            yield return Interactuar("Hablar");
            Comprobar(sesion.Hud.HablanteActual == "Iriel", "Conversación con Iriel");
            yield return Captura("A0_03_iriel");
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A0Iriel) && Estado.Tiene(C.A0Pista), "Iriel registra su pista en el Cuaderno");
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z01_Patio"), "Punto seguro: patio");

            yield return Ruta(a0.Ancla.Punto);
            yield return Interactuar("Tocar la estela");
            Comprobar(a0.Arcada.Recordado && Estado.Tiene(C.A0EcoVisto), "La estela despierta la arcada recordada");
            Comprobar(sesion.EnCinematica, "Primera vez: encuadre de la reconstrucción");
            yield return Esperar(() => !sesion.EnCinematica && a0.Arcada.Solido, "La arcada es sólida al terminar el encuadre", 6f);
            yield return Captura("A0_04_arcada_recordada");

            // Expirar sobre suelo firme: aviso a los 8 s y desaparición sin castigo; reactivar es gratis.
            a0.Arcada.AdelantarTiempo(a0.Arcada.Restante - 7.5f);
            yield return new WaitForSeconds(0.3f);
            Comprobar(a0.Arcada.EnAviso && sesion.Hud.EcoEnPantalla && sesion.Hud.TextoEco.Contains("se desvanece"), "Aviso de los últimos 8 s (barra y texto)");
            yield return Captura("A0_05_aviso");
            a0.Arcada.AdelantarTiempo(30f);
            yield return Esperar(() => a0.Arcada.Estado == EcoDelPasado.Fase.Presente && !a0.Arcada.Solido, "Sin nadie encima, la arcada se desvanece y vuelve la ruina", 4f);
            yield return Interactuar("Tocar la estela");
            yield return Esperar(() => a0.Arcada.Solido && !sesion.EnCinematica, "La estela se reactiva sin penalización y sin repetir el encuadre", 3f);

            // Cruzar el umbral; a mitad del arco el recuerdo «expira» y la sostiene hasta salir.
            List<Vector3> cruce = sesion.Guia.Camino(Pos, a0.PuntoFinal);
            Comprobar(cruce.Count > 1, $"Con la arcada recordada, la guía encuentra paso por el umbral ({cruce.Count} puntos)");
            yield return Caminar(new Vector3(0f, 0f, 21.5f));
            yield return Caminar(new Vector3(0f, 0f, 23.5f));
            Comprobar(sesion.Protagonista.IsGrounded && Pos.y > -0.5f, $"Sobre la arcada recordada (y = {Pos.y:F2})");
            a0.Arcada.AdelantarTiempo(60f);
            yield return new WaitForSeconds(0.6f);
            Comprobar(a0.Arcada.Estado == EcoDelPasado.Fase.Sosteniendo && a0.Arcada.Solido && Pos.y > -0.5f,
                "Al expirar con ella encima, la arcada la sostiene");
            yield return Captura("A0_06_sosteniendo");
            yield return Caminar(a0.PuntoFinal);
            yield return Esperar(() => Estado.Tiene(C.A0), "A0 se registra al pisar suelo firme al otro lado", 4f);
            Comprobar(a0.Arcada.Estado == EcoDelPasado.Fase.Restaurado && a0.Arcada.Restaurado.activeSelf, "La arcada queda restaurada");
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z01_Salida"), "Punto seguro: salida del Atrio");
            Comprobar(sesion.AcertijoActual == sesion.A1, "El objetivo pasa al Puente: «" + sesion.Hud.TextoObjetivo + "»");
            yield return new WaitForSeconds(1.8f);
            yield return Captura("A0_07_restaurada");
        }

        // ================================================================ A1

        IEnumerator ProbarA1()
        {
            A1PuenteAusente a1 = sesion.A1;
            Transform pdElian = sesion.Zona("Z02_Puente").Find("Personajes/Elian/PuntoDialogo");
            yield return Ruta(pdElian.position, true);
            Comprobar(Mathf.Abs(Pos.y - 12f) < 0.6f, "Subida por la gran escalinata hasta el estribo del puente");
            yield return Interactuar("Hablar");
            Comprobar(sesion.Hud.HablanteActual == "Elian", "Conversación con Elian");
            yield return Encuadrado("A1_00_elian_encuadre", sesion.Zona("Z02_Puente").Find("Personajes/Elian"));
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A1Elian) && Estado.Tiene(C.A1Pista), "Elian registra su pista");
            Comprobar(sesion.Guia.Camino(Pos, A1PuenteAusente.CabezaNorte).Count == 0, "Sin tramos recordados, la guía no inventa paso por el puente");
            yield return Captura("A1_01_estribo");

            // Tramo 1: solo él. El 2 y el 3 siguen rotos (no se recuerda todo de una vez).
            yield return Ruta(a1.Anclas[0].Punto);
            yield return Interactuar("Recordar el primer tramo");
            yield return Esperar(() => a1.Tramos[0].Solido, "El primer tramo aparece", 3f);
            Comprobar(!a1.Tramos[1].Recordado && !a1.Tramos[2].Recordado, "Solo el primer tramo: los otros dos siguen rotos");
            yield return Captura("A1_02_tramo1");
            // Desde la estela (a un lado del estribo) se vuelve primero al eje: en línea recta se roza el remate del pretil.
            yield return Caminar(new Vector3(0f, 12f, 64.5f));
            yield return Caminar(new Vector3(0f, 12f, 72f));
            Comprobar(Mathf.Abs(Pos.y - 12f) < 0.5f && sesion.Protagonista.IsGrounded, "Caminando sobre el primer tramo recordado");
            yield return Caminar(A1PuenteAusente.Descanso(0));
            yield return Esperar(() => Estado.Tiene(C.A1Descanso1) && Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z02_Descanso1"),
                "Descanso 1 alcanzado y guardado como punto seguro", 3f);

            // Tramo 2: expira mientras ella está encima → la sostiene; al bajar, se va.
            yield return Ruta(a1.Anclas[1].Punto);
            yield return Interactuar("Recordar el segundo tramo");
            yield return Esperar(() => a1.Tramos[1].Solido, "El segundo tramo aparece desde el descanso", 3f);
            yield return Caminar(new Vector3(0f, 12f, 89f));
            a1.Tramos[1].AdelantarTiempo(a1.Tramos[1].Restante - 6f);
            yield return new WaitForSeconds(0.4f);
            Comprobar(a1.Tramos[1].EnAviso && sesion.Hud.TextoEco.Contains("se desvanece"), "Aviso del segundo tramo en la barra");
            yield return Captura("A1_03_aviso_tramo2");

            // Recarga a mitad de un tramo temporal: nunca se reaparece sobre el eco, sino en el último descanso.
            Nota("Se recarga la escena con la protagonista sobre el segundo tramo recordado.");
            yield return RecargarEscena();
            if (fallo) yield break;
            a1 = sesion.A1;
            Comprobar(Vector3.Distance(Pos, new Vector3(-0.6f, 12f, 81f)) < 1.2f, $"Tras recargar, reaparece en el descanso 1 ({Pos})");
            Comprobar(!a1.Tramos[0].Recordado && !a1.Tramos[1].Recordado && a1.Tramos[0].Estado == EcoDelPasado.Fase.Presente,
                "Los ecos no se guardan: vuelven a ser ruina");
            Comprobar(Estado.Tiene(C.A0) && sesion.A0.Arcada.Estado == EcoDelPasado.Fase.Restaurado, "La arcada de A0 sigue restaurada tras recargar");
            Comprobar(Estado.Tiene(C.A1Elian) && !sesion.Hud.DialogoAbierto, "Elian no repite su presentación");

            yield return Ruta(a1.Anclas[1].Punto);
            yield return Interactuar("Recordar el segundo tramo");
            yield return Esperar(() => a1.Tramos[1].Solido, "Tras recargar, el segundo tramo se recuerda de nuevo", 3f);
            yield return Caminar(new Vector3(0f, 12f, 90f));
            a1.Tramos[1].AdelantarTiempo(60f);
            yield return new WaitForSeconds(0.6f);
            Comprobar(a1.Tramos[1].Estado == EcoDelPasado.Fase.Sosteniendo && Mathf.Abs(Pos.y - 12f) < 0.5f,
                "El tramo expirado la sostiene mientras está encima");
            yield return Captura("A1_04_sosteniendo");
            yield return Caminar(A1PuenteAusente.Descanso(1));
            yield return Esperar(() => a1.Tramos[1].Estado == EcoDelPasado.Fase.Presente, "Al pisar el descanso 2, el tramo sostenido se desvanece", 4f);
            Comprobar(Estado.Tiene(C.A1Descanso2) && Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z02_Descanso2"), "Descanso 2 guardado como punto seguro");

            // Caída: fuera del tercer tramo → vuelta al descanso 2 (nunca a un eco).
            yield return Ruta(a1.Anclas[2].Punto);
            yield return Interactuar("Recordar el tercer tramo");
            yield return Esperar(() => a1.Tramos[2].Solido, "El tercer tramo aparece", 3f);
            yield return Caminar(new Vector3(0f, 12f, 105f));
            int antes = sesion.Regreso.Devoluciones;
            yield return CaerDelTramo(a1.Tramos[2]);
            yield return Esperar(() => sesion.Regreso.Devoluciones > antes && !sesion.Regreso.Recuperando, "La caída activa el regreso seguro", 8f);
            Comprobar(Pos.z > 95.5f && Pos.z < 102.5f && Mathf.Abs(Pos.y - 12f) < 0.6f, $"Vuelve al descanso 2 ({Pos})");
            Comprobar(!EcoDelPasado.EsTemporal(SueloBajo()), "El regreso deja sobre piedra firme, no sobre un eco");
            yield return Captura("A1_05_regreso");

            yield return Ruta(a1.Anclas[2].Punto);
            yield return Interactuar("Recordar el tercer tramo");
            yield return Esperar(() => a1.Tramos[2].Solido, "El tercer tramo vuelve a aparecer (sin penalización)", 3f);
            yield return Caminar(new Vector3(0f, 12f, 108f));
            yield return Caminar(A1PuenteAusente.CabezaNorte);
            yield return Esperar(() => Estado.Tiene(C.A1Orilla), "Orilla norte alcanzada", 3f);
            Comprobar(!a1.PuertaBarrio.Abierta && sesion.Guia.Camino(Pos, new Vector3(-31f, 12f, 141.5f)).Count == 0,
                "La puerta del Barrio sigue cerrada antes del sello");

            yield return Ruta(a1.PuntoSello);
            yield return Interactuar("Poner la mano sobre el sello");
            Comprobar(sesion.EnCinematica, "El sello estabiliza el puente con un encuadre lateral");
            yield return Esperar(() => !sesion.EnCinematica && Estado.Tiene(C.A1), "A1 se registra al terminar", 8f);
            bool tresRestaurados = true;
            foreach (EcoDelPasado t in a1.Tramos) tresRestaurados &= t.Estado == EcoDelPasado.Fase.Restaurado && t.Restaurado.activeSelf;
            Comprobar(tresRestaurados, "Los tres tramos quedan restaurados para siempre");
            Comprobar(a1.PuertaBarrio.Abierta, "La puerta del Barrio Perdido se abre");
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z02_CabezaNorte"), "Punto seguro: cabeza norte");
            yield return new WaitForSeconds(2.5f);
            yield return Captura("A1_06_puente_restaurado");

            // El puente restaurado se puede volver a cruzar a pie sin ecos (atrás y adelante).
            yield return Caminar(new Vector3(0f, 12f, 99f), true);
            Comprobar(Mathf.Abs(Pos.y - 12f) < 0.5f, "El tercer tramo restaurado sostiene sin eco");
            yield return Caminar(A1PuenteAusente.CabezaNorte, true);
        }

        IEnumerator CaerDelTramo(EcoDelPasado tramo)
        {
            // Primero se intenta bajar por el costado (lo que haría alguien despistado). Si el pretil lo impide, el eco se
            // apaga bajo sus pies (Olvidar) para forzar la caída: así se prueba el regreso en cualquier caso.
            float fin = Time.time + 4f;
            while (Time.time < fin && sesion.Regreso.Devoluciones == 0 && Pos.y > 10.5f)
            {
                Teclas(Relativo(new Vector3(9f, 12f, Pos.z) - Pos));
                yield return null;
            }
            Teclas();
            if (Pos.y > 10.5f && !sesion.Regreso.Recuperando)
            {
                Nota("El borde del tramo no deja bajar por el costado; se fuerza la caída apagando el eco.");
                tramo.Olvidar();
            }
            else Nota("La protagonista cae por el costado del tramo.");
        }

        Collider SueloBajo()
        {
            foreach (RaycastHit h in Physics.RaycastAll(Pos + Vector3.up * 0.4f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.transform.IsChildOf(sesion.Protagonista.transform)) return h.collider;
            return null;
        }

        // ================================================================ A2

        IEnumerator ProbarA2()
        {
            A2HoraDetenida a2 = sesion.A2;
            Transform pdMara = sesion.Zona("Z03_Barrio").Find("Personajes/Mara/PuntoDialogo");
            yield return Ruta(pdMara.position, true);
            Comprobar(Mathf.Abs(Pos.y - 25f) < 0.8f, "Llegada al Barrio Perdido por la senda del acantilado");
            yield return Interactuar("Hablar");
            Comprobar(sesion.Hud.HablanteActual == "Mara", "Conversación con Mara");
            yield return Encuadrado("A2_01_mara", sesion.Zona("Z03_Barrio").Find("Personajes/Mara"));
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A2Mara) && Estado.Tiene(C.A2Pista), "Mara registra su pista");

            // Orden libre: farol, taza, carta (distinto del orden de la solución).
            foreach (string s in new[] { "farol", "taza", "carta" })
            {
                A2HoraDetenida.Recuerdo r = a2.Recuerdos.Find(x => x.Simbolo == s);
                yield return Ruta(r.Accion.Punto);
                yield return Interactuar("Tocar");
                yield return Esperar(() => sesion.Hud.DialogoAbierto, $"El recuerdo {A2HoraDetenida.De(s)} se proyecta", 4f);
                yield return Encuadrado("A2_02_recuerdo_" + s, r.Escena != null ? r.Escena : r.Objeto);
                yield return Dialogo();
                yield return Esperar(() => Estado.Tiene(r.Bandera) && !sesion.EnCinematica, $"Recuerdo {A2HoraDetenida.De(s)} anotado", 4f);
                Comprobar(r.Escena == null || !r.Escena.gameObject.activeSelf, "La escena del recuerdo vuelve a ocultarse");
                if (fallo) yield break;
            }
            Comprobar(a2.RecuerdosVistos == 3, "Los tres recuerdos, en orden libre");

            // Volver a mirar un recuerdo no cambia nada (ecos de observación ilimitados).
            A2HoraDetenida.Recuerdo carta = a2.Recuerdos.Find(x => x.Simbolo == "carta");
            yield return Interactuar("Volver a mirar");
            yield return Esperar(() => sesion.Hud.DialogoAbierto, "Volver a mirar un recuerdo", 4f);
            yield return Dialogo();
            yield return Esperar(() => !sesion.EnCinematica, "El recuerdo repetido se cierra", 3f);

            // Cuaderno: categoría Recuerdos con las tres entradas.
            yield return Tecla(Key.Tab);
            sesion.Hud.SeleccionarCategoria("Recuerdos");
            yield return null;
            Comprobar(sesion.Hud.DiarioAbierto && sesion.Hud.NotasVisibles >= 3, $"El Cuaderno guarda los recuerdos ({sesion.Hud.NotasVisibles} entradas)");
            yield return CapturaSinEscala("A2_03_cuaderno");
            yield return Tecla(Key.Tab);
            if (sesion.Hud.DiarioAbierto) yield return Tecla(Key.Escape);
            Comprobar(!sesion.Hud.Modal, "Cuaderno cerrado");

            // A la plaza.
            yield return Ruta(a2.Confirmar.Punto, true);
            Comprobar(Estado.Tiene(C.A2Plaza) && Mathf.Abs(Pos.y - 48f) < 0.8f, "Llegada a la Plaza de los Relojes por la escalinata");
            Comprobar(!a2.PuertaAcueducto.Abierta && !a2.PuertaArchivo.Abierta, "Puertas del Acueducto y del Archivo cerradas");

            // Primer intento con todo en 00: los tres pedestales piden revisión.
            yield return Interactuar("Hacer sonar");
            Comprobar(!a2.Completado && a2.Relojes.TrueForAll(r => r.Revision.activeSelf), "Combinación incorrecta: los tres pedestales se iluminan");
            yield return Captura("A2_04_error_todos");

            // Solo la taza en su hora (00 → 04 → 08).
            A2HoraDetenida.Reloj taza = a2.Relojes.Find(r => r.Simbolo == "taza");
            yield return Ajustar(taza, 8);
            Comprobar(!taza.Revision.activeSelf, "Al mover la aguja, su pedestal deja de pedir revisión");
            yield return Ruta(a2.Confirmar.Punto);
            yield return Interactuar("Hacer sonar");
            A2HoraDetenida.Reloj cartaR = a2.Relojes.Find(r => r.Simbolo == "carta"), farol = a2.Relojes.Find(r => r.Simbolo == "farol");
            Comprobar(!taza.Revision.activeSelf && cartaR.Revision.activeSelf && farol.Revision.activeSelf && a2.Hora(taza) == 8,
                "Segundo intento: el reloj correcto se conserva y solo se señalan los otros dos");
            yield return Captura("A2_05_error_parcial");

            yield return Ajustar(cartaR, 12);
            yield return Ajustar(farol, 18);
            yield return new WaitForSeconds(1.5f);
            yield return Captura("A2_06_agujas");
            yield return Ruta(a2.Confirmar.Punto);
            yield return Interactuar("Hacer sonar");
            Comprobar(Estado.Tiene(C.A2), "08 · 12 · 18: A2 resuelto");
            yield return Esperar(() => !sesion.EnCinematica, "La campana suena y el encuadre termina", 6f);
            yield return new WaitForSeconds(1.5f);
            Comprobar(a2.PuertaAcueducto.Completamente && a2.PuertaArchivo.Completamente, "Se abren las puertas del Acueducto y del Archivo exterior");
            Comprobar(a2.Intentos == 3, $"Intentos registrados: {a2.Intentos}");
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z05_Centro"), "Punto seguro: centro de la plaza");
            Comprobar(sesion.Guia.Camino(Pos, new Vector3(54f, 48f, 325f)).Count > 0, "La guía ya encuentra el camino por la puerta del Acueducto");
            yield return Captura("A2_07_puertas");
        }

        IEnumerator Ajustar(A2HoraDetenida.Reloj r, int hora)
        {
            yield return Ruta(r.Accion.Punto);
            for (int i = 0; i < 8 && sesion.A2.Hora(r) != hora && !fallo; i++)
            {
                yield return Interactuar("Mover la aguja del reloj " + A2HoraDetenida.De(r.Simbolo));
                yield return new WaitForSeconds(0.25f);
            }
            Comprobar(sesion.A2.Hora(r) == hora, $"Reloj {A2HoraDetenida.De(r.Simbolo)} en {hora:00}");
        }

        // ================================================================ guardado

        IEnumerator ProbarGuardado()
        {
            yield return null;
            string json = File.Exists(ProgresoRuinas.Ruta) ? File.ReadAllText(ProgresoRuinas.Ruta) : "";
            foreach (string id in new[] { C.A0, C.A1, C.A2, C.A2Taza, C.A2Carta, C.A2Farol, C.HoraReloj("taza") })
                Comprobar(json.Contains("\"" + id + "\""), "Guardado en disco: " + id);
            Comprobar(!json.Contains("rescoldo.") && Path.GetFileName(ProgresoRuinas.Ruta) == "ruinas_autotest.json",
                "El guardado de las Ruinas es propio y no toca el de otros mundos");
        }

        IEnumerator ComprobarRecarga()
        {
            A2HoraDetenida a2 = sesion.A2;
            Comprobar(Estado.Tiene(C.A0) && Estado.Tiene(C.A1) && Estado.Tiene(C.A2), "La partida vuelve con A0, A1 y A2 resueltos");
            Comprobar(Vector3.Distance(Pos, sesion.Checkpoints[C.PuntoSeguro("CP_Z05_Centro")].position) < 1.2f, $"Reaparece en el centro de la plaza ({Pos})");
            Comprobar(sesion.A0.Arcada.Estado == EcoDelPasado.Fase.Restaurado && sesion.A0.Arcada.Restaurado.activeSelf &&
                !sesion.A0.Arcada.Eco.activeSelf, "A0: la arcada sigue restaurada, sin repetir el eco");
            Comprobar(!sesion.A0.Ancla.Disponible(sesion), "A0: la estela ya no se ofrece");
            bool tramos = true;
            foreach (EcoDelPasado t in sesion.A1.Tramos)
                tramos &= t.Estado == EcoDelPasado.Fase.Restaurado && t.Restaurado.activeSelf && (t.Presente == null || !t.Presente.activeSelf);
            Comprobar(tramos, "A1: los tres tramos siguen restaurados");
            Comprobar(sesion.A1.PuertaBarrio.Completamente, "A1: la puerta del Barrio sigue abierta");
            Comprobar(a2.Recuerdos.TrueForAll(r => Estado.Tiene(r.Bandera)), "A2: los tres recuerdos siguen en el Cuaderno");
            Comprobar(a2.Relojes.TrueForAll(r => a2.Hora(r) == r.Solucion && Mathf.Abs(r.Mostrada - r.Solucion) < 0.05f && !r.Revision.activeSelf),
                "A2: las agujas siguen en 08 · 12 · 18, sin pedestales señalados");
            Comprobar(a2.PuertaAcueducto.Completamente && a2.PuertaArchivo.Completamente, "A2: las puertas siguen abiertas");
            Comprobar(!sesion.EnCinematica && !sesion.Hud.DialogoAbierto, "Ninguna cinemática se repite al cargar");
            Comprobar(sesion.Hud.TextoObjetivo.IndexOf("acueducto", StringComparison.OrdinalIgnoreCase) >= 0, "Objetivo tras A2: «" + sesion.Hud.TextoObjetivo + "»");
            yield return Captura("R_01_plaza_recargada");

            // Volver andando desde la plaza hasta el Atrio por el puente restaurado (camino completo hacia atrás).
            yield return Ruta(new Vector3(0f, 12f, 64f), true);
            Comprobar(Mathf.Abs(Pos.y - 12f) < 0.6f && Pos.z < 66f, "Desde la plaza se vuelve a pie al estribo sur, cruzando el puente restaurado");
            yield return Captura("R_02_puente_desde_norte");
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

        /// <summary>
        /// Espera a que la cámara termine de mezclarse con el encuadre (2,4 s), comprueba que desde ahí se ve el sujeto sin
        /// paredes ni columnas en medio, anota dónde quedó y captura.
        /// </summary>
        IEnumerator Encuadrado(string nombre, Transform sujeto)
        {
            yield return new WaitForSeconds(3.2f);
            CameraSystem.EncuadreCinematico e = sesion.Encuadre;
            Bounds b = CameraSystem.EncuadreCinematico.Limites(sujeto);
            Vector3 cam = Camera.main.transform.position;
            float d = Vector3.Distance(cam, b.center);
            bool libre = Bahia.EncuadreSeguro.Libre(cam, new[] { b.center });
            Comprobar(e.Activo && libre && d > 1.8f && d < 30f,
                $"Encuadre de {sujeto.name}: cámara en {cam} a {d:F1} m, {(libre ? "sin obstáculos" : "CON OBSTÁCULO")}{(e.UltimoCorregido ? " (punto de la escena corregido)" : "")}");
            yield return Captura(nombre);
        }

        IEnumerator Ruta(Vector3 destino, bool correr = false)
        {
            if (fallo) yield break;
            List<Vector3> camino = sesion.Guia.Camino(Pos, destino);
            if (camino.Count == 0) { Comprobar(false, $"La guía no encuentra camino de {Pos} a {destino}"); yield break; }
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
            { Comprobar(false, $"«{indicacion}» en {Pos}: se ve «{actual}»"); DiagnosticoInteraccion(); yield break; }
            yield return Tecla(Key.E);
        }

        IEnumerator Dialogo()
        {
            for (int i = 0; i < 30 && sesion.Hud.DialogoAbierto; i++) { yield return Tecla(Key.E); yield return new WaitForSeconds(0.1f); }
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

        IEnumerator Caminar(Vector3 destino, bool correr = false, float tolerancia = 0.34f)
        {
            if (fallo) yield break;
            float fin = Time.time + 25f;
            int devoluciones = sesion.Regreso.Devoluciones;
            Vector3 ultima = Pos, marca = Pos;
            float revision = Time.time + 3f;
            while (!fallo && Time.time < fin)
            {
                Vector3 delta = destino - Pos;
                delta.y = 0f;
                if (delta.magnitude < tolerancia) break;
                if (sesion.Regreso.Devoluciones != devoluciones)
                { Teclas(); Comprobar(false, $"Caída inesperada camino de {destino}, desde {ultima}"); yield break; }
                if (Time.time > revision)
                {
                    if (Vector3.Distance(Pos, marca) < 0.5f) Nota($"Sin avanzar hacia {destino}: en {Pos}, suelo «{SueloBajo()?.name}», teclas {string.Join("+", Relativo(delta, correr))}");
                    marca = Pos; revision = Time.time + 3f;
                }
                ultima = Pos;
                Teclas(Relativo(delta, correr));
                yield return null;
            }
            Teclas();
            yield return new WaitForSeconds(0.15f);
            if (!fallo && Time.time >= fin) Comprobar(false, $"Caminar a {destino}: atascada en {Pos}");
        }

        // ================================================================ capturas

        IEnumerator Captura(string nombre)
        {
            yield return CapturaSinEscala(nombre);
        }

        IEnumerator CapturaSinEscala(string nombre)
        {
            var camara = Camera.main;
            var canvas = sesion.Hud.Canvas;
            if (camara == null || canvas == null) yield break;
            {
                // Diagnóstico de cámara: cuál manda, dónde está y si algo se interpone con la protagonista.
                var brain = camara.GetComponent<Unity.Cinemachine.CinemachineBrain>();
                string activa0 = brain != null && brain.ActiveVirtualCamera != null ? brain.ActiveVirtualCamera.Name : "?";
                Vector3 ojo = camara.transform.position, ella = Pos + Vector3.up * 1.2f;
                string tapa = Physics.Linecast(ojo, ella, out RaycastHit th, ~((1 << 2) | (1 << 31)), QueryTriggerInteraction.Ignore)
                    && th.collider.GetComponentInParent<CharacterController>() == null ? $", la tapa «{th.collider.name}» a {th.distance:F1} m" : "";
                Nota($"Captura {nombre}: cámara «{activa0}» en {ojo:F2}, a {Vector3.Distance(ojo, ella):F1} m de ella{tapa}{(brain != null && brain.IsBlending ? ", mezclando" : "")}");
            }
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
            Comprobar(!fallo, $"FIN · {pasos} comprobaciones");
            terminada = true;
            Teclas();
            InputSystem.RemoveDevice(teclado);
            UnityEditor.EditorApplication.Exit(fallo ? 4 : 0);
        }
    }
}
#endif
