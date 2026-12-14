using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.UI;
using HuellasDeLuz.World;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Construye el Mundo 1 jugable sobre la bahía aprobada. Menú: Huellas de Luz → Mundo 1 → Construir la Bahía.
    /// Mundo1_Faro no se toca. Diseño: Docs/MUNDO_1_REDISENO.md.
    /// </summary>
    public static partial class BahiaBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/Mundo1_Bahia.unity";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        const string AudioFolder = "Assets/05_Audio/Mundo1";

        static GameHUD hud;
        static PlayerController player;
        static PlayerInteractor interactor;
        static Transform systems, world;
        static Material rock;

        [MenuItem("Huellas de Luz/Mundo 1/Construir la Bahía")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Build();
        }

        public static void Build()
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Vector3 spawn = BahiaMapa.Despertar + Vector3.up * 0.6f;
            Transform cameraTarget = BuildPlayer(actions, spawn);
            Camera camera = BuildCamera(actions, cameraTarget);
            MareaDeNubes tide = OrillaBuilder.BuildBay(camera.transform);
            // El puerto usa un ciclo ágil y una bajamar más larga para explorar la calzada.
            Set(tide, ("teclaDePrueba", false), ("banderaEnMarcha", BahiaIds.RelojMarcha), ("duracion", 12f), ("permanencia", 20f), ("aviso", 10f), ("permanenciaBaja", 47f));

            world = GameObject.Find("Bahia").transform;
            rock = OrillaBuilder.Mat("M_Orilla_Paisaje", "Huellas/Paisaje");
            MakeSolid();
            BuildSystems(actions);
            BuildWorld();
            Regreso();
            DressPlayer();
            AddBuildScenes();

            EditorSceneManager.SaveScene(scene, ScenePath);
            PatchMenu();
            AssetDatabase.SaveAssets();
            Debug.Log("BAHIA escena guardada");
        }

        /// <summary>Colisión: terreno y hitos. La hierba no: se atravesaría a tropezones.</summary>
        static void MakeSolid()
        {
            OrillaBuilder.Place("Bahia_Colision", world, rock);
            GameObject.Find("Bahia_Colision");
            foreach (string model in new[] { "Bahia_Colision", "Bahia_Cerca", "Bahia_Detalle", "Bahia_Villa", "Bahia_Hitos" })
            {
                GameObject go = GameObject.Find(model);
                if (go == null)
                    continue;
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>())
                    f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            }
            foreach (MeshRenderer r in GameObject.Find("Bahia_Colision").GetComponentsInChildren<MeshRenderer>())
                Object.DestroyImmediate(r);
        }

        static void Regreso()
        {
            // Las Galerías no se inundan: las nubes se quedan fuera.
            var dry = new[]
            {
                new Bounds(new Vector3(682f, -43f, 278f), new Vector3(70f, 42f, 44f)),
                new Bounds(new Vector3(685f, -50f, 150f), new Vector3(90f, 40f, 260f)),
            };
            var deep = new[] { new Bounds(new Vector3(124f, 54f, 301f), new Vector3(86f, 7f, 84f)) };
            var tricky = new[] { new Bounds(new Vector3(118f, 60f, 302f), new Vector3(78f, 6f, 76f)) };
            Set(player.GetComponent<RegresoDeMarea>(), ("zonasSecas", dry), ("zonasHondas", deep), ("zonasDudosas", tricky));
        }

        /// <summary>
        /// Luz para el personaje: su material es URP Lit y la bahía no tiene luces de Unity. La luz sigue a la luna
        /// de la marea (ver LuzDePersonaje); los sombreadores de la bahía la ignoran.
        /// </summary>
        static void DressPlayer()
        {
            var go = new GameObject("Luz_Protagonista");
            go.transform.SetParent(systems, false);
            var luz = go.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.shadows = LightShadows.None;
            luz.intensity = 1f;
            go.AddComponent<LuzDePersonaje>();
        }

        /// <summary>La protagonista es el prefab de Assets/Personaje (modelo definitivo, Animator y controlador).</summary>
        static Transform BuildPlayer(InputActionAsset actions, Vector3 spawn)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.PrefabPath);
            if (prefab == null)
            {
                PersonajeSetup.Configurar();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.PrefabPath);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Protagonista";
            go.transform.SetPositionAndRotation(spawn, Quaternion.Euler(0f, 96f, 0f));
            var names = new List<string>();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                names.Add(r.name + ":" + r.sharedMaterials.Length);
            Debug.Log("BAHIA mallas protagonista " + string.Join(", ", names));

            player = go.GetComponent<PlayerController>();
            Set(player, ("actions", actions));
            go.AddComponent<FocoProtagonista>();
            // Postura del descenso: solo en esta escena, no en el prefab compartido.
            go.AddComponent<PosturaDeDescenso>();
            return go.transform.Find("CameraTarget");
        }

        static Camera BuildCamera(InputActionAsset actions, Transform cameraTarget)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.15f;
            camera.farClipPlane = 6000f;
            cameraObject.AddComponent<AudioListener>();
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var brain = cameraObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend.Time = 1.6f;

            var rig = new GameObject("CM Tercera Persona");
            var cm = rig.AddComponent<CinemachineCamera>();
            cm.Target = new CameraTarget { TrackingTarget = cameraTarget };
            LensSettings lens = cm.Lens;
            lens.FieldOfView = 52f;
            lens.NearClipPlane = 0.15f;
            lens.FarClipPlane = 6000f;
            cm.Lens = lens;

            var orbital = rig.AddComponent<CinemachineOrbitalFollow>();
            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.Radius = 6f;
            TrackerSettings tracker = orbital.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.25f, 0.35f, 0.25f);
            orbital.TrackerSettings = tracker;
            orbital.HorizontalAxis.Value = 76f;
            orbital.VerticalAxis.Range = new Vector2(-12f, 60f);
            orbital.VerticalAxis.Value = 4f;
            orbital.VerticalAxis.Center = 4f;
            rig.AddComponent<CinemachineRotationComposer>();

            var deoccluder = rig.AddComponent<CinemachineDeoccluder>();
            deoccluder.CollideAgainst = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));
            deoccluder.IgnoreTag = "Player";
            deoccluder.MinimumDistanceFromTarget = 0.3f;
            var avoid = deoccluder.AvoidObstacles;
            avoid.Enabled = true;
            avoid.DistanceLimit = 0f;
            avoid.MinimumOcclusionTime = 0f;
            avoid.CameraRadius = 0.25f;
            avoid.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            avoid.MaximumEffort = 4;
            avoid.SmoothingTime = 0.15f;
            avoid.Damping = 0.25f;
            avoid.DampingWhenOccluded = 0.05f;
            deoccluder.AvoidObstacles = avoid;

            Set(rig.AddComponent<OrbitCameraInput>(), ("actions", actions));
            return camera;
        }

        static void BuildSystems(InputActionAsset actions)
        {
            systems = new GameObject("Sistemas").transform;
            hud = new GameObject("HUD").AddComponent<GameHUD>();
            hud.transform.SetParent(systems, false);

            interactor = player.gameObject.AddComponent<PlayerInteractor>();
            Set(interactor, ("actions", actions), ("hud", hud));

            var fallback = new GameObject("Inicio_Seguro").transform;
            fallback.SetParent(systems, false);
            fallback.position = BahiaMapa.Despertar + Vector3.up * 0.6f;
            Set(player.gameObject.AddComponent<RespawnController>(), ("fallbackPoint", fallback), ("hud", hud), ("killHeight", -140f));
            Set(player.gameObject.AddComponent<RegresoDeMarea>(), ("hud", hud));

            Set(systems.gameObject.AddComponent<AudioDirector>(), ("clips", AudioClips()));
            Set(Child<QuestDirector>("Misiones"), ("hud", hud));
            Set(Child<PauseMenu>("Menus"), ("hud", hud));
            Set(Child<CursorLock>("Cursor"), ("managed", true));

            var cinematic = new GameObject("CM Cinematica");
            cinematic.transform.SetParent(systems, false);
            var cm = cinematic.AddComponent<CinemachineCamera>();
            cm.Priority = 50;
            LensSettings lens = cm.Lens;
            lens.FieldOfView = 46f;
            lens.FarClipPlane = 6000f;
            lens.NearClipPlane = 0.2f;
            cm.Lens = lens;
            cinematic.SetActive(false);
            Set(Child<CinematicDirector>("Cinematicas"), ("cinematicCamera", cm), ("interactor", interactor), ("hud", hud));
        }

        static T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(systems, false);
            return go.AddComponent<T>();
        }

        static AudioDirector.NamedClip[] AudioClips()
        {
            var map = new Dictionary<string, string>
            {
                ["viento"] = "Amb_Viento", ["paso_a"] = "Sfx_Paso_A", ["paso_b"] = "Sfx_Paso_B", ["pista"] = "Sfx_Pista",
                ["checkpoint"] = "Sfx_Checkpoint", ["voz"] = "Sfx_Voz", ["muros"] = "Sfx_Muros", ["espejo"] = "Sfx_Espejo",
                ["brasero"] = "Sfx_Brasero", ["error"] = "Sfx_Error", ["campana"] = "Sfx_Campana", ["restauracion"] = "Sfx_Restauracion",
                ["menu"] = "Mus_Menu", ["despertar"] = "Mus_Despertar", ["archivo"] = "Mus_Archivo", ["islas"] = "Mus_Viento",
                ["bosque"] = "Mus_Bosque", ["restaurado"] = "Mus_Restaurado", ["faro"] = "Mus_Faro", ["umbral"] = "Mus_Umbral",
                ["descenso"] = "Mus_Descenso", ["rafaga"] = "Sfx_Rafaga", ["hojas"] = "Sfx_Hojas",
            };
            var list = new List<AudioDirector.NamedClip>();
            foreach (KeyValuePair<string, string> pair in map)
                list.Add(new AudioDirector.NamedClip { name = pair.Key, clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{pair.Value}.ogg") ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Resources/Huellas/Sonidos/{pair.Value}.ogg") });
            return list.ToArray();
        }

        static void AddBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        /// <summary>Asigna campos serializados. Admite referencias, números, textos, booleanos y listas.</summary>
        internal static void Set(Object target, params (string name, object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach ((string name, object value) in fields)
            {
                SerializedProperty p = so.FindProperty(name);
                if (p == null)
                {
                    Debug.LogError($"BAHIA no existe el campo {name} en {target.GetType().Name}");
                    continue;
                }
                Assign(p, value);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Assign(SerializedProperty p, object value)
        {
            switch (value)
            {
                case null:
                    if (p.propertyType == SerializedPropertyType.ObjectReference) p.objectReferenceValue = null;
                    break;
                case Object o: p.objectReferenceValue = o; break;
                case float f: p.floatValue = f; break;
                case int i when p.propertyType == SerializedPropertyType.Float: p.floatValue = i; break;
                case int i: p.intValue = i; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Vector3 v: p.vector3Value = v; break;
                case Color c: p.colorValue = c; break;
                case Bounds bo: p.boundsValue = bo; break;
                case AudioDirector.NamedClip[] clips:
                    p.arraySize = clips.Length;
                    for (int i = 0; i < clips.Length; i++)
                    {
                        SerializedProperty e = p.GetArrayElementAtIndex(i);
                        e.FindPropertyRelative("name").stringValue = clips[i].name;
                        e.FindPropertyRelative("clip").objectReferenceValue = clips[i].clip;
                    }
                    break;
                case System.Collections.IList list:
                    p.arraySize = list.Count;
                    for (int i = 0; i < list.Count; i++)
                        Assign(p.GetArrayElementAtIndex(i), list[i]);
                    break;
                default:
                    Debug.LogError("BAHIA tipo sin soporte: " + value?.GetType());
                    break;
            }
        }
    }

    /// <summary>Pruebas por línea de comandos de la Bahía.</summary>
    public static class BahiaTests
    {
        public static void BatchBuild()
        {
            BahiaBuilder.Build();
            EditorApplication.Exit(0);
        }

        /// <summary>Abre la escena y entra en Play Mode; BahiaAutotest toma el control con -bahiatest.</summary>
        public static void RunPlaythrough()
        {
            EditorSceneManager.OpenScene(BahiaBuilder.ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
