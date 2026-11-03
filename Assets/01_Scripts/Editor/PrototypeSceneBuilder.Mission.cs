using System;
using System.Collections.Generic;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.World;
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
    /// Primera misión del prototipo: guardián, acertijo de las tres luces (luna, llama, estrella),
    /// puente destruido y restauración de la zona inicial.
    /// Todo se crea bajo un único objeto raíz «Mision_Guardian», de modo que se puede añadir o
    /// actualizar sobre la escena existente sin regenerar el escenario.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const string MissionRootName = "Mision_Guardian";
        const string RestoredProfilePath = "Assets/Settings/Prototipo_VolumeProfile_Restaurado.asset";
        const string ParticleTexturePath = MaterialFolder + "/T_Particula_Suave.asset";

        static readonly Color MoonGlow = new Color(0.72f, 0.82f, 1f);
        static readonly Color FlameGlow = new Color(1f, 0.52f, 0.18f);
        static readonly Color StarGlow = new Color(1f, 0.9f, 0.62f);

        static Material matCloak, matVoid, matEyes, matMoon, matFlame, matStar, matBridge, matStem, matParticle;
        static Material[] matBulbs;

        [MenuItem("Huellas de Luz/Añadir o actualizar misión del guardián (escena abierta)")]
        public static void AddMissionToOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (GameObject.Find("Mundo/Recorrido/Isla_Inicio") == null
                || GameObject.Find("Mundo/Recorrido/Paso_1") == null
                || GameObject.FindWithTag("Player") == null)
            {
                EditorUtility.DisplayDialog("Huellas de Luz",
                    "Abre la escena Prototipo_Islas (o constrúyela con «Construir escena prototipo») antes de añadir la misión.",
                    "Entendido");
                return;
            }

            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null)
            {
                Debug.LogError($"No se encontró el Input Actions Asset en {InputActionsPath}.");
                return;
            }

            EnsureFolder(MaterialFolder);
            EnsureFolder(MeshFolder);
            CreateMaterials();
            CreateMeshes();

            BuildGuardianMission(actions);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Misión del guardián añadida a «{scene.name}» bajo el objeto «{MissionRootName}».");
        }

        static void BuildGuardianMission(InputActionAsset actions)
        {
            GameObject previous = GameObject.Find(MissionRootName);
            if (previous != null)
                Object.DestroyImmediate(previous);

            rng = new System.Random(20261031);
            CreateMissionMaterials();
            VolumeProfile restoredProfile = CreateRestoredVolumeProfile();

            Transform startIsland = GameObject.Find("Mundo/Recorrido/Isla_Inicio").transform;
            Transform firstStep = GameObject.Find("Mundo/Recorrido/Paso_1").transform;
            Transform routeRoot = startIsland.parent;
            GameObject player = GameObject.FindWithTag("Player");
            GameObject moonObject = GameObject.Find("Luz Lunar");
            GameObject cameraObject = GameObject.FindWithTag("MainCamera");

            Vector3 top = startIsland.position;
            Vector3 dir = Flat(firstStep.position - top).normalized;
            Vector3 spawn = player.transform.position;
            Vector3 At(float angle, float radius) => top + Quaternion.Euler(0f, angle, 0f) * dir * radius;

            Transform root = new GameObject(MissionRootName).transform;

            // Interfaz y sonido.
            var hud = new GameObject("HUD").AddComponent<GameHUD>();
            hud.transform.SetParent(root, false);
            var audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.volume = 0.8f;

            // Acertijo y pedestales (repartidos por la isla, sin seguir el orden correcto en el espacio).
            var puzzle = new GameObject("Acertijo_Tres_Luces").AddComponent<LightOrderPuzzle>();
            puzzle.transform.SetParent(root, false);
            Vector3 llamaPos = At(80f, 4.6f);
            Vector3 estrellaPos = At(-50f, 4.8f);
            Vector3 lunaPos = At(220f, 4.3f);
            SymbolPedestal luna = BuildPedestal(root, "Pedestal_Luna", lunaPos, top, LightSymbol.Luna, "luna", matMoon, MoonGlow, puzzle);
            SymbolPedestal llama = BuildPedestal(root, "Pedestal_Llama", llamaPos, top, LightSymbol.Llama, "llama", matFlame, FlameGlow, puzzle);
            SymbolPedestal estrella = BuildPedestal(root, "Pedestal_Estrella", estrellaPos, top, LightSymbol.Estrella, "estrella", matStar, StarGlow, puzzle);

            // Guardián, en el camino hacia el arco y mirando al punto de inicio.
            Vector3 guardianPos = At(-30f, 3f);
            GuardianNPC guardian = BuildGuardian(root, guardianPos, spawn, puzzle);

            // El protagonista recibe el componente de interacción (se reutiliza si ya existe).
            var interactor = player.GetComponent<PlayerInteractor>();
            if (interactor == null)
                interactor = player.AddComponent<PlayerInteractor>();
            SetReference(interactor, "actions", actions);
            SetReference(interactor, "hud", hud);

            // Puente destruido hacia Paso_1.
            BridgeReconstruction bridge = BuildBridge(root, startIsland, firstStep, routeRoot, dir);

            // Elementos que despiertan con la restauración.
            var avoid = new List<Vector3> { lunaPos, llamaPos, estrellaPos, guardianPos, spawn };
            Transform[] flowers = BuildFlowers(root, top, dir, spawn, avoid);
            var restorationLights = new List<Light>();
            for (int i = 0; i < 3; i++)
            {
                Vector3 position = At(i * 120f + 40f, 3.5f) + Vector3.up * 3.5f;
                restorationLights.Add(AddPointLight(root, $"Luz_Restaurada_{i}", root.InverseTransformPoint(position),
                    new Color(1f, 0.9f, 0.75f), 13f, 1.6f));
            }

            var lanternLights = new List<Light>(restorationLights);
            var lanternGlows = new List<Renderer>();
            foreach (Transform child in startIsland.GetComponentsInChildren<Transform>(true))
            {
                if (child.name != "Farol_Guia")
                    continue;
                lanternLights.AddRange(child.GetComponentsInChildren<Light>(true));
                Transform orb = child.Find("Orbe");
                if (orb != null)
                    lanternGlows.Add(orb.GetComponent<Renderer>());
            }

            var dullCrystals = new List<Renderer>();
            Transform crystals = startIsland.Find("Cristales");
            if (crystals != null)
                dullCrystals.AddRange(crystals.GetComponentsInChildren<Renderer>(true));

            Renderer surface = startIsland.Find("Superficie")?.GetComponent<Renderer>();

            var volume = new GameObject("Volumen_Restaurado").AddComponent<Volume>();
            volume.transform.SetParent(root, false);
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.weight = 0f;
            volume.sharedProfile = restoredProfile;

            Transform effectCenter = new GameObject("Centro_Efectos").transform;
            effectCenter.SetParent(root, false);
            effectCenter.position = top + dir * 2f;

            var restoration = new GameObject("Restauracion_del_Mundo").AddComponent<WorldRestoration>();
            restoration.transform.SetParent(root, false);
            Edit(restoration, so =>
            {
                so.FindProperty("moon").objectReferenceValue = moonObject != null ? moonObject.GetComponent<Light>() : null;
                so.FindProperty("targetCamera").objectReferenceValue = cameraObject != null ? cameraObject.GetComponent<Camera>() : null;
                so.FindProperty("restoredVolume").objectReferenceValue = volume;
                SetArray(so, "lightsToIgnite", lanternLights);
                SetArray(so, "glowsToIgnite", lanternGlows);
                SetArray(so, "crystalsToAwaken", dullCrystals);
                so.FindProperty("awakenedCrystalMaterial").objectReferenceValue = matCrystal;
                SetArray(so, "surfacesToTint", surface != null ? new List<Renderer> { surface } : new List<Renderer>());
                SetArray(so, "growables", new List<Transform>(flowers));
                so.FindProperty("bridge").objectReferenceValue = bridge;
                so.FindProperty("effectCenter").objectReferenceValue = effectCenter;
                so.FindProperty("particleMaterial").objectReferenceValue = matParticle;
                so.FindProperty("audioSource").objectReferenceValue = audio;
            });

            // Ruta cambiante: empieza sencilla y se reordena tras la restauración (ver PrototypeSceneBuilder.Route.cs).
            RouteShiftCinematic followUp = BuildShiftingRoute(root, routeRoot, player, top, dir, bridge, interactor, hud, guardian, audio);

            Edit(puzzle, so =>
            {
                SetArray(so, "correctOrder", new List<SymbolPedestal> { luna, llama, estrella });
                so.FindProperty("restoration").objectReferenceValue = restoration;
                so.FindProperty("hud").objectReferenceValue = hud;
                so.FindProperty("audioSource").objectReferenceValue = audio;
                so.FindProperty("particleMaterial").objectReferenceValue = matParticle;
                so.FindProperty("followUp").objectReferenceValue = followUp;
            });
        }

        // ------------------------------------------------------------------ Guardián

        static GuardianNPC BuildGuardian(Transform parent, Vector3 position, Vector3 lookAt, LightOrderPuzzle puzzle)
        {
            var guardian = new GameObject("Guardian");
            guardian.transform.SetParent(parent, false);
            guardian.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Flat(lookAt - position)));
            var capsule = guardian.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.3f, 0f);
            capsule.height = 2.6f;
            capsule.radius = 0.5f;

            // Figura encapuchada: manto oscuro, rostro vacío con ojos fríos y bastón con un orbe de luz.
            Transform figure = new GameObject("Figura").transform;
            figure.SetParent(guardian.transform, false);
            figure.localPosition = new Vector3(0f, 0.12f, 0f);

            Primitive(PrimitiveType.Cylinder, "Faldon", figure, matCloak, new Vector3(0f, 0.42f, 0f), new Vector3(1.1f, 0.42f, 1.1f), false);
            Primitive(PrimitiveType.Capsule, "Manto", figure, matCloak, new Vector3(0f, 1.3f, 0f), new Vector3(0.95f, 1.05f, 0.95f), false);
            Primitive(PrimitiveType.Sphere, "Hombros", figure, matCloak, new Vector3(0f, 2.0f, 0f), new Vector3(1.05f, 0.45f, 0.75f), false);
            Primitive(PrimitiveType.Sphere, "Capucha", figure, matCloak, new Vector3(0f, 2.42f, -0.02f), new Vector3(0.66f, 0.74f, 0.66f), false);
            Primitive(PrimitiveType.Sphere, "Rostro", figure, matVoid, new Vector3(0f, 2.38f, 0.17f), new Vector3(0.44f, 0.5f, 0.3f), false);
            Primitive(PrimitiveType.Sphere, "Ojo_Izq", figure, matEyes, new Vector3(-0.09f, 2.42f, 0.33f), Vector3.one * 0.06f, false);
            Primitive(PrimitiveType.Sphere, "Ojo_Der", figure, matEyes, new Vector3(0.09f, 2.42f, 0.33f), Vector3.one * 0.06f, false);
            Primitive(PrimitiveType.Cylinder, "Baston", figure, matRuin, new Vector3(0.62f, 1.45f, 0.2f), new Vector3(0.07f, 1.45f, 0.07f), false);
            Primitive(PrimitiveType.Sphere, "Orbe_Baston", figure, matCrystal, new Vector3(0.62f, 3.0f, 0.2f), Vector3.one * 0.24f, false);
            Light staffLight = AddPointLight(figure, "Luz_Baston", new Vector3(0.62f, 3.0f, 0.2f), ColdLight, 7f, 2.4f);

            Transform orbit = new GameObject("Orbita").transform;
            orbit.SetParent(figure, false);
            orbit.localPosition = new Vector3(0f, 1.9f, 0f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.95f + Vector3.up * (i % 2 == 0 ? 0.15f : -0.1f);
                CrystalPiece(orbit, orbit.TransformPoint(local), 0.16f, matCrystal, false);
            }

            var npc = guardian.AddComponent<GuardianNPC>();
            Edit(npc, so =>
            {
                so.FindProperty("puzzle").objectReferenceValue = puzzle;
                so.FindProperty("figure").objectReferenceValue = figure;
                so.FindProperty("orbit").objectReferenceValue = orbit;
                so.FindProperty("staffLight").objectReferenceValue = staffLight;
                so.FindProperty("interactionRadius").floatValue = 2.6f;
            });
            return npc;
        }

        // ------------------------------------------------------------------ Pedestales

        static SymbolPedestal BuildPedestal(Transform parent, string name, Vector3 position, Vector3 islandCenter,
            LightSymbol symbol, string displayName, Material symbolMaterial, Color glow, LightOrderPuzzle puzzle)
        {
            var pedestal = new GameObject(name);
            pedestal.transform.SetParent(parent, false);
            pedestal.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Flat(islandCenter - position)));
            var box = pedestal.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.65f, 0f);
            box.size = new Vector3(0.8f, 1.3f, 0.8f);

            Primitive(PrimitiveType.Cylinder, "Base", pedestal.transform, matRuin, new Vector3(0f, 0.08f, 0f), new Vector3(1.05f, 0.08f, 1.05f), false);
            Primitive(PrimitiveType.Cube, "Columna", pedestal.transform, matRuin, new Vector3(0f, 0.66f, 0f), new Vector3(0.42f, 1f, 0.42f), false);
            Primitive(PrimitiveType.Cube, "Capitel", pedestal.transform, matRuin, new Vector3(0f, 1.2f, 0f), new Vector3(0.72f, 0.12f, 0.72f), false);

            Transform symbolRoot = new GameObject("Simbolo").transform;
            symbolRoot.SetParent(pedestal.transform, false);
            symbolRoot.localPosition = new Vector3(0f, 1.78f, 0f);

            var glowing = new List<Renderer>();
            switch (symbol)
            {
                case LightSymbol.Luna:
                    // Disco luminoso con un disco oscuro delante: se lee como una media luna.
                    glowing.Add(Rotated(Primitive(PrimitiveType.Cylinder, "Disco", symbolRoot, symbolMaterial, Vector3.zero,
                        new Vector3(0.62f, 0.015f, 0.62f), false), Quaternion.Euler(90f, 0f, 0f)));
                    Rotated(Primitive(PrimitiveType.Cylinder, "Sombra", symbolRoot, matVoid, new Vector3(0.17f, 0.1f, 0.035f),
                        new Vector3(0.52f, 0.015f, 0.52f), false), Quaternion.Euler(90f, 0f, 0f));
                    break;

                case LightSymbol.Llama:
                    var flame = new GameObject("Llama");
                    flame.transform.SetParent(symbolRoot, false);
                    flame.transform.localPosition = new Vector3(0f, -0.33f, 0f);
                    flame.transform.localScale = new Vector3(0.34f, 0.66f, 0.34f);
                    flame.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
                    var flameRenderer = flame.AddComponent<MeshRenderer>();
                    flameRenderer.sharedMaterial = symbolMaterial;
                    glowing.Add(flameRenderer);
                    glowing.Add(Primitive(PrimitiveType.Sphere, "Nucleo", symbolRoot, symbolMaterial, new Vector3(0f, -0.2f, 0f),
                        Vector3.one * 0.26f, false).GetComponent<Renderer>());
                    break;

                case LightSymbol.Estrella:
                    for (int i = 0; i < 3; i++)
                        glowing.Add(Rotated(Primitive(PrimitiveType.Cube, $"Rayo_{i}", symbolRoot, symbolMaterial, Vector3.zero,
                            new Vector3(0.08f, 0.64f, 0.05f), false), Quaternion.Euler(0f, 0f, i * 60f)));
                    glowing.Add(Primitive(PrimitiveType.Sphere, "Centro", symbolRoot, symbolMaterial, Vector3.zero,
                        Vector3.one * 0.15f, false).GetComponent<Renderer>());
                    break;
            }

            // Haz de luz que crece hacia arriba al despertar el símbolo.
            Transform beamPivot = new GameObject("Haz").transform;
            beamPivot.SetParent(pedestal.transform, false);
            beamPivot.localPosition = new Vector3(0f, 2.15f, 0f);
            glowing.Add(Primitive(PrimitiveType.Cylinder, "Haz_Luz", beamPivot, symbolMaterial, new Vector3(0f, 0.5f, 0f),
                new Vector3(0.05f, 0.5f, 0.05f), false).GetComponent<Renderer>());

            Light light = AddPointLight(pedestal.transform, "Luz_Simbolo", new Vector3(0f, 1.78f, 0.3f), glow, 6f, 0f);

            var component = pedestal.AddComponent<SymbolPedestal>();
            Edit(component, so =>
            {
                so.FindProperty("symbol").enumValueIndex = (int)symbol;
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("puzzle").objectReferenceValue = puzzle;
                SetArray(so, "glowRenderers", glowing);
                so.FindProperty("glowLight").objectReferenceValue = light;
                so.FindProperty("beamPivot").objectReferenceValue = beamPivot;
                so.FindProperty("symbolRoot").objectReferenceValue = symbolRoot;
                so.FindProperty("glowColor").colorValue = glow;
                so.FindProperty("interactionRadius").floatValue = 1.9f;
            });
            return component;
        }

        // ------------------------------------------------------------------ Puente y flores

        static BridgeReconstruction BuildBridge(Transform parent, Transform startIsland, Transform firstStep, Transform routeRoot, Vector3 dir)
        {
            Transform bridgeRoot = new GameObject("Puente_de_Luz").transform;
            bridgeRoot.SetParent(parent, false);

            Vector3 from = startIsland.position + dir * (Route[0].Radius - 0.4f);
            Vector3 to = firstStep.position - dir * (Route[1].Radius - 0.4f);
            float length = Vector3.Distance(Flat(from), Flat(to));
            const int count = 6;
            float segment = length / count;
            Quaternion rotation = Quaternion.LookRotation(dir);

            var slabs = new List<Transform>();
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                Vector3 position = Vector3.Lerp(from, to, t);
                position.y = Mathf.Lerp(startIsland.position.y, firstStep.position.y, t) - 0.12f;
                GameObject slab = Primitive(PrimitiveType.Cube, $"Losa_{i}", bridgeRoot, matBridge, Vector3.zero,
                    new Vector3(1.7f, 0.24f, segment - 0.06f), true);
                slab.transform.SetPositionAndRotation(position, rotation);
                slabs.Add(slab.transform);
            }

            // Los orbes de «huellas de luz» sobre este hueco aparecen cuando el puente está completo.
            Vector3 gapMiddle = Flat((startIsland.position + dir * Route[0].Radius + firstStep.position - dir * Route[1].Radius) * 0.5f);
            var reveal = new List<GameObject>();
            foreach (Transform child in routeRoot)
                if (child.name == "Huella_Luz" && Vector3.Distance(Flat(child.position), gapMiddle) < 2.5f)
                    reveal.Add(child.gameObject);

            var bridge = bridgeRoot.gameObject.AddComponent<BridgeReconstruction>();
            Edit(bridge, so =>
            {
                so.FindProperty("platform").objectReferenceValue = firstStep;
                SetArray(so, "slabs", slabs);
                SetArray(so, "revealOnComplete", reveal);
            });
            return bridge;
        }

        static Transform[] BuildFlowers(Transform parent, Vector3 top, Vector3 dir, Vector3 spawn, List<Vector3> avoid)
        {
            Transform flowersRoot = new GameObject("Flores_de_Luz").transform;
            flowersRoot.SetParent(parent, false);
            Physics.SyncTransforms();

            Vector3 pathEnd = top + dir * Route[0].Radius;
            var clusters = new List<Transform>();
            for (int attempt = 0; attempt < 500 && clusters.Count < 34; attempt++)
            {
                float radius = Mathf.Sqrt(Range(0.06f, 1f)) * 7.2f;
                if (radius < 1.6f)
                    continue;
                Vector3 point = top + Quaternion.Euler(0f, Range(0f, 360f), 0f) * Vector3.forward * radius;
                if (DistanceToSegment(Flat(point), Flat(spawn), Flat(pathEnd)) < 1.4f)
                    continue;
                bool tooClose = false;
                foreach (Vector3 p in avoid)
                    tooClose |= Vector3.Distance(Flat(point), Flat(p)) < 1.5f;
                if (tooClose || Blocked(point))
                    continue;

                Transform cluster = new GameObject("Flores").transform;
                cluster.SetParent(flowersRoot, false);
                cluster.position = point;
                int count = rng.Next(1, 4);
                for (int i = 0; i < count; i++)
                {
                    Vector3 offset = new Vector3(Range(-0.25f, 0.25f), 0f, Range(-0.25f, 0.25f));
                    float height = Range(0.25f, 0.55f);
                    Primitive(PrimitiveType.Cylinder, "Tallo", cluster, matStem, offset + Vector3.up * (height * 0.5f),
                        new Vector3(0.035f, height * 0.5f, 0.035f), false);
                    Primitive(PrimitiveType.Sphere, "Flor", cluster, matBulbs[rng.Next(matBulbs.Length)], offset + Vector3.up * height,
                        Vector3.one * Range(0.1f, 0.16f), false);
                }
                clusters.Add(cluster);
            }
            return clusters.ToArray();
        }

        static bool Blocked(Vector3 point)
        {
            foreach (Collider c in Physics.OverlapSphere(point + Vector3.up * 0.5f, 0.45f, ~0, QueryTriggerInteraction.Ignore))
                if (c.name != "Superficie")
                    return true;
            return false;
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
            return Vector3.Distance(p, a + ab * t);
        }

        // ------------------------------------------------------------------ Recursos de la misión

        static void CreateMissionMaterials()
        {
            matCloak = GetOrCreateMaterial("M_Guardian_Manto", new Color(0.07f, 0.075f, 0.12f), 0.05f);
            matVoid = GetOrCreateMaterial("M_Guardian_Vacio", new Color(0.005f, 0.005f, 0.01f), 0f);
            matEyes = GetOrCreateMaterial("M_Guardian_Ojos", new Color(0.6f, 0.9f, 1f), 0.5f, ColdLight, 6f);
            matMoon = GetOrCreateMaterial("M_Simbolo_Luna", new Color(0.55f, 0.6f, 0.7f), 0.6f, MoonGlow, 0.15f);
            matFlame = GetOrCreateMaterial("M_Simbolo_Llama", new Color(0.55f, 0.4f, 0.3f), 0.5f, FlameGlow, 0.15f);
            matStar = GetOrCreateMaterial("M_Simbolo_Estrella", new Color(0.6f, 0.55f, 0.4f), 0.6f, StarGlow, 0.15f);
            matBridge = GetOrCreateMaterial("M_Puente_Luz", new Color(0.38f, 0.36f, 0.36f), 0.25f, WarmLight, 0.01f);
            matStem = GetOrCreateMaterial("M_Flor_Tallo", new Color(0.12f, 0.3f, 0.25f), 0.2f);
            matBulbs = new[]
            {
                GetOrCreateMaterial("M_Flor_Dorada", new Color(1f, 0.85f, 0.5f), 0.5f, WarmLight, 2.5f),
                GetOrCreateMaterial("M_Flor_Celeste", new Color(0.6f, 0.9f, 1f), 0.5f, ColdLight, 2.5f),
                GetOrCreateMaterial("M_Flor_Rosa", new Color(1f, 0.7f, 0.8f), 0.5f, new Color(1f, 0.55f, 0.75f), 2.2f),
            };
            matParticle = CreateParticleMaterial();
        }

        static Material CreateParticleMaterial()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTexturePath);
            if (texture == null)
            {
                const int size = 64;
                texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "T_Particula_Suave", wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
                        float a = Mathf.Clamp01(1f - d);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                texture.Apply();
                AssetDatabase.CreateAsset(texture, ParticleTexturePath);
            }

            string path = $"{MaterialFolder}/M_Particula_Luz.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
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

            // Transparente y aditivo: las partículas suman luz.
            mat.SetTexture("_BaseMap", texture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static VolumeProfile CreateRestoredVolumeProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(RestoredProfilePath) != null)
                AssetDatabase.DeleteAsset(RestoredProfilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, RestoredProfilePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(1.4f);
            bloom.scatter.Override(0.75f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.75f));

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.7f);
            color.contrast.Override(8f);
            color.saturation.Override(6f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.92f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);

            foreach (var component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ------------------------------------------------------------------ Utilidades

        static Renderer Rotated(GameObject go, Quaternion localRotation)
        {
            go.transform.localRotation = localRotation;
            return go.GetComponent<Renderer>();
        }

        internal static void Edit(Object target, Action<SerializedObject> edit)
        {
            var serialized = new SerializedObject(target);
            edit(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetArray<T>(SerializedObject serialized, string field, List<T> values) where T : Object
        {
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
