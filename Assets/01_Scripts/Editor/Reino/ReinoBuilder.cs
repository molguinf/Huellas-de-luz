using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Reino;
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
using static HuellasDeLuz.Reino.MundoReino;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>
    /// Construye la escena del Mundo 6, El Reino de los Perritos: islas sobre el mar de nubes, el Gran Puente de la Luz,
    /// flora, agua, arquitectura blanca, objetos de los acertijos A0–A2, perritos, la perrita del reencuentro, nubes,
    /// luz del amanecer, cielo, protagonista y cámara. Menú: Huellas de Luz → Mundo 6 → Construir El Reino de los Perritos.
    /// No toca Bahía, El Rescoldo, Las Ruinas, Los Jardines ni los sistemas globales; la escena no se añade a Build Settings.
    /// </summary>
    public static class ReinoBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/" + Escena + ".unity";
        const string Mats = "Assets/03_Materials/Reino";
        const string Mallas = "Assets/04_Models/Reino";
        const string ProfilePath = "Assets/Settings/Reino_VolumeProfile.asset";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        const string Inventario = "Docs/Mundo6/INVENTARIO_TECNICO.md";

        [MenuItem("Huellas de Luz/Mundo 6/Construir El Reino de los Perritos")]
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
                Debug.LogError("REINO fallo de construcción: " + e);
                EditorApplication.Exit(1);
            }
        }

        static readonly StringBuilder informe = new StringBuilder();

        public static void Build()
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            informe.Clear();
            AssetDatabase.Refresh();
            foreach (string d in new[] { Mats, Mallas, "Docs/Mundo6" })
                Directory.CreateDirectory(d);
            Materiales();
            Obra.Registro.Clear();
            Obra.ReiniciarHalos();
            Obra.TriangulosTotales = 0;

            void Paso(string que) => Debug.Log($"REINO {que} ({reloj.Elapsed.TotalSeconds:0.0} s)");

            LuzSol.Reiniciar();
            Flora.Planear();
            Paso($"plan de la flora: {Flora.Arboles.Count} árboles");
            LuzSol.Relieve();
            Paso("luz del sol que llega al suelo");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var raiz = new GameObject("Reino_de_los_Perritos").transform;
            var zonas = new Dictionary<string, Obra>();
            foreach (string id in new[] { "Z1_Puente", "Z2_Praderas", "Z3_Valle", "Z4_Jardin", "Z5_Prado" })
                zonas[id] = new Obra(id, raiz, Mallas);
            var entorno = new Obra("Z0_Entorno", raiz, Mallas);
            Obra z1 = zonas["Z1_Puente"], z2 = zonas["Z2_Praderas"], z3 = zonas["Z3_Valle"], z4 = zonas["Z4_Jardin"], z5 = zonas["Z5_Prado"];

            Terreno.Construir(zonas, entorno);
            Paso("relieve");
            Flora.Construir(zonas, entorno);
            Paso("flora");
            Agua.Construir(zonas);
            Paso("agua");
            Arquitectura.PlazaLlegada(z1);
            Arquitectura.GranPuente(z1);
            Paso("el Gran Puente");
            Acertijos.A0(z1);
            Sendero pr = SenderoPorId("Praderas");
            Arquitectura.Puentecillo(z2, "Puentecillo_Arroyo", pr.P[7] + Vector3.back * 0.6f, pr.P[8] + Vector3.forward * 0.6f, 2.8f);
            Arquitectura.Templete(z2, "Cenador_Colina", ColinaOeste, 3.2f, 6, 4.2f);
            Arquitectura.Mirador(z2, "Mirador_Colina", ColinaEste, 5f, 0f, 190f);
            Arquitectura.FarolasSendero(z2, "Praderas", "Praderas", 32f, 20f);
            Acertijos.A1(z3);
            Sendero te = SenderoPorId("Terraza"), or = SenderoPorId("Orilla");
            Arquitectura.Puentecillo(z3, "Puentecillo_Terraza", te.P[1] + (te.P[1] - te.P[2]).normalized * 0.6f, te.P[2] + (te.P[2] - te.P[1]).normalized * 0.6f, 2.6f);
            Arquitectura.Puentecillo(z3, "Puentecillo_Orilla", or.P[2] + (or.P[2] - or.P[3]).normalized * 0.6f, or.P[3] + (or.P[3] - or.P[2]).normalized * 0.6f, 2.4f);
            Arquitectura.FarolasSendero(z3, "Valle", "Valle", 30f, 12f);
            Acertijos.A2(z4);
            Arquitectura.FarolasSendero(z5, "Istmo", "Istmo", 24f, 30f, 120f);
            Acertijos.Claro(z5);
            Arquitectura.Santuario(entorno);
            Paso("acertijos y arquitectura");
            Arquitectura.BarrerasBorde(zonas);
            Perros.Construir(zonas);
            Paso("perritos");
            Ambiente.Construir(zonas, entorno);
            Acertijos.Camaras(zonas);
            Paso("nubes, luz y cámaras");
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
            Vector3 llegada = new Vector3(Llegada.x, CotaPuente + 0.1f, Llegada.y);
            PlayerController player = BuildPlayer(actions, llegada, Quaternion.identity);
            Camera cam = BuildCamera(actions, player.transform.Find("CameraTarget"));

            var sistemas = new GameObject("Sistemas").transform;
            var atmo = new GameObject("Atmosfera").AddComponent<AtmosferaReino>();
            atmo.transform.SetParent(sistemas, false);
            Light sol = Luces(sistemas);
            atmo.sol = sol;
            atmo.protagonista = player.transform;
            atmo.puntoDeVista = cam.transform;
            new GameObject("Cursor").AddComponent<CursorLock>().transform.SetParent(sistemas, false);

            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/M_Reino_Cielo.mat");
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
            Debug.Log($"REINO escena guardada: {ScenePath} ({reloj.Elapsed.TotalSeconds:0} s)\n{informe}");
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

        // ---------------------------------------------------------------- puntos

        /// <summary>Puntos de control (checkpoints), la llegada y los puntos del reencuentro.</summary>
        static void Puntos(Dictionary<string, Obra> z)
        {
            var cps = new (string id, Vector3 p, Vector3 mira)[]
            {
                ("CP_Llegada", new Vector3(0f, CotaPuente, -18f), new Vector3(0f, CotaPuente, 10f)),
                ("CP_Puente1", new Vector3(0f, CotaPuente, 96f), new Vector3(0f, CotaPuente, 120f)),
                ("CP_Puente2", new Vector3(0f, CotaPuente, 160f), new Vector3(0f, CotaPuente, 190f)),
                ("CP_Portal", new Vector3(0f, CotaPuente, 246f), new Vector3(0f, CotaPuente, 256f)),
                ("CP_Praderas", Suelo(0f, 276f), Suelo(-8f, 296f)),
                ("CP_Arroyo", Suelo(6f, 402f), Suelo(2f, 412f)),
                ("CP_Valle", Suelo(1f, 482f), Suelo(2f, 504f)),
                ("CP_Templete", Suelo(10f, 571f), Suelo(20f, 562f)),
                ("CP_Plaza", Suelo(0f, 624f), Suelo(0f, 640f)),
                ("CP_Jardin", Suelo(0f, 690f), Suelo(0f, 703f)),
                ("CP_Arco", Suelo(0f, 788f), Suelo(0f, 800f)),
                ("CP_Prado", Suelo(0f, 842f), Suelo(0f, 870f)),
            };
            foreach (var c in cps)
            {
                Obra o = z[Terreno.ZonaDe(c.p.z)];
                o.PuntoSuelo("Checkpoints", c.id, c.p, c.mira);
            }
            z["Z1_Puente"].PuntoSuelo("Puntos", "Llegada", new Vector3(Llegada.x, CotaPuente, Llegada.y), new Vector3(0f, CotaPuente, 40f));
            z["Z5_Prado"].PuntoSuelo("Puntos", "Reencuentro", Suelo(Reencuentro), Suelo(AparicionPerrita));
            z["Z5_Prado"].PuntoSuelo("Puntos", "AparicionPerrita", Suelo(AparicionPerrita), Suelo(Reencuentro));
        }

        // ---------------------------------------------------------------- materiales

        static void Materiales()
        {
            var m = Obra.Materiales;
            m.Clear();
            Obra.ConSombra.Clear();
            Color perla = new Color(1f, 0.95f, 0.85f), oro = new Color(1f, 0.82f, 0.52f), astral = new Color(0.94f, 0.95f, 1f);
            Color aguaHonda = new Color(0.16f, 0.40f, 0.52f), aguaClara = new Color(0.58f, 0.86f, 0.90f);
            m[MatR.Suelo] = Material("M_Reino_Suelo", "Huellas/Reino/Suelo", ("_Roca", 0f), ("_Detalle", 1f), ("_Destellos", 0.35f), ("_Humedad", 0.1f), ("_Lejano", 0f));
            m[MatR.Roca] = Material("M_Reino_Roca", "Huellas/Reino/Suelo", ("_Roca", 0f), ("_Detalle", 1f), ("_Destellos", 0f), ("_Humedad", 0.1f), ("_Lejano", 0.3f));
            m[MatR.Lejos] = Material("M_Reino_Lejos", "Huellas/Reino/Suelo", ("_Roca", 0f), ("_Detalle", 0f), ("_Destellos", 0f), ("_Humedad", 0f), ("_Lejano", 1f));
            m[MatR.Corteza] = Material("M_Reino_Corteza", "Huellas/Reino/Corteza", ("_Surcos", 0.45f), ("_Musgo", 0f), ("_Venas", 0f), ("_Encendido", 0f));
            m[MatR.Madera] = Material("M_Reino_Madera", "Huellas/Reino/Corteza", ("_Surcos", 0.2f), ("_Musgo", 0f), ("_Venas", 0f), ("_Encendido", 0f));
            m[MatR.Copa] = Material("M_Reino_Copa", "Huellas/Reino/Follaje", ("_Translucidez", 0.95f), ("_Emision", 1f), ("_Balanceo", 1f), ("_Apartar", 0f), ("_Crece", 0f), ("_Crecimiento", 1f), ("_Lejania", 0f));
            m[MatR.Planta] = Material("M_Reino_Planta", "Huellas/Reino/Follaje", ("_Translucidez", 0.8f), ("_Emision", 1f), ("_Balanceo", 1.1f), ("_Apartar", 1f), ("_Crece", 0f), ("_Crecimiento", 1f), ("_Lejania", 70f));
            m[MatR.Flor] = Material("M_Reino_Flor", "Huellas/Reino/Follaje", ("_Translucidez", 0.6f), ("_Emision", 1.2f), ("_Balanceo", 1.1f), ("_Apartar", 1f), ("_Crece", 0f), ("_Crecimiento", 1f), ("_Lejania", 60f));
            m[MatR.Luz] = Material("M_Reino_Luz", "Huellas/Reino/Luz", ("_Color", oro), ("_Intensidad", 2.6f), ("_Encendido", 1f), ("_Avance", 1f), ("_Latido", 0.15f));
            m[MatR.Agua] = Material("M_Reino_Agua", "Huellas/Reino/Agua", ("_ColorHondo", aguaHonda), ("_ColorClaro", aguaClara), ("_Cascada", 0f), ("_Llenado", 1f), ("_Presencia", 1f), ("_Velocidad", 0.5f), ("_Repeticion", 10f), ("_Opacidad", 0.7f));
            m[MatR.Cascada] = Material("M_Reino_Cascada", "Huellas/Reino/Agua", ("_ColorHondo", aguaHonda), ("_ColorClaro", aguaClara), ("_Cascada", 1f), ("_Llenado", 1f), ("_Presencia", 1f), ("_Repeticion", 6f), ("_Velocidad", 1.4f), ("_Opacidad", 0.82f));
            m[MatR.Niebla] = Material("M_Reino_Niebla", "Huellas/Reino/Velo", ("_Modo", 0f), ("_Color", new Color(0.94f, 0.90f, 0.96f)), ("_Fuerza", 0.35f), ("_Escala", 0.02f), ("_Cerca", 20f), ("_Suave", 6f), ("_Presencia", 1f));
            m[MatR.Rayo] = Material("M_Reino_Rayo", "Huellas/Reino/Velo", ("_Modo", 1f), ("_Color", new Color(1f, 0.9f, 0.7f)), ("_Fuerza", 1f), ("_Cerca", 8f), ("_Suave", 3f), ("_Presencia", 1f));
            m[MatR.Alma] = Material("M_Reino_Alma", "Huellas/Reino/Alma");
            m[MatR.Piedra] = Material("M_Reino_Piedra", "Huellas/Reino/Piedra", ("_Tinte", Color.white), ("_Vetas", 0.45f), ("_Filo", 0.8f), ("_ColorEmision", new Color(1f, 0.84f, 0.56f)), ("_Encendido", 1f));
            m[MatR.Pelaje] = Material("M_Reino_Pelaje", "Huellas/Reino/Alma", ("_Contorno", 0.55f), ("_ColorContorno", new Color(1f, 0.9f, 0.72f)), ("_Emision", 1.5f), ("_Presencia", 1f), ("_Balanceo", 0f));
            m[MatR.Nube] = Material("M_Reino_Nube", "Huellas/Reino/Nube", ("_Modo", 1f), ("_Luz", new Color(1f, 0.9f, 0.76f)), ("_Sombra", new Color(0.78f, 0.74f, 0.9f)), ("_Rosa", new Color(0.98f, 0.8f, 0.82f)),
                ("_Densidad", 1f), ("_Escala", 0.03f), ("_Velocidad", 1f), ("_Suave", 12f), ("_Cerca", 25f));
            m[MatR.MarNube] = Material("M_Reino_MarNube", "Huellas/Reino/Nube", ("_Modo", 0f), ("_Luz", new Color(1f, 0.9f, 0.78f)), ("_Sombra", new Color(0.80f, 0.76f, 0.92f)), ("_Rosa", new Color(0.98f, 0.82f, 0.84f)),
                ("_Densidad", 1f), ("_Escala", 0.006f), ("_Velocidad", 1f), ("_Suave", 30f), ("_Cerca", 10f));
            foreach (MatR k in new[] { MatR.Suelo, MatR.Roca, MatR.Corteza, MatR.Madera, MatR.Alma, MatR.Piedra, MatR.Pelaje })
                Obra.ConSombra.Add(m[k]);

            MatsAcertijo.Orbe = Material("M_Reino_Orbe", "Huellas/Reino/Luz", ("_Color", new Color(1f, 0.86f, 0.6f)), ("_Intensidad", 3.2f), ("_Encendido", 0f), ("_Apagado", 0.15f), ("_Avance", 1f), ("_Latido", 0.5f));
            MatsAcertijo.Estrella = Material("M_Reino_Estrella", "Huellas/Reino/Luz", ("_Color", astral), ("_Intensidad", 3.5f), ("_Encendido", 1f), ("_Apagado", 0.3f), ("_Avance", 1f), ("_Latido", 0.4f));
            MatsAcertijo.VeloPortal = Material("M_Reino_VeloPortal", "Huellas/Reino/Velo", ("_Modo", 1f), ("_Color", new Color(1f, 0.9f, 0.72f)), ("_Fuerza", 2.6f), ("_Cerca", 3f), ("_Suave", 1f), ("_Presencia", 1f));
            MatsAcertijo.Crece = Material("M_Reino_Crece", "Huellas/Reino/Follaje", ("_Translucidez", 0.8f), ("_Emision", 1f), ("_Balanceo", 0.8f), ("_Apartar", 0.5f), ("_Crece", 1f), ("_Crecimiento", 0f), ("_Lejania", 0f));
            MatsAcertijo.CreceFlor = Material("M_Reino_CreceFlor", "Huellas/Reino/Follaje", ("_Translucidez", 0.7f), ("_Emision", 2f), ("_Balanceo", 0.6f), ("_Apartar", 0f), ("_Crece", 1f), ("_Crecimiento", 0f), ("_Lejania", 0f));
            MatsAcertijo.CortezaViva = Material("M_Reino_CortezaViva", "Huellas/Reino/Corteza", ("_Surcos", 0.65f), ("_Musgo", 0f), ("_Venas", 1f), ("_Encendido", 0f), ("_ColorVenas", oro));
            MatsAcertijo.RayoA2 = Material("M_Reino_RayoA2", "Huellas/Reino/Velo", ("_Modo", 1f), ("_Color", new Color(1f, 0.86f, 0.6f)), ("_Fuerza", 1.4f), ("_Cerca", 6f), ("_Suave", 3f), ("_Presencia", 0f));
            Arquitectura.MatFarolA0 = Material("M_Reino_FarolA0", "Huellas/Reino/Luz", ("_Color", oro), ("_Intensidad", 3f), ("_Encendido", 0f), ("_Apagado", 0.14f), ("_Avance", 1f), ("_Latido", 0.1f));
            Agua.MatA1Agua = Material("M_Reino_A1_Agua", "Huellas/Reino/Agua", ("_ColorHondo", aguaHonda), ("_ColorClaro", aguaClara), ("_Cascada", 0f), ("_Llenado", 1f), ("_Presencia", 1f), ("_Velocidad", 0.6f), ("_Repeticion", 10f));
            Agua.MatA1Cascada = Material("M_Reino_A1_Cascada", "Huellas/Reino/Agua", ("_ColorHondo", aguaHonda), ("_ColorClaro", aguaClara), ("_Cascada", 1f), ("_Llenado", 1f), ("_Presencia", 0f), ("_Repeticion", 6f), ("_Velocidad", 1.4f), ("_Opacidad", 0.85f));
            Obra.ConSombra.Add(MatsAcertijo.CortezaViva);

            Obra.MatHalo = Material("M_Reino_Halo", "Huellas/Reino/Halo", ("_Color", Color.white), ("_Fuerza", 0.8f), ("_Billboard", 1f), ("_Encendido", 1f));
            Ambiente.MatParticula = Material("M_Reino_Particula", "Huellas/Reino/Halo", ("_Color", Color.white), ("_Fuerza", 1.4f), ("_Billboard", 0f), ("_Encendido", 1f));
            Ambiente.MatHojaCae = Material("M_Reino_HojaCae", "Huellas/Reino/Follaje", ("_Translucidez", 0.9f), ("_Emision", 0f), ("_Balanceo", 0f), ("_Apartar", 0f), ("_Crece", 0f), ("_Crecimiento", 1f), ("_Lejania", 0f));
            Obra.CarpetaMateriales = Mats;
            Obra.QuadHalo = QuadHalo();
            Ambiente.MallaHoja = Hoja();
            Material("M_Reino_Cielo", "Huellas/Reino/Cielo",
                ("_Cenit", new Color(0.42f, 0.56f, 0.82f)), ("_Medio", new Color(0.70f, 0.76f, 0.92f)), ("_Horizonte", new Color(0.98f, 0.84f, 0.70f)),
                ("_Sol", new Color(1f, 0.86f, 0.6f)), ("_FuerzaSol", 1.6f), ("_Nubes", 0.35f), ("_Opuesto", new Color(0.93f, 0.80f, 0.86f)), ("_Lavanda", new Color(0.76f, 0.74f, 0.92f)));
            AssetDatabase.SaveAssets();
        }

        static Mesh QuadHalo()
        {
            string ruta = $"{Mallas}/Reino_QuadHalo.asset";
            var q = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (q != null)
                return q;
            q = new Mesh { name = "Reino_QuadHalo" };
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
            string ruta = $"{Mallas}/Reino_Hoja.asset";
            var q = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (q != null)
                return q;
            q = new Mesh { name = "Reino_Hoja" };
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
                throw new InvalidOperationException("REINO no compila el sombreador " + shader);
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
                    Debug.LogWarning($"REINO el sombreador {shader} no tiene {prop}");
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
            // Sol del amanecer, bajo, al norte, detrás del santuario: ella camina hacia la luz durante todo el mundo.
            var sol = new GameObject("Sol").AddComponent<Light>();
            sol.transform.SetParent(sistemas, false);
            sol.type = LightType.Directional;
            sol.transform.rotation = Quaternion.LookRotation(-LuzSol.HaciaLaLuz);
            sol.color = new Color(1f, 0.86f, 0.70f);
            sol.intensity = 1.65f;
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
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.75f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.82f));
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.1f);
            color.contrast.Override(8f);
            color.saturation.Override(4f);
            color.colorFilter.Override(new Color(1f, 0.98f, 0.96f));
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.26f, 0.18f, 0.24f));
            vignette.intensity.Override(0.16f);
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
                throw new InvalidOperationException("REINO falta el prefab de la protagonista: " + PersonajeSetup.PrefabPath);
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
                    Debug.LogError($"REINO no existe el campo {name} en {target.GetType().Name}");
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
            sb.AppendLine("# Mundo 6 — El Reino de los Perritos: inventario técnico");
            sb.AppendLine();
            sb.AppendLine("> Generado por `ReinoBuilder` (Huellas de Luz → Mundo 6 → Construir) a partir de la escena real. No editar a mano.");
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
