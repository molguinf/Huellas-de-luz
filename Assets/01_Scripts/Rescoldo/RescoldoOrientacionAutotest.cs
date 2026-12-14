using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace HuellasDeLuz.Rescoldo
{
    public class RescoldoOrientacionAutotest : MonoBehaviour
    {
        const string Carpeta = "Docs/Revisiones/Rescoldo/Mapa_A0";
        readonly StringBuilder informe = new StringBuilder();
        RescoldoSesion sesion;
        Keyboard teclado;
        int fallos;
        bool terminado;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-orientacion-test") < 0) return;
            LlegadaRescoldo.Saltar = true;
            InputSystem.settings = Instantiate(InputSystem.settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var go = new GameObject("Prueba_Orientacion_Rescoldo"); DontDestroyOnLoad(go); go.AddComponent<RescoldoOrientacionAutotest>();
            Application.runInBackground = true; Application.targetFrameRate = 60;
        }
        void OnEnable() => Application.logMessageReceived += Error;
        void OnDisable() => Application.logMessageReceived -= Error;
        void Error(string texto, string pila, LogType tipo)
        {
            if (!terminado && (tipo == LogType.Error || tipo == LogType.Exception))
            { Verificar(false, texto + " | " + pila); Terminar(); }
        }
        void Verificar(bool ok, string texto)
        { if (!ok) fallos++; informe.AppendLine((ok ? "OK " : "FALLO ") + texto); Debug.Log("RESCOLDO_Q_TEST " + (ok ? "OK " : "FALLO ") + texto); }
        IEnumerator Esperar(float tiempo)
        { float hasta = Time.realtimeSinceStartup + tiempo; while (Time.realtimeSinceStartup < hasta) yield return null; }
        IEnumerator Tecla(Key tecla)
        {
            InputSystem.QueueStateEvent(teclado, new KeyboardState(tecla)); yield return null; yield return null;
            InputSystem.QueueStateEvent(teclado, new KeyboardState()); yield return null; yield return null;
        }
        IEnumerator Caminar(IReadOnlyList<Vector3> camino)
        {
            sesion.Protagonista.AutomationActive = true;
            foreach (Vector3 punto in camino)
            {
                float hasta = Time.realtimeSinceStartup + 4;
                Vector3 delta = punto - sesion.Protagonista.transform.position; delta.y = 0;
                while (delta.magnitude > 0.24f && Time.realtimeSinceStartup < hasta)
                {
                    sesion.Protagonista.AutomationMove = new Vector2(delta.normalized.x, delta.normalized.z);
                    yield return null; delta = punto - sesion.Protagonista.transform.position; delta.y = 0;
                }
            }
            sesion.Protagonista.AutomationMove = Vector2.zero; yield return Esperar(0.3f);
        }
        IEnumerator Foto(string nombre)
        {
            yield return null; yield return null;
            Canvas canvas = sesion.Hud.Canvas; CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Camera cam = Camera.main; RenderMode modo = canvas.renderMode; Camera antes = canvas.worldCamera;
            float escala = canvas.scaleFactor, plano = canvas.planeDistance;
            RenderTexture previo = cam.targetTexture, activo = RenderTexture.active;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            scaler.enabled = false; cam.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam; canvas.planeDistance = 1; canvas.scaleFactor = 1280f / 1920;
            yield return null; yield return null; UnityEngine.Canvas.ForceUpdateCanvases();
            cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(Carpeta, nombre + ".jpg"), tex.EncodeToJPG(82));
            RenderTexture.active = activo; cam.targetTexture = previo;
            canvas.renderMode = modo; canvas.worldCamera = antes; canvas.scaleFactor = escala; canvas.planeDistance = plano; scaler.enabled = true;
            Destroy(tex); rt.Release(); Destroy(rt);
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Carpeta); teclado = InputSystem.AddDevice<Keyboard>();
            float limite = Time.realtimeSinceStartup + 30;
            while (sesion == null && Time.realtimeSinceStartup < limite) { sesion = FindAnyObjectByType<RescoldoSesion>(); yield return null; }
            if (sesion == null) { Verificar(false, "no hay sesion"); Terminar(); yield break; }
            while (!sesion.Lista) yield return null;
            yield return Esperar(7);
            Verificar(sesion.Hud.ObjetivoVisible, "objetivo pendiente sigue visible despues de siete segundos");
            LlamadaRescoldo guia = sesion.GetComponent<LlamadaRescoldo>();
            yield return Tecla(Key.Q); yield return Esperar(0.3f);
            Verificar(guia.SolicitudesAceptadas == 1 && guia.UltimaRuta.Count > 1 && guia.ParticulasEmitidas > 0,
                "Q real del Input System genera ruta y emite estrellas");
            var estrellas = guia.GetComponentInChildren<ParticleSystemRenderer>();
            Verificar(estrellas != null && estrellas.sharedMaterial != null && estrellas.sharedMaterial.name == "M_Particula_Luz",
                "la estela usa el material original de Bahia");
            Verificar(guia.Camino(sesion.Protagonista.transform.position, RescoldoMapa.Fragua).Count == 0,
                "no se ofrece un camino hacia la Fragua inaccesible");
            var camino = new List<Vector3>(guia.UltimaRuta);
            bool dentro = camino.Count > 0;
            foreach (Vector3 p in camino) if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(RescoldoMapa.Ojo.x, RescoldoMapa.Ojo.z)) > 70.6f) dentro = false;
            Verificar(dentro, "toda la senal permanece dentro de la zona transitable actual");
            yield return Foto("01_objetivo_y_q");
            if (camino.Count > 1) yield return Caminar(camino);
            Verificar(sesion.Hud.IndicacionVisible, "seguir la ruta con la fisica real llega a una interaccion valida");
            yield return Tecla(Key.E); yield return Tecla(Key.E);
            if (sesion.Hud.DialogoAbierto) yield return Tecla(Key.E);
            Verificar(sesion.Progreso.Tiene(ContenidoRescoldo.Guardian), "completar el encuentro cambia el destino");
            yield return Esperar(6);
            Verificar(guia.EstrellasVivas == 0, "la senal se apaga y no deja estrellas permanentes");
            int antesQ = guia.SolicitudesAceptadas;
            yield return Tecla(Key.Q); yield return Esperar(0.2f);
            Verificar(guia.SolicitudesAceptadas == antesQ + 1 && guia.UltimaRuta.Count > 1,
                "la siguiente Q guia hacia Amparo");
            camino = new List<Vector3>(guia.UltimaRuta);
            if (camino.Count > 1) yield return Caminar(camino);
            Verificar(sesion.Progreso.Tiene(ContenidoRescoldo.AmparoDescubierta), "al seguir Q se descubre a Amparo");
            yield return Tecla(Key.M);
            Verificar(sesion.Hud.MapaAbierto && Time.timeScale == 0, "M abre el mapa integrado y pausa el mundo");
            bool hayPosicion = false, aclaraZonas = false;
            foreach (RectTransform r in sesion.Hud.Canvas.GetComponentsInChildren<RectTransform>()) if (r.name == "Tu_posicion")
                hayPosicion = Vector2.Distance(r.anchoredPosition, MapaRescoldoUI.Proyectar(sesion.Protagonista.transform.position)) < 0.1f;
            foreach (Text t in sesion.Hud.Canvas.GetComponentsInChildren<Text>()) if (t.text.Contains("aún inaccesibles")) aclaraZonas = true;
            Verificar(hayPosicion && aclaraZonas, "mapa muestra posicion real y distingue los lugares aun inaccesibles");
            int bloqueado = guia.SolicitudesAceptadas; yield return Tecla(Key.Q);
            Verificar(guia.SolicitudesAceptadas == bloqueado, "Q no lanza senales mientras se lee el mapa");
            yield return Foto("02_mapa_actual");
            yield return Tecla(Key.M); yield return Esperar(0.4f);
            Verificar(!sesion.Hud.Modal && Time.timeScale == 1 && sesion.Protagonista.InputEnabled && sesion.Hud.ObjetivoVisible,
                "M cierra y devuelve controles y objetivo permanente");
            sesion.Progreso.Guardar(); sesion.Progreso.Cargar();
            Verificar(sesion.Progreso.Tiene(ContenidoRescoldo.AmparoDescubierta), "el descubrimiento de Amparo persiste al cargar");
            yield return Tecla(Key.E);
            Verificar(sesion.Hud.DialogoAbierto && sesion.Hud.HablanteActual == "Amparo",
                "Amparo conserva su interaccion despues de actualizar el modelo");
            if (sesion.Hud.DialogoAbierto)
            {
                yield return Esperar(1.3f);
                yield return Foto("03_amparo");
            }
            InputSystem.RemoveDevice(teclado); Terminar();
        }
        void Terminar()
        {
            if (terminado) return; terminado = true; Time.timeScale = 1;
            Directory.CreateDirectory(Carpeta); informe.AppendLine("RESULTADO: " + (fallos == 0 ? "todo correcto" : fallos + " fallos"));
            File.WriteAllText(Path.Combine(Carpeta, "resultado.txt"), informe.ToString());
            Debug.Log("RESCOLDO_Q_TEST RESULTADO: " + fallos + " fallos");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(fallos == 0 ? 0 : 3);
#endif
        }
    }
}
