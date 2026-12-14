#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class RescoldoA1Prueba : MonoBehaviour
    {
        const string Carpeta = "Docs/Revisiones/Rescoldo/A1";
        RescoldoSesion sesion;
        Keyboard teclado;
        bool fallo, terminada;
        static bool VerificaAtajo => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a1-atajo") >= 0;
        static string Informe => Path.Combine(Carpeta, VerificaAtajo ? "reapertura.txt" : "recorrido.txt");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a1-test") < 0) return;
            InputSystem.settings = Instantiate(InputSystem.settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            var raiz = new GameObject("Recorrido A1 por teclado");
            DontDestroyOnLoad(raiz);
            raiz.AddComponent<RescoldoA1Prueba>();
        }

        void OnEnable() => Application.logMessageReceived += RegistrarError;
        void OnDisable() => Application.logMessageReceived -= RegistrarError;
        void RegistrarError(string mensaje, string pila, LogType tipo)
        {
            if (!terminada && (tipo == LogType.Error || tipo == LogType.Exception))
                Comprobar(false, mensaje);
        }

        void Comprobar(bool valor, string paso)
        {
            if (terminada) return;
            Directory.CreateDirectory(Carpeta);
            string texto = (valor ? "OK " : "FALLO ") + paso;
            File.AppendAllText(Informe, texto + Environment.NewLine);
            Debug.Log("RECORRIDO_A1 " + texto);
            if (!valor) fallo = true;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Carpeta);
            File.WriteAllText(Informe, "");
            teclado = InputSystem.AddDevice<Keyboard>();
            float espera = Time.realtimeSinceStartup + 50f;
            while ((sesion == null || !sesion.Lista) && Time.realtimeSinceStartup < espera)
            {
                sesion = FindAnyObjectByType<RescoldoSesion>();
                yield return null;
            }
            if (sesion == null || !sesion.Lista || sesion.A1 == null) { Comprobar(false, "Inicio de escena"); Finalizar(); yield break; }
            yield return Recorrer();
            Finalizar();
        }

        IEnumerator Recorrer()
        {
            if (VerificaAtajo)
            {
                yield return ProbarAtajo();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a1-desde-pie") < 0)
                yield return LlegarDesdeOjo();
            else
                Comprobar(sesion.Progreso.Tiene(ContenidoRescoldo.PieCeldas) &&
                    sesion.Progreso.Estado.puntoSeguro == ContenidoRescoldo.CpPieCeldas, "Recarga real de la partida al pie");
            if (fallo) yield break;
            yield return ResolverCeldas();
        }

        IEnumerator ProbarAtajo()
        {
            Comprobar(sesion.Progreso.Tiene(ContenidoRescoldo.A1) &&
                Mathf.Abs(sesion.Protagonista.transform.position.y - 80f) < 0.35f,
                "Al reabrir Unity, la partida resuelta reaparece en la galería alta");
            int luces = 0;
            foreach (var luz in FindObjectsByType<Light>())
                if (luz.name == "Farol de galería" && luz.intensity > 0f) luces++;
            Comprobar(luces == 5 && GameObject.Find("Cierre del mirador") == null, "Los cinco faroles y la salida se restauran");
            var lia = GameObject.Find("Lía, alma humana");
            Comprobar(lia != null && Vector2.Distance(new Vector2(lia.transform.position.x, lia.transform.position.z),
                new Vector2(RescoldoMapa.Pie_Escala.x, RescoldoMapa.Pie_Escala.z)) < 2f, "Lía queda al Pie de la Escala");
            if (fallo) yield break;
            yield return IrAlMirador();
            if (fallo) yield break;
            yield return Viaje(2, 2, 1);
            if (fallo) yield break;
            yield return Caminar(Celda(-2.8f, 12f));
            yield return new WaitForSeconds(1.5f);
            var regreso = sesion.Protagonista.GetComponent<RegresoDeCeniza>();
            int anterior = regreso.Devoluciones;
            yield return Caminar(Celda(1.2f, 12f));
            yield return Esperar(() => regreso.Devoluciones > anterior && !regreso.Recuperando &&
                Mathf.Abs(sesion.Protagonista.transform.position.y - 60f) < 0.45f, "Una caída devuelve a la galería firme");
            yield return Viaje(1, 2, 1);
            yield return Viaje(1, 1, 0);
            yield return Viaje(0, 1, 0);
            if (!fallo) Comprobar(sesion.Protagonista.transform.position.y < 6.5f, "El atajo permite bajar por los tres ascensores");
        }

        IEnumerator LlegarDesdeOjo()
        {
            yield return Tecla(Key.Q);
            Comprobar(sesion.GetComponent<LlamadaRescoldo>().SolicitudesAceptadas > 0, "Q responde después de la llegada");
            yield return Caminar(SendaRescoldo.Punto(8f));
            for (float d = 16f; d < 48f && !fallo; d += 8f) yield return Caminar(SendaRescoldo.Punto(d));
            if (fallo) yield break;
            yield return Caminar(sesion.A0.Amparo.transform.position - SendaRescoldo.Lateral(50f) * 1.55f);
            yield return Tecla(Key.E);
            Comprobar(sesion.Hud.HablanteActual == "Amparo", "Interacción con Amparo desde el camino");
            yield return Dialogo();
            if (fallo) yield break;
            for (float d = 56f; d < 96f && !fallo; d += 8f) yield return Caminar(SendaRescoldo.Punto(d));
            yield return Caminar(SendaRescoldo.Punto(96f));
            yield return Esperar(() => sesion.Progreso.Tiene(ContenidoRescoldo.A0), "A0 completado en el Umbral");
            if (fallo) yield break;
            for (float d = 105f; d < 357f && !fallo; d += 10f) yield return Caminar(SendaRescoldo.Punto(d), true);
            yield return Caminar(SendaRescoldo.Punto(357f));
            Comprobar(sesion.Progreso.Tiene(ContenidoRescoldo.PieCeldas), "Llegada y checkpoint al pie");
        }

        IEnumerator ResolverCeldas()
        {
            yield return Caminar(SendaRescoldo.Punto(SendaRescoldo.DistanciaPieCeldas + 0.8f));
            yield return Caminar(A1Celdas.DescansoAcceso);
            yield return Caminar(Celda(-3f, -1.9f));
            yield return Captura(fallo ? "diagnostico_acceso" : "01_galeria_inferior");
            yield return Caminar(Celda(-3.45f, 6.7f));
            yield return Tecla(Key.E);
            yield return Dialogo();
            Comprobar(sesion.Progreso.Tiene(ContenidoRescoldo.ReglasCeldas), "Eco de las reglas desde la galería inferior");
            if (fallo) yield break;
            yield return Accion(Celda(-2.4f, 1.85f), "Depositar");
            Comprobar(sesion.Progreso.Valor(A1Celdas.EstadoCestas) == 0, "Depositar sin ceniza conserva la configuración");
            yield return PaladaInicial();
            yield return Accion(Celda(-2.4f, -1.85f), "Retirar");
            yield return Esperar(() => sesion.Progreso.Valor(A1Celdas.EstadoCestas) == 27, "Se puede retirar y transportar una palada");
            yield return Accion(Celda(-2.4f, 1.85f), "Depositar");
            yield return Esperar(() => sesion.Progreso.Valor(A1Celdas.EstadoCestas) == 1, "Se puede corregir la cesta");
            yield return new WaitForSeconds(3.8f);
            Comprobar(sesion.Progreso.Guardar() && sesion.Progreso.Cargar() && sesion.Progreso.Valor(A1Celdas.EstadoCestas) == 1,
                "Guardar y cargar una cesta a media carga");
            yield return PaladaInicial();
            if (fallo) yield break;
            for (int veces = 0; veces < 2 && !fallo; veces++)
            {
                yield return Accion(Celda(-3.4f, 4f), "Recoger");
                yield return Viaje(0, 0, 1);
                yield return Accion(Celda(-2.4f, 9.85f), "Depositar");
                yield return new WaitForSeconds(6.2f);
                yield return Viaje(0, 1, 0);
            }
            Comprobar(sesion.Progreso.Valor(A1Celdas.EstadoCestas) == 8, "Las dos cestas pequeñas quedan llenas");
            if (fallo) yield break;
            for (int veces = 0; veces < 2 && !fallo; veces++)
            {
                yield return Accion(Celda(-3.4f, 4f), "Recoger");
                yield return Viaje(0, 0, 1);
                yield return Viaje(0, 1, 2);
                yield return Accion(Celda(-2.4f, 17.85f), "Depositar");
                yield return new WaitForSeconds(7.3f);
                if (veces == 0) { yield return Viaje(0, 2, 1); yield return Viaje(0, 1, 0); }
            }
            Comprobar(sesion.Progreso.Valor(A1Celdas.EstadoCestas) == 26, "La cesta grande acepta dos paladas con ambas pequeñas llenas");
            if (fallo) yield break;
            yield return Viaje(2, 0, 1);
            yield return Viaje(2, 1, 2);
            yield return new WaitForSeconds(3f);
            if (!fallo) yield return Captura("02_puerta_de_lia");
            yield return Accion(Celda(-4f, 11.5f), "Hablar con Lía");
            yield return Dialogo();
            yield return Esperar(() => sesion.Progreso.Tiene(ContenidoRescoldo.A1), "A1 se completa al hablar con Lía");
            yield return new WaitForSeconds(4f);
            yield return IrAlMirador();
            Comprobar(sesion.Progreso.Guardar() && sesion.Progreso.Cargar() && sesion.Progreso.Tiene(ContenidoRescoldo.A1) &&
                sesion.Progreso.Estado.puntoSeguro == A1Celdas.CpGaleria, "La resolución y el checkpoint sobreviven a la recarga");
        }

        IEnumerator IrAlMirador()
        {
            yield return Caminar(Celda(-3f, 17f));
            yield return Caminar(Celda(-3f, 27f));
            Comprobar(sesion.Progreso.Tiene(ContenidoRescoldo.MiradorCeldas), "Paso por el mirador desbloqueado");
            if (!fallo) yield return Captura("03_mirador");
        }

        IEnumerator PaladaInicial()
        {
            yield return Accion(Celda(-3.4f, 4f), "Recoger");
            yield return Accion(Celda(-2.4f, 1.85f), "Depositar");
            yield return new WaitForSeconds(7f);
        }

        IEnumerator Captura(string nombre) => Captura(sesion.Hud, Path.Combine(Carpeta, nombre + ".jpg"));

        internal static IEnumerator Captura(RescoldoHUD hud, string ruta)
        {
            var camara = Camera.main;
            var canvas = hud.Canvas;
            var scaler = canvas.GetComponent<CanvasScaler>();
            RenderMode modo = canvas.renderMode;
            Camera anterior = canvas.worldCamera;
            RenderTexture salida = camara.targetTexture, activa = RenderTexture.active;
            float factor = canvas.scaleFactor, distancia = canvas.planeDistance;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            scaler.enabled = false;
            camara.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camara;
            canvas.scaleFactor = 1280f / 1920f;
            canvas.planeDistance = 1f;
            yield return null;
            Canvas.ForceUpdateCanvases();
            camara.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(ruta, tex.EncodeToJPG(86));
            RenderTexture.active = activa;
            camara.targetTexture = salida;
            canvas.renderMode = modo;
            canvas.worldCamera = anterior;
            canvas.scaleFactor = factor;
            canvas.planeDistance = distancia;
            scaler.enabled = true;
            rt.Release();
            Destroy(rt);
            Destroy(tex);
        }

        static Vector3 Celda(float x, float z) => RescoldoMapa.Celdas_Pie + new Vector3(x, 0f, z);

        IEnumerator Viaje(int cesta, int desde, int hasta)
        {
            if (fallo) yield break;
            float z = cesta * 8f;
            float[] alturas = { 6f, 22f, 40f, 60f, 80f };
            yield return Caminar(Celda(-1.25f, z));
            if (sesion.Enfocado != null && sesion.Enfocado.Indicacion.StartsWith("Llamar ascensor", StringComparison.Ordinal))
            {
                yield return Tecla(Key.E);
                yield return new WaitForSeconds(8f);
            }
            yield return Caminar(Celda(1.05f + cesta * 0.115f, z));
            yield return Accion(Celda(1.05f + cesta * 0.115f, z + (hasta > desde ? 0.74f : -0.74f)),
                hasta > desde ? "Subir un tramo" : "Bajar un tramo");
            yield return Esperar(() => !sesion.Protagonista.Guiada &&
                Mathf.Abs(sesion.Protagonista.transform.position.y - alturas[cesta + hasta]) < 0.4f,
                $"Ascensor {cesta + 1} llega a {alturas[cesta + hasta]} m");
            if (!fallo) yield return Caminar(Celda(-1.25f, z));
        }

        IEnumerator Esperar(Func<bool> condicion, string paso)
        {
            float fin = Time.time + 11f;
            while (!fallo && !condicion() && Time.time < fin) yield return null;
            if (!fallo) Comprobar(condicion(), paso);
        }

        IEnumerator Accion(Vector3 punto, string indicacion)
        {
            if (fallo) yield break;
            yield return Caminar(punto);
            if (fallo) yield break;
            string actual = sesion.Enfocado != null ? sesion.Enfocado.Indicacion : "sin indicación";
            float limite = Time.time + 8f;
            while (!actual.StartsWith(indicacion, StringComparison.Ordinal) && Time.time < limite)
            {
                yield return null;
                actual = sesion.Enfocado != null ? sesion.Enfocado.Indicacion : "sin indicación";
            }
            if (!actual.StartsWith(indicacion, StringComparison.Ordinal))
            { Comprobar(false, indicacion + " en " + punto + " / " + actual); yield break; }
            yield return Tecla(Key.E);
        }

        IEnumerator Dialogo()
        {
            for (int i = 0; i < 20 && sesion.Hud.DialogoAbierto; i++) yield return Tecla(Key.E);
            Comprobar(!sesion.Hud.DialogoAbierto, "Diálogo avanzado con E");
        }

        IEnumerator Tecla(Key k)
        {
            InputSystem.QueueStateEvent(teclado, new KeyboardState(k));
            yield return null;
            InputSystem.QueueStateEvent(teclado, new KeyboardState());
            yield return null;
            yield return null;
        }

        IEnumerator Caminar(Vector3 destino, bool correr = false)
        {
            if (fallo) yield break;
            float fin = Time.time + 20f;
            while (!fallo && Time.time < fin)
            {
                Vector3 delta = destino - sesion.Protagonista.transform.position;
                delta.y = 0;
                if (delta.magnitude < 0.34f) break;
                Transform cam = Camera.main.transform;
                Vector3 frente = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                Vector3 derecha = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
                Vector2 relativo = new Vector2(Vector3.Dot(delta, derecha), Vector3.Dot(delta, frente)).normalized;
                var teclas = new System.Collections.Generic.List<Key>(3);
                if (correr && delta.magnitude > 2f) teclas.Add(Key.LeftShift);
                if (Mathf.Abs(relativo.x) > 0.39f) teclas.Add(relativo.x > 0 ? Key.D : Key.A);
                if (Mathf.Abs(relativo.y) > 0.39f) teclas.Add(relativo.y > 0 ? Key.W : Key.S);
                InputSystem.QueueStateEvent(teclado, new KeyboardState(teclas.ToArray()));
                yield return null;
            }
            InputSystem.QueueStateEvent(teclado, new KeyboardState());
            yield return new WaitForSeconds(0.18f);
            if (!fallo && Time.time >= fin)
                Comprobar(false, "Caminar a " + destino + " desde " + sesion.Protagonista.transform.position);
        }

        void Finalizar()
        {
            terminada = true;
            InputSystem.RemoveDevice(teclado);
            UnityEditor.EditorApplication.Exit(fallo ? 4 : 0);
        }
    }
}
#endif
