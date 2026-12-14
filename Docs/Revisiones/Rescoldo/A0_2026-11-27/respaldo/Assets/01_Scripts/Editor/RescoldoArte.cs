using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HuellasDeLuz.Player;
using HuellasDeLuz.Rescoldo;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Rediseño artístico integral de El Rescoldo (2026-11-25). Se aplica SOBRE la escena existente: no la reconstruye
    /// (no llama a RescoldoBuilder.Build ni a Perfil) y no toca la protagonista, cámaras, interfaz, guardado ni A0.
    /// - Coloca la capa nueva (Tools/Blender/Rescoldo/rescoldo_arte.py) bajo Mundo/Arte_Rescoldo, con colisión solo en
    ///   las mallas «_Solido» (lo que se pisa o bloquea).
    /// - Oculta (sin borrar) el aspecto de la pared, los hitos y los velos provisionales; sus colisiones siguen igual.
    /// - Deja desactivados el Vado y los escalones forjables: aparecen con la Fragua y con A6, no antes.
    /// - Ajusta la atmósfera, el cielo y la gradación a la paleta aprobada.
    /// Idempotente: se puede aplicar tantas veces como haga falta.
    /// </summary>
    public static class RescoldoArte
    {
        const string Modelos = "Assets/04_Models/Rescoldo/Arte";
        const string Mats = "Assets/03_Materials/Rescoldo/Arte";
        const string Raiz = "Arte_Rescoldo";

        static readonly (string archivo, string nodo, bool activo)[] Piezas =
        {
            ("Caldera", "Caldera_Terrazas_y_Horizonte", true),
            ("Ojo", "Z1_Ojo", true),
            ("Llano", "Z2_Llano_y_Borde_de_la_Herida", true),
            ("Celdas", "Z3_Celdas", true),
            ("Fragua", "Z4_Fragua_Mayor", true),
            ("Cantera", "Z5_Cantera_de_Obsidiana", true),
            ("Fuelles", "Z6_Fuelles", true),
            ("Escala", "Z7_Z9_Z10_Pie_Escala_y_Puerta_del_Alba", true),
            ("Puentes", "Puentes_y_Cornisas", true),
            ("Vado", "Z8_Vado_de_Pomez (se activa al encender la Fragua)", false),
            ("Forja", "Z9_Escalones_Forjables (se activan al forjar las cadenas)", false),
        };

        static readonly string[] Ocultar = { "Rescoldo_Pared", "Rescoldo_Corona", "Rescoldo_Hitos", "Rescoldo_Brasas", "Rescoldo_Alba", "Rescoldo_Velos" };

        [MenuItem("Huellas de Luz/Mundo 2/Aplicar rediseño artístico")]
        static void AplicarDesdeMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Aplicar();
        }

        public static void AplicarBatch()
        {
            Aplicar();
            EditorApplication.Exit(0);
        }

        public static void Aplicar()
        {
            AssetDatabase.Refresh();
            var escena = EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath, OpenSceneMode.Single);
            Dictionary<string, Material> mats = Materiales();

            GameObject mundo = GameObject.Find("Mundo") ?? new GameObject("Mundo");
            Transform viejo = mundo.transform.Find(Raiz);
            if (viejo != null)
                Object.DestroyImmediate(viejo.gameObject);
            var raiz = new GameObject(Raiz).transform;
            raiz.SetParent(mundo.transform, false);

            int colisiones = 0, renderers = 0;
            foreach ((string archivo, string nodo, bool activo) in Piezas)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Modelos}/Rescoldo_Arte_{archivo}.fbx");
                if (asset == null)
                    throw new InvalidOperationException("RESCOLDO falta Rescoldo_Arte_" + archivo + ".fbx: ejecuta Tools/Blender/Rescoldo/rescoldo_arte.py");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, raiz);
                go.name = nodo;
                // Misma colocación que RescoldoBuilder.Place: +X este, +Z norte.
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string clave = Clave(r.name);
                    if (!mats.TryGetValue(clave, out Material m))
                        throw new InvalidOperationException("RESCOLDO sin material para " + r.name);
                    r.sharedMaterial = m;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    renderers++;
                    if (r.name.EndsWith("_Solido"))
                    {
                        var f = r.GetComponent<MeshFilter>();
                        var c = r.gameObject.AddComponent<MeshCollider>();
                        c.sharedMesh = f.sharedMesh;
                        colisiones++;
                    }
                }
                go.SetActive(activo);
            }

            int ocultos = 0;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (Array.IndexOf(Ocultar, r.name) >= 0 && !r.transform.IsChildOf(raiz))
                {
                    r.enabled = false;
                    ocultos++;
                }

            // Reparación previa al rediseño: la sobrescritura de material del prefab de luz apuntaba a un identificador
            // interno que ya no existe y la columna de llegada quedaba con el material Lit por defecto (cilindro opaco).
            var materialLuz = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Materials/Rescoldo/M_Rescoldo_Luz.mat");
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.name == "Rescoldo_Luz_Ojo" && r.sharedMaterial != materialLuz)
                {
                    r.sharedMaterial = materialLuz;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    Debug.Log("RESCOLDO columna de llegada: material M_Rescoldo_Luz restaurado");
                }

            Faroles();
            Atmosfera();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Debug.Log($"RESCOLDO arte aplicado: {renderers} mallas, {colisiones} con colisión, {ocultos} provisionales ocultas");
        }

        /// <summary>«Fragua_Piedra_Solido» → «Piedra»; «Caldera_Velo» → «Velo».</summary>
        static string Clave(string nombre)
        {
            string n = nombre.EndsWith("_Solido") ? nombre.Substring(0, nombre.Length - 7) : nombre;
            int i = n.LastIndexOf('_');
            return i >= 0 ? n.Substring(i + 1) : n;
        }

        static Dictionary<string, Material> Materiales()
        {
            Directory.CreateDirectory(Mats);
            var ruido = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/03_Materials/Rescoldo/T_Rescoldo_Ruido.png");
            var d = new Dictionary<string, Material>();
            Color ceniza = new Color(0.50f, 0.45f, 0.52f);
            d["Piedra"] = Mat("Piedra", "Huellas/CalderaArte", ruido, ("_Sillares", 1f), ("_TamSillar", new Vector4(2.3f, 1.05f, 0, 0)),
                ("_Detalle", 0.55f), ("_Ceniza", 0.55f), ("_CenizaColor", ceniza), ("_Contorno", 0.45f), ("_Claridad", 1.0f), ("_Emision", 2f));
            d["Acantilado"] = Mat("Acantilado", "Huellas/CalderaArte", ruido, ("_Sillares", 0f), ("_Estratos", 0f), ("_Detalle", 0.45f), ("_Ceniza", 0f),
                ("_CenizaColor", ceniza), ("_Contorno", 0.18f), ("_Claridad", 1.0f));
            d["Roca"] = Mat("Roca", "Huellas/CalderaArte", ruido, ("_Sillares", 0f), ("_Estratos", 0.55f), ("_Detalle", 0.7f), ("_Ceniza", 0.45f),
                ("_CenizaColor", ceniza), ("_Contorno", 0.55f), ("_Claridad", 1.0f));
            d["Metal"] = Mat("Metal", "Huellas/CalderaArte", ruido, ("_Detalle", 0.3f), ("_Ceniza", 0.2f), ("_CenizaColor", ceniza), ("_Brillo", 0.45f),
                ("_Contorno", 0.6f), ("_Claridad", 1.1f));
            d["Obsidiana"] = Mat("Obsidiana", "Huellas/CalderaArte", ruido, ("_Detalle", 0.15f), ("_Ceniza", 0f), ("_CenizaColor", ceniza),
                ("_Brillo", 0.55f), ("_Fresnel", new Color(0.20f, 0.11f, 0.30f)), ("_Contorno", 0.35f), ("_Claridad", 0.85f), ("_Emision", 2.2f));
            d["Follaje"] = Mat("Follaje", "Huellas/CalderaArte", ruido, ("_Detalle", 0.6f), ("_Ceniza", 0.1f), ("_CenizaColor", ceniza), ("_Envolver", 0.8f),
                ("_Contorno", 0.5f), ("_Claridad", 1.15f));
            d["Tela"] = Mat("Tela", "Huellas/CalderaArte", ruido, ("_Detalle", 0.25f), ("_Ceniza", 0.05f), ("_CenizaColor", ceniza), ("_Envolver", 0.7f),
                ("_Contorno", 0.4f), ("_Claridad", 1.2f), ("_Emision", 1.2f));
            d["Luz"] = Mat("Luz", "Huellas/CalderaArte", ruido, ("_Detalle", 0f), ("_Ceniza", 0f), ("_Emision", 1.7f), ("_Claridad", 1.0f));
            d["Velo"] = Mat("Velo", "Huellas/CalderaLuz", ruido, ("_Color", new Color(1f, 0.92f, 0.9f)), ("_Fuerza", 0.9f), ("_Bordes", 1.2f),
                ("_VelocidadCaida", 2.2f));
            return d;
        }

        static Material Mat(string nombre, string shader, Texture2D ruido, params (string prop, object valor)[] props)
        {
            string ruta = $"{Mats}/M_RescoldoArte_{nombre}.mat";
            Shader s = Shader.Find(shader);
            if (s == null)
                throw new InvalidOperationException("RESCOLDO no compila el sombreador " + shader);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = s;
            if (m.HasProperty("_Noise")) m.SetTexture("_Noise", ruido);
            foreach ((string prop, object valor) in props)
                switch (valor)
                {
                    case float f: m.SetFloat(prop, f); break;
                    case Color c: m.SetColor(prop, c); break;
                    case Vector4 v: m.SetVector(prop, v); break;
                }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Faroles()
        {
            string ruta = $"{Modelos}/Rescoldo_Arte_Faroles.json";
            string texto = File.ReadAllText(ruta);
            var lista = new List<Vector4>();
            foreach (string trozo in texto.Split('{'))
            {
                if (!trozo.Contains("\"fuerza\"")) continue;
                lista.Add(new Vector4(Num(trozo, "\"x\""), Num(trozo, "\"y\""), Num(trozo, "\"z\""), Num(trozo, "\"fuerza\"")));
            }
            Transform sistemas = GameObject.Find("Sistemas").transform;
            Transform t = sistemas.Find("Faroles");
            FarolesRescoldo faroles = t != null ? t.GetComponent<FarolesRescoldo>() : null;
            if (faroles == null)
            {
                var go = new GameObject("Faroles");
                go.transform.SetParent(sistemas, false);
                faroles = go.AddComponent<FarolesRescoldo>();
            }
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            faroles.Configurar(lista.ToArray(), player != null ? player.transform : null);
            EditorUtility.SetDirty(faroles);
        }

        static float Num(string s, string clave)
        {
            int i = s.IndexOf(clave, StringComparison.Ordinal) + clave.Length;
            i = s.IndexOf(':', i) + 1;
            int j = i;
            while (j < s.Length && "-+.0123456789eE ".IndexOf(s[j]) >= 0) j++;
            return float.Parse(s.Substring(i, j - i).Trim(), CultureInfo.InvariantCulture);
        }

        /// <summary>Paleta aprobada: carbón, azul ceniza, violeta, malva, ceniza perla y una luz cálida delicada.</summary>
        static void Atmosfera()
        {
            var atmo = Object.FindAnyObjectByType<AtmosferaRescoldo>();
            Campos(atmo,
                ("colorAlto", (object)new Color(0.84f, 0.70f, 0.84f)), ("fuerzaAlta", 1.05f),
                ("cenit", new Color(0.13f, 0.11f, 0.18f)), ("suelo", new Color(0.12f, 0.08f, 0.10f)),
                ("brasa", new Color(1.0f, 0.50f, 0.26f)), ("fuerzaBrasa", 1.0f),
                ("colorAire", new Color(0.21f, 0.17f, 0.26f)), ("colorAireAlto", new Color(0.50f, 0.40f, 0.56f)),
                ("densidad", 0.0016f), ("caidaConAltura", 0.006f), ("calidezBaja", 0.55f),
                ("colorAireLejos", new Color(0.40f, 0.32f, 0.47f)), ("distanciaLejos", 720f),
                ("brumaDensidad", 0.0026f), ("brumaAltura", 13f), ("brumaColor", new Color(0.46f, 0.38f, 0.52f)), ("dispersionFranja", 0.85f),
                ("colorRelleno", new Color(0.78f, 0.72f, 0.88f)), ("fuerzaRelleno", 0.75f));
            atmo.Publicar();

            var cielo = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Materials/Rescoldo/M_Rescoldo_Cielo.mat");
            cielo.SetColor("_Cenit", new Color(0.075f, 0.06f, 0.115f));
            cielo.SetColor("_Horizonte", new Color(0.36f, 0.24f, 0.36f));
            cielo.SetColor("_Franja", new Color(0.98f, 0.72f, 0.80f));
            cielo.SetColor("_FranjaOro", new Color(1.0f, 0.66f, 0.46f));
            cielo.SetColor("_Rubor", new Color(0.13f, 0.05f, 0.08f));
            cielo.SetFloat("_FranjaAltura", 24f);
            cielo.SetFloat("_FranjaAncho", 18f);
            cielo.SetFloat("_FranjaFuerza", 1.0f);
            EditorUtility.SetDirty(cielo);

            RenderSettings.ambientSkyColor = new Color(0.30f, 0.27f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.20f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.11f, 0.12f);

            // Gradación sobre el perfil existente (no se regenera): menos contraste duro, saturación contenida, bloom suave.
            var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/Rescoldo_VolumeProfile.asset");
            if (perfil.TryGet(out ColorAdjustments color))
            {
                color.postExposure.Override(0.35f);
                color.contrast.Override(10f);
                color.saturation.Override(-4f);
                color.colorFilter.Override(new Color(1.0f, 0.97f, 1.0f));
            }
            if (perfil.TryGet(out Bloom bloom))
            {
                bloom.threshold.Override(0.85f);
                bloom.intensity.Override(0.7f);
                bloom.scatter.Override(0.7f);
                bloom.tint.Override(new Color(1f, 0.84f, 0.74f));
            }
            if (perfil.TryGet(out Vignette vin))
                vin.intensity.Override(0.28f);
            EditorUtility.SetDirty(perfil);
        }

        static void Campos(Object destino, params (string nombre, object valor)[] campos)
        {
            var so = new SerializedObject(destino);
            foreach ((string nombre, object valor) in campos)
            {
                SerializedProperty p = so.FindProperty(nombre) ?? throw new InvalidOperationException("RESCOLDO no existe " + nombre);
                switch (valor)
                {
                    case Color c: p.colorValue = c; break;
                    case float f: p.floatValue = f; break;
                    default: throw new InvalidOperationException("RESCOLDO tipo no admitido en " + nombre);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Diagnóstico: mallas grandes que se dibujan, con su material, y colisiones de la capa artística.</summary>
        public static void Informe()
        {
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath, OpenSceneMode.Single);
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var f = r.GetComponent<MeshFilter>();
                if (r.bounds.extents.magnitude < 150f) continue;
                Debug.Log($"RESCOLDO malla {r.name} activa={r.gameObject.activeInHierarchy && r.enabled} mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} " +
                          $"verts={(f && f.sharedMesh ? f.sharedMesh.vertexCount : 0)} tam={r.bounds.size}");
            }
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        public static void QuienTapa()
        {
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath, OpenSceneMode.Single);
            var llegada = GameObject.Find("CM Llegada").transform;
            Vector3 a = llegada.position;
            Vector3 b = Object.FindAnyObjectByType<PlayerController>().transform.position + Vector3.up;
            var ray = new Ray(a, (b - a).normalized);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>())
                if (r.enabled && r.gameObject.activeInHierarchy && r.bounds.IntersectRay(ray, out float d) && d < Vector3.Distance(a, b) + 2f)
                    Debug.Log($"RESCOLDO tapa {r.name} padre={(r.transform.parent ? r.transform.parent.name : "-")} mat={(r.sharedMaterial ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "-")} d={d:0.0} tam={r.bounds.size}");
            EditorApplication.Exit(0);
        }

        public static void Experimento()
        {
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath, OpenSceneMode.Single);
            Object.FindAnyObjectByType<AtmosferaRescoldo>().Publicar();
            var cam = new GameObject("x").AddComponent<Camera>();
            cam.farClipPlane = 6000f; cam.enabled = false; cam.fieldOfView = 50f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.transform.position = new Vector3(150f, 190f, 120f);
            cam.transform.LookAt(new Vector3(190f, 230f, 230f));
            string o = "Docs/Revisiones/Rescoldo/Arte_2026-11-25/experimento";
            Directory.CreateDirectory(o);
            MeshRenderer pared = null;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>()) if (r.name == "Caldera_Pared_Acantilado") pared = r;
            CaptureTools.Render(cam, o + "/a_normal.png", 960, 540);
            Material m = pared.sharedMaterial;
            float det = m.GetFloat("_Detalle"), con = m.GetFloat("_Contorno");
            m.SetFloat("_Detalle", 0f); m.SetFloat("_Contorno", 0f);
            CaptureTools.Render(cam, o + "/b_sin_grano.png", 960, 540);
            m.SetFloat("_Detalle", det); m.SetFloat("_Contorno", con);
            pared.enabled = false;
            CaptureTools.Render(cam, o + "/c_sin_pared.png", 960, 540);
            EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- capturas de revisión

        [MenuItem("Huellas de Luz/Mundo 2/Capturas del rediseño artístico")]
        static void CapturarDesdeMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Capturar();
        }

        /// <summary>-executeMethod HuellasDeLuz.EditorTools.RescoldoArte.Capturar -out carpeta. No guarda la escena.</summary>
        public static void Capturar()
        {
            string salida = "Docs/Revisiones/Rescoldo/Arte_2026-11-25/capturas";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-out") salida = args[i + 1];
            Directory.CreateDirectory(salida);
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath, OpenSceneMode.Single);
            var atmo = Object.FindAnyObjectByType<AtmosferaRescoldo>();
            var faroles = Object.FindAnyObjectByType<FarolesRescoldo>();
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            Transform pj = player.transform;
            Vector3 pjPos = pj.position;
            Quaternion pjRot = pj.rotation;

            var go = new GameObject("CapturaTemporal");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 6000f;
            cam.nearClipPlane = 0.15f;
            cam.enabled = false;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>())
            {
                ps.transform.position = RescoldoMapa.Ojo + Vector3.up * 8f;
                ps.Simulate(18f, true, true);
            }

            void Foto(string nombre, Vector3 desde, Vector3 hacia, float fov)
            {
                cam.transform.SetPositionAndRotation(desde, Quaternion.LookRotation(hacia - desde, Vector3.up));
                cam.fieldOfView = fov;
                atmo.Publicar();
                if (faroles != null) faroles.Publicar(desde);
                CaptureTools.Render(cam, Path.Combine(salida, nombre + ".png"), 1600, 900);
            }

            // La cámara de juego: órbita de 6 m detrás de la protagonista, con la misma lente (52°).
            // Busca el suelo con colisión más cercano a la altura pedida (evita tableros de arriba y huecos de abajo).
            Vector3 Suelo(Vector3 p)
            {
                float mejor = float.MaxValue;
                Vector3 r = p;
                foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 40f, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.transform.IsChildOf(pj) || h.normal.y < 0.6f) continue;
                    float d = Mathf.Abs(h.point.y - p.y);
                    if (d < mejor) { mejor = d; r = h.point; }
                }
                return r;
            }

            void Jugador(string nombre, Vector3 pie, Vector3 mirar, float alzado = 6f, float fov = 52f)
            {
                pie = Suelo(pie);
                Vector3 adelante = mirar - pie;
                adelante.y = 0f;
                adelante.Normalize();
                pj.SetPositionAndRotation(pie, Quaternion.LookRotation(adelante));
                Physics.SyncTransforms();
                Vector3 objetivo = pie + Vector3.up * 1.45f;
                Vector3 desde = objetivo - adelante * 6f * Mathf.Cos(alzado * Mathf.Deg2Rad) + Vector3.up * 6f * Mathf.Sin(alzado * Mathf.Deg2Rad);
                Foto(nombre, desde, objetivo + adelante * 4f + Vector3.up * 0.6f, fov);
            }

            Vector3 S(Vector3 p, float y) => new Vector3(p.x, y, p.z);
            Vector3 ojo = RescoldoMapa.Ojo;
            var llegada = GameObject.Find("CM Llegada");
            if (llegada != null)
                Foto("01_llegada", llegada.transform.position, llegada.transform.position + llegada.transform.forward, llegada.GetComponent<CinemachineCamera>().Lens.FieldOfView);
            // Tras la llegada la columna de luz se cierra (EscenarioRescoldo); las demás vistas son de juego.
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>())
                if (r.name == "Rescoldo_Luz_Ojo")
                {
                    var bloque = new MaterialPropertyBlock();
                    r.GetPropertyBlock(bloque);
                    bloque.SetFloat("_Cierre", 1f);
                    bloque.SetVector("_CentroXZ", new Vector4(r.bounds.center.x, r.bounds.center.z, 0, 0));
                    r.SetPropertyBlock(bloque);
                }
            Jugador("02_jugador_ojo_hacia_la_fragua", pjPos, Vector3.zero);
            Jugador("03_jugador_hacia_amparo", ojo + new Vector3(-6f, -0.3f, 7f), RescoldoMapa.Amparo);
            Jugador("04_jugador_junto_a_amparo", RescoldoMapa.Amparo + new Vector3(6f, -0.6f, -5f), new Vector3(-60f, 0f, -170f), 10f);
            Foto("05_panorama_desde_el_ojo", ojo + new Vector3(0f, 1.6f, 0f), new Vector3(0f, 95f, 120f), 72f);
            Foto("06_panorama_alto", new Vector3(60f, 290f, -360f), new Vector3(0f, 70f, 60f), 58f);
            Jugador("07_llano_de_los_sentados", RescoldoMapa.Llano + new Vector3(40f, -2.5f, -30f), new Vector3(-128f, 6f, -218f), 8f);
            Jugador("08_celdas_desde_el_pie", RescoldoMapa.Celdas_Pie + new Vector3(30f, 0f, 0f), RescoldoMapa.Celda_Lia + Vector3.up * 10f, 18f, 60f);
            Jugador("09_celdas_galeria", RescoldoMapa.Celdas_Nivel_60 + new Vector3(2f, 0f, 14f), RescoldoMapa.Celdas_Nivel_60 + new Vector3(4f, 0f, -20f), 4f);
            Jugador("10_puente_de_escoria", new Vector3(-150f, 73f, -1f), RescoldoMapa.Fragua_Oeste, 8f, 58f);
            Jugador("11_fragua_mayor", RescoldoMapa.Fragua_Oeste + new Vector3(-30f, -9f, -1f), RescoldoMapa.Fragua + Vector3.up * 30f, 14f, 62f);
            Jugador("12_fragua_plataforma", RescoldoMapa.Fragua + new Vector3(-31f, 0.1f, -14f), RescoldoMapa.Fragua + Vector3.up * 14f, 12f, 62f);
            Jugador("13_puente_de_la_veta_a_la_cantera", new Vector3(160f, 95f, 14f), RescoldoMapa.Obsidiana_Entrada + new Vector3(30f, 20f, 0f), 8f, 58f);
            Jugador("14_cantera_de_obsidiana", RescoldoMapa.Obsidiana_Entrada + new Vector3(2f, 0.1f, 0f), RescoldoMapa.Vera + new Vector3(20f, 15f, 0f), 10f, 60f);
            Jugador("15_fuelles", RescoldoMapa.Fuelles + new Vector3(18f, 0.1f, -16f), RescoldoMapa.Damian + Vector3.up * 8f, 10f, 60f);
            Jugador("16_pie_de_la_escala", RescoldoMapa.Pie_Escala + new Vector3(-12f, 0f, -30f), RescoldoMapa.Escalon_Roto, 24f, 62f);
            Jugador("17_gran_escala_desde_el_rellano", RescoldoMapa.Rellano + new Vector3(-3f, 0.1f, -4f), RescoldoMapa.Puerta_Alba + Vector3.up * 10f, 14f, 60f);
            Foto("18_gran_escala_lateral", new Vector3(150f, 170f, 120f), new Vector3(110f, 250f, 280f), 62f);
            Jugador("19_puerta_del_alba", RescoldoMapa.Puerta_Alba + new Vector3(10f, 0f, -14f), RescoldoMapa.Puerta_Alba + Vector3.up * 12f, 10f, 62f);
            Foto("20_desde_el_borde_hacia_la_caldera", RescoldoMapa.Puerta_Alba + new Vector3(0f, 3f, -6f), new Vector3(0f, 60f, -150f), 70f);
            Jugador("21_borde_de_la_herida", new Vector3(128f, 0f, -80f), new Vector3(150f, 0f, 40f), 8f, 58f);
            Jugador("22_cornisa_del_viento", new Vector3(-262f, 104f, 134f), RescoldoMapa.Fuelles + Vector3.up * 10f, 8f, 58f);
            Foto("23_tele_fragua_desde_el_ojo", ojo + Vector3.up * 1.6f, RescoldoMapa.Fragua + Vector3.up * 50f, 24f);
            Foto("24_tele_escala_desde_el_ojo", ojo + Vector3.up * 1.6f, RescoldoMapa.Escalon_Roto + Vector3.up * 10f, 26f);

            pj.SetPositionAndRotation(pjPos, pjRot);
            Object.DestroyImmediate(go);
            Debug.Log("RESCOLDO capturas del rediseño en " + Path.GetFullPath(salida));
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }
    }
}
