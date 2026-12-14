#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class RescoldoA23Prueba : MonoBehaviour
    {
        RescoldoSesion sesion;
        bool fallo;
        Mouse raton;
        static bool ProbarPuentes => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-puentes") >= 0;
        static bool SoloGradas => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-gradas") >= 0;
        static string Informe => SoloGradas ? "Docs/Revisiones/Rescoldo/Gradas_recorrido.txt" :
            ProbarPuentes ? "Docs/Revisiones/Rescoldo/Puentes_recorrido.txt" : "Docs/Revisiones/Rescoldo/A2_A3_prueba.txt";

        public static void Abrir()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a23-test") < 0)
                throw new InvalidOperationException("Se requiere una partida aislada de prueba.");
            foreach (string sufijo in new[] { "", ".bak", ".tmp" })
            {
                string p = Path.Combine(Application.persistentDataPath, "rescoldo_a23_autotest.json" + sufijo);
                if (File.Exists(p)) File.Delete(p);
            }
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/00_Scenes/Mundo2_Rescoldo.unity");
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Lanzar()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a23-test") < 0) return;
            LlegadaRescoldo.Saltar = true;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            InputSystem.settings = Instantiate(InputSystem.settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var raiz = new GameObject("Prueba A2 y A3");
            DontDestroyOnLoad(raiz);
            raiz.AddComponent<RescoldoA23Prueba>();
        }

        void Comprobar(bool ok, string paso)
        {
            fallo |= !ok;
            string linea = (ok ? "OK " : "FALLO ") + paso;
            Debug.Log("A23 " + linea);
            File.AppendAllText(Informe, linea + Environment.NewLine);
        }

        IEnumerator Start()
        {
            File.WriteAllText(Informe, "");
            float limite = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup <= limite && (sesion == null || !sesion.Lista))
            {
                sesion = FindAnyObjectByType<RescoldoSesion>();
                yield return null;
            }
            Comprobar(sesion != null && sesion.Lista && sesion.Paso != null, "Se inicia la escena con los dos acertijos conectados");
            if (!fallo) yield return Probar();
            EditorApplication.Exit(fallo ? 3 : 0);
        }

        IEnumerator Recorrer(PasoRescoldo paso, Vector3[] ruta, int primero, string llegada)
        {
            var jugador = sesion.Protagonista;
            yield return Situar(ruta[primero]);
            Time.timeScale = 2f;
            jugador.AutomationActive = true;
            jugador.AutomationSprint = true;
            for (int sentido = 1; sentido >= -1; sentido -= 2)
            {
                int indice = sentido > 0 ? primero + 1 : ruta.Length - 2;
                while (indice >= primero && indice < ruta.Length)
                {
                    Vector3 a = ruta[indice - sentido], b = ruta[indice];
                    float fin = Time.time + Vector3.Distance(a, b) / 2f + 5f;
                    while (Time.time < fin)
                    {
                        Vector3 resto = b - jugador.transform.position;
                        resto.y = 0;
                        if (resto.sqrMagnitude < .14f) break;
                        jugador.AutomationMove = new Vector2(resto.x, resto.z).normalized * Mathf.Clamp(resto.magnitude, .3f, 1f);
                        if (jugador.transform.position.y < Mathf.Min(a.y, b.y) - 1f) break;
                        yield return null;
                    }
                    jugador.AutomationMove = Vector2.zero;
                    Vector3 error = jugador.transform.position - b;
                    Comprobar(new Vector2(error.x, error.z).magnitude < .4f && Mathf.Abs(error.y) < .65f,
                        $"Tramo {indice - sentido} → {indice} hacia {b} · posición {jugador.transform.position}");
                    if (fallo)
                    {
                        Vector3 p = jugador.transform.position;
                        Vector3 dir = Vector3.ProjectOnPlane(b - p, Vector3.up).normalized;
                        foreach (var hit in Physics.CapsuleCastAll(p + Vector3.up * .36f, p + Vector3.up * 1.45f,
                            .3f, dir, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                            Debug.Log($"A23 obstáculo {hit.collider.name} a {hit.distance:F2}, normal {hit.normal}");
                        yield break;
                    }
                    indice += sentido;
                }
                if (sentido > 0) Comprobar(paso.Estado.Tiene(llegada), "La ida activa el checkpoint de llegada");
            }
            Time.timeScale = 1f;
        }

        IEnumerator Probar()
        {
            var estado = sesion.Progreso;
            // Precondición de esta prueba dirigida. No se usa el archivo de la partida normal.
            estado.Activar(ContenidoRescoldo.PieCeldas);
            estado.Activar(ContenidoRescoldo.A1);
            var paso = sesion.Paso;
            if (SoloGradas)
            {
                estado.Activar(PasoRescoldo.A2);
                yield return Recorrer(paso, PasoRescoldo.TrazadoCornisa, 15, PasoRescoldo.Fuelles);
                yield break;
            }
            if (ProbarPuentes)
            {
                yield return Recorrer(paso, PasoRescoldo.TrazadoOriental, 0, PasoRescoldo.Cantera);
                sesion.Protagonista.AutomationActive = false;
                if (fallo) yield break;
            }
            var cantera = FindAnyObjectByType<ObsidianaA2>();
            Comprobar(paso.Permitido(RescoldoMapa.Puente_Escoria[1]) &&
                Physics.Raycast(RescoldoMapa.Puente_Escoria[1] + Vector3.up * 1f, Vector3.down, 2f),
                "El puente oriental tiene suelo y permite avanzar tras A1");
            raton = InputSystem.AddDevice<Mouse>();

            yield return Situar(PasoRescoldo.Entrada + new Vector3(2,0,-2));
            Comprobar(estado.Tiene(PasoRescoldo.Cantera), "Entrar a la terraza registra el checkpoint de la cantera");
            Interactuar("Hablar con Vera");
            CerrarDialogo();
            Comprobar(estado.Tiene(ObsidianaA2.VeraVista), "Vera explica las tres miradas");

            for (int escena = 0; escena < 3 && !fallo; escena++)
            {
                for (int pieza = 0; pieza < 3 && !fallo; pieza++)
                {
                    Vector3 p = cantera.Destino();
                    yield return Situar(p - Vector3.right * .38f);
                    Interactuar("Apartar la ceniza");
                }
                if (fallo) break;
                yield return Situar(cantera.Destino());
                var camara = cantera.GetComponentInChildren<Unity.Cinemachine.CinemachineCamera>();
                Comprobar(sesion.EnCinematica && camara.Priority.Value == 60, $"La silla {escena + 1} activa la cámara de perspectiva");
                if (fallo) break;
                Vector3 dir = camara.transform.rotation.eulerAngles;
                Vector2 delta = new Vector2(Mathf.DeltaAngle(dir.y, 90f), Mathf.DeltaAngle(0, dir.x)) / .16f;
                InputSystem.QueueDeltaStateEvent(raton.delta, delta);
                yield return new WaitForSeconds(1.28f);
                Comprobar(estado.Valor("rescoldo.a2.miradas") == escena + 1, $"El grabado {escena + 1} queda alineado usando la entrada del ratón");
                Comprobar(sesion.Hud.DialogoAbierto, $"El grabado {escena + 1} abre el recuerdo del padre");
                CerrarDialogo();
            }
            if (fallo) yield break;
            yield return Situar(cantera.Destino());
            Interactuar("Hablar con Vera");
            CerrarDialogo();
            Comprobar(estado.Tiene(PasoRescoldo.A2) && paso.Permitido(RescoldoMapa.Cornisa_Viento[4]), "Vera abre la veta y se habilita la Cornisa");
            if (fallo) yield break;

            var fuelles = FindAnyObjectByType<FuellesA3>();
            yield return Situar(fuelles.Destino());
            Interactuar("Hablar con Damián");
            CerrarDialogo();
            Comprobar(estado.Tiene(FuellesA3.DamianVisto) && estado.Tiene(PasoRescoldo.Fuelles), "Damián explica el pulso y se registra el checkpoint");
            var fase = typeof(FuellesA3).GetMethod("Fase", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < 3 && !fallo; i++)
            {
                yield return Situar(fuelles.Destino());
                for (int aciertos = 1; aciertos <= 4; aciertos++)
                {
                    float periodo = FuellesA3.Periodos[i];
                    if (aciertos > 1)
                        yield return new WaitUntil(() => (float)fase.Invoke(fuelles, new object[] { i }) < periodo - FuellesA3.Ventana);
                    yield return new WaitUntil(() => FuellesA3.Lleno((float)fase.Invoke(fuelles, new object[] { i }), periodo));
                    Interactuar("Pisar el fuelle");
                    if (fallo) break;
                }
                int peso = i == 0 ? 1 : i == 1 ? 5 : 25;
                Comprobar((estado.Valor("rescoldo.a3.pulsos") / peso) % 5 == 4,
                    $"Fuelle de {FuellesA3.Periodos[i]} segundos completa cuatro pulsos");
            }
            if (fallo) yield break;
            yield return Situar(fuelles.Destino());
            Interactuar("Hablar con Damián");
            CerrarDialogo();
            Comprobar(estado.Tiene(PasoRescoldo.A3), "Damián pone en marcha los ductos");
            yield return Situar(fuelles.Salida);
            Interactuar("Bajar por el tobogán");
            yield return new WaitForSeconds(18f);
            Comprobar(estado.Tiene(PasoRescoldo.Pie) && !sesion.Protagonista.Guiada, "El descenso acaba en el checkpoint del Pie de la Escala");
            Comprobar(estado.Guardar() && estado.Cargar() && estado.Tiene(PasoRescoldo.A2) && estado.Tiene(PasoRescoldo.A3),
                "La resolución de los dos acertijos se conserva al recargar");
            InputSystem.RemoveDevice(raton);
        }

        IEnumerator Situar(Vector3 p)
        {
            sesion.Protagonista.Teleport(p + Vector3.up * .10f, Quaternion.identity);
            yield return new WaitForSeconds(.35f);
        }

        void Interactuar(string prefijo)
        {
            var actor = sesion.BuscarInteraccion();
            bool ok = actor != null && actor.Indicacion.StartsWith(prefijo, StringComparison.Ordinal);
            if (ok) actor.Interactuar(sesion);
            else Comprobar(false, prefijo + " / " + (actor == null ? "fuera de alcance" : actor.Indicacion));
        }

        void CerrarDialogo()
        {
            for (int i = 0; i < 24 && sesion.Hud.DialogoAbierto; i++) sesion.Hud.AvanzarDialogo();
        }
    }
}
#endif
