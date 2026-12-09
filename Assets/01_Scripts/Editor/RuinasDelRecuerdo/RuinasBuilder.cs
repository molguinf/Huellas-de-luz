using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Player;
using HuellasDeLuz.Ruinas;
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

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>
    /// Construye la escena del Mundo 3, Las Ruinas del Recuerdo: las nueve zonas, sus variantes de eco, los objetos de
    /// los acertijos A0–A5 (sin lógica), los personajes, el entorno, la luz y la atmósfera.
    /// Menú: Huellas de Luz → Mundo 3 → Construir Las Ruinas del Recuerdo. No toca Bahía, El Rescoldo ni los sistemas globales;
    /// la escena no se añade a la lista de compilación (eso lo decide quien integre la progresión).
    /// Diseño: Ruinas_del_Recuerdo_Diseno_Claude.docx. Inventario: Docs/Mundo3/INVENTARIO_TECNICO.md (se genera aquí).
    /// </summary>
    public static class RuinasBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/Mundo3_RuinasDelRecuerdo.unity";
        const string Mats = "Assets/03_Materials/RuinasDelRecuerdo";
        const string Mallas = "Assets/04_Models/RuinasDelRecuerdo";
        const string UI = "Assets/06_UI/RuinasDelRecuerdo";
        const string ProfilePath = "Assets/Settings/Ruinas_VolumeProfile.asset";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        const string Inventario = "Docs/Mundo3/INVENTARIO_TECNICO.md";

        [MenuItem("Huellas de Luz/Mundo 3/Construir Las Ruinas del Recuerdo")]
        static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Build();
        }

        public static void BatchBuild()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("RUINAS fallo de construcción: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            AssetDatabase.Refresh();
            foreach (string d in new[] { Mats, Mallas, UI, Mundo3.CarpetaPrefabs, "Docs/Mundo3" })
                Directory.CreateDirectory(d);
            // Los prefabs del mundo 3 se regeneran: se borra solo su carpeta propia.
            AssetDatabase.DeleteAsset(Mundo3.CarpetaPrefabs);
            Directory.CreateDirectory(Mundo3.CarpetaPrefabs);

            Materiales();
            Iconos();
            Mundo3.Inventario.Clear();
            Mundo3.Conexiones.Clear();
            Mundo3.Recorridos.Clear();
            Obra.Registro.Clear();
            Obra.ReiniciarHalos();
            Kit.Faroles.Clear();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var raiz = new GameObject("Ruinas_del_Recuerdo").transform;

            var zonas = new (string id, Action<Obra> construir)[]
            {
                ("Z01_Atrio", Mundo3.Z01_Atrio),
                ("Z02_Puente", Mundo3.Z02_Puente),
                ("Z03_Barrio", Mundo3.Z03_Barrio),
                ("Z04_Acueducto", Mundo3.Z04_Acueducto),
                ("Z05_Plaza", Mundo3.Z05_Plaza),
                ("Z06_Archivo", Mundo3.Z06_Archivo),
                ("Z07_Jardines", Mundo3.Z07_Jardines),
                ("Z08_Palacio", Mundo3.Z08_Palacio),
                ("Z09_Puerta", Mundo3.Z09_Puerta),
                ("Z00_Entorno", Mundo3.Z00_Entorno),
            };
            foreach (var z in zonas)
            {
                var t0 = reloj.Elapsed.TotalSeconds;
                var o = new Obra(z.id, raiz, Mallas);
                z.construir(o);
                Kit.Faroles.Clear();
                o.GuardarMallas();
                Limpiar(o.Raiz);
                Debug.Log($"RUINAS {z.id} construida en {reloj.Elapsed.TotalSeconds - t0:0.0} s");
            }

            // Protagonista, cámara y sistemas visuales.
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Vector3 llegada = Mapa.Llegada + Vector3.up * 0.1f;
            PlayerController player = BuildPlayer(actions, llegada, Quaternion.identity);
            BuildCamera(actions, player.transform.Find("CameraTarget"));

            var sistemas = new GameObject("Sistemas").transform;
            var atmo = new GameObject("Atmosfera").AddComponent<AtmosferaRuinas>();
            atmo.transform.SetParent(sistemas, false);
            Luces(sistemas);
            new GameObject("Cursor").AddComponent<CursorLock>().transform.SetParent(sistemas, false);

            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/M_Ruinas_Cielo.mat");
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.58f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.34f, 0.40f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.22f, 0.31f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            var volumen = new GameObject("Volumen").AddComponent<Volume>();
            volumen.transform.SetParent(sistemas, false);
            volumen.isGlobal = true;
            volumen.sharedProfile = Perfil();
            atmo.Publicar();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            EscribirInventario();
            RuinasVerificacion.GuardarRecorridos();
            Debug.Log($"RUINAS escena guardada: {ScenePath} ({reloj.Elapsed.TotalSeconds:0} s). " + string.Join(" | ", Obra.Registro));
        }

        /// <summary>Quita los grupos vacíos de una zona para que la jerarquía sea legible.</summary>
        static void Limpiar(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform c = t.GetChild(i);
                if (c.GetComponents<Component>().Length == 1 && c.childCount == 0)
                    Object.DestroyImmediate(c.gameObject);
            }
        }

        // ---------------------------------------------------------------- materiales

        static void Materiales()
        {
            var m = Obra.Materiales;
            m.Clear();
            m[Mat.Piedra] = Material("M_Ruinas_Piedra", "Huellas/Ruinas/Piedra", ("_Juntas", 0.55f), ("_Nacar", 0.2f), ("_Musgo", 0.35f), ("_Vetas", 0f));
            m[Mat.Roca] = Material("M_Ruinas_Roca", "Huellas/Ruinas/Piedra", ("_Juntas", 0f), ("_Variacion", 0.2f), ("_Detalle", 0.8f), ("_Nacar", 0.1f), ("_Musgo", 0.45f), ("_Vetas", 0f));
            m[Mat.Liso] = Material("M_Ruinas_Liso", "Huellas/Ruinas/Piedra", ("_Juntas", 0f), ("_Variacion", 0f), ("_Detalle", 0.25f), ("_Nacar", 0.25f), ("_Musgo", 0f), ("_Vetas", 0f));
            m[Mat.Restaurado] = Material("M_Ruinas_Restaurado", "Huellas/Ruinas/Piedra", ("_Juntas", 0.4f), ("_Nacar", 0.3f), ("_Musgo", 0.1f), ("_Vetas", 1f));
            m[Mat.Follaje] = Material("M_Ruinas_Follaje", "Huellas/Ruinas/Follaje");
            m[Mat.Luz] = Material("M_Ruinas_Luz", "Huellas/Ruinas/Luz", ("_Intensidad", 3f), ("_Encendido", 1f));
            // En un mundo claro el eco aditivo se quemaba a blanco con el bloom: menos intensidad y un cian más saturado.
            m[Mat.Eco] = Material("M_Ruinas_Eco", "Huellas/Ruinas/Eco", ("_Cull", 2f), ("_Intensidad", 0.72f), ("_Relleno", 0.16f), ("_Contorno", 1.05f),
                ("_Juntas", 0.8f), ("_ColorA", new Color(0.42f, 0.80f, 0.92f, 1f)));
            m[Mat.EcoFigura] = Material("M_Ruinas_EcoFigura", "Huellas/Ruinas/Eco", ("_Juntas", 0f), ("_Relleno", 0.26f), ("_Cull", 0f), ("_Intensidad", 0.85f),
                ("_Contorno", 1.2f), ("_ColorA", new Color(0.48f, 0.84f, 0.94f, 1f)));
            m[Mat.Alma] = Material("M_Ruinas_Alma", "Huellas/Ruinas/Alma");
            m[Mat.Agua] = Material("M_Ruinas_Agua", "Huellas/Ruinas/Agua", ("_Cascada", 0f));
            m[Mat.Cascada] = Material("M_Ruinas_Cascada", "Huellas/Ruinas/Agua", ("_Cascada", 1f), ("_Repeticion", 6f), ("_Velocidad", 1.4f));
            m[Mat.Velo] = Material("M_Ruinas_Niebla", "Huellas/Ruinas/Velo", ("_Modo", 0f), ("_Color", new Color(0.40f, 0.52f, 0.66f)), ("_Fuerza", 0.75f), ("_Escala", 0.012f), ("_Cerca", 30f), ("_Suave", 14f));
            m[Mat.Rayo] = Material("M_Ruinas_Rayo", "Huellas/Ruinas/Velo", ("_Modo", 1f), ("_Color", new Color(0.90f, 0.90f, 0.85f)), ("_Fuerza", 0.9f), ("_Cerca", 14f), ("_Suave", 4f));
            m[Mat.Montana] = Material("M_Ruinas_Montana", "Huellas/Ruinas/Piedra", ("_Juntas", 0f), ("_Variacion", 0f), ("_Detalle", 0.4f), ("_Nacar", 0f), ("_Musgo", 0f), ("_Contorno", 0.5f), ("_Vetas", 0f));
            Obra.MatHalo = Material("M_Ruinas_Halo", "Huellas/Ruinas/Halo", ("_Color", Color.white), ("_Fuerza", 0.8f), ("_Billboard", 1f));
            Mundo3.MatParticula = Material("M_Ruinas_Particula", "Huellas/Ruinas/Halo", ("_Color", Color.white), ("_Fuerza", 1.6f), ("_Billboard", 0f));
            Obra.CarpetaMateriales = Mats;
            Obra.QuadHalo = QuadHalo();
            Material("M_Ruinas_Cielo", "Huellas/Ruinas/Cielo",
                ("_Cenit", new Color(0.10f, 0.17f, 0.29f)), ("_Medio", new Color(0.24f, 0.35f, 0.50f)),
                ("_Horizonte", new Color(0.55f, 0.64f, 0.78f)), ("_Violeta", new Color(0.53f, 0.43f, 0.58f)),
                ("_Halo", new Color(0.93f, 0.93f, 0.88f)), ("_FuerzaHalo", 1.3f), ("_Nubes", 0.55f));
            AssetDatabase.SaveAssets();
        }

        static Mesh QuadHalo()
        {
            string ruta = $"{Mallas}/Ruinas_QuadHalo.asset";
            var q = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (q != null)
                return q;
            q = new Mesh { name = "Ruinas_QuadHalo" };
            q.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            q.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            q.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            q.RecalculateNormals();
            // Límites holgados: el sombreador lo orienta a la cámara.
            q.bounds = new Bounds(Vector3.zero, Vector3.one * 1.5f);
            AssetDatabase.CreateAsset(q, ruta);
            return q;
        }

        static Material Material(string name, string shader, params (string prop, object value)[] props)
        {
            string path = $"{Mats}/{name}.mat";
            Shader s = Shader.Find(shader);
            if (s == null)
                throw new InvalidOperationException("RUINAS no compila el sombreador " + shader);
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
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- luz y posproceso

        static void Luces(Transform sistemas)
        {
            // Luz blanca alta del noroeste (detrás del Palacio): el mundo más luminoso hasta ahora.
            var sol = new GameObject("Luz_Blanca").AddComponent<Light>();
            sol.transform.SetParent(sistemas, false);
            sol.type = LightType.Directional;
            sol.transform.rotation = Quaternion.LookRotation(-Mapa.HaciaLaLuz);
            sol.color = new Color(0.93f, 0.92f, 0.86f);
            sol.intensity = 1.55f;
            sol.shadows = LightShadows.Soft;
            sol.shadowStrength = 0.72f;
            sol.shadowBias = 0.08f;
            sol.shadowNormalBias = 0.5f;
            // Relleno frío sin sombras desde el lado opuesto, para que las caras en sombra no se hundan en negro.
            var relleno = new GameObject("Luz_Relleno").AddComponent<Light>();
            relleno.transform.SetParent(sistemas, false);
            relleno.type = LightType.Directional;
            Vector3 d = new Vector3(Mapa.HaciaLaLuz.x, -0.35f, Mapa.HaciaLaLuz.z);
            relleno.transform.rotation = Quaternion.LookRotation(d.normalized);
            relleno.color = new Color(0.55f, 0.66f, 0.85f);
            relleno.intensity = 0.32f;
            relleno.shadows = LightShadows.None;
        }

        static VolumeProfile Perfil()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.65f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(0.86f, 0.95f, 1f));
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.25f);
            color.contrast.Override(10f);
            color.saturation.Override(4f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.06f, 0.08f, 0.16f));
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.6f);
            foreach (VolumeComponent c in profile.components)
                AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---------------------------------------------------------------- protagonista y cámara (copia del patrón de El Rescoldo)

        static PlayerController BuildPlayer(InputActionAsset actions, Vector3 spawn, Quaternion giro)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("RUINAS falta el prefab de la protagonista: " + PersonajeSetup.PrefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Protagonista";
            go.transform.SetPositionAndRotation(spawn, giro);
            var player = go.GetComponent<PlayerController>();
            Set(player, ("actions", actions));
            return player;
        }

        static Camera BuildCamera(InputActionAsset actions, Transform cameraTarget)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.15f;
            camera.farClipPlane = 4000f;
            cameraObject.AddComponent<AudioListener>();
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.requiresDepthTexture = true;
            var brain = cameraObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend.Time = 2.4f;

            var rig = new GameObject("CM Tercera Persona");
            var cm = rig.AddComponent<CinemachineCamera>();
            cm.Target = new CameraTarget { TrackingTarget = cameraTarget };
            LensSettings lens = cm.Lens;
            lens.FieldOfView = 52f;
            lens.NearClipPlane = 0.15f;
            lens.FarClipPlane = 4000f;
            cm.Lens = lens;
            var orbital = rig.AddComponent<CinemachineOrbitalFollow>();
            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.Radius = 6f;
            TrackerSettings tracker = orbital.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.25f, 0.35f, 0.25f);
            orbital.TrackerSettings = tracker;
            orbital.HorizontalAxis.Value = 0f;
            orbital.VerticalAxis.Range = new Vector2(-12f, 60f);
            orbital.VerticalAxis.Value = 8f;
            orbital.VerticalAxis.Center = 8f;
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

        static void Set(Object target, params (string name, object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach ((string name, object value) in fields)
            {
                SerializedProperty p = so.FindProperty(name);
                if (p == null)
                {
                    Debug.LogError($"RUINAS no existe el campo {name} en {target.GetType().Name}");
                    continue;
                }
                if (value is Object o)
                    p.objectReferenceValue = o;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- iconos de interfaz (recursos locales)

        /// <summary>
        /// Iconos de los símbolos del mundo 3 dibujados desde los mismos trazos que se tallan en la piedra: versión
        /// encendida (cian con halo) y apagada (lavanda), más un aro de interacción y un marco de página del Cuaderno.
        /// </summary>
        static void Iconos()
        {
            const int n = 256;
            foreach (string id in RuinasSimbolos.Todos)
            {
                List<List<Vector2>> trazos = RuinasSimbolos.Trazos(id);
                Png($"{UI}/Icono_{id}.png", n, (u, v) => Trazo(trazos, u, v, new Color(0.643f, 0.878f, 0.929f), true));
                Png($"{UI}/Icono_{id}_Apagado.png", n, (u, v) => Trazo(trazos, u, v, new Color(0.57f, 0.65f, 0.79f), false));
            }
            Png($"{UI}/Aro_Interaccion.png", n, (u, v) =>
            {
                float r = new Vector2(u, v).magnitude;
                float aro = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.035f, 2f));
                float halo = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.14f, 2f)) * 0.35f;
                float a = Mathf.Clamp01(aro + halo);
                return new Color(0.80f, 0.95f, 0.98f, a);
            });
            Png($"{UI}/Pagina_Cuaderno.png", 512, (u, v) =>
            {
                // Papel claro con borde lobulado y una franja de luz en el margen.
                float borde = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                float lobulo = 0.9f + 0.025f * Mathf.Cos(Mathf.Atan2(v, u) * 16f);
                if (borde > lobulo)
                    return new Color(0, 0, 0, 0);
                float filo = Mathf.Clamp01((lobulo - borde) / 0.03f);
                Color papel = Color.Lerp(new Color(0.86f, 0.86f, 0.82f), new Color(0.78f, 0.80f, 0.84f), (v + 1f) * 0.5f);
                float linea = Mathf.Exp(-Mathf.Pow((borde - (lobulo - 0.06f)) / 0.006f, 2f));
                papel = Color.Lerp(papel, new Color(0.55f, 0.80f, 0.88f), linea * 0.7f);
                papel.a = filo;
                return papel;
            });
            AssetDatabase.Refresh();
            foreach (string f in Directory.GetFiles(UI, "*.png"))
            {
                string ruta = f.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
                if (imp == null || imp.textureType == TextureImporterType.Sprite)
                    continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
        }

        static Color Trazo(List<List<Vector2>> trazos, float u, float v, Color color, bool halo)
        {
            // El símbolo ocupa el 78 % del icono.
            Vector2 p = new Vector2(u, v) / 0.78f;
            float d = float.MaxValue;
            foreach (List<Vector2> t in trazos)
                for (int i = 0; i + 1 < t.Count; i++)
                    d = Mathf.Min(d, DistSegmento(p, t[i], t[i + 1]));
            const float grosor = 0.07f;
            float linea = Mathf.Clamp01((grosor - d) / 0.025f + 0.5f);
            float brillo = halo ? Mathf.Exp(-Mathf.Pow(Mathf.Max(d - grosor, 0f) / 0.16f, 2f)) * 0.45f : 0f;
            Color c = Color.Lerp(color, Color.white, linea * (halo ? 0.35f : 0f));
            c.a = Mathf.Clamp01(linea + brillo);
            return c;
        }

        static float DistSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        static void Png(string ruta, int n, Func<float, float, Color> pixel)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // 2×2 muestras por píxel para bordes suaves.
                    Color acc = Color.clear;
                    for (int s = 0; s < 4; s++)
                    {
                        float u = ((x + 0.25f + 0.5f * (s & 1)) / n) * 2f - 1f;
                        float v = ((y + 0.25f + 0.5f * (s >> 1)) / n) * 2f - 1f;
                        acc += pixel(u, v);
                    }
                    px[y * n + x] = acc * 0.25f;
                }
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        // ---------------------------------------------------------------- inventario técnico para Codex

        static string Ruta(Transform t)
        {
            var partes = new List<string>();
            for (Transform c = t; c != null; c = c.parent)
                partes.Add(c.name);
            partes.Reverse();
            return string.Join("/", partes);
        }

        static string F(Vector3 v) => $"({v.x:0.##}, {v.y:0.##}, {v.z:0.##})";

        public static void EscribirInventario()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Mundo 3 — Las Ruinas del Recuerdo: inventario técnico");
            sb.AppendLine();
            sb.AppendLine("> Generado por `RuinasBuilder` (Huellas de Luz → Mundo 3 → Construir) a partir de la escena real.");
            sb.AppendLine("> No editar a mano: se reescribe en cada construcción. Las decisiones y desvíos están en `CONTINUIDAD_VISUAL.md`.");
            sb.AppendLine();
            sb.AppendLine($"Escena: `{ScenePath}` (no añadida a Build Settings). Mallas: `{Mallas}/<Zona>_Mallas.asset`. Prefabs: `{Mundo3.CarpetaPrefabs}`.");
            sb.AppendLine();
            sb.AppendLine("Convenciones de cada zona (`Ruinas_del_Recuerdo/<Zona>/...`): `Escenario` (estático), `Presente` / `EcoTemporal` / `Restaurado` (variantes con el mismo pivote; ");
            sb.AppendLine("EcoTemporal y Restaurado empiezan inactivas), `Interactivos` (objetos móviles o que aparecen, con su colisión de hijo), `Anclas`, `Personajes`, ");
            sb.AppendLine("`Recuerdos` (escenas inactivas), `Vegetacion`, `Luces`, `Atmosfera`, `Colisiones` (colisión simplificada de lo estático), `Camaras`, `Checkpoints`, `Puntos`.");
            sb.AppendLine();
            foreach (var grupo in Mundo3.Inventario.GroupBy(e => e.Zona))
            {
                sb.AppendLine($"## {grupo.Key}");
                sb.AppendLine();
                sb.AppendLine("| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |");
                sb.AppendLine("|---|---|---|---|---|---|---|");
                foreach (Entrada e in grupo.OrderBy(e => e.Categoria).ThenBy(e => e.Id))
                {
                    if (e.T == null)
                        continue;
                    string nota = (e.Nota ?? "").Replace("|", "/").Replace("\n", " ");
                    sb.AppendLine($"| {e.Categoria} | `{e.Id}` | `{Ruta(e.T)}` | {F(e.T.position)} | {e.T.eulerAngles.y:0} | {(e.T.gameObject.activeInHierarchy ? "sí" : "no")} | {nota} |");
                }
                sb.AppendLine();
            }
            if (Mundo3.Conexiones.Count > 0)
            {
                sb.AppendLine("## Conexiones entre zonas");
                sb.AppendLine();
                sb.AppendLine("| Zona | Desde | Hacia | Requisito | Nota |");
                sb.AppendLine("|---|---|---|---|---|");
                foreach (var c in Mundo3.Conexiones)
                    sb.AppendLine($"| {c.zona} | {c.desde} | {c.hacia} | {c.requisito} | {c.nota} |");
                sb.AppendLine();
            }
            sb.AppendLine("## Archivos de mallas");
            sb.AppendLine();
            foreach (string r in Obra.Registro)
                sb.AppendLine("- " + r);
            Directory.CreateDirectory(Path.GetDirectoryName(Inventario));
            File.WriteAllText(Inventario, sb.ToString(), new UTF8Encoding(false));
        }
    }
}
