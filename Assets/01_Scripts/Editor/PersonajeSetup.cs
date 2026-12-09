using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Integra el personaje definitivo exportado desde Blender (Assets/Personaje/Unity) en el juego:
    /// importación Humanoid y clips, material URP Lit, Animator Controller y prefab de la protagonista.
    /// No modifica el FBX ni las texturas: solo sus ajustes de importación (.meta). Se puede repetir.
    /// Menú: Huellas de Luz → Personaje → Configurar protagonista.
    /// </summary>
    public static class PersonajeSetup
    {
        public const string Raiz = "Assets/Personaje";
        const string Exportacion = Raiz + "/Unity";
        public const string ModeloPath = Exportacion + "/Personaje_Etapa03.fbx";
        /// <summary>Caminar y Correr rehechos con zancada real (Tools/Blender/Protagonista/animar_locomocion.py).
        /// Solo esqueleto y clips: se importa como Humanoid con el Avatar del modelo.</summary>
        public const string LocomocionPath = Exportacion + "/Personaje_Etapa03_Locomocion.fbx";
        const string Texturas = Exportacion + "/Textures";
        public const string MaterialPath = Raiz + "/Materiales/M_Personaje.mat";
        public const string ControllerPath = Raiz + "/Animacion/AC_Protagonista.controller";
        public const string PrefabPath = Raiz + "/Prefabs/Protagonista.prefab";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        const string InformePath = "Docs/Revisiones/Personaje/validacion_importacion.txt";

        /// <summary>
        /// Altura de la protagonista en el juego. El FBX mide 1,09 m, pero el mundo (controlador de 1,8 m, bancos,
        /// puertas, cámara y almas de 1,66 a 1,86 m) está hecho para unos 1,7 m: el modelo se escala al colocarlo.
        /// </summary>
        public const float Altura = 1.7f;

        /// <summary>
        /// Ritmo de los clips. Caminar y Correr se generan en Blender para avanzar justo a la velocidad del juego
        /// (PlayerController: 1,8 y 7 m/s con la protagonista a 1,7 m): a ritmo 1 los pies no patinan. Si cambian
        /// esas velocidades, hay que cambiarlas también en animar_locomocion.py y volver a exportar.
        /// </summary>
        const float RitmoCaminar = 1f, RitmoCorrer = 1f, RitmoAire = 0.85f, RitmoAterrizar = 1.6f;

        // Fotogramas del clip Saltar (24 fps), medidos en Blender: despega en el 14, aterriza en el 27.
        const int SaltoDespegue = 14, SaltoAterrizaje = 27;

        [MenuItem("Huellas de Luz/Personaje/Configurar protagonista")]
        public static void Configurar()
        {
            CarpetasPropias();
            ConfigurarTexturas();
            Material material = CrearMaterial();
            ConfigurarModelo(material);
            ConfigurarClips();
            ForzarPoseT();
            ConfigurarLocomocion();
            AnimatorController controlador = CrearControlador();
            CrearPrefab(controlador);
            Validar();
            AssetDatabase.SaveAssets();
        }

        public static void BatchConfigurar()
        {
            Configurar();
            EditorApplication.Exit(0);
        }

        static void CarpetasPropias()
        {
            foreach (string carpeta in new[] { "Materiales", "Animacion", "Prefabs" })
                if (!AssetDatabase.IsValidFolder(Raiz + "/" + carpeta))
                    AssetDatabase.CreateFolder(Raiz, carpeta);
        }

        // ------------------------------------------------------------------ Importación

        static void ConfigurarTexturas()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Texturas }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                string nombre = Path.GetFileNameWithoutExtension(path);
                imp.textureType = nombre.EndsWith("_Normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.sRGBTexture = nombre.EndsWith("_BaseColor");
                imp.alphaSource = nombre.EndsWith("_MetallicSmoothness") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                imp.alphaIsTransparency = false;
                imp.mipmapEnabled = true;
                // 4096 en disco; 2048 en el juego: el objetivo es una gráfica integrada (UHD 620) y la cámara nunca se acerca tanto.
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
        }

        static Material CrearMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (material == null)
            {
                material = new Material(lit) { name = "M_Personaje" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.shader = lit;
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Texturas}/T_Personaje_{n}.png");
            material.SetTexture("_BaseMap", T("BaseColor"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_WorkflowMode", 1f);
            material.SetTexture("_MetallicGlossMap", T("MetallicSmoothness"));
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.SetTexture("_BumpMap", T("Normal"));
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
            // Telas de una sola capa (poncho, falda, alas): se ven por las dos caras.
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.doubleSidedGI = true;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        static void ConfigurarModelo(Material material)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(ModeloPath);
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.importBlendShapes = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importVisibility = false;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.skinWeights = ModelImporterSkinWeights.Standard;
            imp.optimizeGameObjects = false;
            imp.importAnimation = true;
            imp.SaveAndReimport();

            foreach (Material importado in AssetDatabase.LoadAllAssetsAtPath(ModeloPath).OfType<Material>())
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), importado.name), material);
            imp.SaveAndReimport();
        }

        static void ConfigurarClips()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(ModeloPath);
            var clips = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation toma in imp.defaultClipAnimations)
            {
                string nombre = toma.takeName.Split('|').Last();
                ModelImporterClipAnimation Clip(string n, bool bucle, float desde, float hasta, bool alturaHorneada) =>
                    Toma(toma.takeName, n, bucle, desde, hasta, alturaHorneada);
                switch (nombre)
                {
                    case "Caminar":
                    case "Correr":
                        // Sustituidos por los de LocomocionPath; se conservan con otro nombre como referencia.
                        clips.Add(Clip(nombre + "_Original", true, toma.firstFrame, toma.lastFrame, true));
                        break;
                    case "Idle":
                        clips.Add(Clip(nombre, true, toma.firstFrame, toma.lastFrame, true));
                        break;
                    case "Saltar":
                        // El salto lo hace la física: la subida del clip no se suma al cuerpo (altura no horneada).
                        clips.Add(Clip("Saltar", false, toma.firstFrame, toma.lastFrame, false));
                        float f0 = toma.firstFrame - 1f;
                        clips.Add(Clip("Saltar_Aire", false, f0 + SaltoDespegue, f0 + SaltoAterrizaje, false));
                        clips.Add(Clip("Saltar_Aterrizar", false, f0 + SaltoAterrizaje, toma.lastFrame, false));
                        break;
                    default:
                        Debug.LogWarning("PERSONAJE toma desconocida: " + toma.takeName);
                        break;
                }
            }
            imp.clipAnimations = clips.ToArray();
            imp.SaveAndReimport();
        }

        static ModelImporterClipAnimation Toma(string takeName, string n, bool bucle, float desde, float hasta, bool alturaHorneada)
        {
            return new ModelImporterClipAnimation
            {
                name = n,
                takeName = takeName,
                firstFrame = desde,
                lastFrame = hasta,
                loopTime = bucle,
                loopPose = bucle,
                // Las animaciones están en el sitio: el controlador mueve, gira y salta.
                lockRootRotation = true,
                keepOriginalOrientation = false,
                lockRootPositionXZ = true,
                keepOriginalPositionXZ = false,
                lockRootHeightY = alturaHorneada,
                heightFromFeet = true,
                keepOriginalPositionY = false,
                maskType = ClipAnimationMaskType.None,
            };
        }

        /// <summary>
        /// Caminar y Correr del FBX de locomoción: mismo esqueleto que el modelo, así que usa su Avatar (con la pose T
        /// ya corregida) y los huesos de falda, poncho, pelo y alas se animan por su ruta, igual que en el modelo.
        /// </summary>
        static void ConfigurarLocomocion()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(LocomocionPath);
            imp.importCameras = false;
            imp.importLights = false;
            imp.importVisibility = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            // Este FBX solo trae el esqueleto, así que tiene un único nodo raíz (Personaje_Armature). Sin esto Unity lo
            // fusiona con la raíz del archivo, Hips cambia de padre, el Avatar copiado no encaja y no se crean los clips.
            imp.preserveHierarchy = true;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            imp.sourceAvatar = AssetDatabase.LoadAllAssetsAtPath(ModeloPath).OfType<Avatar>().First();
            imp.optimizeGameObjects = false;
            imp.importAnimation = true;
            imp.SaveAndReimport();

            imp.clipAnimations = imp.defaultClipAnimations
                .Select(t => Toma(t.takeName, t.takeName.Split('|').Last(), true, t.firstFrame, t.lastFrame, true))
                .ToArray();
            imp.SaveAndReimport();
        }

        /// <summary>
        /// El modelo está en pose A y Mecanim mide los músculos desde una pose T. Se le da esa referencia al Avatar
        /// girando solo los brazos en la descripción humanoide: la malla, los pesos y los clips no cambian.
        /// </summary>
        static void ForzarPoseT()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(ModeloPath);
            HumanDescription desc = imp.humanDescription;
            if (desc.skeleton == null || desc.skeleton.Length == 0)
                return;
            var instancia = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModeloPath));
            Transform[] huesos = instancia.GetComponentsInChildren<Transform>(true);
            Transform H(string n) => huesos.First(t => t.name == n);
            foreach ((string brazo, string antebrazo) in new[] { ("LeftArm", "LeftForeArm"), ("RightArm", "RightForeArm") })
            {
                Transform b = H(brazo);
                Vector3 actual = (H(antebrazo).position - b.position).normalized;
                // Horizontal y hacia fuera, hacia el lado en el que ya está el brazo.
                Vector3 meta = new Vector3(Mathf.Sign(actual.x), 0f, 0f);
                b.rotation = Quaternion.FromToRotation(actual, meta) * b.rotation;
            }
            SkeletonBone[] esqueleto = desc.skeleton;
            for (int i = 0; i < esqueleto.Length; i++)
                if (esqueleto[i].name == "LeftArm" || esqueleto[i].name == "RightArm")
                    esqueleto[i].rotation = H(esqueleto[i].name).localRotation;
            Object.DestroyImmediate(instancia);
            desc.skeleton = esqueleto;
            // El mapeo automático toma mechones de pelo por mandíbula y ojos; son huesos de pelo, con su propia animación.
            desc.human = desc.human.Where(h => !h.boneName.StartsWith("Hair_")).ToArray();
            imp.humanDescription = desc;
            imp.SaveAndReimport();
        }

        // ------------------------------------------------------------------ Animator

        static AnimationClip ClipDe(string nombre, string path = ModeloPath) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == nombre);

        static AnimatorController CrearControlador()
        {
            // Se comprueba antes de vaciar el controlador: si falta un clip, el que ya funcionaba queda intacto.
            AnimationClip idle = ClipDe("Idle"), caminar = ClipDe("Caminar", LocomocionPath), correr = ClipDe("Correr", LocomocionPath),
                saltoAire = ClipDe("Saltar_Aire"), saltoAterrizar = ClipDe("Saltar_Aterrizar");
            if (idle == null || caminar == null || correr == null || saltoAire == null || saltoAterrizar == null)
                throw new System.InvalidOperationException("PERSONAJE: faltan clips (revisa los errores de importación del FBX). No se ha tocado AC_Protagonista.");

            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ac == null)
                ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            // Se reconstruye entero sobre el mismo archivo, para conservar su GUID y las referencias.
            foreach (AnimatorControllerParameter p in ac.parameters)
                ac.RemoveParameter(p);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            foreach (ChildAnimatorState s in sm.states)
                sm.RemoveState(s.state);
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<BlendTree>())
                AssetDatabase.RemoveObjectFromAsset(sub);

            ac.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            ac.AddParameter("EnAire", AnimatorControllerParameterType.Bool);
            ac.AddParameter("VelocidadVertical", AnimatorControllerParameterType.Float);

            // Velocidades reales del controlador: el árbol de mezcla usa los mismos metros por segundo.
            var tmp = new GameObject("tmp");
            tmp.AddComponent<CharacterController>();
            var pc = tmp.AddComponent<PlayerController>();
            float andar = pc.WalkSpeed, velocidadCorrer = pc.RunSpeed;
            Object.DestroyImmediate(tmp);

            AnimatorState locomocion = ac.CreateBlendTreeInController("Locomocion", out BlendTree arbol, 0);
            arbol.name = "Locomocion";
            arbol.blendType = BlendTreeType.Simple1D;
            arbol.blendParameter = "Velocidad";
            arbol.useAutomaticThresholds = false;
            arbol.AddChild(idle, 0f);
            arbol.AddChild(caminar, andar);
            arbol.AddChild(correr, velocidadCorrer);
            ChildMotion[] hijos = arbol.children;
            hijos[1].timeScale = RitmoCaminar;
            hijos[2].timeScale = RitmoCorrer;
            arbol.children = hijos;
            sm.defaultState = locomocion;

            AnimatorState aire = sm.AddState("Aire");
            aire.motion = saltoAire;
            aire.speed = RitmoAire;
            AnimatorState aterrizar = sm.AddState("Aterrizar");
            aterrizar.motion = saltoAterrizar;
            aterrizar.speed = RitmoAterrizar;

            AnimatorStateTransition T(AnimatorState de, AnimatorState a, float duracion, float salida = -1f)
            {
                AnimatorStateTransition t = de.AddTransition(a);
                t.hasExitTime = salida >= 0f;
                t.exitTime = Mathf.Max(salida, 0f);
                t.duration = duracion;
                t.hasFixedDuration = true;
                t.interruptionSource = TransitionInterruptionSource.None;
                return t;
            }
            T(locomocion, aire, 0.1f).AddCondition(AnimatorConditionMode.If, 0f, "EnAire");
            T(aire, aterrizar, 0.06f).AddCondition(AnimatorConditionMode.IfNot, 0f, "EnAire");
            T(aterrizar, aire, 0.08f).AddCondition(AnimatorConditionMode.If, 0f, "EnAire");
            // Si aterriza andando, recupera el paso enseguida; si aterriza quieta, termina el gesto.
            T(aterrizar, locomocion, 0.15f, 0.25f).AddCondition(AnimatorConditionMode.Greater, 1.5f, "Velocidad");
            T(aterrizar, locomocion, 0.2f, 0.75f);

            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
            return ac;
        }

        // ------------------------------------------------------------------ Prefab

        static void CrearPrefab(AnimatorController controlador)
        {
            var raiz = new GameObject("Protagonista") { tag = "Player" };
            // Mismos valores que tenía el jugador de la Bahía: el movimiento y las colisiones no cambian.
            var cc = raiz.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.4f;
            cc.skinWidth = 0.05f;
            cc.minMoveDistance = 0f;

            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModeloPath), raiz.transform);
            modelo.name = "Modelo";
            modelo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            float alto = AlturaDe(modelo);
            modelo.transform.localScale = Vector3.one * (Altura / alto);

            Animator animator = modelo.GetComponent<Animator>();
            if (animator == null)
                animator = modelo.AddComponent<Animator>();
            animator.runtimeAnimatorController = controlador;
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(ModeloPath).OfType<Avatar>().First();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>())
            {
                // La Bahía no proyecta sombras en tiempo real (gráfica integrada): el personaje tampoco.
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var objetivo = new GameObject("CameraTarget").transform;
            objetivo.SetParent(raiz.transform, false);
            objetivo.localPosition = new Vector3(0f, 1.5f, 0f);

            var pc = raiz.AddComponent<PlayerController>();
            BahiaBuilder.Set(pc, ("actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath)), ("cameraTarget", objetivo));
            BahiaBuilder.Set(raiz.AddComponent<AnimadorProtagonista>(), ("control", pc), ("animator", animator));
            BahiaBuilder.Set(raiz.AddComponent<AnimacionProtagonista>(), ("control", pc), ("animator", animator));

            PrefabUtility.SaveAsPrefabAsset(raiz, PrefabPath);
            Object.DestroyImmediate(raiz);
        }

        static float AlturaDe(GameObject modelo)
        {
            float alto = 0f;
            foreach (SkinnedMeshRenderer r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Bounds b = r.sharedMesh.bounds;
                // Cada malla tiene sus límites en su propio espacio: se pasan los ocho vértices al del modelo.
                for (int i = 0; i < 8; i++)
                {
                    Vector3 v = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 w = modelo.transform.InverseTransformPoint(r.transform.TransformPoint(v));
                    alto = Mathf.Max(alto, w.y);
                }
            }
            return alto > 0.1f ? alto : 1f;
        }

        // ------------------------------------------------------------------ Validación

        static void Validar()
        {
            var log = new StringBuilder();
            void L(string t)
            {
                log.AppendLine(t);
                Debug.Log("PERSONAJE " + t);
            }
            var imp = (ModelImporter)AssetImporter.GetAtPath(ModeloPath);
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(ModeloPath).OfType<Avatar>().FirstOrDefault();
            L($"Modelo: {ModeloPath}");
            L($"Tipo de animación: {imp.animationType}; avatar válido: {avatar != null && avatar.isValid}; humanoide: {avatar != null && avatar.isHuman}");
            var asignados = imp.humanDescription.human.ToDictionary(h => h.humanName, h => h.boneName);
            string[] obligatorios = HumanTrait.BoneName.Where((_, i) => HumanTrait.RequiredBone(i)).ToArray();
            string faltan = string.Join(", ", obligatorios.Where(o => !asignados.ContainsKey(o)));
            L($"Huesos humanoides asignados: {asignados.Count}; obligatorios sin asignar: {(faltan.Length > 0 ? faltan : "ninguno")}");
            foreach (var kv in asignados.OrderBy(k => k.Key))
                L($"  {kv.Key} = {kv.Value}");
            foreach (AnimationClip c in new[] { ModeloPath, LocomocionPath }.SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p)).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")))
                L($"Clip {c.name}: {c.length:0.000} s, bucle {c.isLooping}, humano {c.isHumanMotion}, avance medio {c.averageSpeed.magnitude:0.000} m/s");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Transform modelo = prefab.transform.Find("Modelo");
            L($"Prefab: {PrefabPath}; escala del modelo {modelo.localScale.x:0.000} (altura {Altura} m)");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            L($"Material: {mat.shader.name}; base {mat.GetTexture("_BaseMap")?.name}; normal {mat.GetTexture("_BumpMap")?.name}; metálico/suavidad {mat.GetTexture("_MetallicGlossMap")?.name}");
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>())
                L($"  Malla {r.name}: {string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "FALTA"))}");
            Directory.CreateDirectory(Path.GetDirectoryName(InformePath));
            File.WriteAllText(InformePath, log.ToString());
        }
    }
}
