using System.Collections.Generic;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Player;
using HuellasDeLuz.World;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Construye la escena del primer prototipo jugable (islas flotantes, protagonista provisional,
    /// cámara Cinemachine y atmósfera). Se puede ejecutar varias veces: regenera la escena y actualiza
    /// los materiales, mallas y perfil de post-procesado que crea.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const string ScenePath = "Assets/00_Scenes/Prototipo_Islas.unity";
        const string MaterialFolder = "Assets/03_Materials/Prototipo";
        const string MeshFolder = "Assets/04_Models/Prototipo";
        const string VolumeProfilePath = "Assets/Settings/Prototipo_VolumeProfile.asset";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        static readonly Color FogColor = new Color(0.055f, 0.08f, 0.13f);
        static readonly Color WarmLight = new Color(1f, 0.74f, 0.42f);
        static readonly Color ColdLight = new Color(0.45f, 0.78f, 1f);

        static Material matTop, matRim, matSide, matRuin, matCrystal, matGuide, matDestination, matPlayer, matVisor;
        static Mesh[] rockMeshes;
        static Mesh crystalMesh;
        static System.Random rng;

        struct Platform
        {
            public string Name;
            public Vector3 Top;     // centro de la superficie transitable
            public float Radius;
            public Platform(string name, Vector3 top, float radius) { Name = name; Top = top; Radius = radius; }
        }

        // Recorrido principal en «S» hacia el destino, visible desde la isla inicial.
        // Huecos (borde a borde): 2.5, 1.9 (+0.6), 3.2 (+0.6, carrera), 2.3 (+1.0), 3.7 (carrera),
        // 1.7 (+1.0), 2.0 (+1.0), 1.7 (+1.0), 1.1 (+1.0). Alcance estimado del salto: ~2.7 m andando, ~4.7 m corriendo.
        static readonly Platform[] Route =
        {
            new Platform("Isla_Inicio",        new Vector3(0f,    0f,   0f),    8f),
            new Platform("Paso_1",             new Vector3(2f,    0f,   12.5f), 2.2f),
            new Platform("Paso_2",             new Vector3(5.5f,  0.6f, 17.5f), 2.0f),
            new Platform("Paso_3_Carrera",     new Vector3(7f,    1.2f, 24.5f), 2.0f),
            new Platform("Paso_4",             new Vector3(4.5f,  2.2f, 30.5f), 2.2f),
            new Platform("Isla_Cristales",     new Vector3(-0.8f, 2.2f, 40.6f), 5.5f),
            new Platform("Ascenso_1",          new Vector3(3.5f,  3.2f, 48.5f), 1.8f),
            new Platform("Ascenso_2",          new Vector3(1f,    4.2f, 53.5f), 1.8f),
            new Platform("Ascenso_3",          new Vector3(-2.5f, 5.2f, 57.5f), 1.8f),
            new Platform("Isla_Destino",       new Vector3(0f,    6.2f, 66f),   6f),
        };

        [MenuItem("Huellas de Luz/Construir escena prototipo")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null)
            {
                Debug.LogError($"No se encontró el Input Actions Asset en {InputActionsPath}.");
                return;
            }

            rng = new System.Random(20261030);
            EnsureFolder(MaterialFolder);
            EnsureFolder(MeshFolder);
            CreateMaterials();
            CreateMeshes();
            VolumeProfile profile = CreateVolumeProfile();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupEnvironment(profile);
            Transform world = new GameObject("Mundo").transform;
            BuildRoute(world);
            BuildBackdrop(world);
            Transform cameraTarget = BuildPlayer(actions);
            BuildCamera(actions, cameraTarget);
            new GameObject("Sistemas").AddComponent<CursorLock>();

            BuildGuardianMission(actions); // ver PrototypeSceneBuilder.Mission.cs

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Escena prototipo construida y guardada en {ScenePath}.");
        }

        // ------------------------------------------------------------------ Recursos

        static void CreateMaterials()
        {
            matTop = GetOrCreateMaterial("M_Isla_Superficie", new Color(0.40f, 0.48f, 0.50f), 0.15f);
            matRim = GetOrCreateMaterial("M_Isla_Contorno", new Color(0.2f, 0.4f, 0.5f), 0.2f, ColdLight, 1.4f);
            matSide = GetOrCreateMaterial("M_Isla_Roca", new Color(0.13f, 0.14f, 0.19f), 0.1f);
            matRuin = GetOrCreateMaterial("M_Ruina_Piedra", new Color(0.33f, 0.34f, 0.40f), 0.2f);
            matCrystal = GetOrCreateMaterial("M_Cristal_Frio", new Color(0.25f, 0.6f, 0.85f), 0.8f, ColdLight, 3f);
            matGuide = GetOrCreateMaterial("M_Luz_Guia", new Color(1f, 0.8f, 0.45f), 0.5f, WarmLight, 5f);
            matDestination = GetOrCreateMaterial("M_Destino", new Color(1f, 0.85f, 0.55f), 0.8f, WarmLight, 6f);
            matPlayer = GetOrCreateMaterial("M_Protagonista", new Color(0.80f, 0.77f, 0.72f), 0.3f);
            matVisor = GetOrCreateMaterial("M_Protagonista_Visor", new Color(1f, 0.85f, 0.55f), 0.5f, WarmLight, 4f);
        }

        static Material GetOrCreateMaterial(string name, Color baseColor, float smoothness,
            Color emission = default, float emissionIntensity = 0f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            if (emissionIntensity > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission * emissionIntensity);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void CreateMeshes()
        {
            rockMeshes = new Mesh[3];
            for (int i = 0; i < rockMeshes.Length; i++)
                rockMeshes[i] = SaveMesh(BuildRockMesh(100 + i), $"MS_Isla_Base_{i}");
            crystalMesh = SaveMesh(BuildCrystalMesh(), "MS_Cristal");
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{MeshFolder}/{name}.asset";
            mesh.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Base rocosa irregular de una isla: radio 1 arriba (y = 0) y vértice inferior en y ≈ -1.</summary>
        static Mesh BuildRockMesh(int seed)
        {
            var random = new System.Random(seed);
            const int segments = 14;
            const int rings = 5;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            for (int k = 0; k < rings; k++)
            {
                float t = k / (float)rings;
                float twist = k == 0 ? 0f : (float)random.NextDouble() * 0.4f;
                for (int s = 0; s < segments; s++)
                {
                    float jitter = k == 0 ? 1f : 1f + ((float)random.NextDouble() - 0.5f) * 0.36f;
                    float radius = Mathf.Lerp(1f, 0.1f, Mathf.Pow(t, 0.8f)) * jitter;
                    float angle = (s / (float)segments) * Mathf.PI * 2f + twist;
                    float y = -t + (k == 0 ? 0f : ((float)random.NextDouble() - 0.5f) * 0.08f);
                    vertices.Add(new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius));
                }
            }
            int apex = vertices.Count;
            vertices.Add(new Vector3(((float)random.NextDouble() - 0.5f) * 0.2f, -1.1f, ((float)random.NextDouble() - 0.5f) * 0.2f));

            for (int k = 0; k < rings - 1; k++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = k * segments + s;
                    int b = k * segments + (s + 1) % segments;
                    int c = (k + 1) * segments + s;
                    int d = (k + 1) * segments + (s + 1) % segments;
                    triangles.AddRange(new[] { a, b, d, a, d, c });
                }
            }
            int last = (rings - 1) * segments;
            for (int s = 0; s < segments; s++)
                triangles.AddRange(new[] { last + s, last + (s + 1) % segments, apex });

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Cristal hexagonal facetado: base en y = 0, punta en y = 1, radio 0.5.</summary>
        static Mesh BuildCrystalMesh()
        {
            const int sides = 6;
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i / (float)sides * Mathf.PI * 2f;
                ring[i] = new Vector3(Mathf.Cos(angle) * 0.5f, 0.3f, Mathf.Sin(angle) * 0.5f);
            }
            var top = new Vector3(0f, 1f, 0f);
            var bottom = Vector3.zero;

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 m0 = ring[i], m1 = ring[(i + 1) % sides];
                Tri(top, m1, m0);
                Tri(m0, m1, bottom);
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static VolumeProfile CreateVolumeProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
                AssetDatabase.DeleteAsset(VolumeProfilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.82f));

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.35f);
            color.contrast.Override(12f);
            color.saturation.Override(-12f);
            color.colorFilter.Override(new Color(0.88f, 0.94f, 1f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            foreach (var component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ------------------------------------------------------------------ Ambiente

        static void SetupEnvironment(VolumeProfile profile)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.25f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.13f, 0.20f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.05f, 0.08f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.fogColor = FogColor;

            var moon = new GameObject("Luz Lunar").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.6f, 0.7f, 0.95f);
            moon.intensity = 0.8f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.8f;
            moon.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.sun = moon;

            var volume = new GameObject("Volumen Global").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ Recorrido

        static void BuildRoute(Transform world)
        {
            Transform route = new GameObject("Recorrido").transform;
            route.SetParent(world, false);

            for (int i = 0; i < Route.Length; i++)
            {
                Platform p = Route[i];
                float depth = p.Radius > 4f ? p.Radius * 1.3f : p.Radius * 1.8f;
                Transform island = Island(route, p.Name, p.Top, p.Radius, depth, true);

                if (i < Route.Length - 1)
                {
                    Platform next = Route[i + 1];
                    Vector3 dir = Flat(next.Top - p.Top).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, dir);

                    // Farol en el borde de salida, desplazado a un lado para no estorbar el salto.
                    float lanternOffset = p.Radius > 4f ? 1.8f : p.Radius * 0.6f;
                    Vector3 lanternPos = p.Top + dir * (p.Radius - 0.5f) + side * lanternOffset;
                    GuideLantern(island, lanternPos);
                    if (p.Radius > 4f)
                        GuideLantern(island, p.Top + dir * (p.Radius - 0.5f) - side * lanternOffset);

                    LightTrail(route, p, next, dir);
                }
            }

            DecorateStartIsland(route.Find("Isla_Inicio"));
            DecorateCrystalIsland(route.Find("Isla_Cristales"));
            DecorateDestination(route.Find("Isla_Destino"));
        }

        /// <summary>Isla: superficie cilíndrica transitable, contorno luminoso y base rocosa.</summary>
        static Transform Island(Transform parent, string name, Vector3 top, float radius, float depth, bool walkable)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = top;

            const float thickness = 0.6f;
            GameObject surface = Primitive(PrimitiveType.Cylinder, "Superficie", root, matTop,
                new Vector3(0f, -thickness * 0.5f, 0f), new Vector3(radius * 2f, thickness * 0.5f, radius * 2f), false);
            if (walkable)
                surface.AddComponent<MeshCollider>().sharedMesh = surface.GetComponent<MeshFilter>().sharedMesh;

            Primitive(PrimitiveType.Cylinder, "Contorno", root, matRim,
                new Vector3(0f, -0.09f, 0f), new Vector3(radius * 2f + 0.1f, 0.025f, radius * 2f + 0.1f), false);

            var rock = new GameObject("Base");
            rock.transform.SetParent(root, false);
            rock.transform.localPosition = new Vector3(0f, -thickness + 0.05f, 0f);
            rock.transform.localRotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
            rock.transform.localScale = new Vector3(radius * 1.02f, depth, radius * 1.02f);
            rock.AddComponent<MeshFilter>().sharedMesh = rockMeshes[rng.Next(rockMeshes.Length)];
            rock.AddComponent<MeshRenderer>().sharedMaterial = matSide;

            return root;
        }

        static void GuideLantern(Transform parent, Vector3 basePosition)
        {
            const float height = 1.1f;
            Transform lantern = new GameObject("Farol_Guia").transform;
            lantern.SetParent(parent, false);
            lantern.position = basePosition;

            Primitive(PrimitiveType.Cube, "Poste", lantern, matRuin,
                new Vector3(0f, height * 0.5f, 0f), new Vector3(0.22f, height, 0.22f), true);
            Primitive(PrimitiveType.Sphere, "Orbe", lantern, matGuide,
                new Vector3(0f, height + 0.22f, 0f), Vector3.one * 0.3f, false);
            AddPointLight(lantern, "Luz", new Vector3(0f, height + 0.22f, 0f), WarmLight, 6f, 2.5f);
        }

        /// <summary>«Huellas de luz»: orbes flotantes en arco sobre cada hueco, que marcan el salto.</summary>
        static void LightTrail(Transform parent, Platform from, Platform to, Vector3 dir)
        {
            Vector3 start = from.Top + dir * from.Radius;
            Vector3 end = to.Top - dir * to.Radius;
            for (int i = 1; i <= 3; i++)
            {
                float t = i / 4f;
                Vector3 position = Vector3.Lerp(start, end, t);
                position.y = Mathf.Lerp(from.Top.y, to.Top.y, t) + 1.0f + Mathf.Sin(t * Mathf.PI) * 0.6f;
                Primitive(PrimitiveType.Sphere, "Huella_Luz", parent, matGuide, Vector3.zero, Vector3.one * 0.16f, false)
                    .transform.position = position;
            }
        }

        static void DecorateStartIsland(Transform island)
        {
            Vector3 top = island.position;
            Vector3 dir = Flat(Route[1].Top - top).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Quaternion facing = Quaternion.LookRotation(dir);

            // Arco en ruinas que enmarca la salida hacia el destino.
            Vector3 arch = top + dir * 5.8f;
            Transform ruins = new GameObject("Ruinas").transform;
            ruins.SetParent(island, false);
            Primitive(PrimitiveType.Cube, "Pilar_Arco_I", ruins, matRuin, Vector3.zero, new Vector3(0.7f, 4f, 0.7f), true)
                .transform.SetPositionAndRotation(arch + side * 1.7f + Vector3.up * 2f, facing);
            Primitive(PrimitiveType.Cube, "Pilar_Arco_D", ruins, matRuin, Vector3.zero, new Vector3(0.7f, 4f, 0.7f), true)
                .transform.SetPositionAndRotation(arch - side * 1.7f + Vector3.up * 2f, facing);
            Primitive(PrimitiveType.Cube, "Dintel_Arco", ruins, matRuin, Vector3.zero, new Vector3(4.3f, 0.6f, 0.9f), true)
                .transform.SetPositionAndRotation(arch + Vector3.up * 4.3f, facing * Quaternion.Euler(0f, 0f, 3f));

            // Pilares rotos alrededor, lejos de la ruta.
            float[] angles = { 110f, 150f, 200f, 245f, 290f };
            foreach (float angle in angles)
            {
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * dir * Range(5f, 6.6f);
                float h = Range(0.8f, 3f);
                Primitive(PrimitiveType.Cube, "Pilar_Roto", ruins, matRuin, Vector3.zero, new Vector3(0.6f, h, 0.6f), true)
                    .transform.SetPositionAndRotation(top + offset + Vector3.up * h * 0.5f,
                        Quaternion.Euler(Range(-4f, 4f), Range(0f, 90f), Range(-4f, 4f)));
            }
            Primitive(PrimitiveType.Cube, "Bloque_Caido", ruins, matRuin, Vector3.zero, new Vector3(2.2f, 0.6f, 0.7f), true)
                .transform.SetPositionAndRotation(top - dir * 4.5f + side * 2.5f + Vector3.up * 0.3f,
                    Quaternion.Euler(0f, 35f, 8f));

            // Pequeños cristales apagados: anticipan la restauración del mundo.
            CrystalCluster(island, top - side * 5.5f - dir * 1.5f, 0.8f, 3, false);
        }

        static void DecorateCrystalIsland(Transform island)
        {
            Vector3 top = island.position;
            Vector3 dir = Flat(Route[6].Top - top).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);

            // Muro alto en el lado oeste: sirve para probar la colisión de la cámara.
            Primitive(PrimitiveType.Cube, "Muro_Ruina", island, matRuin, Vector3.zero, new Vector3(0.8f, 5f, 5.5f), true)
                .transform.SetPositionAndRotation(top + new Vector3(-4.4f, 2.5f, -0.5f), Quaternion.Euler(0f, 8f, 0f));

            // Grupos de cristales a los lados del paso (la ruta cruza la isla por x ≈ 1.8).
            CrystalCluster(island, top + new Vector3(-3.2f, 0f, 3f), 1.4f, 4, true);
            CrystalCluster(island, top + new Vector3(4.3f, 0f, 0.3f), 0.9f, 3, true);
            CrystalCluster(island, top - dir * 4.2f + side * 1.5f, 0.7f, 3, true);
            AddPointLight(island, "Luz_Cristales", new Vector3(-3.2f, 2f, 3f), ColdLight, 9f, 3f);
            AddPointLight(island, "Luz_Cristales_2", new Vector3(4.3f, 1.5f, 0.3f), ColdLight, 7f, 2f);
        }

        static void DecorateDestination(Transform island)
        {
            Vector3 top = island.position;
            Vector3 spireBase = top + new Vector3(0f, 0f, 2f);

            // Gran cristal cálido: el destino, visible desde la isla inicial.
            var spire = new GameObject("Cristal_Destino");
            spire.transform.SetParent(island, false);
            spire.transform.position = spireBase;
            spire.transform.localScale = new Vector3(2.4f, 8f, 2.4f);
            spire.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            spire.AddComponent<MeshRenderer>().sharedMaterial = matDestination;
            spire.AddComponent<BoxCollider>();
            AddPointLight(island, "Luz_Destino", island.InverseTransformPoint(spireBase + Vector3.up * 4f), WarmLight, 20f, 6f);

            // Anillo de pilares que forma un santuario, abierto hacia la llegada (sur).
            for (int i = 0; i < 7; i++)
            {
                float angle = 40f + i * (280f / 6f);
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.back * 4.6f;
                float h = i % 3 == 1 ? Range(1.5f, 2.2f) : Range(3.2f, 4f);
                Primitive(PrimitiveType.Cube, "Pilar_Santuario", island, matRuin, Vector3.zero, new Vector3(0.6f, h, 0.6f), true)
                    .transform.SetPositionAndRotation(spireBase + offset + Vector3.up * h * 0.5f, Quaternion.Euler(0f, angle, 0f));
            }

            // Fragmentos flotantes alrededor de la punta.
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f;
                Vector3 position = spireBase + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 2.6f + Vector3.up * Range(4f, 7f);
                CrystalPiece(island, position, Range(0.35f, 0.6f), matDestination, false);
            }
        }

        static void CrystalCluster(Transform parent, Vector3 basePosition, float size, int count, bool lit)
        {
            Transform cluster = new GameObject("Cristales").transform;
            cluster.SetParent(parent, false);
            cluster.position = basePosition;
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3(Range(-0.6f, 0.6f), -0.1f, Range(-0.6f, 0.6f)) * size;
                float scale = size * Range(0.6f, 1.2f);
                var piece = CrystalPiece(cluster, basePosition + offset, scale, lit ? matCrystal : matRuin, true);
                piece.transform.rotation = Quaternion.Euler(Range(-18f, 18f), Range(0f, 360f), Range(-18f, 18f));
            }
        }

        static GameObject CrystalPiece(Transform parent, Vector3 position, float scale, Material material, bool collider)
        {
            var piece = new GameObject("Cristal");
            piece.transform.SetParent(parent, false);
            piece.transform.position = position;
            piece.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
            piece.transform.localScale = new Vector3(scale * 0.6f, scale * 2.2f, scale * 0.6f);
            piece.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider)
                piece.AddComponent<BoxCollider>();
            return piece;
        }

        // ------------------------------------------------------------------ Fondo

        static void BuildBackdrop(Transform world)
        {
            Transform backdrop = new GameObject("Fondo").transform;
            backdrop.SetParent(world, false);

            (Vector3 pos, float radius)[] islands =
            {
                (new Vector3(-28f, -6f, 18f), 7f),
                (new Vector3(30f, 4f, 34f), 9f),
                (new Vector3(-36f, 10f, 72f), 10f),
                (new Vector3(34f, -10f, 82f), 8f),
                (new Vector3(-14f, -14f, 98f), 12f),
                (new Vector3(22f, 15f, 104f), 6f),
                (new Vector3(-40f, -3f, -12f), 6f),
                (new Vector3(26f, -8f, -16f), 5f),
            };
            foreach (var (pos, radius) in islands)
            {
                Transform island = Island(backdrop, "Isla_Lejana", pos, radius, radius * 1.5f, false);
                if (rng.NextDouble() < 0.6)
                    CrystalCluster(island, pos + new Vector3(Range(-radius, radius) * 0.4f, 0f, Range(-radius, radius) * 0.4f),
                        radius * 0.18f, 3, true);
            }

            // Rocas flotantes pequeñas para dar escala al vacío.
            for (int i = 0; i < 28; i++)
            {
                var rock = new GameObject("Roca_Flotante");
                rock.transform.SetParent(backdrop, false);
                float angle = Range(0f, 360f);
                float distance = Range(14f, 55f);
                rock.transform.position = new Vector3(0f, 0f, 35f)
                                          + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance
                                          + Vector3.up * Range(-22f, 12f);
                rock.transform.rotation = Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
                float s = Range(0.5f, 2.2f);
                rock.transform.localScale = new Vector3(s, s * Range(0.8f, 1.6f), s);
                rock.AddComponent<MeshFilter>().sharedMesh = rockMeshes[rng.Next(rockMeshes.Length)];
                rock.AddComponent<MeshRenderer>().sharedMaterial = matSide;
            }
        }

        // ------------------------------------------------------------------ Protagonista y cámara

        static Transform BuildPlayer(InputActionAsset actions)
        {
            Vector3 dir = Flat(Route[1].Top - Route[0].Top).normalized;
            Vector3 spawn = Route[0].Top + new Vector3(0f, 0.02f, -2f);
            Quaternion facing = Quaternion.LookRotation(dir);

            var player = new GameObject("Protagonista");
            player.tag = "Player";
            player.transform.SetPositionAndRotation(spawn, facing);

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.05f;
            controller.minMoveDistance = 0f;

            Primitive(PrimitiveType.Capsule, "Cuerpo_Provisional", player.transform, matPlayer,
                new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), false);
            Primitive(PrimitiveType.Cube, "Visor", player.transform, matVisor,
                new Vector3(0f, 1.45f, 0.3f), new Vector3(0.42f, 0.1f, 0.12f), false);
            AddPointLight(player.transform, "Huella_de_luz", new Vector3(0f, 1.1f, 0f), WarmLight, 3.5f, 1.2f);

            Transform cameraTarget = new GameObject("CameraTarget").transform;
            cameraTarget.SetParent(player.transform, false);
            cameraTarget.localPosition = new Vector3(0f, 1.5f, 0f);

            Transform respawn = new GameObject("PuntoInicio_Provisional").transform;
            respawn.SetPositionAndRotation(spawn, facing);

            var playerController = player.AddComponent<PlayerController>();
            SetReference(playerController, "actions", actions);
            SetReference(playerController, "cameraTarget", cameraTarget);

            var fallRespawn = player.AddComponent<FallRespawn>();
            SetReference(fallRespawn, "respawnPoint", respawn);

            return cameraTarget;
        }

        internal static void BuildCamera(InputActionAsset actions, Transform cameraTarget)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(cameraTarget.position + new Vector3(0f, 2f, -5.5f),
                Quaternion.Euler(15f, 0f, 0f));
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FogColor;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraObject.AddComponent<CinemachineBrain>();

            var rig = new GameObject("CM Tercera Persona");
            var cm = rig.AddComponent<CinemachineCamera>();
            cm.Target = new CameraTarget { TrackingTarget = cameraTarget };
            LensSettings lens = cm.Lens;
            lens.FieldOfView = 55f;
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 400f;
            cm.Lens = lens;

            var orbital = rig.AddComponent<CinemachineOrbitalFollow>();
            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.Radius = 5.5f;
            TrackerSettings tracker = orbital.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.25f, 0.35f, 0.25f);
            orbital.TrackerSettings = tracker;
            orbital.HorizontalAxis.Value = Quaternion.LookRotation(Flat(Route[1].Top - Route[0].Top)).eulerAngles.y;
            orbital.VerticalAxis.Range = new Vector2(-10f, 60f);
            orbital.VerticalAxis.Value = 15f;
            orbital.VerticalAxis.Center = 15f;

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

            var input = rig.AddComponent<OrbitCameraInput>();
            SetReference(input, "actions", actions);
        }

        // ------------------------------------------------------------------ Utilidades

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material material,
            Vector3 localPosition, Vector3 localScale, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!keepCollider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Light AddPointLight(Transform parent, string name, Vector3 localPosition, Color color, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = localPosition;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        internal static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
