using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuellasDeLuz.EditorTools.Reino;
using HuellasDeLuz.Intro;
using HuellasDeLuz.Reino;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.EditorTools.Intro
{
    /// <summary>
    /// Construye la escena de la introducción (Assets/00_Scenes/Intro_Historia.unity): decorados, luz, cielo, posproceso,
    /// la protagonista viva (el modelo del juego con la textura de Tools/Intro/textura_protagonista_viva.py), la perrita
    /// del Reino con su collar, la cámara y el director (IntroHistoria) con la música Intro1/Intro2 y el mar.
    /// Añade la escena a Build Settings justo después del menú. No toca Bahía, El Rescoldo ni Las Ruinas.
    /// Menú: Huellas de Luz → Introducción → Construir la introducción.
    /// </summary>
    public static class IntroBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/" + IntroHistoria.Escena + ".unity";
        const string Mats = "Assets/03_Materials/Intro";
        const string Mallas = "Assets/04_Models/Intro";
        const string ProfilePath = "Assets/Settings/Intro_VolumeProfile.asset";
        const string TexturaViva = "Assets/Personaje/Intro/T_Personaje_Viva_BaseColor.png";
        const string MaterialViva = "Assets/Personaje/Materiales/M_Personaje_Viva.mat";
        const string Musica1 = "Assets/05_Audio/Background songs/Intro1.mp3";
        const string Musica2 = "Assets/05_Audio/Background songs/Intro2.mp3";
        const string Mar = "Assets/05_Audio/Intro/Amb_Mar.wav";

        [MenuItem("Huellas de Luz/Introducción/Construir la introducción")]
        static void ConstruirDesdeMenu()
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
                Debug.LogError("INTRO fallo de construcción: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            AssetDatabase.Refresh();
            foreach (string d in new[] { Mats, Mallas, "Assets/Personaje/Intro" })
                Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            Materiales();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var raiz = new GameObject("Introduccion").transform;

            var oPradera = new Obra("Intro_Pradera", raiz, Mallas);
            Transform pradera = IntroDecorados.Pradera(oPradera, Decorado.Pradera, out GameObject lucesPradera);
            oPradera.GuardarMallas();
            var oCasa = new Obra("Intro_Habitacion", raiz, Mallas);
            Transform habitacion = IntroDecorados.Habitacion(oCasa, Decorado.Habitacion, out GameObject lucesTarde, out GameObject lucesNoche);
            oCasa.GuardarMallas();
            var oClinica = new Obra("Intro_Clinica", raiz, Mallas);
            Transform clinica = IntroDecorados.Clinica(oClinica, Decorado.Clinica, out GameObject lucesClinica);
            oClinica.GuardarMallas();

            var oReparto = new Obra("Intro_Reparto", raiz, Mallas);
            Transform protagonista = Protagonista(oReparto.Grupo("Personajes"));
            PerritoReino perrita = Perrita(oReparto, out GameObject collarPerrita);
            GameObject collarEnMano = IntroDecorados.Collar(oReparto, "Personajes", "Collar_EnMano", 0.075f);
            collarEnMano.SetActive(false);
            oReparto.GuardarMallas();

            Light sol = Sol();
            Camera camara = Camara();
            Volume volumen = Volumen();

            var director = new GameObject("IntroHistoria").AddComponent<IntroHistoria>();
            Asignar(director,
                ("camara", camara), ("sol", sol), ("volumen", volumen),
                ("cieloDia", Cielo("M_Intro_Cielo_Dia", new Color(0.60f, 0.55f, 0.78f), new Color(0.55f, 0.46f, 0.46f), 0.8f, 1.25f, 2)),
                ("cieloAtardecer", Cielo("M_Intro_Cielo_Atardecer", new Color(0.56f, 0.46f, 0.66f), new Color(0.40f, 0.34f, 0.38f), 1.25f, 0.95f, 2)),
                ("cieloNoche", Cielo("M_Intro_Cielo_Noche", new Color(0.22f, 0.28f, 0.55f), new Color(0.04f, 0.05f, 0.09f), 0.6f, 0.16f, 0)),
                ("pradera", pradera), ("habitacion", habitacion), ("clinica", clinica),
                ("lucesTarde", lucesTarde), ("lucesNoche", lucesNoche), ("lucesClinica", lucesClinica), ("lucesPradera", lucesPradera),
                ("protagonista", protagonista), ("perrita", perrita), ("collarPerrita", collarPerrita), ("collarEnMano", collarEnMano),
                ("musicaFeliz", Audio(Musica1)), ("musicaTriste", Audio(Musica2)), ("sonidoMar", Audio(Mar)));

            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/M_Intro_Cielo_Dia.mat");
            RenderSettings.sun = sol;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Lightmapping.lightingSettings = Iluminacion();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AnadirABuild();
            AssetDatabase.SaveAssets();
            Debug.Log("INTRO escena construida: " + ScenePath + " · " + string.Join(" · ", Obra.Registro));
        }

        // ---------------------------------------------------------------- materiales

        static void Materiales()
        {
            Shader vivo = Shader.Find("Huellas/Intro/Vivo"), luz = Shader.Find("Huellas/Intro/Luz");
            if (vivo == null || luz == null)
                throw new InvalidOperationException("INTRO faltan los sombreadores Huellas/Intro/Vivo o Huellas/Intro/Luz");
            IntroDecorados.Vivo = Mat("M_Intro_Vivo", vivo, ("_Contorno", 0.18f), ("_Envoltura", 0.35f), ("_Cull", 2f));
            IntroDecorados.Doble = Mat("M_Intro_DobleCara", vivo, ("_Contorno", 0.1f), ("_Envoltura", 0.5f), ("_Translucidez", 0.6f), ("_Balanceo", 1f), ("_Cull", 0f));
            IntroDecorados.Hierba = Mat("M_Intro_Hierba", vivo, ("_Contorno", 0.05f), ("_Envoltura", 0.55f), ("_Translucidez", 0.9f), ("_Balanceo", 1f), ("_Cull", 0f));
            IntroDecorados.Copa = Mat("M_Intro_Copa", vivo, ("_Contorno", 0.15f), ("_Envoltura", 0.6f), ("_Translucidez", 0.5f), ("_Balanceo", 1f), ("_Cull", 2f));
            IntroDecorados.Haz = Mat("M_Intro_Haz", luz, ("_Modo", 0f), ("_Fuerza", 0.2f));
            IntroDecorados.Mota = Mat("M_Intro_Mota", luz, ("_Modo", 1f), ("_Fuerza", 1.4f));
            // La perrita: el mismo modelo del Reino, con pelaje vivo (sin el contorno de luz de las almas, solo un borde cálido).
            Material pelaje = Mat("M_Intro_Pelaje", vivo, ("_Contorno", 0.32f), ("_Envoltura", 0.5f), ("_Emision", 1.2f), ("_Cull", 2f));
            pelaje.SetColor("_ColorContorno", new Color(1f, 0.86f, 0.66f));
            Obra.Materiales[MatR.Pelaje] = pelaje;
            Obra.ConSombra.Clear();
            foreach (Material m in new[] { IntroDecorados.Vivo, IntroDecorados.Copa, pelaje })
                Obra.ConSombra.Add(m);
            Obra.Registro.Clear();

            // La protagonista viva: el material del juego con la textura de color viva.
            var ti = (TextureImporter)AssetImporter.GetAtPath(TexturaViva);
            if (ti == null)
                throw new InvalidOperationException("INTRO falta " + TexturaViva + " (python Tools/Intro/textura_protagonista_viva.py)");
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 4096;
            ti.SaveAndReimport();
            var original = AssetDatabase.LoadAssetAtPath<Material>(PersonajeSetup.MaterialPath);
            var viva = AssetDatabase.LoadAssetAtPath<Material>(MaterialViva);
            if (viva == null)
            {
                viva = new Material(original) { name = "M_Personaje_Viva" };
                AssetDatabase.CreateAsset(viva, MaterialViva);
            }
            else
                viva.CopyPropertiesFromMaterial(original);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturaViva);
            viva.SetTexture("_BaseMap", tex);
            if (viva.HasProperty("_MainTex")) viva.SetTexture("_MainTex", tex);
            EditorUtility.SetDirty(viva);
            AssetDatabase.SaveAssets();
        }

        static Material Mat(string nombre, Shader shader, params (string, float)[] valores)
        {
            string ruta = $"{Mats}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(shader) { name = nombre };
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            foreach (var (k, v) in valores) m.SetFloat(k, v);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Guarda un material creado por los decorados (los haces de luz, cada uno con su color).</summary>
        public static void GuardarMaterial(Material m)
        {
            string ruta = $"{Mats}/{m.name}.mat";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(m, ruta);
        }

        static Material Cielo(string nombre, Color tinte, Color suelo, float atmosfera, float exposicion, int disco)
        {
            Shader s = Shader.Find("Skybox/Procedural");
            string ruta = $"{Mats}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(s) { name = nombre };
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.SetFloat("_SunDisk", disco);
            m.SetFloat("_SunSize", 0.045f);
            m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", atmosfera);
            m.SetColor("_SkyTint", tinte);
            m.SetColor("_GroundColor", suelo);
            m.SetFloat("_Exposure", exposicion);
            EditorUtility.SetDirty(m);
            return m;
        }

        static AudioClip Audio(string ruta)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
            if (clip == null) Debug.LogWarning("INTRO falta el audio " + ruta);
            return clip;
        }

        static LightingSettings Iluminacion()
        {
            const string ruta = "Assets/Settings/Intro_Iluminacion.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(ruta);
            if (ls == null)
            {
                ls = new LightingSettings { name = "Intro_Iluminacion" };
                AssetDatabase.CreateAsset(ls, ruta);
            }
            ls.bakedGI = false;
            ls.realtimeGI = false;
            ls.autoGenerate = false;
            return ls;
        }

        // ---------------------------------------------------------------- reparto

        /// <summary>La protagonista viva: el FBX del juego, su Animator (AC_Protagonista), la textura viva y la caricia (CariciaIntro).</summary>
        static Transform Protagonista(Transform padre)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.ModeloPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.PrefabPath);
            var controlador = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PersonajeSetup.ControllerPath);
            var viva = AssetDatabase.LoadAssetAtPath<Material>(MaterialViva);
            if (fbx == null || prefab == null || controlador == null)
                throw new InvalidOperationException("INTRO falta el modelo, el prefab o el Animator de la protagonista");
            Transform modeloPrefab = prefab.transform.Find("Modelo");
            Vector3 escala = modeloPrefab != null ? modeloPrefab.localScale : Vector3.one * (PersonajeSetup.Altura / 1.09f);

            var raiz = new GameObject("Protagonista_Viva").transform;
            raiz.SetParent(padre, false);
            raiz.position = Decorado.Pradera;
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            modelo.name = "Modelo";
            modelo.transform.SetParent(raiz, false);
            modelo.transform.localScale = escala;
            var animator = modelo.GetComponent<Animator>();
            if (animator == null) animator = modelo.AddComponent<Animator>();
            animator.runtimeAnimatorController = controlador;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = viva;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
            }
            raiz.gameObject.AddComponent<CariciaIntro>();
            return raiz;
        }

        /// <summary>La perrita del Reino (misma raza, mismas piezas y animación) con su collar al cuello.</summary>
        static PerritoReino Perrita(Obra o, out GameObject collar)
        {
            Perros.Raza r = Perros.Perrita;
            PerritoReino perrita = Perros.Construir(o, "Personajes", "Perrita", r, Vector3.zero, 0f, 7);
            perrita.modo = PerritoReino.Modo.Guion;
            perrita.alturaPropia = true;
            perrita.curiosidad = 1f;
            foreach (Renderer rr in perrita.GetComponentsInChildren<Renderer>())
                rr.shadowCastingMode = ShadowCastingMode.On;

            // El cuello, con las mismas proporciones que usa ReinoPerros (el perro se construye en el origen mirando a +z).
            float t = r.Tam, rb = 0.15f * t * r.Pelo, lb = 0.27f * t * r.Largo, L = 0.34f * t * r.Patas, H = L + rb * 0.75f;
            float hr = 0.12f * t * r.Cabeza * (r.Pelo > 1.15f ? 1.08f : 1f);
            Vector3 cuello = new Vector3(0f, H + rb * 0.55f, lb * 0.85f);
            Vector3 cc = cuello + new Vector3(0f, hr * 0.95f, hr * 0.7f);
            Vector3 n0 = cuello + new Vector3(0f, -rb * 0.35f, -rb * 0.3f), n1 = Vector3.Lerp(cuello, cc, 0.5f);
            Vector3 centro = Vector3.Lerp(n0, n1, 0.42f);
            float radio = Mathf.Lerp(rb * 0.78f, hr * 0.8f, 0.42f) + 0.006f;
            collar = IntroDecorados.Collar(o, "Personajes", "Collar_Perrita", radio);
            Transform cuerpo = perrita.transform.Find("Cuerpo");
            collar.transform.SetPositionAndRotation(centro, Quaternion.FromToRotation(Vector3.up, (n1 - n0).normalized));
            collar.transform.SetParent(cuerpo != null ? cuerpo : perrita.transform, true);
            perrita.transform.position = Decorado.Pradera + new Vector3(1.2f, 0f, 13f);
            return perrita;
        }

        // ---------------------------------------------------------------- luz, cámara y posproceso

        static Light Sol()
        {
            var go = new GameObject("Sol");
            go.transform.rotation = Quaternion.Euler(13f, 185f, 0f);
            var sol = go.AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.color = new Color(1f, 0.82f, 0.62f);
            sol.intensity = 1.55f;
            sol.shadows = LightShadows.Soft;
            sol.shadowStrength = 0.85f;
            sol.shadowBias = 0.04f;
            sol.shadowNormalBias = 0.3f;
            return sol;
        }

        static Camera Camara()
        {
            var go = new GameObject("Camara_Intro") { tag = "MainCamera" };
            go.transform.SetPositionAndRotation(Decorado.Pradera + new Vector3(-3.1f, 1.05f, -2.5f), Quaternion.Euler(4f, 8f, 0f));
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 700f;
            cam.fieldOfView = 38f;
            go.AddComponent<AudioListener>();
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.Medium;
            data.requiresDepthTexture = true;
            return cam;
        }

        static Volume Volumen()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.82f));
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.1f);
            color.contrast.Override(6f);
            color.saturation.Override(6f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.94f));
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.1f, 0.06f, 0.1f));
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.5f);
            DepthOfField dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(8f);
            dof.gaussianEnd.Override(26f);
            dof.gaussianMaxRadius.Override(1.1f);
            FilmGrain grano = profile.Add<FilmGrain>(true);
            grano.type.Override(FilmGrainLookup.Thin1);
            grano.intensity.Override(0.14f);
            foreach (VolumeComponent c in profile.components)
                AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Posproceso");
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = profile;
            return v;
        }

        // ---------------------------------------------------------------- utilidades

        static void Asignar(UnityEngine.Object objetivo, params (string campo, UnityEngine.Object valor)[] valores)
        {
            var so = new SerializedObject(objetivo);
            foreach (var (campo, valor) in valores)
            {
                SerializedProperty p = so.FindProperty(campo);
                if (p == null)
                    throw new InvalidOperationException("INTRO el director no tiene el campo " + campo);
                p.objectReferenceValue = valor;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>La introducción va justo después del menú en Build Settings (sin tocar el resto de escenas).</summary>
        static void AnadirABuild()
        {
            var escenas = EditorBuildSettings.scenes.ToList();
            if (escenas.Any(s => s.path == ScenePath))
                return;
            int menu = escenas.FindIndex(s => s.path.EndsWith("/Menu_Principal.unity"));
            escenas.Insert(menu >= 0 ? menu + 1 : 0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = escenas.ToArray();
        }
    }
}
