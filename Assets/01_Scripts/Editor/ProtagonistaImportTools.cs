using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Prepara la protagonista: importación Humanoid, materiales URP y validación del Avatar.
    /// Solo toca la carpeta del personaje. Menú: Huellas de Luz → Protagonista → Preparar y validar.
    /// </summary>
    public static class ProtagonistaImportTools
    {
        const string Root = "Assets/04_Models/Characters/Protagonista";
        const string ModelPath = Root + "/Models/Protagonista.fbx";
        const string MaterialFolder = Root + "/Materials";
        const string TextureFolder = Root + "/Textures";
        const string ReportPath = "Docs/Modelado3D/Protagonista/Revisiones/Final/validacion_unity.txt";

        readonly struct Spec
        {
            public readonly string name, texture;
            public readonly Color color, emission;
            public readonly bool transparent;
            public readonly float smoothness;

            public Spec(string name, string texture, Color color, Color emission, float smoothness, bool transparent = false)
            {
                this.name = name;
                this.texture = texture;
                this.color = color;
                this.emission = emission;
                this.smoothness = smoothness;
                this.transparent = transparent;
            }
        }

        static readonly Spec[] Materials =
        {
            new Spec("M_Prota_Cuerpo", null, new Color(0.74f, 0.74f, 0.79f), Color.black, 0.4f),
            new Spec("M_Prota_Rostro", null, new Color(0.30f, 0.30f, 0.37f), Color.black, 0.5f),
            new Spec("M_Prota_Ojos", null, new Color(1f, 0.95f, 0.82f), new Color(1f, 0.92f, 0.72f) * 6f, 0.6f),
            new Spec("M_Prota_Cabello", "T_Prota_Cabello", Color.white, Color.white, 0.3f),
            new Spec("M_Prota_Manto", "T_Prota_Manto", Color.white, Color.white, 0.2f),
            new Spec("M_Prota_Falda", "T_Prota_Falda", Color.white, Color.white, 0.2f),
            new Spec("M_Prota_Vestido", null, new Color(0.86f, 0.89f, 0.97f), new Color(0.86f, 0.89f, 0.97f) * 0.25f, 0.15f),
            new Spec("M_Prota_Velo", "T_Prota_Velo", Color.white, Color.white, 0.2f, true),
            new Spec("M_Prota_Bufanda", null, new Color(0.99f, 0.96f, 0.90f), new Color(0.99f, 0.94f, 0.85f) * 0.3f, 0.1f),
            new Spec("M_Prota_Botas", null, new Color(0.98f, 0.94f, 0.88f), new Color(0.98f, 0.92f, 0.82f) * 0.25f, 0.3f),
            new Spec("M_Prota_Lazos", null, new Color(0.98f, 0.93f, 0.82f), new Color(1f, 0.8f, 0.47f) * 0.4f, 0.4f),
            new Spec("M_Prota_Medallon_Oro", null, new Color(1f, 0.78f, 0.42f), new Color(1f, 0.72f, 0.35f) * 1.2f, 0.65f),
            new Spec("M_Prota_Medallon_Fondo", null, new Color(0.98f, 0.74f, 0.42f), new Color(1f, 0.62f, 0.3f) * 2f, 0.5f),
            new Spec("M_Prota_Medallon_Huella", null, new Color(1f, 0.97f, 0.9f), new Color(1f, 0.95f, 0.85f) * 8f, 0.6f),
        };

        [MenuItem("Huellas de Luz/Protagonista/Preparar y validar")]
        public static void PrepareAndValidate()
        {
            ConfigureTextures();
            Dictionary<string, Material> materials = CreateMaterials();
            ConfigureModel(materials);
            EnforceTPose();
            Validate();
        }

        public static void BatchPrepareAndValidate()
        {
            PrepareAndValidate();
            EditorApplication.Exit(0);
        }

        static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = path.Contains("Velo_Color");
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
        }

        static Dictionary<string, Material> CreateMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var result = new Dictionary<string, Material>();
            foreach (Spec spec in Materials)
            {
                string path = $"{MaterialFolder}/{spec.name}.mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(lit);
                    AssetDatabase.CreateAsset(m, path);
                }
                m.shader = lit;
                m.SetColor("_BaseColor", spec.color);
                m.SetFloat("_Smoothness", spec.smoothness);
                m.SetFloat("_Cull", (float)CullMode.Off);
                if (spec.texture != null)
                    m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{spec.texture}_Color.png"));

                bool glows = spec.emission.maxColorComponent > 0f;
                if (glows)
                {
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    m.SetColor("_EmissionColor", spec.emission);
                    if (spec.texture != null)
                        m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{spec.texture}_Emision.png"));
                }
                if (spec.transparent)
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)RenderQueue.Transparent;
                    m.SetOverrideTag("RenderType", "Transparent");
                }
                EditorUtility.SetDirty(m);
                result[spec.name] = m;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        static void ConfigureModel(Dictionary<string, Material> materials)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.SaveAndReimport();

            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath).Where(a => a is Material))
                if (materials.TryGetValue(asset.name, out Material material))
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), asset.name), material);
            importer.SaveAndReimport();
        }

        /// <summary>
        /// El modelo está en A-Pose y Mecanim mide las animaciones desde una T-Pose. Se le indica esa referencia en el
        /// Avatar girando solo los brazos en la descripción humanoide: la malla y el enlace al esqueleto no cambian.
        /// </summary>
        static void EnforceTPose()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            HumanDescription description = importer.humanDescription;
            if (description.skeleton == null || description.skeleton.Length == 0)
                return;

            var instance = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            Transform[] bones = instance.GetComponentsInChildren<Transform>(true);
            Transform Find(string n) => bones.First(t => t.name == n);
            foreach ((string upper, string lower, float side) in new[] { ("LeftUpperArm", "LeftLowerArm", 1f), ("RightUpperArm", "RightLowerArm", -1f) })
            {
                // El personaje mira a +Z en Unity: su izquierda es -X.
                Transform arm = Find(upper);
                Vector3 current = (Find(lower).position - arm.position).normalized;
                Vector3 target = Vector3.left * side;
                arm.rotation = Quaternion.FromToRotation(current, target) * arm.rotation;
            }
            SkeletonBone[] skeleton = description.skeleton;
            for (int i = 0; i < skeleton.Length; i++)
            {
                if (skeleton[i].name == "LeftUpperArm" || skeleton[i].name == "RightUpperArm")
                    skeleton[i].rotation = Find(skeleton[i].name).localRotation;
            }
            Object.DestroyImmediate(instance);
            description.skeleton = skeleton;
            importer.humanDescription = description;
            importer.SaveAndReimport();
        }

        static void Validate()
        {
            var log = new StringBuilder();
            void Line(string text)
            {
                log.AppendLine(text);
                Debug.Log("PROTAGONISTA " + text);
            }

            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            Line($"Tipo de animación: {importer.animationType}");
            Line($"Avatar: {(avatar != null ? avatar.name : "ninguno")}, válido: {avatar != null && avatar.isValid}, humano: {avatar != null && avatar.isHuman}");
            if (avatar == null)
            {
                File.WriteAllText(ReportPath, log.ToString());
                return;
            }

            var mapped = new HashSet<string>(importer.humanDescription.human.Select(h => h.humanName));
            string[] required = HumanTrait.BoneName.Where((_, i) => HumanTrait.RequiredBone(i)).ToArray();
            Line($"Huesos humanoides asignados: {mapped.Count} de {HumanTrait.BoneCount}");
            Line($"Obligatorios sin asignar: {string.Join(", ", required.Where(r => !mapped.Contains(r)))}");
            foreach (HumanBone b in importer.humanDescription.human.Where(h => !h.boneName.Contains("Thumb") && !h.boneName.Contains("Index") && !h.boneName.Contains("Middle") && !h.boneName.Contains("Ring") && !h.boneName.Contains("Little")))
                Line($"  {b.humanName} -> {b.boneName}");

            var instance = (GameObject)Object.Instantiate(model);
            Transform[] bones = instance.GetComponentsInChildren<Transform>(true);
            Transform Find(string n) => bones.FirstOrDefault(t => t.name == n);
            Line($"Altura: cabeza {Find("Head").position.y:0.000} m, cadera {Find("Hips").position.y:0.000} m");
            Vector3 heel = Find("LeftFoot").position, toe = Find("LeftToes").position;
            Line($"Mira hacia +Z: {(toe.z > heel.z ? "sí" : "NO")} (tobillo z={heel.z:0.000}, dedos z={toe.z:0.000})");
            Line($"Mano izquierda en x={Find("LeftHand").position.x:0.000}: {(Find("LeftHand").position.x < 0 ? "lado correcto" : "LADO INVERTIDO")}");

            SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            int triangles = 0;
            foreach (SkinnedMeshRenderer s in skins)
            {
                triangles += s.sharedMesh.triangles.Length / 3;
                Line($"  Malla {s.name}: {s.sharedMesh.triangles.Length / 3} triángulos, {s.bones.Length} huesos, materiales: {string.Join(", ", s.sharedMaterials.Select(m => m != null ? m.name : "FALTA"))}");
            }
            Line($"Triángulos deformables: {triangles}");
            Transform medal = Find("Prota_Medallon");
            Line($"Medallón: {(medal != null ? $"hijo de {medal.parent.name}, renderer {(medal.GetComponent<Renderer>() != null ? "propio" : "FALTA")}" : "NO ENCONTRADO")}");

            // Mecanim: con todos los músculos a cero el modelo debe adoptar la T-Pose de referencia.
            var handler = new HumanPoseHandler(avatar, instance.transform);
            var pose = new HumanPose();
            handler.GetHumanPose(ref pose);
            pose.muscles = new float[HumanTrait.MuscleCount];
            handler.SetHumanPose(ref pose);
            Transform shoulder = Find("LeftUpperArm"), hand = Find("LeftHand");
            Vector3 arm = hand.position - shoulder.position;
            Line($"Pose de referencia: inclinación del brazo {Vector3.Angle(arm, new Vector3(arm.x, 0f, arm.z)):0.0}° respecto a la horizontal");

            // Mover un músculo debe mover el hueso: confirma que el Avatar gobierna el esqueleto.
            Quaternion before = Find("LeftLowerLeg").localRotation;
            int knee = System.Array.IndexOf(HumanTrait.MuscleName, "Left Lower Leg Stretch");
            pose.muscles[knee] = -1f;
            handler.SetHumanPose(ref pose);
            Line($"Músculo de rodilla izquierda: giro {Quaternion.Angle(before, Find("LeftLowerLeg").localRotation):0.0}°");
            handler.Dispose();
            Object.DestroyImmediate(instance);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, log.ToString());
        }
    }
}
