using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Procedural;
using HuellasDeLuz.Quests;
using HuellasDeLuz.UI;
using HuellasDeLuz.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    public static partial class Mundo1Builder
    {
        static GameHUD hud;
        static PlayerInteractor interactor;
        static PlayerController player;
        static Light moon;
        static Camera mainCamera;
        static Transform systems;

        static void BuildMenuScene(VolumeProfile profile)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rng = new System.Random(5);
            RenderSettings.skybox = matSky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.fogColor = new Color(0.2f, 0.18f, 0.48f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.36f, 0.46f);
            RenderSettings.ambientEquatorColor = new Color(0.2f, 0.23f, 0.3f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.12f);

            var light = new GameObject("Luna").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.color = new Color(0.72f, 0.8f, 1f);
            light.transform.rotation = Quaternion.Euler(24f, 150f, 0f);

            var volume = new GameObject("Volumen").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.farClipPlane = 1500f;
            camera.fieldOfView = 42f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = new Vector3(0f, 14f, -70f);
            cameraObject.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 38f, 120f) - cameraObject.transform.position);

            Transform world = Group("Mundo");
            ProceduralIsland island = NewIsland("Isla_Faro", world, new Vector3(0f, 8f, 120f), 34f, 777, 60f, walkable: false);
            Palette(island, new Color(0.23f, 0.27f, 0.26f), new Color(0.27f, 0.26f, 0.23f), new Color(0.5f, 0.48f, 0.44f), new Color(0.3f, 0.3f, 0.35f), new Color(0.4f, 0.72f, 0.95f));
            Finish(island);
            Kit("Faro", island.transform.position, 180f, world, Solid.None);

            var clouds = GameObject.CreatePrimitive(PrimitiveType.Quad);
            clouds.name = "Mar_de_Nubes";
            Object.DestroyImmediate(clouds.GetComponent<Collider>());
            clouds.transform.position = new Vector3(0f, -22f, 200f);
            clouds.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            clouds.transform.localScale = Vector3.one * 2400f;
            clouds.GetComponent<MeshRenderer>().sharedMaterial = matCloud;

            var root = new GameObject("Sistemas").transform;
            Configure(root.gameObject.AddComponent<AudioDirector>(), ("clips", AudioClips()));
            Add<MainMenu>("Menu", root);

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), MenuScenePath);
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
            };
            var list = new List<AudioDirector.NamedClip>();
            foreach (KeyValuePair<string, string> pair in map)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{pair.Value}.ogg") ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Resources/Huellas/Sonidos/{pair.Value}.ogg");
                if (clip == null)
                    Debug.LogError("Falta el audio " + pair.Value);
                list.Add(new AudioDirector.NamedClip { name = pair.Key, clip = clip });
            }
            return list.ToArray();
        }

        static void BuildEnvironment(VolumeProfile profile)
        {
            RenderSettings.skybox = matSky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0042f;
            RenderSettings.fogColor = new Color(0.2f, 0.2f, 0.5f);
            RenderSettings.ambientMode = AmbientMode.Trilight;

            moon = new GameObject("Luna").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moon.transform.rotation = Quaternion.Euler(38f, 28f, 0f);
            RenderSettings.sun = moon;
            matSky.SetVector("_MoonDir", -moon.transform.forward);
            matSky.SetFloat("_Warm", 0f);

            var volume = new GameObject("Volumen").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static Transform BuildPlayer(InputActionAsset actions, Vector3 spawn)
        {
            var go = new GameObject("Protagonista") { tag = "Player" };
            go.transform.SetPositionAndRotation(spawn, Quaternion.identity);

            var controller = go.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.05f;
            controller.minMoveDistance = 0f;

            GameObject model = Kit("Protagonista", spawn, 0f, go.transform, Solid.None, material: matCharacter);
            model.name = "Modelo";

            Transform cameraTarget = Group("CameraTarget", go.transform);
            cameraTarget.localPosition = new Vector3(0f, 1.5f, 0f);
            PointLight("Huella_de_luz", spawn + new Vector3(0f, 1.2f, 0f), new Color(1f, 0.82f, 0.6f), 4.5f, 0.55f, go.transform);

            player = go.AddComponent<PlayerController>();
            Set(player, "actions", actions);
            Set(player, "cameraTarget", cameraTarget);

            Transform Limb(string n) => FindChild(model.transform, n);
            Configure(go.AddComponent<ProceduralLimbs>(),
                ("controller", player), ("torso", Limb("Torso")), ("head", Limb("Cabeza")), ("cape", Limb("Capa")),
                ("armLeft", Limb("BrazoI")), ("armRight", Limb("BrazoD")), ("legLeft", Limb("PiernaI")), ("legRight", Limb("PiernaD")));
            Configure(go.AddComponent<SpiritTrail>(), ("particleMaterial", matParticle), ("controller", player));
            return cameraTarget;
        }

        internal static Transform FindChild(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            throw new System.ArgumentException("No existe la pieza " + name + " en " + root.name);
        }

        static void BuildSystems(InputActionAsset actions, Transform cameraTarget, Transform fallback)
        {
            PrototypeSceneBuilder.BuildCamera(actions, cameraTarget);
            mainCamera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            mainCamera.clearFlags = CameraClearFlags.Skybox;
            mainCamera.farClipPlane = 1600f;
            CinemachineBrain brain = mainCamera.GetComponent<CinemachineBrain>();
            brain.DefaultBlend.Time = 1.6f;
            var rig = GameObject.Find("CM Tercera Persona").GetComponent<CinemachineCamera>();
            LensSettings lens = rig.Lens;
            lens.FarClipPlane = 1600f;
            lens.FieldOfView = 58f;
            rig.Lens = lens;

            systems = Group("Sistemas");
            hud = new GameObject("HUD").AddComponent<GameHUD>();
            hud.transform.SetParent(systems, false);

            interactor = player.gameObject.AddComponent<PlayerInteractor>();
            Set(interactor, "actions", actions);
            Set(interactor, "hud", hud);

            Configure(player.gameObject.AddComponent<RespawnController>(), ("fallbackPoint", fallback), ("hud", hud));

            Configure(systems.gameObject.AddComponent<AudioDirector>(), ("clips", AudioClips()));
            Add<QuestDirector>("Misiones", systems, ("hud", hud));
            Add<PauseMenu>("Menus", systems, ("hud", hud));
            Configure(Add<CursorLock>("Cursor", systems), ("managed", true));

            var cinematicObject = new GameObject("CM Cinematica");
            cinematicObject.transform.SetParent(systems, false);
            var cm = cinematicObject.AddComponent<CinemachineCamera>();
            cm.Priority = 50;
            LensSettings cinematicLens = cm.Lens;
            cinematicLens.FieldOfView = 48f;
            cinematicLens.FarClipPlane = 1600f;
            cinematicLens.NearClipPlane = 0.2f;
            cm.Lens = cinematicLens;
            cinematicObject.SetActive(false);
            Add<CinematicDirector>("Cinematicas", systems, ("cinematicCamera", cm), ("interactor", interactor), ("hud", hud));
        }

        static void BuildAtmosphere(Vector3 archivo, Vector3 viento, Vector3 bosque, Vector3 faro, Vector3 umbral)
        {
            AtmosphereDirector.Zone Zone(string name, Vector3 center, float radius, string flag, Color fogDead, Color fogLive, string musicDead, string musicLive,
                float densityDead = 0.0066f, float densityLive = 0.0026f)
            {
                return new AtmosphereDirector.Zone
                {
                    name = name, center = center, radius = radius, restoreFlag = flag, fogDead = fogDead, fogLive = fogLive,
                    densityDead = densityDead, densityLive = densityLive,
                    ambientDead = Color.Lerp(fogDead, Color.white, 0.3f) * 1.15f, ambientLive = Color.Lerp(fogLive, Color.white, 0.2f) * 0.8f,
                    musicDead = musicDead, musicLive = musicLive,
                };
            }

            var zones = new[]
            {
                Zone("Despertar", Vector3.zero, 70f, "", new Color(0.1f, 0.17f, 0.32f), new Color(0.62f, 0.44f, 0.56f), "despertar", "restaurado", 0.0036f),
                Zone("Archivo", archivo, 90f, Ids.TizonDone, new Color(0.14f, 0.15f, 0.34f), new Color(0.7f, 0.48f, 0.46f), "archivo", "restaurado", 0.0034f),
                Zone("Viento", viento, 110f, Ids.NoaDone, new Color(0.08f, 0.2f, 0.36f), new Color(0.4f, 0.6f, 0.7f), "islas", "restaurado", 0.003f),
                Zone("Bosque", bosque, 90f, Ids.AlbaDone, new Color(0.06f, 0.2f, 0.26f), new Color(0.38f, 0.6f, 0.48f), "bosque", "restaurado", 0.0044f),
                Zone("Faro", faro, 70f, Ids.FaroEncendido, new Color(0.18f, 0.14f, 0.34f), new Color(0.74f, 0.5f, 0.46f), "faro", "faro", 0.0024f),
                Zone("Umbral", umbral, 70f, Ids.FaroEncendido, new Color(0.3f, 0.28f, 0.48f), new Color(0.78f, 0.64f, 0.52f), "umbral", "umbral", 0.0024f, 0.0016f),
            };
            Add<AtmosphereDirector>("Atmosfera", systems, ("zones", zones), ("moon", moon), ("skyMaterial", matSky), ("mainCamera", mainCamera));
        }

        static void BuildWorldScene(VolumeProfile profile)
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rng = new System.Random(20261103);

            BuildEnvironment(profile);
            Vector3 spawn = new Vector3(2f, 0.3f, -24f);
            Transform cameraTarget = BuildPlayer(actions, spawn);
            Transform fallback = Group("Inicio_Seguro");
            fallback.SetPositionAndRotation(spawn, Quaternion.identity);
            BuildSystems(actions, cameraTarget, fallback);

            Transform world = Group("Mundo");
            BuildRegions(world);

            EditorSceneManager.SaveScene(scene, WorldScenePath);
        }
    }
}
