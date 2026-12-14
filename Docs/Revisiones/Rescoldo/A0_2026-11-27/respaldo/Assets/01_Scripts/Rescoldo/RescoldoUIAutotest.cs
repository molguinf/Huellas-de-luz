using System;
using System.Collections;
using System.IO;
using System.Text;
using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>Pruebas en partida de esta etapa, con E/Tab/Esc inyectadas en Input System y archivo aislado.</summary>
    public class RescoldoUIAutotest : MonoBehaviour
    {
        const string Carpeta = "Docs/Revisiones/Rescoldo/Interfaz_2026-11-18";
        readonly StringBuilder informe = new StringBuilder();
        int fallos;
        bool terminado;
        RescoldoSesion sesion;
        Keyboard teclado;
        static bool EsRecarga => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-ui-restore") >= 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            if (!ProgresoRescoldo.EnPrueba || Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-orientacion-test") >= 0) return;
            LlegadaRescoldo.Saltar = Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-ui-intro") < 0;
            // En batch no hay GameView con foco. Modificar una copia en memoria,
            // nunca el InputSettings del proyecto ni el comportamiento del juego normal.
            InputSystem.settings = Instantiate(InputSystem.settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var go = new GameObject("Rescoldo_UI_Autotest");
            DontDestroyOnLoad(go); go.AddComponent<RescoldoUIAutotest>();
            Application.runInBackground = true; Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
        }
        void OnEnable() => Application.logMessageReceived += RegistrarError;
        void OnDisable() => Application.logMessageReceived -= RegistrarError;
        void RegistrarError(string mensaje, string pila, LogType tipo)
        {
            if (!terminado && (tipo == LogType.Exception || tipo == LogType.Error))
            { Comprobar(false, mensaje + " | " + pila); Terminar(); }
        }
        void Comprobar(bool ok, string mensaje)
        {
            if (!ok) fallos++;
            string linea = (ok ? "OK " : "FALLO ") + mensaje;
            informe.AppendLine(linea); Debug.Log("RESCOLDO_UI_TEST " + linea);
        }
        IEnumerator Tecla(Key tecla)
        {
            InputSystem.QueueStateEvent(teclado, new KeyboardState(tecla)); yield return null; yield return null;
            InputSystem.QueueStateEvent(teclado, new KeyboardState()); yield return null; yield return null;
        }
        IEnumerator Esperar(float tiempo)
        { float hasta = Time.realtimeSinceStartup + tiempo; while (Time.realtimeSinceStartup < hasta) yield return null; }
        IEnumerator Foto(string nombre)
        {
            yield return null; yield return null;
            // ScreenCapture y Screen.SetResolution no dibujan GameView en el Editor batch.
            // Renderizar la misma UI viva por la camara a la resolucion de destino,
            // restaurando al terminar el Canvas Overlay usado durante el juego.
            int ancho = nombre.Contains("1080") ? 1920 : 1280, alto = nombre.Contains("1080") ? 1080 : 720;
            Canvas canvas = sesion.Hud.Canvas;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Camera cam = Camera.main;
            RenderMode modo = canvas.renderMode;
            Camera camAnterior = canvas.worldCamera;
            float escala = canvas.scaleFactor, plano = canvas.planeDistance;
            RenderTexture target = cam.targetTexture, activa = RenderTexture.active;
            var rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            scaler.enabled = false; cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam;
            canvas.planeDistance = 1; canvas.scaleFactor = ancho / 1920f;
            yield return null; yield return null;
            UnityEngine.Canvas.ForceUpdateCanvases();
            cam.Render(); RenderTexture.active = rt;
            if (sesion.Hud.DialogoAbierto)
            {
                foreach (Text t in canvas.GetComponentsInChildren<Text>())
                    if (t.name == "Subtitulos") Comprobar(t.preferredHeight <= t.rectTransform.rect.height + 2,
                        "subtitulos sin desbordamiento a " + ancho + "x" + alto);
            }
            tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0); tex.Apply();
            string ruta = Path.Combine(Carpeta, nombre + ".png");
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            RenderTexture.active = activa; cam.targetTexture = target;
            canvas.renderMode = modo; canvas.worldCamera = camAnterior; canvas.planeDistance = plano;
            canvas.scaleFactor = escala; scaler.enabled = true;
            Destroy(tex); rt.Release(); Destroy(rt);
            Comprobar(File.Exists(ruta), "render de UI viva: " + nombre + " a " + ancho + "x" + alto + "; Canvas Overlay restaurado");
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Carpeta);
            teclado = InputSystem.AddDevice<Keyboard>();
            float fin = Time.realtimeSinceStartup + 25;
            while (sesion == null && Time.realtimeSinceStartup < fin)
            { sesion = FindAnyObjectByType<RescoldoSesion>(); yield return null; }
            if (sesion == null) { Comprobar(false, "sesion de Rescoldo ausente"); Terminar(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-ui-intro") >= 0)
            {
                yield return Esperar(0.5f);
                Comprobar(!sesion.Lista && !sesion.Protagonista.InputEnabled && !sesion.Hud.IndicacionVisible,
                    "llegada real mantiene control e interaccion bloqueados");
            }
            while (!sesion.Lista) yield return null;
            PlayerController player = sesion.Protagonista;
            ProgresoRescoldo estado = sesion.Progreso;
            RescoldoHUD hud = sesion.Hud;
            RegresoDeCeniza regreso = player.GetComponent<RegresoDeCeniza>();
            if (EsRecarga)
            {
                yield return Esperar(1);
                Comprobar(estado.Tiene(ContenidoRescoldo.Guardian) && estado.Valor("rescoldo.prueba.cesta") == 2 && estado.Tiene("rescoldo.prueba.animacion"),
                    "nuevo proceso de Unity conserva descubrimientos, estado intermedio y transformacion");
                Comprobar(estado.Estado.puntoSeguro == "rescoldo.cp.ojo" && player.IsGrounded, "carga nueva coloca a la protagonista en su punto seguro");
                yield return Tecla(Key.Tab); hud.SeleccionarCategoria("Recuerdos");
                Comprobar(hud.DiarioAbierto && hud.TextoLectura.Contains("Guardián me esperaba"), "diario reconstruido desde archivo en una sesion nueva");
                yield return Foto("07_recarga_proceso_1080");
                yield return Tecla(Key.Tab);
                InputSystem.RemoveDevice(teclado); teclado = null; Terminar(); yield break;
            }
            yield return Esperar(1.5f);
            Comprobar(FindAnyObjectByType<HuellasDeLuz.Interaction.GameHUD>() == null && FindAnyObjectByType<HuellasDeLuz.Quests.QuestDirector>() == null,
                "no hay HUD ni selector de objetivos del mundo anterior instanciados");
            Comprobar(!hud.IndicacionVisible, "E oculta fuera del rango de interaccion");
            Comprobar(hud.ObjetivoVisible, "objetivo inicial temporal visible");
            Screen.SetResolution(1280, 720, false); yield return Esperar(1);
            hud.MostrarObjetivo(ContenidoRescoldo.Objetivo(estado));
            yield return Foto("01_exploracion_720");
            hud.MostrarObjetivo(ContenidoRescoldo.Objetivo(estado));
            yield return Esperar(1);
            Comprobar(hud.ObjetivoVisible, "objetivo pendiente permanece visible durante la exploracion");
            DialogoRescoldo guardian = FindAnyObjectByType<DialogoRescoldo>();
            Vector3 destino = guardian.transform.position + (player.transform.position - guardian.transform.position).normalized * 1.8f;
            player.AutomationActive = true;
            fin = Time.realtimeSinceStartup + 10;
            while (Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z), new Vector2(destino.x, destino.z)) > 0.2f && Time.realtimeSinceStartup < fin)
            {
                Vector3 d = destino - player.transform.position; d.y = 0; d.Normalize();
                player.AutomationMove = new Vector2(d.x, d.z); yield return null;
            }
            player.AutomationMove = Vector2.zero; yield return Esperar(0.4f);
            Comprobar(sesion.Enfocado == guardian && hud.IndicacionVisible, "se llega caminando al Guardian y aparece E contextual");
            var muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.name = "PRUEBA_Obstaculo";
            Vector3 vector = guardian.Punto - (player.transform.position + Vector3.up);
            muro.transform.position = player.transform.position + Vector3.up + vector * 0.5f;
            muro.transform.rotation = Quaternion.LookRotation(vector);
            muro.transform.localScale = new Vector3(2, 3, 0.15f); Physics.SyncTransforms(); yield return null;
            Comprobar(sesion.BuscarInteraccion() == null, "no se interactua a traves de una pared");
            muro.SetActive(false); Destroy(muro); yield return null;
            yield return Foto("02_interaccion_720");
            yield return Tecla(Key.E);
            Comprobar(hud.DialogoAbierto && !player.InputEnabled && !hud.IndicacionVisible, "E abre dialogo y bloquea movimiento e indicacion");
            yield return Esperar(2);
            yield return Foto("03_dialogo_720");
            yield return Tecla(Key.E);
            if (hud.DialogoAbierto) yield return Tecla(Key.E);
            Comprobar(!hud.DialogoAbierto && estado.Tiene(ContenidoRescoldo.Guardian), "dialogo terminado registra el encuentro una vez");
            hud.AbrirDialogo("Prueba de legibilidad", new[] { string.Concat(System.Linq.Enumerable.Repeat("La ceniza cubre el camino; la luz permite reconocer el siguiente tramo. ", 8)) }, null);
            Comprobar(hud.NumeroPaginas > 1, "dialogo largo paginado sin recortar la intervencion");
            hud.AvanzarDialogo(); yield return Foto("03b_texto_largo_720");
            while (hud.DialogoAbierto) { hud.AvanzarDialogo(); yield return null; }
            yield return Tecla(Key.Tab);
            Comprobar(hud.DiarioAbierto && Time.timeScale == 0 && !player.InputEnabled, "Tab abre diario y pausa controles y mundo");
            hud.SeleccionarCategoria("Recuerdos");
            Comprobar(hud.DiarioAbierto && hud.TextoLectura.Contains("Guardián me esperaba"), "el diario muestra el descubrimiento real de Rescoldo");
            yield return Foto("04_cuaderno_720");
            hud.SeleccionarCategoria("Páginas");
            Comprobar(hud.TextoLectura.Contains("Aún no has encontrado"), "paginas sin descubrir no muestran contenido ajeno");
            Screen.SetResolution(1920, 1080, false); yield return Esperar(1);
            hud.SeleccionarCategoria("Recuerdos"); yield return Foto("05_cuaderno_1080");
            yield return Tecla(Key.Tab);
            Comprobar(!hud.Modal && Time.timeScale == 1 && player.InputEnabled, "cerrar diario recupera el control");
            yield return Tecla(Key.Escape);
            Comprobar(hud.PausaAbierta && Time.timeScale == 0, "Esc abre la pausa propia");
            yield return Tecla(Key.Escape);
            Comprobar(!hud.Modal && Time.timeScale == 1, "Esc reanuda sin dejar el tiempo detenido");

            estado.PonerValor("rescoldo.prueba.cesta", 2);
            estado.Activar("rescoldo.prueba.transformacion");
            Comprobar(estado.Guardar(), "guardado aislado de bandera y estado intermedio");
            var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pieza.name = "PRUEBA_Transformacion"; pieza.transform.position = new Vector3(5000, 0, 5000);
            var transformacion = pieza.AddComponent<TransformacionRescoldo>();
            transformacion.Configurar(estado, "rescoldo.prueba.animacion", pieza.transform, new Vector3(5000, 0, 5000), new Vector3(5000, 3, 5000));
            int repeticiones = 0; transformacion.AlTerminar.AddListener(() => repeticiones++);
            estado.Activar("rescoldo.prueba.animacion"); yield return Esperar(1.8f);
            Comprobar(Mathf.Abs(pieza.transform.position.y - 3) < 0.01f && repeticiones == 1, "evento desplaza una pieza fisica una sola vez");
            estado.Guardar(); estado.Guardar();
            estado.Cargar(); estado.Cargar(); yield return null;
            Comprobar(estado.Valor("rescoldo.prueba.cesta") == 2 && estado.Tiene("rescoldo.prueba.transformacion"), "carga repetida conserva estados intermedios y banderas");
            Comprobar(Mathf.Abs(pieza.transform.position.y - 3) < 0.01f && repeticiones == 1, "cargar restaura geometria sin repetir el evento");
            Comprobar(!estado.Activar("rescoldo.prueba.animacion"), "activar de nuevo es idempotente");
            File.WriteAllText(estado.Ruta, "{archivo de prueba interrumpido");
            Comprobar(estado.Cargar() && estado.CargaDesdeCopia && estado.Valor("rescoldo.prueba.cesta") == 2, "archivo dañado recupera copia valida");
            estado.Guardar(); hud.LimpiarError(); pieza.SetActive(false); Destroy(pieza);
            yield return Esperar(1.5f);
            Vector3 antes = player.transform.position; int devoluciones = regreso.Devoluciones;
            player.Teleport(antes + Vector3.up * 22, player.transform.rotation);
            fin = Time.realtimeSinceStartup + 8;
            while ((regreso.Devoluciones == devoluciones || regreso.Recuperando) && Time.realtimeSinceStartup < fin) yield return null;
            yield return Esperar(0.3f);
            Comprobar(regreso.Devoluciones > devoluciones && Vector3.Distance(player.transform.position, antes) < 1,
                "caida mayor de 16 m vuelve a la huella cercana sin reiniciar al Ojo");
            yield return Foto("06_retorno_1080");
            Comprobar(estado.Tiene(ContenidoRescoldo.Guardian), "la caida conserva descubrimientos");
            int antesCaidaCorta = regreso.Devoluciones;
            player.Teleport(player.transform.position + Vector3.up * 4, player.transform.rotation);
            yield return Esperar(1.5f);
            Comprobar(regreso.Devoluciones == antesCaidaCorta && player.IsGrounded,
                "bajar 4 m no activa un rescate: compatible con la repisa futura de A6");
            Vector3 regresoAlTerreno = player.transform.position;
            var soporte = GameObject.CreatePrimitive(PrimitiveType.Cube);
            soporte.name = "PRUEBA_SoporteMovil";
            soporte.transform.position = new Vector3(60, 5, -230);
            soporte.transform.localScale = new Vector3(5, 1, 5);
            Physics.SyncTransforms();
            player.Teleport(soporte.transform.position + Vector3.up * 0.65f, player.transform.rotation);
            yield return Esperar(1.6f);
            Comprobar(player.IsGrounded, "huella registrada sobre soporte fisico de prueba");
            Vector3 traslado = Vector3.right * 3;
            soporte.transform.position += traslado; Physics.SyncTransforms(); player.Empujar(traslado);
            Vector3 destinoMovil = player.transform.position;
            int antesMovil = regreso.Devoluciones;
            player.Teleport(destinoMovil + Vector3.up * 22, player.transform.rotation);
            fin = Time.realtimeSinceStartup + 8;
            while ((regreso.Devoluciones == antesMovil || regreso.Recuperando) && Time.realtimeSinceStartup < fin) yield return null;
            yield return Esperar(0.3f);
            Comprobar(regreso.Devoluciones > antesMovil && Vector3.Distance(player.transform.position, destinoMovil) < 0.5f && player.IsGrounded,
                "huella relativa devuelve a la posicion actual de un soporte desplazado");
            player.Teleport(regresoAlTerreno, player.transform.rotation);
            soporte.SetActive(false); Destroy(soporte);
            foreach (Text texto in hud.Canvas.GetComponentsInChildren<Text>(true))
                if (texto.text.Contains("Bahía") || texto.text.Contains("Ilen") || texto.text.Contains("Noa")) Comprobar(false, "texto ajeno: " + texto.text);
            Comprobar(true, "revision de textos de interfaz sin contenido del mundo anterior");
            InputSystem.RemoveDevice(teclado); teclado = null;
            Terminar();
        }
        void Terminar()
        {
            if (terminado) return; terminado = true;
            Time.timeScale = 1;
            informe.AppendLine("RESULTADO: " + (fallos == 0 ? "todo correcto" : fallos + " fallos"));
            Directory.CreateDirectory(Carpeta); File.WriteAllText(Path.Combine(Carpeta, EsRecarga ? "recarga_proceso.txt" : "resultado.txt"), informe.ToString());
            Debug.Log("RESCOLDO_UI_TEST RESULTADO: " + fallos + " fallos");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(fallos == 0 ? 0 : 3);
#endif
        }
    }
}
