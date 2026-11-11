using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Revisión visual de la Bahía sin tocar la escena: fotografía a cada personaje y el recorrido del agua,
    /// y mide si los personajes pisan el suelo o atraviesan algo. La escena se abre y se cierra sin guardar.
    /// </summary>
    public static class BahiaCapturas
    {
        public static void BatchCapturar()
        {
            string salida = "Docs/Revisiones/Bahia";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-out")
                    salida = args[i + 1];
            try
            {
                Capturar(salida);
            }
            catch (Exception e)
            {
                Debug.LogError("BAHIA capturas: " + e);
            }
            EditorApplication.Exit(0);
        }

        static void Capturar(string salida)
        {
            EditorSceneManager.OpenScene(BahiaBuilder.ScenePath, OpenSceneMode.Single);
            // Solo para medir: todo lo visible recibe colisión, también la decoración. La escena no se guarda.
            foreach (MeshRenderer mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mr.GetComponent<Collider>() != null || mr.GetComponentInParent<SoulMotion>() != null)
                    continue;
                if (mr.name.StartsWith("Mar") || mr.name.Contains("Cielo") || mr.name.Contains("Niebla") || mr.name.Contains("Bruma"))
                    continue;
                mr.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            Physics.SyncTransforms();
            Camera cam = Camera.main;
            MareaDeNubes marea = Object.FindFirstObjectByType<MareaDeNubes>();
            marea.Fijar(1);
            var informe = new StringBuilder();

            // Personajes: de cerca y con su entorno, y una medida de cómo apoyan.
            string dirAlmas = Path.Combine(salida, "Personajes");
            Directory.CreateDirectory(dirAlmas);
            var almas = Object.FindObjectsByType<SoulMotion>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(a => a.name).ToList();
            foreach (SoulMotion alma in almas)
            {
                GameObject go = alma.gameObject;
                bool activa = go.activeSelf;
                go.SetActive(true);
                Vector3 p = go.transform.position;
                Vector3 f = go.transform.forward;
                f.y = 0f;
                f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
                Vector3 r = Vector3.Cross(Vector3.up, f);
                informe.AppendLine($"{go.name} en {p} (activo al empezar: {activa}): {Apoyo(go, p)}");
                Foto(cam, marea, Despejado(p, f, 4.2f, 1.4f, propios(go)), p + Vector3.up * 0.9f, 40f, Path.Combine(dirAlmas, go.name + "_cerca.png"));
                Foto(cam, marea, Despejado(p, (f + r * 0.6f).normalized, 12f, 5f, propios(go)), p + Vector3.up * 0.8f, 50f, Path.Combine(dirAlmas, go.name + "_entorno.png"));
                go.SetActive(activa);
            }

            // Agua de los Jardines: vacía y con todos los canales llenos.
            string dirAgua = Path.Combine(salida, "Agua");
            Directory.CreateDirectory(dirAgua);
            var vistas = new (string nombre, Vector3 desde, Vector3 hacia, float fov)[]
            {
                ("01_Jardines_general", new Vector3(560f, 168f, 268f), new Vector3(566f, 106f, 336f), 55f),
                ("02_Estanque_origen", new Vector3(626f, 126f, 332f), new Vector3(642f, 117f, 352f), 55f),
                ("03_Rellano_P1", new Vector3(600f, 120f, 332f), new Vector3(613f, 112f, 349f), 55f),
                ("04_Terrazas_P2_P3", new Vector3(548f, 118f, 306f), new Vector3(548f, 106f, 324f), 60f),
                ("05_Arbol_y_union", new Vector3(526f, 114f, 330f), new Vector3(507f, 106f, 350f), 55f),
                ("06_P4_y_acueducto", new Vector3(486f, 116f, 344f), new Vector3(506f, 104f, 312f), 60f),
                ("07_Final_acueducto", new Vector3(540f, 112f, 286f), new Vector3(520f, 100f, 300f), 60f),
            };
            RedDeAgua red = Object.FindFirstObjectByType<RedDeAgua>();
            var canales = new List<Renderer>();
            if (red != null)
            {
                SerializedProperty lista = new SerializedObject(red).FindProperty("canales");
                for (int i = 0; i < lista.arraySize; i++)
                {
                    var rend = lista.GetArrayElementAtIndex(i).FindPropertyRelative("agua").objectReferenceValue as Renderer;
                    if (rend != null)
                        canales.Add(rend);
                }
            }
            informe.AppendLine($"Canales con agua: {canales.Count}");
            var bloque = new MaterialPropertyBlock();
            foreach (bool llenos in new[] { false, true })
            {
                foreach (Renderer c in canales)
                {
                    c.enabled = llenos;
                    c.GetPropertyBlock(bloque);
                    bloque.SetFloat("_Llenado", 1f);
                    c.SetPropertyBlock(bloque);
                }
                foreach (var v in vistas)
                    Foto(cam, marea, v.desde, v.hacia, v.fov, Path.Combine(dirAgua, $"{v.nombre}_{(llenos ? "llenos" : "vacios")}.png"));
            }
            File.WriteAllText(Path.Combine(salida, "informe_personajes.txt"), informe.ToString());
            Debug.Log("BAHIA capturas listas:\n" + informe);
        }

        static HashSet<Collider> propios(GameObject go) => new HashSet<Collider>(go.GetComponentsInChildren<Collider>(true));

        /// <summary>Un punto de vista desde el que se vea a la persona: prueba alrededor hasta no tener nada delante.</summary>
        static Vector3 Despejado(Vector3 p, Vector3 frente, float distancia, float alto, HashSet<Collider> propios)
        {
            Vector3 mira = p + Vector3.up * 1.0f;
            for (int k = 0; k < 16; k++)
            {
                float giro = (k % 2 == 0 ? 1 : -1) * (k + 1) / 2 * 30f;
                float d = distancia * (k < 12 ? 1f : 0.6f);
                Vector3 desde = p + Quaternion.Euler(0f, giro, 0f) * frente * d + Vector3.up * (alto + (k >= 12 ? 1.5f : 0f));
                bool tapado = Physics.Linecast(desde, mira, out RaycastHit h) && !propios.Contains(h.collider);
                if (!tapado && !Physics.CheckSphere(desde, 0.3f))
                    return desde;
            }
            return p + frente * distancia + Vector3.up * (alto + 3f);
        }

        /// <summary>Distancia al suelo bajo los pies y colisionadores ajenos dentro del cuerpo.</summary>
        static string Apoyo(GameObject alma, Vector3 p)
        {
            var propios = new HashSet<Collider>(alma.GetComponentsInChildren<Collider>(true));
            string suelo = "sin suelo debajo";
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 30f).OrderBy(h => h.distance))
            {
                if (propios.Contains(h.collider))
                    continue;
                float hueco = p.y - h.point.y;
                suelo = $"suelo «{h.collider.name}» a {hueco:+0.00;-0.00} m de los pies";
                break;
            }
            var dentro = Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.45f, 0.3f)
                .Where(c => !propios.Contains(c)).Select(c => c.name).Distinct().ToArray();
            return suelo + (dentro.Length > 0 ? "; atraviesa: " + string.Join(", ", dentro) : "; no atraviesa nada");
        }

        static void Foto(Camera cam, MareaDeNubes marea, Vector3 desde, Vector3 hacia, float fov, string ruta)
        {
            cam.transform.position = desde;
            cam.transform.rotation = Quaternion.LookRotation(hacia - desde, Vector3.up);
            cam.fieldOfView = fov;
            marea.transform.position = new Vector3(desde.x, 0f, desde.z);
            CaptureTools.Render(cam, ruta, 1280, 720);
        }
    }
}
