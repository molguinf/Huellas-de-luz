using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Prueba visual de la Orilla: escena aparte que no toca Mundo1_Faro.
    /// Menú: Huellas de Luz → Orilla → Construir prueba. Lote: BatchBuildAndCapture con -out carpeta.
    /// </summary>
    public static class OrillaBuilder
    {
        const string ScenePath = "Assets/00_Scenes/Mundo1_Orilla_Prueba.unity";
        internal const string Mats = "Assets/03_Materials/Orilla";
        internal const string Models = "Assets/04_Models/Orilla";
        const string ProfilePath = "Assets/Settings/Orilla_VolumeProfile.asset";
        const float MapX = -200f, MapY = -300f, MapW = 1200f, MapH = 1000f;

        static readonly (string name, Vector3 pos, Vector3 target, float fov)[] Shots =
        {
            ("Vista_Principal", new Vector3(-20f, 4.4f, -4f), new Vector3(330f, 44f, 100f), 42f),
            ("Vista_Faro", new Vector3(-8f, 4.2f, 10f), new Vector3(722f, 214f, -58f), 22f),
            ("Vista_Reloj", new Vector3(-6f, 4f, -6f), new Vector3(352f, 118f, 318f), 22f),
        };

        [MenuItem("Huellas de Luz/Orilla/Construir prueba")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Build();
        }

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 6000f;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            Aim(cam, Shots[0]);
            cameraGo.AddComponent<CamaraContemplar>();

            BuildBay(cameraGo.transform);
            PlaceFigure();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("ORILLA escena guardada");
        }

        /// <summary>La bahía aprobada, tal cual: la comparten la prueba visual y el mundo jugable.</summary>
        public static MareaDeNubes BuildBay(Transform cameraTransform)
        {
            ConfigureAssets();
            Material rock = Mat("M_Orilla_Paisaje", "Huellas/Paisaje");
            rock.SetTexture("_Noise", AssetDatabase.LoadAssetAtPath<Texture2D>(Mats + "/T_Orilla_Nube.png"));
            rock.SetColor("_TonoArena", C(0.50f, 0.60f, 0.86f));
            Material sea = Mat("M_Orilla_MarNubes", "Huellas/MarNubes");
            sea.SetTexture("_Nube", AssetDatabase.LoadAssetAtPath<Texture2D>(Mats + "/T_Orilla_Nube.png"));
            sea.SetTexture("_Altura", AssetDatabase.LoadAssetAtPath<Texture2D>(Mats + "/T_Orilla_Altura.png"));
            sea.SetVector("_Mapa", new Vector4(MapX, MapY, MapW, MapH));
            sea.SetColor("_Valle", C(0.090f, 0.125f, 0.280f));
            sea.SetColor("_Cresta", C(0.380f, 0.440f, 0.660f));
            sea.SetColor("_Sol", C(0.720f, 0.660f, 0.680f));
            sea.SetColor("_Fulgor", C(0.100f, 0.320f, 0.460f));
            Material sky = Mat("M_Orilla_Cielo", "Huellas/CieloPintado");
            sky.SetTexture("_Panorama", AssetDatabase.LoadAssetAtPath<Texture2D>(Mats + "/T_Orilla_Cielo.png"));
            sky.SetFloat("_Giro", -22f);
            sky.SetFloat("_LatMax", 46f);
            sky.SetFloat("_Exposicion", 0.8f);
            sky.SetFloat("_Curva", 1.2f);
            sky.SetColor("_Frio", C(0.74f, 0.84f, 1.22f));
            sky.SetFloat("_Enfriar", 0.4f);
            sky.SetColor("_Cenit", C(0.050f, 0.075f, 0.190f));
            AssetDatabase.SaveAssets();

            RenderSettings.skybox = sky;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.55f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.47f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.27f, 0.4f);

            Transform world = new GameObject("Bahia").transform;
            foreach (string model in new[] { "Bahia_Lejos", "Bahia_Cerca", "Bahia_Detalle", "Bahia_Hitos", "Bahia_Villa", "Orilla_Primer_Plano" })
                Place(model, world, rock);

            PlaceLighthouseGlow(world);

            var volume = new GameObject("Volumen").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Profile();

            var seaGo = new GameObject("Mar_de_Nubes");
            seaGo.AddComponent<MeshFilter>().sharedMesh = SeaMesh();
            var seaRenderer = seaGo.AddComponent<MeshRenderer>();
            seaRenderer.sharedMaterial = sea;
            seaRenderer.shadowCastingMode = ShadowCastingMode.Off;
            seaRenderer.receiveShadows = false;
            var tide = seaGo.AddComponent<MareaDeNubes>();
            var so = new SerializedObject(tide);
            so.FindProperty("seguir").objectReferenceValue = cameraTransform;
            FillHours(so.FindProperty("horas"));
            so.ApplyModifiedPropertiesWithoutUndo();

            Material cards = Mat("M_Orilla_Cartas", "Huellas/CartaNube");
            cards.SetTexture("_Lamina", AssetDatabase.LoadAssetAtPath<Texture2D>(Mats + "/T_Orilla_Cartas.png"));
            cards.SetColor("_Tono", C(0.550f, 0.600f, 0.800f));
            cards.SetColor("_Sombra", C(0.150f, 0.190f, 0.380f));
            var cardGo = new GameObject("Bancos_de_Nubes");
            cardGo.AddComponent<MeshFilter>().sharedMesh = CardMesh(Shots[0].pos);
            var cardRenderer = cardGo.AddComponent<MeshRenderer>();
            cardRenderer.sharedMaterial = cards;
            cardRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var lightsGo = new GameObject("Toques_de_Luz");
            lightsGo.AddComponent<MeshFilter>().sharedMesh = LightMesh();
            var lightsRenderer = lightsGo.AddComponent<MeshRenderer>();
            lightsRenderer.sharedMaterial = Mat("M_Orilla_Destello", "Huellas/Destello");
            lightsRenderer.shadowCastingMode = ShadowCastingMode.Off;
            lightsRenderer.receiveShadows = false;
            return tide;
        }

        /// <summary>
        /// El faro apagado no está muerto: guarda la memoria de Ilen. Hilo de oro en la rampa, vidrieras y corona armilar.
        /// </summary>
        public static void PlaceLighthouseGlow(Transform parent)
        {
            Material glow = Mat("M_Orilla_LuzViva", "Huellas/LuzViva");
            var thread = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/Faro_Luz.fbx");
            if (thread != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(thread, parent);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                Dress(go, glow);
            }
            var crown = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/Faro_Corona.fbx");
            if (crown == null)
                return;
            var ring = (GameObject)PrefabUtility.InstantiatePrefab(crown, parent);
            ring.name = "Corona_Armilar";
            ring.transform.SetPositionAndRotation(new Vector3(722f, 295f, -58f), Quaternion.identity);
            Dress(ring, glow);
            var tilts = new[] { new Vector3(62f, 0f, 18f), new Vector3(-48f, 30f, 0f), new Vector3(90f, 60f, 0f) };
            var speeds = new[] { 4.5f, -7f, 11f };
            int i = 0;
            foreach (Transform child in ring.transform)
            {
                child.localPosition = Vector3.zero;
                child.localRotation = Quaternion.Euler(tilts[i % 3]);
                var spin = child.gameObject.AddComponent<SlowSpin>();
                var so = new SerializedObject(spin);
                so.FindProperty("degreesPerSecond").floatValue = speeds[i % 3];
                so.ApplyModifiedPropertiesWithoutUndo();
                i++;
            }
        }

        static void Dress(GameObject go, Material material)
        {
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        /// <summary>Figura de escala, provisional: la protagonista todavía no está aprobada ni tiene sus materiales finales.</summary>
        static void PlaceFigure()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/04_Models/Characters/Protagonista/Models/Protagonista.fbx");
            GameObject ground = GameObject.Find("Bahia_Cerca");
            if (asset == null || ground == null)
                return;
            var collider = ground.AddComponent<MeshCollider>();
            collider.sharedMesh = ground.GetComponentInChildren<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();
            var spot = new Vector3(0f, 40f, 1f);
            if (Physics.Raycast(spot, Vector3.down, out RaycastHit hit, 80f))
                spot = hit.point;
            var figure = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            figure.name = "Figura_Escala_Provisional";
            figure.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, 96f, 0f));
            Material cloth = Unlit("M_Orilla_Figura_Tela", new Color(0.20f, 0.27f, 0.47f));
            Material pale = Unlit("M_Orilla_Figura_Perla", new Color(0.46f, 0.47f, 0.55f));
            Material dark = Unlit("M_Orilla_Figura_Rostro", new Color(0.1f, 0.1f, 0.14f));
            foreach (Renderer r in figure.GetComponentsInChildren<Renderer>())
            {
                Material m = r.name.Contains("Cuerpo") ? dark : r.name.Contains("Manto") || r.name.Contains("Falda") ? cloth : pale;
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = m;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (Transform t in figure.GetComponentsInChildren<Transform>())
                if (t.name == "LeftUpperArm" || t.name == "RightUpperArm")
                    t.Rotate(Vector3.forward, t.name[0] == 'L' ? -32f : 32f, Space.Self);
        }

        static Material Unlit(string name, Color color)
        {
            Material m = Mat(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", color);
            return m;
        }

        public static void BatchBuildAndCapture()
        {
            string output = "Docs/Revisiones/Orilla/Capturas";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-out")
                    output = args[i + 1];
            Build();
            Capture(output);
            EditorApplication.Exit(0);
        }

        static void Capture(string output)
        {
            Directory.CreateDirectory(output);
            var cam = Camera.main;
            var tide = Object.FindFirstObjectByType<MareaDeNubes>();
            tide.Fijar(1);
            tide.transform.position = new Vector3(cam.transform.position.x, 0f, cam.transform.position.z);
            foreach (var shot in Shots)
            {
                Aim(cam, shot);
                tide.transform.position = new Vector3(cam.transform.position.x, 0f, cam.transform.position.z);
                CaptureTools.Render(cam, Path.Combine(output, shot.name + ".png"), 1920, 1080);
            }
            Aim(cam, Shots[0]);
            for (int h = 0; h < 3; h++)
            {
                tide.Fijar(h);
                CaptureTools.Render(cam, Path.Combine(output, $"Marea_{h}.png"), 1920, 1080);
            }

            // Animación de la marea: de baja a alta y vuelta, con el mar en movimiento.
            string frames = Path.Combine(output, "marea");
            Directory.CreateDirectory(frames);
            const int total = 48;
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)(total - 1);
                bool up = t < 0.5f;
                tide.Interpolar(up ? 0 : 2, up ? 2 : 0, up ? t * 2f : t * 2f - 1f, 40f + t * 140f);
                CaptureTools.Render(cam, Path.Combine(frames, $"m{i:00}.png"), 800, 450);
            }
            tide.Fijar(1);
            Measure(cam, 1280, 720);
            Measure(cam, 1920, 1080);
        }

        /// <summary>Tiempo medio de dibujar la vista en esta máquina. Es orientativo: el modo batch no es una build.</summary>
        static void Measure(Camera cam, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1, 1, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            void Flush()
            {
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                RenderTexture.active = null;
            }
            cam.Render();
            Flush();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            const int n = 40;
            for (int i = 0; i < n; i++)
            {
                cam.Render();
                Flush();
            }
            clock.Stop();
            cam.targetTexture = null;
            float ms = clock.ElapsedMilliseconds / (float)n;
            Debug.Log($"ORILLA coste {width}x{height}: {ms:0.0} ms por imagen, {1000f / ms:0} imágenes por segundo");
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }

        static void Aim(Camera cam, (string name, Vector3 pos, Vector3 target, float fov) shot)
        {
            cam.transform.position = shot.pos;
            cam.transform.rotation = Quaternion.LookRotation(shot.target - shot.pos);
            cam.fieldOfView = shot.fov;
        }

        internal static void Place(string model, Transform parent, Material material)
        {
            string path = $"{Models}/{model}.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            // El FBX llega girado media vuelta respecto a Blender: +X este y +Z norte es la convención de la bahía.
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        static void ConfigureAssets()
        {
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Models }))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (importer.materialImportMode == ModelImporterMaterialImportMode.None && importer.importNormals == ModelImporterNormals.Import)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.useFileScale = true;
                importer.SaveAndReimport();
            }
            Texture(Mats + "/T_Orilla_Cielo.png", true, TextureWrapMode.Repeat, 4096, false);
            Texture(Mats + "/T_Orilla_Nube.png", false, TextureWrapMode.Repeat, 1024, true);
            Texture(Mats + "/T_Orilla_Altura.png", false, TextureWrapMode.Clamp, 1024, false);
            Texture(Mats + "/T_Orilla_Cartas.png", true, TextureWrapMode.Clamp, 1024, true);
        }

        static void Texture(string path, bool sRGB, TextureWrapMode wrap, int size, bool mips)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return;
            importer.sRGBTexture = sRGB;
            importer.wrapMode = wrap;
            importer.maxTextureSize = size;
            importer.mipmapEnabled = mips;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        internal static Material Mat(string name, string shader)
        {
            string path = $"{Mats}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader s = Shader.Find(shader);
            if (s == null)
                throw new InvalidOperationException("No compila el shader " + shader);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = s;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Malla polar densa cerca de la cámara y cada vez más gruesa hacia el horizonte.</summary>
        static Mesh SeaMesh()
        {
            const int rings = 110, segments = 220;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            verts.Add(Vector3.zero);
            for (int r = 1; r <= rings; r++)
            {
                float radius = 3f * Mathf.Pow(1.0655f, r);
                for (int s = 0; s < segments; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                }
            }
            for (int s = 0; s < segments; s++)
                tris.AddRange(new[] { 0, 1 + (s + 1) % segments, 1 + s });
            for (int r = 0; r < rings - 1; r++)
                for (int s = 0; s < segments; s++)
                {
                    int a = 1 + r * segments + s, b = 1 + r * segments + (s + 1) % segments;
                    int c = a + segments, d = b + segments;
                    tris.AddRange(new[] { a, b, c, b, d, c });
                }
            var mesh = new Mesh { name = "Mar_Polar", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(12000f, 600f, 12000f));
            string path = $"{Mats}/Mar_Polar.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>
        /// Bancos de nubes: a lo largo de la costa, frente al pie del cabo y grandes masas en el horizonte.
        /// El centro de la bahía queda libre para que se lea la distancia. Se ordenan de lejos a cerca desde la vista principal.
        /// </summary>
        static Mesh CardMesh(Vector3 view)
        {
            var random = new System.Random(11);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var cards = new List<(Vector3 pos, float size)>();
            // Pie de los acantilados de la bahía.
            for (int i = 0; i < 26; i++)
            {
                float a = R(0.15f, 2.6f);
                cards.Add((new Vector3(380f + Mathf.Cos(a) * 345f * R(0.86f, 1.0f), R(-6f, 0f), 70f + Mathf.Sin(a) * 235f * R(0.86f, 1.0f)), R(70f, 150f)));
            }
            // Pie del cabo del faro: un banco que tapa la base y deja el cabo emergiendo de las nubes.
            for (int i = 0; i < 9; i++)
                cards.Add((new Vector3(R(560f, 700f), R(-8f, 0f), R(-190f, -40f)), R(110f, 190f)));
            // Mar abierto y horizonte.
            for (int i = 0; i < 44; i++)
            {
                float a = R(0.25f, 3.3f) + Mathf.PI * 0.5f + 0.6f;
                float d = R(1100f, 3600f);
                cards.Add((new Vector3(380f + Mathf.Sin(a) * d, R(-30f, 0f), 70f + Mathf.Cos(a) * d * 1f), d * R(0.16f, 0.3f)));
            }
            // Nubes bajas dispersas: rompen el plano del mar sin tapar el centro de la vista.
            for (int i = 0; i < 40; i++)
            {
                float a = R(0f, 6.28f), d = R(0.25f, 0.92f);
                var p = new Vector3(380f + Mathf.Cos(a) * 345f * d, R(-9f, -3f), 70f + Mathf.Sin(a) * 235f * d);
                cards.Add((p, R(26f, 62f)));
            }
            // Lejanía tras la boca de la bahía.
            for (int i = 0; i < 14; i++)
                cards.Add((new Vector3(R(180f, 620f), R(-10f, 0f), R(-560f, -240f)), R(120f, 240f)));

            cards.Sort((p, q) => Vector3.Distance(q.pos, view).CompareTo(Vector3.Distance(p.pos, view)));
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var corner = new List<Vector2>();
            var extra = new List<Vector2>();
            var tris = new List<int>();
            const float bottom = 0.30f, top = 0.86f;
            foreach ((Vector3 pos, float size) in cards)
            {
                int cell = random.Next(4);
                float u0 = (cell % 2) * 0.5f, v0 = (cell / 2) * 0.5f;
                bool flip = random.Next(2) == 0;
                float phase = R(0f, 6.28f), height = size * (top - bottom);
                int b = verts.Count;
                for (int k = 0; k < 4; k++)
                {
                    float x = k == 1 || k == 2 ? 1f : 0f, y = k >= 2 ? 1f : 0f;
                    verts.Add(pos);
                    uv.Add(new Vector2(u0 + (flip ? 1f - x : x) * 0.5f, v0 + Mathf.Lerp(bottom, top, y) * 0.5f));
                    corner.Add(new Vector2((x - 0.5f) * size, y * height));
                    extra.Add(new Vector2(phase, y));
                }
                tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            var mesh = new Mesh { name = "Bancos_Nubes" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, corner);
            mesh.SetUVs(2, extra);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(12000f, 1500f, 12000f));
            string path = $"{Mats}/Bancos_Nubes.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Cartas de luz en una sola malla y una sola llamada de dibujo.</summary>
        internal sealed class LightCards
        {
            readonly System.Random random = new System.Random(23);
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<Vector2> corners = new List<Vector2>();
            readonly List<Vector4> data = new List<Vector4>();
            readonly List<Vector4> tints = new List<Vector4>();
            readonly List<int> tris = new List<int>();

            public void Add(Vector3 pos, float radius, float forward, Color color, float hour = -1f, float alive = 0f)
            {
                int b = verts.Count;
                float phase = (float)random.NextDouble() * 6.28f;
                for (int k = 0; k < 4; k++)
                {
                    verts.Add(pos);
                    corners.Add(new Vector2(k == 1 || k == 2 ? 1f : -1f, k >= 2 ? 1f : -1f));
                    data.Add(new Vector4(radius, forward, phase, hour));
                    tints.Add(new Vector4(color.r, color.g, color.b, alive));
                }
                tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(verts);
                mesh.SetUVs(0, corners);
                mesh.SetUVs(1, data);
                mesh.SetUVs(2, tints);
                mesh.SetTriangles(tris, 0);
                mesh.bounds = new Bounds(new Vector3(350f, 300f, 150f), new Vector3(9000f, 6000f, 9000f));
                string path = $"{Mats}/{name}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
        }

        /// <summary>
        /// Los toques de luz de la Orilla. La historia manda: el faro está apagado, así que en su linterna solo hay un reflejo
        /// frío de la luna, y la Villa sigue a oscuras salvo tres velas. Lo único cálido es el reloj, que marca la hora de la marea.
        /// </summary>
        static Mesh LightMesh()
        {
            var random = new System.Random(23);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var verts = new List<Vector3>();
            var corners = new List<Vector2>();
            var data = new List<Vector4>();
            var tints = new List<Vector4>();
            var tris = new List<int>();
            void Add(Vector3 pos, float radius, float forward, Color color, float hour = -1f, float alive = 0f)
            {
                int b = verts.Count;
                float phase = R(0f, 6.28f);
                for (int k = 0; k < 4; k++)
                {
                    verts.Add(pos);
                    corners.Add(new Vector2(k == 1 || k == 2 ? 1f : -1f, k >= 2 ? 1f : -1f));
                    data.Add(new Vector4(radius, forward, phase, hour));
                    tints.Add(new Vector4(color.r, color.g, color.b, alive));
                }
                tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }

            // Faro apagado: la luna en el cristal de la linterna y un velo apenas visible en la bruma.
            var lantern = new Vector3(722f, 295f, -58f);
            Color moon = C(0.62f, 0.72f, 1.0f);
            Add(lantern, 15f, 13f, moon * 1.1f);
            // Lo que el faro guarda: una calidez que no pertenece al resto de la bahía, y su estrella.
            Color ember = C(1.0f, 0.66f, 0.34f);
            Add(new Vector3(722f, 343f, -58f), 15f, 12f, ember * 2.4f, -1f, 0.18f);
            Add(new Vector3(722f, 343f, -58f), 58f, 12f, ember * 0.22f);
            Add(new Vector3(722f, 240f, -58f), 150f, 45f, ember * 0.05f);

            // Reloj: mismos ejes que bahia_hitos.py, con la cara mirando a la Orilla.
            var center = new Vector3(352f, 154f, 318f);
            Vector3 face = new Vector3(-352f, 0f, -318f).normalized;
            Vector3 side = new Vector3(-face.z, 0f, face.x);
            Vector3 Dial(float angle) => side * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
            const float ring = 34f;
            Color gold = C(1.0f, 0.70f, 0.36f);
            float[] marks = { 2.09f, Mathf.PI / 2f, 1.05f };
            for (int i = 0; i < marks.Length; i++)
            {
                Vector3 p = center + Dial(marks[i]) * (ring + 5.5f);
                Add(p, 8f, 3f, gold * 2.2f, i);
                Add(p, 30f, 18f, gold * 0.3f, i);
            }
            foreach (float t in new[] { 0.3f, 0.6f, 0.92f })
                Add(center + face * 2.2f + Dial(2.2f) * (ring - 8f) * t, 3.4f, 1f, gold * 0.8f);
            Add(center + face * 0.5f, 42f, 22f, moon * 0.09f);
            foreach ((float s, float u, float floor) in new[] { (-1f, 1f, 58f), (1f, -1f, 34f) })
                for (int k = -1; k <= 1; k++)
                    Add(new Vector3(center.x, 88f + floor + 4.5f + k * 2.6f, center.z) + side * (s * (ring + 12f) + u * 4f) + face * 11.2f, 8f, 1f, gold * 0.42f, -1f, 0.2f);

            // Tres velas en la Villa, en ventanas reales: la promesa de lo que se encenderá al avanzar.
            Color candle = C(1.0f, 0.62f, 0.30f);
            foreach (Vector3 p in new[] { new Vector3(240.2f, 56.6f, 294.5f), new Vector3(262.4f, 77.6f, 350.4f), new Vector3(209.7f, 43.4f, 315.6f) })
                Add(p, 3.6f, 1.5f, candle * 1.1f, -1f, 0.35f);

            // La constelación de la huella, sobre el faro: lo primero que se ve y lo último que se alcanza.
            Color star = C(0.86f, 0.9f, 1f);
            Vector3 sky = new Vector3(3000f, 2023f, 0f);
            foreach ((float u, float v, float s) in new[] { (0f, 0f, 2.6f), (-3.6f, 3.2f, 1.7f), (-1.3f, 5f, 1.9f), (1.4f, 5f, 1.9f), (3.7f, 3.2f, 1.7f) })
                Add(sky + new Vector3(0f, v * 60f, u * 60f), 72f * s, 0f, star * 1.3f, -1f, 0.2f);

            // Chispas frías que deriva la marea sobre la bahía: la magia que queda en este mundo.
            Color spark = C(0.46f, 0.74f, 1.0f);
            for (int i = 0; i < 20; i++)
            {
                float d = R(26f, 120f), a = R(-0.6f, 0.75f);
                Add(new Vector3(-20f + Mathf.Cos(a) * d, R(-1f, 3f), -4f + Mathf.Sin(a) * d), R(0.16f, 0.34f) * (1f + d * 0.012f), 0f, spark * R(0.5f, 1.1f), -1f, 1f);
            }

            var mesh = new Mesh { name = "Toques_de_Luz" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, data);
            mesh.SetUVs(2, tints);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(new Vector3(350f, 150f, 150f), new Vector3(1400f, 500f, 1000f));
            string path = $"{Mats}/Toques_de_Luz.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void FillHours(SerializedProperty horas)
        {
            // Marea baja, media y alta. Color en espacio lineal.
            var data = new (string n, float level, Color air, Color glow, Color sun, Color top, Color low, float dens)[]
            {
                ("Primera estrella", -20f, C(0.210f, 0.260f, 0.450f), C(0.320f, 0.345f, 0.510f), C(0.720f, 0.560f, 0.480f), C(0.170f, 0.220f, 0.380f), C(0.060f, 0.080f, 0.160f), 0.0009f),
                ("Luna alta", -9f, C(0.260f, 0.310f, 0.520f), C(0.385f, 0.415f, 0.590f), C(0.820f, 0.660f, 0.540f), C(0.210f, 0.260f, 0.440f), C(0.080f, 0.100f, 0.200f), 0.00105f),
                ("Lucero", 0.8f, C(0.310f, 0.360f, 0.580f), C(0.470f, 0.490f, 0.650f), C(0.880f, 0.740f, 0.600f), C(0.250f, 0.300f, 0.480f), C(0.100f, 0.120f, 0.230f), 0.0015f),
            };
            horas.arraySize = data.Length;
            for (int i = 0; i < data.Length; i++)
            {
                SerializedProperty h = horas.GetArrayElementAtIndex(i);
                h.FindPropertyRelative("nombre").stringValue = data[i].n;
                h.FindPropertyRelative("nivel").floatValue = data[i].level;
                h.FindPropertyRelative("aire").colorValue = data[i].air;
                h.FindPropertyRelative("brillo").colorValue = data[i].glow;
                h.FindPropertyRelative("luz").colorValue = data[i].sun;
                h.FindPropertyRelative("cenit").colorValue = data[i].top;
                h.FindPropertyRelative("suelo").colorValue = data[i].low;
                h.FindPropertyRelative("densidad").floatValue = data[i].dens;
            }
        }

        internal static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        static VolumeProfile Profile()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.75f);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(-0.42f);
            color.contrast.Override(20f);
            color.saturation.Override(4f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.02f, 0.03f, 0.12f));
            vignette.intensity.Override(0.36f);
            vignette.smoothness.Override(0.6f);
            foreach (VolumeComponent c in profile.components)
                AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
