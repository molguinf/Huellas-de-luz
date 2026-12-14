using System.IO;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Player;
using HuellasDeLuz.Rescoldo;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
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
    /// <summary>
    /// Construye SOLO la vista de llegada de El Rescoldo (El Ojo): la caldera tal como se ve al llegar, el detalle
    /// cercano del Ojo, el Guardián, Amparo y los Sentados (provisionales), la luz, la niebla y la ceniza.
    /// Menú: Huellas de Luz → Mundo 2 → Construir El Ojo. La Bahía y sus escenas no se tocan.
    /// Diseño: Docs/MUNDO_2_DISENO.md. Medidas: Tools/Blender/Rescoldo/rescoldo_mapa.py.
    /// </summary>
    public static class RescoldoBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/Mundo2_Rescoldo.unity";
        const string Models = "Assets/04_Models/Rescoldo";
        const string Mats = "Assets/03_Materials/Rescoldo";
        const string GuardianModel = "Assets/04_Models/Orilla/Alma_Guardian.fbx";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        const string ProfilePath = "Assets/Settings/Rescoldo_VolumeProfile.asset";
        const string RuidoPath = Mats + "/T_Rescoldo_Ruido.png";
        const float RadioVista = 70f;

        static Transform mundo;

        [MenuItem("Huellas de Luz/Mundo 2/Construir El Ojo (vista de llegada)")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Build();
        }

        public static void BatchBuild()
        {
            Build();
            EditorApplication.Exit(0);
        }

        /// <summary>Abre la escena y entra en Play Mode; RescoldoOjoAutotest toma el control con -rescoldotest.</summary>
        public static void RunTest()
        {
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        /// <summary>La misma prueba desde el editor abierto: al terminar sale de Play Mode, no cierra Unity.</summary>
        [MenuItem("Huellas de Luz/Mundo 2/Probar El Ojo en partida")]
        static void RunTestFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            SessionState.SetBool(RescoldoOjoAutotest.ClaveMenu, true);
            RunTest();
        }

        // Repara la escena existente sin reconstruir materiales, luces ni decoracion.
        [MenuItem("Huellas de Luz/Mundo 2/Reparar suelo y aparicion")]
        public static void RepararColisiones()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (MeshCollider collider in root.GetComponentsInChildren<MeshCollider>(true))
                {
                    MeshFilter filter = collider.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null)
                        continue;
                    collider.sharedMesh = null;
                    collider.sharedMesh = filter.sharedMesh;
                    collider.isTrigger = false;
                    collider.enabled = true;
                }
            Physics.SyncTransforms();
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            Vector3 origin = RescoldoMapa.Ojo + Vector3.up * 4f;
            RaycastHit hit = default;
            bool supported = false;
            foreach (RaycastHit candidate in Physics.RaycastAll(origin, Vector3.down, 8f,
                         ~0, QueryTriggerInteraction.Ignore))
            {
                if (player != null && candidate.collider.transform.IsChildOf(player.transform))
                    continue;
                if (candidate.normal.y < 0.65f || (supported && candidate.distance >= hit.distance))
                    continue;
                hit = candidate;
                supported = true;
            }
            if (player == null || !supported)
                throw new System.InvalidOperationException("Rescoldo: no hay suelo transitable en la aparicion.");
            Vector3 spawn = hit.point + Vector3.up * 0.1f;
            player.transform.position = spawn;
            Set(player.GetComponent<LimiteDeVista>(), ("aparicion", spawn));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("RESCOLDO suelo reasignado y aparicion segura en " + spawn);
        }

        public static void RepararYProbar()
        {
            RepararColisiones();
            RunTest();
        }

        public static void Build()
        {
            AssetDatabase.Refresh();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Texture2D ruido = Ruido();

            Material roca = Mat("M_Rescoldo_Roca", "Huellas/Caldera", ("_Noise", ruido), ("_Detalle", 0.7f), ("_Emision", 3.2f), ("_Brillo", 0f));
            Material hierro = Mat("M_Rescoldo_Hitos", "Huellas/Caldera", ("_Noise", ruido), ("_Detalle", 0.45f), ("_Emision", 3.0f), ("_Brillo", 0.25f), ("_Contorno", 0.5f));
            Material alma = Mat("M_Rescoldo_Alma", "Huellas/CalderaAlma", ("_Emision", 3.5f), ("_Levantar", 0.12f));
            Material guardian = Mat("M_Rescoldo_Guardian", "Huellas/CalderaAlma", ("_TinteLuz", new Color(1.0f, 0.62f, 0.30f)), ("_Levantar", 0.2f));
            Material luz = Mat("M_Rescoldo_Luz", "Huellas/CalderaLuz", ("_Color", new Color(1.0f, 0.82f, 0.58f)), ("_Fuerza", 1.1f), ("_Bordes", 1.6f));
            Material ceniza = Mat("M_Rescoldo_Ceniza", "Huellas/CalderaCeniza", ("_Color", new Color(0.82f, 0.78f, 0.76f, 0.75f)));
            Material cielo = Mat("M_Rescoldo_Cielo", "Huellas/CalderaCielo");

            mundo = new GameObject("Mundo").transform;
            var terreno = new GameObject("Terreno").transform;
            terreno.SetParent(mundo, false);
            Place("Rescoldo_Suelo", terreno, roca, solid: true);
            Place("Rescoldo_Pared", terreno, roca, solid: true);
            var ojo = new GameObject("Z1_Ojo").transform;
            ojo.SetParent(mundo, false);
            Place("Rescoldo_Ojo", ojo, roca, solid: true);
            Place("Rescoldo_Ojo_Atrezo", ojo, roca, solid: true);
            Place("Rescoldo_Luz", ojo, luz);
            var hitos = new GameObject("Hitos_Lejanos").transform;
            hitos.SetParent(mundo, false);
            Place("Rescoldo_Hitos", hitos, hierro);
            var almas = new GameObject("Almas").transform;
            Place("Rescoldo_Almas", almas, alma);
            Guardian(almas, guardian);

            Vector3 aparicion = RescoldoMapa.Ojo + Vector3.up * 0.2f;
            Vector3 haciaFragua = RescoldoMapa.Fragua - RescoldoMapa.Ojo;
            haciaFragua.y = 0f;
            PlayerController player = BuildPlayer(actions, aparicion, Quaternion.LookRotation(haciaFragua));
            Transform cameraTarget = player.transform.Find("CameraTarget");
            Camera camera = BuildCamera(actions, cameraTarget);
            CinemachineCamera llegada = BuildLlegada(player.transform);

            var sistemas = new GameObject("Sistemas").transform;
            var atmo = new GameObject("Atmosfera").AddComponent<AtmosferaRescoldo>();
            atmo.transform.SetParent(sistemas, false);
            Light alta = Luz("Luz_Alta", sistemas), brasa = Luz("Luz_Brasa", sistemas);
            Set(atmo, ("luzAlta", alta), ("luzBrasa", brasa), ("protagonista", player.transform));
            var lleg = new GameObject("Llegada").AddComponent<LlegadaRescoldo>();
            lleg.transform.SetParent(sistemas, false);
            Set(lleg, ("camaraLlegada", llegada), ("protagonista", player));
            new GameObject("Cursor").AddComponent<CursorLock>().transform.SetParent(sistemas, false);
            Ceniza(sistemas, ceniza, camera.transform);

            RenderSettings.skybox = cielo;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.15f, 0.22f);
            RenderSettings.ambientEquatorColor = new Color(0.12f, 0.10f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.08f, 0.06f);
            var volumen = new GameObject("Volumen").AddComponent<Volume>();
            volumen.transform.SetParent(sistemas, false);
            volumen.isGlobal = true;
            volumen.sharedProfile = Perfil();

            Set(player.gameObject.AddComponent<LimiteDeVista>(), ("centro", RescoldoMapa.Ojo), ("radio", RadioVista), ("aparicion", aparicion));
            atmo.Publicar();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("RESCOLDO escena guardada: " + ScenePath);
        }

        // ---------------------------------------------------------------- piezas

        static void Place(string model, Transform parent, Material material, bool solid = false)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{model}.fbx");
            if (asset == null)
            {
                Debug.LogError("RESCOLDO falta el modelo " + model + ": ejecuta Tools/Blender/Rescoldo/rescoldo_ojo.py");
                return;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            // El FBX llega girado media vuelta respecto a Blender: así +X es el este y +Z el norte, como en la Bahía.
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            if (solid)
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>())
                    f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
        }

        static void Guardian(Transform parent, Material material)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(GuardianModel);
            if (asset == null)
            {
                Debug.LogError("RESCOLDO falta el modelo del Guardián: " + GuardianModel);
                return;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.name = "Guardian_Llegada";
            Vector3 mira = RescoldoMapa.Ojo - RescoldoMapa.Guardian_Llegada;
            mira.y = 0f;
            go.transform.SetPositionAndRotation(RescoldoMapa.Guardian_Llegada, Quaternion.LookRotation(mira));
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        static PlayerController BuildPlayer(InputActionAsset actions, Vector3 spawn, Quaternion giro)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.PrefabPath);
            if (prefab == null)
            {
                PersonajeSetup.Configurar();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.PrefabPath);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Protagonista";
            go.transform.SetPositionAndRotation(spawn, giro);
            var player = go.GetComponent<PlayerController>();
            Set(player, ("actions", actions));
            return player;
        }

        /// <summary>La misma cámara de juego que la Bahía (órbita de 6 m, 52°, Deoccluder), construida aquí sin tocar la de la Bahía.</summary>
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
            brain.DefaultBlend.Time = 2.4f;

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
            orbital.HorizontalAxis.Value = -9f;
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

        /// <summary>Cámara de la llegada: baja, detrás y a la derecha de la protagonista, en contrapicado hacia la chimenea y la Escala.</summary>
        static CinemachineCamera BuildLlegada(Transform protagonista)
        {
            var go = new GameObject("CM Llegada");
            var cm = go.AddComponent<CinemachineCamera>();
            cm.Priority = -10;
            LensSettings lens = cm.Lens;
            lens.FieldOfView = 62f;
            lens.NearClipPlane = 0.15f;
            lens.FarClipPlane = 6000f;
            cm.Lens = lens;
            go.transform.SetPositionAndRotation(PosicionLlegada(protagonista), RotacionLlegada(protagonista));
            return cm;
        }

        internal static Vector3 PosicionLlegada(Transform protagonista)
        {
            Vector3 adelante = protagonista.forward;
            Vector3 derecha = protagonista.right;
            return protagonista.position - adelante * 5.2f + derecha * 1.9f + Vector3.up * 0.75f;
        }

        internal static Quaternion RotacionLlegada(Transform protagonista)
        {
            // Entre la chimenea (a la izquierda) y la Escala (a la derecha), con la mirada 17° hacia arriba.
            Vector3 hacia = Quaternion.Euler(0f, 14f, 0f) * protagonista.forward;
            return Quaternion.LookRotation(hacia) * Quaternion.Euler(-17f, 0f, 0f);
        }

        static Light Luz(string nombre, Transform parent)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.shadows = LightShadows.None;
            return l;
        }

        static void Ceniza(Transform parent, Material material, Transform seguir)
        {
            var go = new GameObject("Ceniza_que_cae");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.duration = 20f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 16f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.55f), new Color(0.9f, 0.86f, 0.84f, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3000;
            main.gravityModifier = 0f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 190f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(70f, 18f, 70f);
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.25f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.75f, -0.4f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.18f;
            noise.scrollSpeed = 0.1f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Set(go.AddComponent<CenizaQueCae>(), ("seguir", seguir));
            ps.Play();
        }

        static VolumeProfile Perfil()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.7f);
            bloom.intensity.Override(0.85f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.82f, 0.7f));
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.15f);
            color.contrast.Override(16f);
            color.saturation.Override(2f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.05f, 0.02f, 0.06f));
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.6f);
            foreach (VolumeComponent c in profile.components)
                AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---------------------------------------------------------------- recursos

        /// <summary>Ruido de valor periódico en tres canales (escalas distintas), para el detalle de roca y ceniza.</summary>
        static Texture2D Ruido()
        {
            if (!File.Exists(RuidoPath))
            {
                const int n = 256;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, true);
                var rng = new System.Random(7);
                float[][] tablas = new float[3][];
                int[] celdas = { 8, 24, 64 };
                for (int k = 0; k < 3; k++)
                {
                    tablas[k] = new float[celdas[k] * celdas[k]];
                    for (int i = 0; i < tablas[k].Length; i++)
                        tablas[k][i] = (float)rng.NextDouble();
                }
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float[] c = new float[3];
                        for (int k = 0; k < 3; k++)
                        {
                            int m = celdas[k];
                            float u = x * m / (float)n, v = y * m / (float)n;
                            int i0 = (int)u, j0 = (int)v;
                            float fu = u - i0, fv = v - j0;
                            fu = fu * fu * (3 - 2 * fu);
                            fv = fv * fv * (3 - 2 * fv);
                            float a = tablas[k][(i0 % m) * m + j0 % m], b = tablas[k][((i0 + 1) % m) * m + j0 % m];
                            float cc = tablas[k][(i0 % m) * m + (j0 + 1) % m], d = tablas[k][((i0 + 1) % m) * m + (j0 + 1) % m];
                            c[k] = Mathf.Lerp(Mathf.Lerp(a, b, fu), Mathf.Lerp(cc, d, fu), fv);
                        }
                        px[y * n + x] = new Color(c[0] * 0.6f + c[1] * 0.4f, c[1] * 0.5f + c[2] * 0.5f, c[0], 1f);
                    }
                tex.SetPixels32(px);
                tex.Apply();
                Directory.CreateDirectory(Mats);
                File.WriteAllBytes(RuidoPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(RuidoPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(RuidoPath);
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(RuidoPath);
        }

        static Material Mat(string name, string shader, params (string prop, object value)[] props)
        {
            string path = $"{Mats}/{name}.mat";
            Shader s = Shader.Find(shader);
            if (s == null)
                throw new System.InvalidOperationException("RESCOLDO no compila el sombreador " + shader);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = s;
            foreach ((string prop, object value) in props)
            {
                switch (value)
                {
                    case float f: m.SetFloat(prop, f); break;
                    case Color c: m.SetColor(prop, c); break;
                    case Texture t: m.SetTexture(prop, t); break;
                }
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static void Set(Object target, params (string name, object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach ((string name, object value) in fields)
            {
                SerializedProperty p = so.FindProperty(name);
                if (p == null)
                {
                    Debug.LogError($"RESCOLDO no existe el campo {name} en {target.GetType().Name}");
                    continue;
                }
                switch (value)
                {
                    case Object o: p.objectReferenceValue = o; break;
                    case float f: p.floatValue = f; break;
                    case Vector3 v: p.vector3Value = v; break;
                    case bool b: p.boolValue = b; break;
                    case int i: p.intValue = i; break;
                    case string s: p.stringValue = s; break;
                    default: Debug.LogError($"RESCOLDO tipo no admitido en {name}"); break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
