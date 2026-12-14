using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Jardines;
using HuellasDeLuz.Player;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static HuellasDeLuz.Jardines.MundoJardines;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Construye la escena del Mundo 4, Los Jardines de las Almas: relieve, flora, agua, objetos de los acertijos A0–A2,
    /// almas, atmósfera, luz, cielo, protagonista y cámara. Menú: Huellas de Luz → Mundo 4 → Construir Los Jardines.
    /// No toca Bahía, El Rescoldo, Las Ruinas ni los sistemas globales; la escena no se añade a la lista de compilación.
    /// </summary>
    public static class JardinesBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/" + Escena + ".unity";
        const string Mats = "Assets/03_Materials/Jardines";
        const string Mallas = "Assets/04_Models/Jardines";
        const string ProfilePath = "Assets/Settings/Jardines_VolumeProfile.asset";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        const string Inventario = "Docs/Mundo4/INVENTARIO_TECNICO.md";

        [MenuItem("Huellas de Luz/Mundo 4/Construir Los Jardines de las Almas")]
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
                Debug.LogError("JARDINES fallo de construcción: " + e);
                EditorApplication.Exit(1);
            }
        }

        static readonly StringBuilder informe = new StringBuilder();

        public static void Build()
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            informe.Clear();
            AssetDatabase.Refresh();
            foreach (string d in new[] { Mats, Mallas, "Docs/Mundo4" })
                Directory.CreateDirectory(d);
            Materiales();
            Obra.Registro.Clear();
            Obra.ReiniciarHalos();
            Obra.TriangulosTotales = 0;

            void Paso(string que) => Debug.Log($"JARDINES {que} ({reloj.Elapsed.TotalSeconds:0.0} s)");

            LuzSol.Reiniciar();
            Flora.Planear();
            Paso($"plan de la flora: {Flora.Arboles.Count} árboles");
            LuzSol.Relieve();
            Paso("luz del sol que llega al suelo");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var raiz = new GameObject("Jardines_de_las_Almas").transform;
            var zonas = new Dictionary<string, Obra>();
            foreach (string id in new[] { "Z1_Bosque", "Z2_Sendero", "Z3_Canon", "Z4_Corazon" })
                zonas[id] = new Obra(id, raiz, Mallas);
            var entorno = new Obra("Z0_Entorno", raiz, Mallas);

            Terreno.Construir(zonas, entorno);
            Paso("relieve");
            Flora.Construir(zonas, entorno);
            Paso("flora");
            Agua.Construir(zonas);
            Paso("agua");
            Acertijos.A0(zonas["Z2_Sendero"]);
            Acertijos.A1(zonas["Z3_Canon"]);
            Acertijos.A2(zonas["Z4_Corazon"]);
            Acertijos.Puente(zonas["Z2_Sendero"]);
            Acertijos.Arco(zonas["Z3_Canon"]);
            Barreras(zonas);
            Paso("acertijos y estructuras");
            Personajes.Construir(zonas);
            Ambiente.Construir(zonas, entorno);
            Paso("almas y atmósfera");
            Puntos(zonas);

            foreach (Obra o in zonas.Values)
            {
                o.GuardarMallas();
                Limpiar(o.Raiz);
            }
            entorno.GuardarMallas();
            Limpiar(entorno.Raiz);

            // Protagonista, cámara y sistemas.
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Vector3 llegada = Suelo(Llegada) + Vector3.up * 0.1f;
            PlayerController player = BuildPlayer(actions, llegada, Quaternion.identity);
            Camera cam = BuildCamera(actions, player.transform.Find("CameraTarget"));

            var sistemas = new GameObject("Sistemas").transform;
            var atmo = new GameObject("Atmosfera").AddComponent<AtmosferaJardines>();
            atmo.transform.SetParent(sistemas, false);
            Light sol = Luces(sistemas);
            atmo.sol = sol;
            atmo.protagonista = player.transform;
            atmo.puntoDeVista = cam.transform;
            new GameObject("Cursor").AddComponent<CursorLock>().transform.SetParent(sistemas, false);

            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/M_Jardines_Cielo.mat");
            RenderSettings.sun = sol;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            var volumen = new GameObject("Volumen").AddComponent<Volume>();
            volumen.transform.SetParent(sistemas, false);
            volumen.isGlobal = true;
            volumen.sharedProfile = Perfil();
            atmo.Publicar();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            informe.Insert(0, $"Árboles: {Flora.Arboles.Count}. Triángulos totales: {Obra.TriangulosTotales / 1000}k.\n");
            foreach (string r in Obra.Registro) informe.AppendLine(r);
            EscribirInventario(raiz);
            Debug.Log($"JARDINES escena guardada: {ScenePath} ({reloj.Elapsed.TotalSeconds:0} s)\n{informe}");
        }

        static void Limpiar(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform c = t.GetChild(i);
                if (c.GetComponents<Component>().Length == 1 && c.childCount == 0)
                    Object.DestroyImmediate(c.gameObject);
            }
        }

        // ---------------------------------------------------------------- barreras y puntos

        static void Barreras(Dictionary<string, Obra> z)
        {
            Obra z2 = z["Z2_Sendero"];
            for (float zz = 124f; zz < 214f; zz += 6f)
                Acertijos.Barrera(z2, $"Barrera_Mirador_{zz:0}", new Vector3(46.4f, 0, zz), new Vector3(46.4f, 0, zz + 6f), 2.6f, true);
            Obra z3 = z["Z3_Canon"];
            Acertijos.BarreraCornisa(z3, "CornisaEste", 1, 8, 1);
            // La subida al manantial se lee desde el fondo del cañón: una hilera de campanillas de luz.
            Acertijos.GuiaCornisa(z3, "CornisaEste", 1);
            Acertijos.BarreraCornisa(z3, "BajadaOeste", 1, 6, -1);
            Obra z4 = z["Z4_Corazon"];
            Acertijos.Barrera(z4, "Barrera_Promontorio_O", new Vector3(-17f, 0, 540f), new Vector3(-17f, 0, 565.5f), 2.6f, true);
            Acertijos.Barrera(z4, "Barrera_Promontorio_E", new Vector3(17f, 0, 540f), new Vector3(17f, 0, 565.5f), 2.6f, true);
            Acertijos.Barrera(z4, "Barrera_Promontorio_N", new Vector3(-17f, 0, 565.5f), new Vector3(17f, 0, 565.5f), 2.6f, true);
            Acertijos.Barrera(z4, "Barrera_Borde_O", new Vector3(-62f, 0, 549f), new Vector3(-17f, 0, 549f), 2.6f, true);
            Acertijos.Barrera(z4, "Barrera_Borde_E", new Vector3(17f, 0, 549f), new Vector3(62f, 0, 549f), 2.6f, true);
        }

        /// <summary>Puntos de control (checkpoints), la llegada y los encuadres de zona.</summary>
        static void Puntos(Dictionary<string, Obra> z)
        {
            var cps = new (string id, Vector3 p, Vector3 mira)[]
            {
                ("CP_Llegada", Suelo(0f, -38f), Suelo(-3f, -22f)),
                ("CP_Bosque", Suelo(-3.6f, 66f), Suelo(3f, 84f)),
                ("CP_Brote1", Suelo(-6f, 130f), Suelo(-3f, 141f)),
                ("CP_Arroyo", Suelo(3f, 196f), Suelo(2f, 203f)),
                ("CP_Desfiladero", Suelo(0f, 225f), Suelo(1.5f, 242f)),
                ("CP_Canon", Suelo(9f, 274f), Suelo(12f, 290f)),
                ("CP_Poza", Suelo(-3f, 360f), Suelo(-2.2f, 366.6f)),
                ("CP_Manantial", new Vector3(21f, CotaManantial, 408f), new Vector3(22.5f, CotaManantial, 418f)),
                ("CP_Balsa", new Vector3(-21.8f, CotaBalsa, 411f), new Vector3(-21.5f, CotaBalsa, 406f)),
                ("CP_Grieta", Suelo(1.2f, 437f), Suelo(0f, 450f)),
                ("CP_Corazon", Suelo(0f, 458f), Suelo(0f, 470f)),
                ("CP_Contemplacion", Suelo(0f, 556f), Suelo(0f, 561f)),
            };
            foreach (var c in cps)
            {
                Obra o = z[Terreno.ZonaDe(c.p.z)];
                o.PuntoSuelo("Checkpoints", c.id, new Vector3(c.p.x, Altura(c.p.x, c.p.z), c.p.z), c.mira);
            }
            z["Z1_Bosque"].PuntoSuelo("Puntos", "Llegada", Suelo(Llegada), Suelo(-3f, -22f));
            z["Z4_Corazon"].PuntoSuelo("Puntos", "Contemplacion", Suelo(Contemplacion), Suelo(0f, 640f));
            z["Z1_Bosque"].Punto("Camaras", "Z1_CAM_Llegada", Suelo(6f, -46f) + Vector3.up * 3.2f, Suelo(0f, -10f) + Vector3.up * 12f);
            z["Z2_Sendero"].Punto("Camaras", "Z2_CAM_Mirador", Suelo(38f, 160f) + Vector3.up * 2.5f, new Vector3(110f, -10f, 175f));
            z["Z3_Canon"].Punto("Camaras", "Z3_CAM_Entrada", Suelo(0f, 228f) + Vector3.up * 3f, Suelo(5f, 300f) + Vector3.up * 14f);
            z["Z4_Corazon"].Punto("Camaras", "Z4_CAM_Entrada", Suelo(0f, 452f) + Vector3.up * 3f, new Vector3(0f, 30f, 505f));
        }

        // ---------------------------------------------------------------- materiales

        static void Materiales()
        {
            var m = Obra.Materiales;
            m.Clear();
            Obra.ConSombra.Clear();
            Color perla = new Color(1f, 0.95f, 0.85f), oro = new Color(1f, 0.82f, 0.48f), turquesa = new Color(0.45f, 0.95f, 0.88f);
            m[MatJ.Suelo] = Material("M_Jardines_Suelo", "Huellas/Jardines/Suelo", ("_Roca", 0f), ("_Detalle", 1f), ("_Destellos", 0.6f), ("_Humedad", 0.15f), ("_Lejano", 0f));
            m[MatJ.Roca] = Material("M_Jardines_Roca", "Huellas/Jardines/Suelo", ("_Roca", 1f), ("_Detalle", 1f), ("_Destellos", 0.35f), ("_Humedad", 0.35f), ("_Lejano", 0f));
            m[MatJ.Lejos] = Material("M_Jardines_Lejos", "Huellas/Jardines/Suelo", ("_Roca", 0f), ("_Detalle", 0f), ("_Destellos", 0f), ("_Humedad", 0f), ("_Lejano", 1f));
            m[MatJ.Corteza] = Material("M_Jardines_Corteza", "Huellas/Jardines/Corteza", ("_Surcos", 0.6f), ("_Musgo", 0.7f), ("_Venas", 0f), ("_Encendido", 0f));
            m[MatJ.Madera] = Material("M_Jardines_Madera", "Huellas/Jardines/Corteza", ("_Surcos", 0.2f), ("_Musgo", 0.12f), ("_Venas", 0f), ("_Encendido", 0f));
            m[MatJ.Copa] = Material("M_Jardines_Copa", "Huellas/Jardines/Follaje", ("_Translucidez", 0.85f), ("_Emision", 1f), ("_Balanceo", 1f), ("_Apartar", 0f), ("_Crece", 0f), ("_Crecimiento", 1f), ("_Lejania", 0f));
            m[MatJ.Planta] = Material("M_Jardines_Planta", "Huellas/Jardines/Follaje", ("_Translucidez", 0.7f), ("_Emision", 1f), ("_Balanceo", 1f), ("_Apartar", 1f), ("_Crece", 0f), ("_Crecimiento", 1f), ("_Lejania", 80f));
            m[MatJ.Flor] = Material("M_Jardines_Flor", "Huellas/Jardines/Follaje", ("_Translucidez", 0.6f), ("_Emision", 1.4f), ("_Balanceo", 1f), ("_Apartar", 1f), ("_Crece", 0f), ("_Crecimiento", 1f), ("_Lejania", 60f));
            m[MatJ.Luz] = Material("M_Jardines_Luz", "Huellas/Jardines/Luz", ("_Color", perla), ("_Intensidad", 2.5f), ("_Encendido", 1f), ("_Avance", 1f), ("_Latido", 0.2f));
            m[MatJ.Agua] = Material("M_Jardines_Agua", "Huellas/Jardines/Agua", ("_Cascada", 0f), ("_Llenado", 1f), ("_Presencia", 1f), ("_Velocidad", 0.5f), ("_Repeticion", 10f));
            m[MatJ.Cascada] = Material("M_Jardines_Cascada", "Huellas/Jardines/Agua", ("_Cascada", 1f), ("_Llenado", 1f), ("_Presencia", 1f), ("_Repeticion", 6f), ("_Velocidad", 1.4f), ("_Opacidad", 0.85f));
            m[MatJ.Niebla] = Material("M_Jardines_Niebla", "Huellas/Jardines/Velo", ("_Modo", 0f), ("_Color", new Color(0.66f, 0.76f, 0.68f)), ("_Fuerza", 0.5f), ("_Escala", 0.03f), ("_Cerca", 14f), ("_Suave", 5f), ("_Presencia", 1f));
            m[MatJ.Rayo] = Material("M_Jardines_Rayo", "Huellas/Jardines/Velo", ("_Modo", 1f), ("_Color", new Color(1f, 0.88f, 0.62f)), ("_Fuerza", 1f), ("_Cerca", 6f), ("_Suave", 3f), ("_Presencia", 1f));
            m[MatJ.Alma] = Material("M_Jardines_Alma", "Huellas/Jardines/Alma");
            foreach (MatJ k in new[] { MatJ.Suelo, MatJ.Roca, MatJ.Corteza, MatJ.Madera, MatJ.Alma })
                Obra.ConSombra.Add(m[k]);

            MatsAcertijo.Crece = Material("M_Jardines_Crece", "Huellas/Jardines/Follaje", ("_Translucidez", 0.8f), ("_Emision", 1f), ("_Balanceo", 0.8f), ("_Apartar", 0.5f), ("_Crece", 1f), ("_Crecimiento", 0f), ("_Lejania", 0f));
            MatsAcertijo.CreceFlor = Material("M_Jardines_CreceFlor", "Huellas/Jardines/Follaje", ("_Translucidez", 0.7f), ("_Emision", 2f), ("_Balanceo", 0.8f), ("_Apartar", 0.5f), ("_Crece", 1f), ("_Crecimiento", 0f), ("_Lejania", 0f));
            MatsAcertijo.LuzDormida = Material("M_Jardines_LuzDormida", "Huellas/Jardines/Luz", ("_Color", oro), ("_Intensidad", 3f), ("_Encendido", 0f), ("_Apagado", 0.2f), ("_Avance", 1f), ("_Latido", 0.6f));
            MatsAcertijo.Hilo = Material("M_Jardines_Hilo", "Huellas/Jardines/Luz", ("_Base", new Color(0.06f, 0.045f, 0.03f)), ("_Color", oro), ("_Intensidad", 3.2f), ("_Encendido", 1f), ("_Apagado", 0.04f), ("_Avance", 0f), ("_Latido", 0.25f));
            MatsAcertijo.Nucleo = Material("M_Jardines_Nucleo", "Huellas/Jardines/Luz", ("_Color", turquesa), ("_Intensidad", 3f), ("_Encendido", 0f), ("_Apagado", 0.15f), ("_Avance", 1f), ("_Latido", 0.5f));
            MatsAcertijo.Semilla = Material("M_Jardines_Semilla", "Huellas/Jardines/Luz", ("_Color", oro), ("_Intensidad", 3.4f), ("_Encendido", 0f), ("_Apagado", 0.25f), ("_Avance", 1f), ("_Latido", 0.7f));
            MatsAcertijo.CortezaViva = Material("M_Jardines_CortezaViva", "Huellas/Jardines/Corteza", ("_Surcos", 0.75f), ("_Musgo", 0.8f), ("_Venas", 1f), ("_Encendido", 0f), ("_ColorVenas", oro));
            MatsAcertijo.RayoA2 = Material("M_Jardines_RayoA2", "Huellas/Jardines/Velo", ("_Modo", 1f), ("_Color", new Color(1f, 0.86f, 0.58f)), ("_Fuerza", 1.3f), ("_Cerca", 6f), ("_Suave", 3f), ("_Presencia", 0f));
            Agua.MatA1Agua = Material("M_Jardines_A1_Agua", "Huellas/Jardines/Agua", ("_Cascada", 0f), ("_Llenado", 0f), ("_Presencia", 1f), ("_Velocidad", 0.6f), ("_Repeticion", 10f));
            Agua.MatA1Cascada = Material("M_Jardines_A1_Cascada", "Huellas/Jardines/Agua", ("_Cascada", 1f), ("_Llenado", 1f), ("_Presencia", 0f), ("_Repeticion", 6f), ("_Velocidad", 1.4f), ("_Opacidad", 0.85f));
            Obra.ConSombra.Add(MatsAcertijo.CortezaViva);

            Obra.MatHalo = Material("M_Jardines_Halo", "Huellas/Jardines/Halo", ("_Color", Color.white), ("_Fuerza", 0.8f), ("_Billboard", 1f), ("_Encendido", 1f));
            Ambiente.MatParticula = Material("M_Jardines_Particula", "Huellas/Jardines/Halo", ("_Color", Color.white), ("_Fuerza", 1.4f), ("_Billboard", 0f), ("_Encendido", 1f));
            Ambiente.MatHojaCae = Material("M_Jardines_HojaCae", "Huellas/Jardines/Follaje", ("_Translucidez", 0.9f), ("_Emision", 0f), ("_Balanceo", 0f), ("_Apartar", 0f), ("_Crece", 0f), ("_Crecimiento", 1f), ("_Lejania", 0f));
            Obra.CarpetaMateriales = Mats;
            Obra.QuadHalo = QuadHalo();
            Ambiente.MallaHoja = Hoja();
            Material("M_Jardines_Cielo", "Huellas/Jardines/Cielo",
                ("_Cenit", new Color(0.30f, 0.52f, 0.78f)), ("_Medio", new Color(0.52f, 0.70f, 0.86f)), ("_Horizonte", new Color(0.84f, 0.88f, 0.80f)),
                ("_Sol", new Color(1f, 0.88f, 0.62f)), ("_FuerzaSol", 1.2f), ("_Nubes", 0.5f));
            AssetDatabase.SaveAssets();
        }

        static Mesh QuadHalo()
        {
            string ruta = $"{Mallas}/Jardines_QuadHalo.asset";
            var q = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (q != null)
                return q;
            q = new Mesh { name = "Jardines_QuadHalo" };
            q.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            q.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            q.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            q.RecalculateNormals();
            q.bounds = new Bounds(Vector3.zero, Vector3.one * 1.5f);
            AssetDatabase.CreateAsset(q, ruta);
            return q;
        }

        static Mesh Hoja()
        {
            string ruta = $"{Mallas}/Jardines_Hoja.asset";
            var q = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (q != null)
                return q;
            q = new Mesh { name = "Jardines_Hoja" };
            q.vertices = new[] { new Vector3(0, 0, -0.5f), new Vector3(0.28f, 0.04f, 0f), new Vector3(0, 0, 0.5f), new Vector3(-0.28f, 0.04f, 0f) };
            q.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            q.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            q.SetUVs(1, new List<Vector4> { Vector4.zero, Vector4.zero, Vector4.zero, Vector4.zero });
            q.SetUVs(2, new List<Vector4> { new Vector4(0, 0, 0, -1), new Vector4(0, 0, 0, -1), new Vector4(0, 0, 0, -1), new Vector4(0, 0, 0, -1) });
            q.RecalculateNormals();
            q.RecalculateBounds();
            AssetDatabase.CreateAsset(q, ruta);
            return q;
        }

        static Material Material(string name, string shader, params (string prop, object value)[] props)
        {
            string path = $"{Mats}/{name}.mat";
            Shader s = Shader.Find(shader);
            if (s == null)
                throw new InvalidOperationException("JARDINES no compila el sombreador " + shader);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = s;
            foreach ((string prop, object value) in props)
            {
                if (!m.HasProperty(prop))
                {
                    Debug.LogWarning($"JARDINES el sombreador {shader} no tiene {prop}");
                    continue;
                }
                switch (value)
                {
                    case float f: m.SetFloat(prop, f); break;
                    case Color c: m.SetColor(prop, c); break;
                    case Texture t: m.SetTexture(prop, t); break;
                }
            }
            m.enableInstancing = false;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- luz y posproceso

        static Light Luces(Transform sistemas)
        {
            // Sol dorado y bajo, del norte: ella camina hacia la luz durante todo el mundo.
            var sol = new GameObject("Sol").AddComponent<Light>();
            sol.transform.SetParent(sistemas, false);
            sol.type = LightType.Directional;
            sol.transform.rotation = Quaternion.LookRotation(-LuzSol.HaciaLaLuz);
            sol.color = new Color(1f, 0.89f, 0.72f);
            sol.intensity = 1.75f;
            sol.shadows = LightShadows.Soft;
            sol.shadowStrength = 0.8f;
            sol.shadowBias = 0.06f;
            sol.shadowNormalBias = 0.45f;
            return sol;
        }

        static VolumeProfile Perfil()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.80f));
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.2f);
            color.contrast.Override(12f);
            color.saturation.Override(6f);
            color.colorFilter.Override(new Color(1f, 0.985f, 0.95f));
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.05f, 0.09f, 0.05f));
            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.6f);
            foreach (VolumeComponent c in profile.components)
                AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---------------------------------------------------------------- protagonista y cámara (mismo patrón que el Mundo 3)

        static PlayerController BuildPlayer(InputActionAsset actions, Vector3 spawn, Quaternion giro)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("JARDINES falta el prefab de la protagonista: " + PersonajeSetup.PrefabPath);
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
            lens.FieldOfView = 54f;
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
            orbital.VerticalAxis.Value = 6f;
            orbital.VerticalAxis.Center = 6f;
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
                    Debug.LogError($"JARDINES no existe el campo {name} en {target.GetType().Name}");
                    continue;
                }
                if (value is Object o)
                    p.objectReferenceValue = o;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- inventario

        static string Ruta(Transform t)
        {
            var partes = new List<string>();
            for (Transform c = t; c != null; c = c.parent) partes.Add(c.name);
            partes.Reverse();
            return string.Join("/", partes);
        }

        static string F(Vector3 v) => $"({v.x:0.#}, {v.y:0.#}, {v.z:0.#})";

        static void EscribirInventario(Transform raiz)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Mundo 4 — Los Jardines de las Almas: inventario técnico");
            sb.AppendLine();
            sb.AppendLine("> Generado por `JardinesBuilder` (Huellas de Luz → Mundo 4 → Construir) a partir de la escena real. No editar a mano.");
            sb.AppendLine();
            sb.AppendLine($"Escena: `{ScenePath}` (no añadida a Build Settings). Mallas: `{Mallas}/<Zona>_Mallas.asset`. Materiales: `{Mats}`.");
            sb.AppendLine();
            sb.AppendLine("```");
            sb.Append(informe);
            sb.AppendLine("```");
            sb.AppendLine();
            foreach (Transform zona in raiz)
            {
                sb.AppendLine($"## {zona.name}");
                sb.AppendLine();
                sb.AppendLine("| Grupo | Objeto | Posición | Activo | Hijos |");
                sb.AppendLine("|---|---|---|---|---|");
                foreach (string g in new[] { "Acertijos", "Agua/A1", "Personajes", "Checkpoints", "Puntos", "Camaras" })
                {
                    Transform t = zona.Find(g);
                    if (t == null) continue;
                    foreach (Transform c in t)
                    {
                        if (g == "Acertijos" && c.name.StartsWith("COL_")) continue;
                        var hijos = new List<string>();
                        foreach (Transform h in c) hijos.Add(h.name);
                        sb.AppendLine($"| {g} | `{c.name}` | {F(c.position)} | {(c.gameObject.activeSelf ? "sí" : "no")} | {string.Join(", ", hijos)} |");
                    }
                }
                int n = 0;
                foreach (Transform g in zona) n += g.childCount;
                sb.AppendLine();
                sb.AppendLine($"Objetos en la zona: {n}.");
                sb.AppendLine();
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Inventario));
            File.WriteAllText(Inventario, sb.ToString(), new UTF8Encoding(false));
        }
    }
}
