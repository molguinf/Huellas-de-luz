using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HuellasDeLuz.Procedural;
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
    /// Construye el Mundo 1 (Docs/MUNDO_1_DISENO.md) y el menú principal. Reproducible: se puede ejecutar
    /// desde el menú «Huellas de Luz» o en modo batch. Las posiciones de la ruta están diseñadas a mano;
    /// la geometría de islas, la dispersión, los muros y la ruta del viento se generan con semilla.
    /// </summary>
    public static partial class Mundo1Builder
    {
        public const string WorldScenePath = "Assets/00_Scenes/Mundo1_Faro.unity";
        public const string MenuScenePath = "Assets/00_Scenes/Menu_Principal.unity";
        const string MaterialFolder = "Assets/03_Materials/Mundo1";
        const string ModelFolder = "Assets/04_Models/Mundo1";
        const string AudioFolder = "Assets/05_Audio/Mundo1";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        static Material matVeil, matWorld, matCharacter, matSoul, matGlow, matBeam, matFog, matCloud, matSky, matParticle, matFoliage;
        static Texture2D noise;
        static System.Random rng;

        [MenuItem("Huellas de Luz/Mundo 1/Construir mundo y menú")]
        public static void BuildAll()
        {
            // Antes de la primera partida guardada: fijan la carpeta de guardado (H-06, T-0.4).
            PlayerSettings.companyName = "HuellasDeLuz";
            PlayerSettings.productName = "Huellas de luz";
            CreateMaterials();
            VolumeProfile profile = CreateVolumeProfile();
            BuildMenuScene(profile);
            BuildWorldScene(profile);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Mundo 1 construido.");
        }

        public static void BatchBuild()
        {
            BuildAll();
            EditorApplication.Exit(0);
        }

        static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(WorldScenePath, true),
            };
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.path != MenuScenePath && s.path != WorldScenePath)
                    scenes.Add(new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------ Materiales

        static Material GetMaterial(string name, string shader)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find(shader);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void CreateMaterials()
        {
            string noisePath = $"{MaterialFolder}/T_Ruido.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(noisePath);
            if (importer.sRGBTexture || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.sRGBTexture = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            noise = AssetDatabase.LoadAssetAtPath<Texture2D>(noisePath);

            matWorld = GetMaterial("M_Mundo", "Huellas/Mundo");
            matWorld.SetTexture("_Noise", noise);
            matWorld.enableInstancing = false;
            matWorld.SetColor("_DeadTint", new Color(0.86f, 0.88f, 1f));
            matWorld.SetFloat("_Saturation", 0.55f);
            matWorld.SetFloat("_Rim", 0.34f);
            matWorld.SetFloat("_Nacre", 0.75f);
            matWorld.SetFloat("_Sparkle", 1.1f);
            matWorld.SetFloat("_Veins", 1.3f);
            matWorld.SetFloat("_Under", 0.4f);
            matWorld.SetFloat("_EmissionDead", 0.6f);

            matFoliage = GetMaterial("M_Mundo_Follaje", "Huellas/Mundo");
            matFoliage.SetTexture("_Noise", noise);
            matFoliage.SetFloat("_Cull", (float)CullMode.Off);
            matFoliage.SetColor("_DeadTint", new Color(0.86f, 0.88f, 1f));
            matFoliage.SetFloat("_Saturation", 0.5f);
            matFoliage.SetFloat("_Nacre", 0.9f);
            matFoliage.SetFloat("_EmissionDead", 0.7f);

            matCharacter = GetMaterial("M_Personaje", "Huellas/Mundo");
            matCharacter.SetTexture("_Noise", noise);
            matCharacter.SetFloat("_IgnoreRestore", 1f);
            matCharacter.SetFloat("_SwayScale", 2.4f);
            matCharacter.SetFloat("_Rim", 0.5f);
            matCharacter.SetFloat("_EmissionDead", 1f);
            matCharacter.SetFloat("_Cull", (float)CullMode.Off);

            matSoul = GetMaterial("M_Alma", "Huellas/Espiritu");
            matSoul.SetColor("_Color", new Color(0.62f, 0.84f, 1f));

            matGlow = GetMaterial("M_Destello", "Huellas/Espiritu");
            matGlow.SetColor("_Color", new Color(0.85f, 0.93f, 1f));
            matGlow.SetFloat("_Core", 1f);
            matGlow.SetFloat("_Rim", 0f);
            matGlow.SetFloat("_Bands", 0f);

            matBeam = GetMaterial("M_Haz", "Huellas/Espiritu");
            matBeam.SetColor("_Color", new Color(1f, 0.82f, 0.5f));
            matBeam.SetFloat("_Core", 0.3f);
            matBeam.SetFloat("_Rim", 0.6f);
            matBeam.SetFloat("_Bands", 0f);
            matBeam.SetFloat("_Beam", 1f);
            matBeam.SetFloat("_Alpha", 0.34f);

            matFog = GetMaterial("M_Niebla", "Huellas/Niebla");
            matFog.SetTexture("_Noise", noise);
            matFog.SetFloat("_Scale", 0.018f);
            matFog.SetFloat("_Density", 0.55f);
            matFog.SetFloat("_EdgeFade", 0.45f);
            matFog.SetFloat("_NearFade", 26f);

            matVeil = GetMaterial("M_Velo", "Huellas/Velo");
            matVeil.SetTexture("_Noise", noise);

            matCloud = GetMaterial("M_Mar_Nubes", "Huellas/Niebla");
            matCloud.SetTexture("_Noise", noise);
            matCloud.SetFloat("_Scale", 0.0035f);
            matCloud.SetFloat("_Speed", 0.004f);
            matCloud.SetFloat("_Density", 1.5f);
            matCloud.SetFloat("_EdgeFade", 0.08f);
            matCloud.SetFloat("_NearFade", 10f);
            matCloud.SetFloat("_Glow", 1.1f);
            matCloud.SetColor("_Crest", new Color(0.85f, 0.75f, 1f));

            matSky = GetMaterial("M_Cielo", "Huellas/Cielo");
            matSky.SetTexture("_Noise", noise);
            matSky.SetColor("_Top", new Color(0.015f, 0.025f, 0.09f));
            matSky.SetColor("_Mid", new Color(0.05f, 0.09f, 0.24f));
            matSky.SetColor("_Horizon", new Color(0.26f, 0.42f, 0.56f));
            matSky.SetColor("_Bottom", new Color(0.12f, 0.16f, 0.32f));
            matSky.SetColor("_TopW", new Color(0.16f, 0.2f, 0.52f));
            matSky.SetColor("_MidW", new Color(0.56f, 0.36f, 0.56f));
            matSky.SetColor("_HorizonW", new Color(1f, 0.72f, 0.46f));
            matSky.SetColor("_BottomW", new Color(0.7f, 0.42f, 0.5f));
            matSky.SetFloat("_Stars", 1.2f);
            matSky.SetFloat("_Aurora", 0.55f);
            matSky.SetFloat("_PlanetSize", 0.13f);

            matParticle = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Materials/Prototipo/M_Particula_Luz.mat");
            AssetDatabase.SaveAssets();
        }

        static VolumeProfile CreateVolumeProfile()
        {
            const string path = "Assets/Settings/Mundo1_VolumeProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null)
                AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            // Neutral conserva la saturación de los tonos pastel; ACES los llevaría hacia el realismo.
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.78f);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0f);
            color.contrast.Override(8f);
            color.saturation.Override(6f);
            SplitToning toning = profile.Add<SplitToning>(true);
            toning.shadows.Override(new Color(0.36f, 0.4f, 0.62f));
            toning.highlights.Override(new Color(1f, 0.84f, 0.7f));
            toning.balance.Override(-30f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.08f, 0.03f, 0.2f));
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.55f);
            foreach (VolumeComponent component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ------------------------------------------------------------------ Utilidades

        /// <summary>Asigna un campo (también privado o heredado) y marca el objeto como modificado.</summary>
        internal static void Set(Object target, string field, object value)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo info = t.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (info == null)
                    continue;
                info.SetValue(target, value);
                EditorUtility.SetDirty(target);
                return;
            }
            throw new ArgumentException($"{target.GetType().Name} no tiene el campo {field}");
        }

        static T Add<T>(string name, Transform parent, params (string field, object value)[] fields) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return Configure(go.AddComponent<T>(), fields);
        }

        static T Configure<T>(T component, params (string field, object value)[] fields) where T : Component
        {
            foreach ((string field, object value) in fields)
                Set(component, field, value);
            return component;
        }

        static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            return go.transform;
        }

        static GameObject LoadModel(string name)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{name}.fbx");
            if (model == null)
                throw new FileNotFoundException("Falta el modelo " + name);
            return model;
        }

        enum Solid { None, Mesh, Box, Capsule }

        /// <summary>Coloca una pieza del kit con el material del mundo.</summary>
        static GameObject Kit(string name, Vector3 position, float yaw = 0f, Transform parent = null, Solid solid = Solid.Mesh,
            Vector3? scale = null, Material material = null)
        {
            var go = (GameObject)Object.Instantiate((Object)LoadModel(name));
            go.name = name;
            if (parent != null)
                go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation);
            if (scale.HasValue)
                go.transform.localScale = Vector3.Scale(go.transform.localScale, scale.Value);

            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterial = material != null ? material : matWorld;
                if (material == matSoul || material == matBeam)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }

            switch (solid)
            {
                case Solid.Mesh:
                    foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
                        f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                    break;
                case Solid.Box:
                    var bounds = new Bounds();
                    bool first = true;
                    foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
                    {
                        Bounds b = f.sharedMesh.bounds;
                        Vector3 min = go.transform.InverseTransformPoint(f.transform.TransformPoint(b.min));
                        Vector3 max = go.transform.InverseTransformPoint(f.transform.TransformPoint(b.max));
                        if (first)
                            bounds = new Bounds((min + max) * 0.5f, Vector3.zero);
                        bounds.Encapsulate(min);
                        bounds.Encapsulate(max);
                        first = false;
                    }
                    var box = go.AddComponent<BoxCollider>();
                    box.center = bounds.center;
                    box.size = new Vector3(Mathf.Abs(bounds.size.x), Mathf.Abs(bounds.size.y), Mathf.Abs(bounds.size.z));
                    break;
                case Solid.Capsule:
                    var capsule = go.AddComponent<CapsuleCollider>();
                    capsule.radius = 0.55f;
                    capsule.height = 7f;
                    capsule.center = new Vector3(0f, 3.5f, 0f);
                    break;
            }
            return go;
        }

        static Light PointLight(string name, Vector3 position, Color color, float range, float intensity, Transform parent)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>Rampa de losas entre dos puntos. Devuelve las losas para poder animarlas.</summary>
        static List<Transform> SlabRamp(string name, Vector3 from, Vector3 to, Transform parent, float width = 1f, Vector3? glow = null)
        {
            Transform root = Group(name, parent);
            float length = Vector3.Distance(from, to);
            int count = Mathf.CeilToInt(length / 0.97f);
            Vector3 dir = (to - from).normalized;
            Quaternion rotation = Quaternion.LookRotation(dir, Vector3.up);
            var slabs = new List<Transform>();
            for (int i = 0; i < count; i++)
            {
                Vector3 position = Vector3.Lerp(from, to, (i + 0.5f) / count);
                GameObject slab = Kit("Losa_Puente", position, 0f, root, Solid.None, new Vector3(width, 1f, 1.06f));
                slab.transform.rotation = rotation * slab.transform.rotation;
                var box = slab.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, -0.12f, 0f);
                box.size = new Vector3(3f, 0.26f, 1f);
                slabs.Add(slab.transform);
            }
            return slabs;
        }

        static Vector3 Ground(ProceduralIsland island, float x, float z)
        {
            Vector3 p = island.transform.position;
            return new Vector3(x, p.y + island.Height(x - p.x, z - p.z), z);
        }

        // ------------------------------------------------------------------ Paletas

        /// <summary>
        /// Paleta de isla. Ninguna tierra de este reino es de color tierra: el tono lo marca la región
        /// y las entradas solo aportan la vena. El resultado no depende del valor de entrada, se puede reaplicar.
        /// </summary>
        static void Palette(ProceduralIsland i, Color ground, Color alt, Color path, Color cliff, Color vein)
        {
            string n = i.name;
            float hue = n.Contains("Bosque") ? 0.43f : n.Contains("Faro") || n.Contains("Errante") ? 0.83f : n.Contains("Archivo") || n.Contains("Balcon") ? 0.66f
                : n.Contains("Umbral") ? 0.1f : n.Contains("Despertar") || n.Contains("Inicio") ? 0.53f : 0.57f;
            i.ground = Color.HSVToRGB(hue, 0.6f, 0.4f);
            i.groundAlt = Color.HSVToRGB(Mathf.Repeat(hue + 0.05f, 1f), 0.52f, 0.46f);
            i.path = Color.HSVToRGB(Mathf.Repeat(hue + 0.08f, 1f), 0.14f, 0.72f);
            i.cliff = Color.HSVToRGB(Mathf.Repeat(hue + 0.08f, 1f), 0.34f, 0.3f);
            i.vein = new Color(0.32f, 0.58f, 0.86f);
        }

        static ProceduralIsland NewIsland(string name, Transform parent, Vector3 center, float radius, int seed, float depth,
            float irregularity = 0.12f, float topNoise = 0.55f, float resolution = 2.6f, bool walkable = true, Material material = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.SetActive(false);
            var island = go.AddComponent<ProceduralIsland>();
            go.GetComponent<MeshRenderer>().sharedMaterial = material != null ? material : matWorld;
            island.seed = seed;
            island.radius = radius;
            island.depth = depth;
            island.irregularity = irregularity;
            island.topNoise = topNoise;
            island.resolution = resolution;
            island.walkable = walkable;
            return island;
        }

        static void Finish(ProceduralIsland island) => island.gameObject.SetActive(true);

        static Mesh[] Meshes(params string[] names) => names.Select(n => LoadModel(n).GetComponentInChildren<MeshFilter>(true).sharedMesh).ToArray();

        static ScatterField Scatter(ProceduralIsland island, int seed, List<Vector3> protectedZones, params ScatterField.Layer[] layers)
        {
            var go = new GameObject("Dispersion");
            go.SetActive(false);
            go.transform.SetParent(island.transform, false);
            var field = go.AddComponent<ScatterField>();
            field.seed = seed;
            field.island = island;
            field.material = matFoliage;
            field.layers = layers.ToList();
            field.protectedZones = protectedZones;
            go.SetActive(true);
            return field;
        }

        static ScatterField.Layer Layer(string name, float density, Vector2 scale, ScatterField.Growth growth, float clumping, params string[] models)
        {
            return new ScatterField.Layer { name = name, density = density, scale = scale, growth = growth, clumping = clumping, meshes = Meshes(models) };
        }
    }
}
