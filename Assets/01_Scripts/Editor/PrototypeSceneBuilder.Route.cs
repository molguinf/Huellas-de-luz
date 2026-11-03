using System.Collections.Generic;
using System.Text;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Ruta cambiante: prepara las islas del recorrido para moverse, las coloca en su disposición sencilla
    /// y crea la cámara cinemática que muestra cómo se reordenan al restaurarse la luz.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // Tramos que se reordenan: (ancla inicial, islas que cambian…, ancla final). Paso_1 es ancla porque lo usa el puente.
        static readonly string[][] ShiftingSegments =
        {
            new[] { "Paso_1", "Paso_2", "Paso_3_Carrera", "Paso_4", "Isla_Cristales" },
            new[] { "Isla_Cristales", "Ascenso_1", "Ascenso_2", "Ascenso_3", "Isla_Destino" },
        };

        static RouteShiftCinematic BuildShiftingRoute(Transform root, Transform routeRoot, GameObject player, Vector3 top, Vector3 dir,
            BridgeReconstruction bridge, PlayerInteractor interactor, GameHUD hud, GuardianNPC guardian, AudioSource audio)
        {
            Dictionary<string, List<Transform>> orbsByIsland = TrailOrbsByIsland(routeRoot);

            var segments = new List<ShiftingRoute.Segment>();
            foreach (string[] names in ShiftingSegments)
            {
                var platforms = new List<FloatingPlatform>();
                var orbs = new List<Transform>();
                for (int i = 0; i < names.Length; i++)
                {
                    Transform island = routeRoot.Find(names[i]);
                    if (island == null)
                    {
                        Debug.LogWarning($"Ruta cambiante: no se encontró la isla «{names[i]}»; se omite el tramo.");
                        platforms = null;
                        break;
                    }
                    platforms.Add(PreparePlatform(island));
                    if (i < names.Length - 1 && orbsByIsland.TryGetValue(names[i], out List<Transform> gapOrbs))
                        orbs.AddRange(gapOrbs);
                }
                if (platforms == null)
                    continue;

                segments.Add(new ShiftingRoute.Segment
                {
                    name = $"{names[0]} → {names[names.Length - 1]}",
                    from = platforms[0],
                    to = platforms[platforms.Count - 1],
                    platforms = platforms.GetRange(1, platforms.Count - 2).ToArray(),
                    trailOrbs = orbs.ToArray(),
                });
            }

            var route = new GameObject("Ruta_Cambiante").AddComponent<ShiftingRoute>();
            route.transform.SetParent(root, false);
            Edit(route, so =>
            {
                SerializedProperty list = so.FindProperty("segments");
                list.arraySize = segments.Count;
                for (int i = 0; i < segments.Count; i++)
                {
                    SerializedProperty s = list.GetArrayElementAtIndex(i);
                    s.FindPropertyRelative("name").stringValue = segments[i].name;
                    s.FindPropertyRelative("from").objectReferenceValue = segments[i].from;
                    s.FindPropertyRelative("to").objectReferenceValue = segments[i].to;
                    SetRelativeArray(s.FindPropertyRelative("platforms"), segments[i].platforms);
                    SetRelativeArray(s.FindPropertyRelative("trailOrbs"), segments[i].trailOrbs);
                }
                so.FindProperty("metricsSource").objectReferenceValue = player.GetComponent<PlayerController>();
                so.FindProperty("particleMaterial").objectReferenceValue = matParticle;
                so.FindProperty("audioSource").objectReferenceValue = audio;
            });

            // Disposición inicial sencilla, visible ya en el Editor.
            var report = new StringBuilder();
            bool gentleOk = route.ApplyGentleLayout(report);
            Physics.SyncTransforms();
            bool hardOk = route.TryBuildHardLayout(route.Seed, true, out _, report);
            string summary = $"Ruta cambiante — disposición sencilla {(gentleOk ? "válida" : "CON PROBLEMAS")}, " +
                             $"disposición difícil (semilla {route.Seed}) {(hardOk ? "válida" : "SIN SOLUCIÓN")}.\n{report}";
            if (gentleOk && hardOk)
                Debug.Log(summary);
            else
                Debug.LogWarning(summary);

            // Cámara cinemática: vista lateral elevada desde la que se leen los huecos del recorrido.
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Transform focus = new GameObject("Foco_Cinematica").transform;
            focus.SetParent(root, false);
            focus.position = route.Centroid;

            var cameraObject = new GameObject("CM Cinematica_Islas");
            cameraObject.transform.SetParent(root, false);
            Vector3 cameraPosition = top + side * 17f + dir * 22f + Vector3.up * 11f;
            cameraObject.transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(focus.position - cameraPosition));
            var cm = cameraObject.AddComponent<CinemachineCamera>();
            cm.Priority = 20;
            cm.Target = new CameraTarget { TrackingTarget = focus };
            LensSettings lens = cm.Lens;
            lens.FieldOfView = 50f;
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 400f;
            cm.Lens = lens;
            cameraObject.AddComponent<CinemachineRotationComposer>();
            cameraObject.SetActive(false);

            var cinematic = new GameObject("Secuencia_Ruta_Cambiante").AddComponent<RouteShiftCinematic>();
            cinematic.transform.SetParent(root, false);
            Edit(cinematic, so =>
            {
                so.FindProperty("route").objectReferenceValue = route;
                so.FindProperty("bridge").objectReferenceValue = bridge;
                so.FindProperty("cinematicCamera").objectReferenceValue = cm;
                so.FindProperty("focus").objectReferenceValue = focus;
                so.FindProperty("interactor").objectReferenceValue = interactor;
                so.FindProperty("hud").objectReferenceValue = hud;
                so.FindProperty("guardian").objectReferenceValue = guardian;
            });
            return cinematic;
        }

        /// <summary>Añade (o reutiliza) FloatingPlatform en una isla creada por BuildRoute.</summary>
        static FloatingPlatform PreparePlatform(Transform island)
        {
            var platform = island.GetComponent<FloatingPlatform>();
            if (platform == null)
                platform = island.gameObject.AddComponent<FloatingPlatform>();

            Transform surface = island.Find("Superficie");
            var lanterns = new List<Transform>();
            foreach (Transform child in island)
                if (child.name == "Farol_Guia")
                    lanterns.Add(child);

            Edit(platform, so =>
            {
                float radius = surface != null ? surface.localScale.x * 0.5f : 2f;
                so.FindProperty("radius").floatValue = radius;
                so.FindProperty("surface").objectReferenceValue = surface;
                so.FindProperty("rim").objectReferenceValue = island.Find("Contorno");
                so.FindProperty("rockBase").objectReferenceValue = island.Find("Base");
                so.FindProperty("depthFactor").floatValue = radius > 4f ? 1.3f : 1.8f;
                SetRelativeArray(so.FindProperty("lanterns"), lanterns.ToArray());
            });
            return platform;
        }

        /// <summary>BuildRoute crea cada isla seguida de los 3 orbes del hueco hacia la siguiente; se agrupan por isla de salida.</summary>
        static Dictionary<string, List<Transform>> TrailOrbsByIsland(Transform routeRoot)
        {
            var result = new Dictionary<string, List<Transform>>();
            var islandNames = new HashSet<string>();
            foreach (Platform p in Route)
                islandNames.Add(p.Name);

            string current = null;
            foreach (Transform child in routeRoot)
            {
                if (islandNames.Contains(child.name))
                {
                    current = child.name;
                    result[current] = new List<Transform>();
                }
                else if (child.name == "Huella_Luz" && current != null)
                {
                    result[current].Add(child);
                }
            }
            return result;
        }

        static void SetRelativeArray<T>(SerializedProperty property, T[] values) where T : Object
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // ------------------------------------------------------------------ Comprobación de semillas

        [MenuItem("Huellas de Luz/Comprobar semillas de la ruta cambiante (escena abierta)")]
        public static void CheckShiftingRouteSeeds()
        {
            var route = Object.FindAnyObjectByType<ShiftingRoute>();
            if (route == null)
            {
                EditorUtility.DisplayDialog("Huellas de Luz",
                    "No hay ninguna ruta cambiante en la escena abierta. Ejecuta antes «Añadir o actualizar misión del guardián».",
                    "Entendido");
                return;
            }

            Physics.SyncTransforms();
            const int tested = 100;
            var valid = new List<int>();
            for (int seed = 1; seed <= tested; seed++)
                if (route.TryBuildHardLayout(seed, true, out _, null))
                    valid.Add(seed);

            var detail = new StringBuilder();
            bool currentOk = route.TryBuildHardLayout(route.Seed, true, out _, detail);
            string list = valid.Count > 0 ? string.Join(", ", valid.GetRange(0, Mathf.Min(30, valid.Count))) : "ninguna";
            Debug.Log($"Ruta cambiante: {valid.Count}/{tested} semillas válidas (primeras: {list}).\n" +
                      $"Semilla actual {route.Seed}: {(currentOk ? "válida" : "NO VÁLIDA")}.\n{detail}", route);
            EditorGUIUtility.PingObject(route);
        }
    }
}
