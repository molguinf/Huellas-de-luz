using System.Collections.Generic;
using System.IO;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>Puebla la bahía: zonas, almas, acertijos y reacciones a las banderas del guion.</summary>
    public static partial class BahiaBuilder
    {
        static Material matCueva, matAlma, matEco, matRelieve, matAgua, matBruma, matDestello, matParticula, matHaz, matHilo;
        static Transform raiz;

        static void BuildWorld()
        {
            raiz = new GameObject("Mundo").transform;
            Materials();
            foreach (string z in new[] { "Zona_Paso", "Zona_Villa", "Zona_Puerto", "Zona_Jardines", "Zona_Campanario", "Zona_Boca", "Zona_Cabo", "Zona_Umbral" })
                Zone(z, rock);
            Zone("Zona_Galerias", matCueva);
            OrillaBuilder.Place("Zona_Jardines_Canales", raiz, rock);

            Stones();
            Orilla();
            Marisma();
            Villa();
            Puerto();
            Descenso();
            Jardines();
            Campanario();
            Roca();
            Galerias();
            Cabo();
            Velas();
            Sequences();
            Musica();
            Pulido();
        }

        static void Materials()
        {
            var noise = AssetDatabase.LoadAssetAtPath<Texture2D>(OrillaBuilder.Mats + "/T_Orilla_Nube.png");
            matCueva = OrillaBuilder.Mat("M_Orilla_Cueva", "Huellas/Paisaje");
            matCueva.SetTexture("_Noise", noise);
            matCueva.SetFloat("_Interior", 0.04f);
            matCueva.SetFloat("_Contorno", 0f);
            matAlma = OrillaBuilder.Mat("M_Orilla_Alma", "Huellas/Alma");
            matEco = OrillaBuilder.Mat("M_Orilla_Eco", "Huellas/Eco");
            matRelieve = OrillaBuilder.Mat("M_Orilla_Relieve", "Huellas/Eco");
            matRelieve.SetColor("_Color", new Color(1f, 0.72f, 0.4f));
            matRelieve.SetFloat("_SoloConFoco", 1f);
            matRelieve.SetFloat("_Alfa", 1f);
            matAgua = OrillaBuilder.Mat("M_Orilla_Agua", "Huellas/Agua");
            matAgua.SetTexture("_Noise", noise);
            matAgua.SetColor("_Color", new Color(0.20f, 0.34f, 0.56f));
            matAgua.SetColor("_Hondo", new Color(0.05f, 0.10f, 0.22f));
            matBruma = OrillaBuilder.Mat("M_Orilla_Bruma", "Huellas/Bruma");
            matBruma.SetTexture("_Noise", noise);
            matDestello = OrillaBuilder.Mat("M_Orilla_Destello", "Huellas/Destello");
            matHilo = OrillaBuilder.Mat("M_Orilla_Hilo", "Huellas/Hilo");
            matParticula = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Materials/Prototipo/M_Particula_Luz.mat");
            matHaz = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Materials/Mundo1/M_Haz.mat");
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ Utilidades

        static GameObject Zone(string name, Material material)
        {
            OrillaBuilder.Place(name, raiz, material);
            GameObject go = GameObject.Find(name);
            if (go == null)
            {
                Debug.LogError("BAHIA falta el modelo " + name);
                return null;
            }
            foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>())
                f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            return go;
        }

        /// <summary>Pieza centrada en el origen. yaw en grados, 0 es el frente hacia +Z.</summary>
        static GameObject Prop(string name, Vector3 position, float yaw, Transform parent, Material material, bool solid = false)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{OrillaBuilder.Models}/{name}.fbx");
            if (asset == null)
            {
                Debug.LogError("BAHIA falta la pieza " + name);
                return new GameObject(name);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 180f + yaw, 0f));
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            if (solid)
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>())
                    f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            return go;
        }

        static Transform Node(string name, Vector3 position, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent != null ? parent : raiz, false);
            t.position = position;
            return t;
        }

        /// <summary>Alma: raíz que gira hacia la protagonista, con el modelo dentro mirando a +Z.</summary>
        static GameObject Soul(string speaker, string model, Vector3 position, float yaw, float radius = 3f, string requires = "", string forbids = "", Material material = null)
        {
            Transform root = Node(model + "_" + speaker, position);
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject m = Prop(model, position, yaw + 180f, root, material != null ? material : matAlma);
            Set(root.gameObject.AddComponent<SoulMotion>(), ("model", m.transform), ("bob", 0.02f), ("lookDistance", 7f));
            if (!string.IsNullOrEmpty(speaker))
                Set(root.gameObject.AddComponent<TalkingSoul>(), ("speakerKey", speaker), ("interactionRadius", radius), ("requiresFlag", requires), ("forbidsFlag", forbids));
            return root.gameObject;
        }

        static void Clue(string key, Vector3 position, bool consumed = false, float radius = 2.6f, string requires = "", GameObject visual = null)
        {
            Transform t = Node("Pista_" + key, position);
            Set(t.gameObject.AddComponent<ClueObject>(), ("readableKey", key), ("consumed", consumed), ("interactionRadius", radius), ("requiresFlag", requires), ("visual", visual), ("particleMaterial", matParticula));
        }

        static void Page(string key, Vector3 position, string requires = "", float radius = 2.2f)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Pagina";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(raiz, false);
            quad.transform.SetPositionAndRotation(position + Vector3.up * 0.06f, Quaternion.Euler(90f, 20f, 0f));
            quad.transform.localScale = new Vector3(0.42f, 0.56f, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = matAlmaPapel;
            quad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Clue(key, position, consumed: true, radius: radius, requires: requires, visual: quad);
        }

        static Material matAlmaPapel => OrillaBuilder.Mat("M_Orilla_Papel", "Universal Render Pipeline/Unlit");

        static void React(string flag, GameObject[] show, GameObject[] hide = null, float delay = 0f, bool animate = false)
        {
            Transform t = Node("Si_" + flag, Vector3.zero);
            Set(t.gameObject.AddComponent<FlagToggle>(), ("flag", flag), ("show", show ?? new GameObject[0]), ("hide", hide ?? new GameObject[0]), ("delay", delay), ("animate", animate));
        }

        static void Trigger(string flag, Vector3 position, float radius, string requires = "", string banner = "")
        {
            Transform t = Node("Zona_" + flag, position);
            Set(t.gameObject.AddComponent<ZonaBandera>(), ("bandera", flag), ("radio", radius), ("requiere", requires), ("aviso", banner));
        }

        static void Glow(string name, IEnumerable<(Vector3 pos, float radius, Color color)> cards, GameObject[] into = null, float alive = 0f)
        {
            var lights = new OrillaBuilder.LightCards();
            foreach ((Vector3 pos, float radius, Color color) in cards)
                lights.Add(pos, radius, 1f, color, -1f, alive);
            Transform t = Node(name, Vector3.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = lights.Build(name);
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = matDestello;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (into != null)
                into[0] = t.gameObject;
        }

        /// <summary>Cinta de agua sobre una polilínea. uv.x: avance de 0 a 1. uv.y: metros.</summary>
        /// <summary>Cinta de agua. pendiente: 0 a 1 fija la espuma de caída; negativa la calcula tramo a tramo.</summary>
        static GameObject Ribbon(string name, Vector3[] points, float width, Vector3? side = null, float pendiente = -1f)
        {
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var q = new List<Vector2>();
            var tris = new List<int>();
            float total = 0f;
            for (int i = 0; i + 1 < points.Length; i++)
                total += Vector3.Distance(points[i], points[i + 1]);
            float run = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 d = points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)];
                Vector3 lado = side ?? Vector3.Cross(Vector3.up, d).normalized;
                verts.Add(points[i] - lado * width * 0.5f);
                verts.Add(points[i] + lado * width * 0.5f);
                uv.Add(new Vector2(run / total, run));
                uv.Add(new Vector2(run / total, run));
                Vector3 h = d;
                h.y = 0f;
                float caida = pendiente >= 0f ? pendiente : Mathf.Clamp01((Mathf.Abs(d.y) / Mathf.Max(h.magnitude, 0.01f) - 0.12f) * 1.6f);
                q.Add(new Vector2(-1f, caida));
                q.Add(new Vector2(1f, caida));
                if (i + 1 < points.Length)
                {
                    run += Vector3.Distance(points[i], points[i + 1]);
                    int b = i * 2;
                    tris.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, q);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            string path = $"{OrillaBuilder.Mats}/Cinta_{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            Transform t = Node(name, Vector3.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = matAgua;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return t.gameObject;
        }

        static Vector3 Up(Vector3 p, float y) => p + Vector3.up * y;

        // ------------------------------------------------------------------ Piedras de Luz

        static void Stones()
        {
            Stone("orilla", "la Orilla", BahiaMapa.Piedra_Orilla, 20f);
            Stone("paso", "el Paso", BahiaMapa.Piedra_Paso, 60f);
            Stone("marisma", "el Gran Arco", BahiaMapa.Piedra_Marisma, 90f);
            Stone("villa", "la Villa", BahiaMapa.Piedra_Villa, 100f);
            Stone("puerto", "el Puerto", BahiaMapa.Piedra_Puerto, 120f);
            Stone("campanario", "el Campanario", BahiaMapa.Piedra_Campanario, 110f);
            Stone("jardines", "los Jardines", BahiaMapa.Piedra_Jardines, 100f);
            Stone("galerias", "las Galerías", new Vector3(688f, -41f, 262f), 140f);
            Stone("cabo", "el Cabo", BahiaMapa.Piedra_Cabo, 200f);
        }

        static void Stone(string id, string name, Vector3 position, float yaw)
        {
            GameObject model = Prop("Prop_Piedra_Luz", position, yaw, raiz, rock, solid: true);
            Transform t = Node("Piedra_" + id, position);
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            Transform spawn = Node("Punto", position + t.forward * 2.4f + Vector3.up * 0.3f, t);
            spawn.rotation = t.rotation;
            Set(t.gameObject.AddComponent<Checkpoint>(), ("id", id), ("displayName", name), ("spawnPoint", spawn), ("particleMaterial", matParticula), ("activationRadius", 5f));
            Set(t.gameObject.AddComponent<ViajeDeLuz>(), ("id", id), ("nombre", name), ("hud", hud), ("interactionRadius", 2.8f));
            Glow("Brillo_" + id, new[] { (Up(position, 1.5f), 1.6f, new Color(1f, 0.74f, 0.42f) * 1.1f) }, null, 0.3f);
        }

        // ------------------------------------------------------------------ Orilla y Paso

        static void Orilla()
        {
            Soul("guardian_inicio", "Alma_Guardian", BahiaMapa.Guardian_Inicio, 170f, 4f);
            Clue("barca", BahiaMapa.Barca_Vestigio, radius: 3.5f);
            Page("pagina1", BahiaMapa.Pagina_Orilla);
            // Pulido 2026-11-27: sin bancos para sentarse. Los miradores siguen ahí; se contempla de pie.
            RocasDeLaPlaya();
            Page("pagina2", BahiaMapa.Pagina_Paso);
            Soul("tadeo", "Alma_Tadeo", BahiaMapa.Tadeo, 40f, 4.2f);
        }

        static void Marisma()
        {
            var firm = new List<Vector3>();
            int n = 23;
            for (int i = 0; i < n; i++)
            {
                float x = 85f + i * 3.05f;
                float y = 287f + (x - 85f) * 0.385f + Mathf.Sin(i * 1.15f) * 2.2f;
                firm.Add(new Vector3(x, 60f, y));
            }
            Transform group = Node("Marisma_Piedras", Vector3.zero);
            var rng = new System.Random(4);
            foreach (Vector3 p in firm)
            {
                GameObject s = Prop("Prop_Piedra_Firme", p, (float)rng.NextDouble() * 360f, group, rock);
                Solid(s, p);
                s.AddComponent<SueloFirme>();
            }
            // Las falsas no tienen musgo: nadie las pisó nunca.
            for (int i = 0; i < n; i++)
                foreach (float off in new[] { -7.6f, -3.8f, 3.8f, 7.6f })
                {
                    Vector3 p = firm[i] + new Vector3((float)rng.NextDouble() * 1.2f - 0.6f, 0f, off);
                    bool lejos = true;
                    foreach (Vector3 f in firm)
                        lejos &= (f - p).magnitude > 2.9f;
                    if (!lejos || rng.NextDouble() < 0.28 || p.z < 272f || p.z > 332f)
                        continue;
                    GameObject s = Prop("Prop_Piedra_Falsa", p, (float)rng.NextDouble() * 360f, group, rock);
                    Solid(s, p);
                    s.AddComponent<PiedraMarisma>();
                }
            // Niebla: tapa lo que hay debajo.
            GameObject fog = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fog.name = "Niebla_Marisma";
            Object.DestroyImmediate(fog.GetComponent<Collider>());
            fog.transform.SetParent(raiz, false);
            fog.transform.SetPositionAndRotation(new Vector3(116f, 58.6f, 301f), Quaternion.Euler(90f, 0f, 0f));
            fog.transform.localScale = new Vector3(126f, 86f, 1f);
            fog.GetComponent<MeshRenderer>().sharedMaterial = matBruma;

            // Peregrinos: un eco en fila cruza por las piedras firmes, una y otra vez.
            var path = new List<Vector3> { Up(BahiaMapa.Marisma_Entrada, 0f) };
            foreach (Vector3 p in firm)
                path.Add(Up(p, 0.05f));
            path.Add(BahiaMapa.Marisma_Salida);
            for (int i = 0; i < 5; i++)
            {
                GameObject e = Prop("Alma_Eco", path[0], 180f, raiz, matEco);
                Transform root = Node("Eco_Peregrino_" + i, path[0]);
                e.transform.SetParent(root, true);
                Set(root.gameObject.AddComponent<EcoRecuerdo>(), ("camino", path.ToArray()), ("velocidad", 2.4f), ("saltito", 0.42f), ("pausa", 4f), ("retraso", i * 2.4f));
            }
            // Al cruzar, tus pasos quedan marcados para siempre con luz.
            var steps = new List<(Vector3, float, Color)>();
            foreach (Vector3 p in firm)
                steps.Add((Up(p, 0.25f), 0.8f, new Color(1f, 0.78f, 0.46f) * 1.1f));
            var holder = new GameObject[1];
            Glow("Huellas_de_Luz_Marisma", steps, holder);
            React(BahiaIds.PasoCruzado, new[] { holder[0] });
            Trigger(BahiaIds.PasoCruzado, BahiaMapa.Marisma_Salida, 5f, "", "");
            Trigger(BahiaIds.ArcoVisto, BahiaMapa.Gran_Arco, 9f, "", "La Villa de las Velas");
        }

        static void Solid(GameObject stone, Vector3 p)
        {
            var box = stone.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.3f, 0f);
            box.size = new Vector3(2.2f, 0.6f, 2.2f);
        }

        // ------------------------------------------------------------------ Villa

        static void Villa()
        {
            Soul("eloy", "Alma_Eloy", BahiaMapa.Eloy, 200f, 3.4f);
            GameObject sereno = Soul("sereno", "Alma_Sereno", new Vector3(290f, 88f, 250f), 0f, 3.2f);
            Set(sereno.GetComponent<SoulMotion>(), ("facePlayer", false));
            Set(sereno.AddComponent<RondaAlma>(), ("puntos", new[] { new Vector3(290f, 88f, 250f), new Vector3(330f, 88f, 246f), new Vector3(340f, 88f, 272f), new Vector3(298f, 88f, 284f), new Vector3(272f, 88f, 268f) }));
            Clue("mesa", BahiaMapa.Mesa + Vector3.up * 0.2f, consumed: true, radius: 3f);
            Page("pagina3", BahiaMapa.Pagina_Villa, radius: 3.2f);

            // Carillón: cuatro campanillas, de la más grande a la más pequeña.
            Vector3 c = BahiaMapa.Carillon;
            var bells = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = c + new Vector3(-1.9f + i * 1.3f, 3.8f, 0.3f + i * 0.28f);
                GameObject b = Prop("Prop_Campana", p, 0f, raiz, rock);
                b.transform.localScale = Vector3.one * 0.7f * CancionDeNoa.Tamanos[i];
                bells[i] = b.transform;
            }
            Transform t = Node("Carillon_Plaza", c);
            var brilloCarillon = new GameObject[1];
            Glow("Brillo_Carillon", new[] { (c + new Vector3(0f, 3.9f, 0.7f), 3.2f, new Color(1f, 0.78f, 0.48f) * 0.55f) }, brilloCarillon, 0.6f);
            Set(t.gameObject.AddComponent<Carillon>(), ("particulas", matParticula), ("campanillas", bells), ("interactionRadius", 3.2f),
                ("brillo", brilloCarillon[0]), ("voz", Voz(t, c + Vector3.up * 3.8f, "Sfx_Campana", 10f, 110f)));

            Transform lockNode = Node("Cerradura_Reloj", BahiaMapa.Cerradura);
            Set(lockNode.gameObject.AddComponent<RelojCerradura>(), ("requiresFlag", BahiaIds.EloyCede), ("forbidsFlag", BahiaIds.RelojMarcha), ("interactionRadius", 3.2f));
            var key = new GameObject[1];
            Glow("Llave_Puesta", new[] { (Up(BahiaMapa.Cerradura, 1.6f), 0.9f, new Color(1f, 0.74f, 0.42f) * 1.4f) }, key, 0.3f);
            React(BahiaIds.EloyCede, new[] { key[0] });
            React(BahiaIds.RelojMarcha, null, new[] { key[0] });
        }

        // ------------------------------------------------------------------ Puerto

        static void Puerto()
        {
            Trigger(BahiaIds.PuertoLlegada, BahiaMapa.Piedra_Puerto, 16f, BahiaIds.RelojMarcha, "");
            Clue("mural", AccesoGalerias.FrenteMural, radius: 4.2f);
            Clue("carta", BahiaMapa.Carta, radius: 2.8f, requires: BahiaIds.RelojMarcha);
            GameObject eco = Prop("Alma_Eco", new Vector3(404f, 4f, 200f), 90f, raiz, matEco);
            Transform ecoRoot = Node("Eco_Estibador", eco.transform.position);
            eco.transform.SetParent(ecoRoot, true);
            Set(ecoRoot.gameObject.AddComponent<EcoRecuerdo>(), ("camino", new[] { new Vector3(400f, 4f, 202f), new Vector3(414f, 4f, 200f), new Vector3(417f, 4f, 201f) }), ("velocidad", 1.6f), ("saltito", 0f), ("pausa", 3f));
            Clue("eco_estibadores", new Vector3(408f, 4f, 201f), radius: 7f, requires: BahiaIds.RelojMarcha);
            Page("pagina6", BahiaMapa.Capilla + new Vector3(-2f, 0.1f, 1f));
            Clue("capilla", BahiaMapa.Capilla + new Vector3(-2f, 0f, 1f), radius: 4f);

            // Barca: flota sobre las nubes, y la dársena la guarda.
            GameObject boat = Prop("Prop_Barca", BahiaMapa.Barca + Vector3.up * -8f, 0f, raiz, rock);
            var plataforma = boat.AddComponent<PlataformaMarea>();
            var box = boat.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.6f, 0f);
            box.size = new Vector3(9f, 0.6f, 2.8f);

            var chain = new GameObject[1];
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            c.name = "Cadena";
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(raiz, false);
            c.transform.position = new Vector3(431f, -4f, 200f);
            c.transform.localScale = new Vector3(0.28f, 7f, 0.28f);
            c.GetComponent<MeshRenderer>().sharedMaterial = rock;
            chain[0] = c;

            Transform ring = Node("Argolla", BahiaMapa.Argolla);
            Set(ring.gameObject.AddComponent<ArgollaBarca>(), ("barca", plataforma), ("cadena", c), ("hud", hud), ("interactionRadius", 7.5f), ("requiresFlag", BahiaIds.RelojMarcha));
            Transform up = Node("Escala_Arriba", new Vector3(413f, 4.6f, 200f));
            // Sobre la cubierta de la barca (que se crea 8 m más abajo): antes quedaba 8 m por encima, fuera de alcance.
            Transform ladder = Node("Escala", boat.transform.position + Vector3.up * 0.9f);
            ladder.SetParent(boat.transform, true);
            Set(ladder.gameObject.AddComponent<EscalaBarca>(), ("barca", plataforma), ("arriba", up), ("interactionRadius", 6f));

            // Tablas que flotan hacia la capilla ahogada: solo se pisan con la marea alta.
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = Vector3.Lerp(new Vector3(436.5f, -6f, 187f), new Vector3(446f, -6f, 179f), i / 4f);
                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = "Tabla_" + i;
                plank.transform.SetParent(raiz, false);
                plank.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 40f + i * 9f, 0f));
                plank.transform.localScale = new Vector3(2.6f, 0.22f, 1.5f);
                plank.GetComponent<MeshRenderer>().sharedMaterial = OrillaBuilder.Mat("M_Orilla_Madera", "Universal Render Pipeline/Unlit");
                Set(plank.AddComponent<PlataformaMarea>(), ("sobreNivel", 0.3f), ("semiCaja", new Vector3(1.5f, 1.2f, 1f)));
            }
        }

        // ------------------------------------------------------------------ Jardines

        static void Jardines()
        {
            // Alba lleva el agua: se sale del estanque y se llega al árbol.
            GameObject alba = Soul("alba", "Alma_Alba", BahiaMapa.Alba, 200f, 3.2f);
            var route = new[] { BahiaMapa.Alba, new Vector3(622f, 116f, 344f), new Vector3(600f, 110f, 342f), new Vector3(570f, 106f, 336f), new Vector3(530f, 106f, 344f), Up(BahiaMapa.Arbol_Rocio, 0f) + new Vector3(4f, -0.6f, -4f) };
            Set(alba.AddComponent<SoulGuide>(), ("startFlag", BahiaIds.AlbaMet), ("finishedFlag", BahiaIds.AlbaRuta), ("waypoints", route), ("wakeDistance", 9f), ("speed", 2.6f), ("hopHeight", 0f), ("motion", alba.GetComponent<SoulMotion>()));
            Trigger(BahiaIds.AlbaRuta, BahiaMapa.Arbol_Rocio, 9f, BahiaIds.AlbaMet);

            Page("pagina4", BahiaMapa.Pagina_Jardines);
            Clue("eco_rocio", new Vector3(574f, 108f, 326f), radius: 6f, requires: BahiaIds.AlbaRuta);
            GameObject eco = Prop("Alma_Eco", new Vector3(590f, 108f, 326f), 90f, raiz, matEco);
            Transform ecoRoot = Node("Eco_Rocio", eco.transform.position);
            eco.transform.SetParent(ecoRoot, true);
            Set(ecoRoot.gameObject.AddComponent<EcoRecuerdo>(), ("camino", new[] { BahiaMapa.Partidor_P1 + new Vector3(2f, 0f, -2f), new Vector3(590f, 108.4f, 328f), BahiaMapa.Partidor_P2 + new Vector3(2f, 0.2f, 2f), BahiaMapa.Partidor_P3 + new Vector3(2f, 0.2f, 2f), Up(BahiaMapa.Arbol_Rocio, -0.4f) + new Vector3(3f, 0f, -3f) }), ("velocidad", 2.2f), ("saltito", 0f), ("pausa", 4f));

            // Del manantial al acueducto, y el árbol que revive al desbordar su poza.
            AguaDeLosJardines();
        }

        static Partidor Wheel(string name, Vector3 position, RedDeAgua red, int solution, params Vector3[] exits)
        {
            GameObject m = Prop("Prop_Partidor", position, 0f, raiz, rock, solid: false);
            Transform t = Node("Partidor_" + name, position);
            var p = t.gameObject.AddComponent<Partidor>();
            Set(p, ("red", red), ("rueda", m.transform), ("salidas", exits), ("solucion", solution), ("requiresFlag", "alba.cuenta"), ("interactionRadius", 3f));
            return p;
        }

        static void Roca()
        {
            GameObject rocaModel = Prop("Prop_Roca_Errante", Vector3.zero, 0f, raiz, rock, solid: true);
            Transform roca = Node("Roca_Errante", new Vector3(22f, 22f, 226f));
            rocaModel.transform.SetParent(roca, false);
            rocaModel.transform.localPosition = Vector3.zero;
            GameObject musgo = Soul("musgo", "Alma_Musgo", roca.position + new Vector3(0f, 0.05f, 0f), 120f, 3.4f);
            musgo.transform.SetParent(roca, true);
            Set(roca.gameObject.AddComponent<DriftingIsland>(), ("positions", new[] { new Vector3(22f, 22f, 226f), new Vector3(300f, 86f, 222f), new Vector3(446f, 2.5f, 212f) }), ("stageFlags", new[] { BahiaIds.EloyMet, BahiaIds.RelojMarcha }));
        }

        static GameObject OrillaFlowers()
        {
            GameObject f = Prop("Prop_Flores", Vector3.zero, 180f, raiz, matAlma);
            return f;
        }

        // ------------------------------------------------------------------ Campanario

        static void Campanario()
        {
            GameObject noa = Soul("noa", "Alma_Noa", BahiaMapa.Noa, 40f, 3.4f);
            Set(noa.AddComponent<AlmaQueSube>(), ("flag", BahiaIds.NoaParte));

            var cancion = Node("Cancion", BahiaMapa.Cuerdas).gameObject.AddComponent<CancionDeNoa>();
            Set(cancion, ("hud", hud), ("particulas", matParticula), ("noa", noa.transform));
            Set(noa.AddComponent<TarareoDeNoa>(), ("hud", hud), ("particulas", matParticula));
            var hilosNota = new CuerdaDeLuz[4];
            string[] flags = { BahiaIds.Campana1, BahiaIds.Campana2, BahiaIds.Campana3, BahiaIds.Campana4 };
            Vector3[] rocks = { BahiaMapa.Campana_1, BahiaMapa.Campana_2, BahiaMapa.Campana_3, BahiaMapa.Campana_4 };
            for (int i = 0; i < 4; i++)
            {
                // Campana en su peñasco: al soltar la cuerda, esta vuelve al puesto de Noa.
                GameObject b = Prop("Prop_Campana", Up(rocks[i], 4.6f), 0f, raiz, rock);
                b.transform.localScale = Vector3.one * (1.9f - i * 0.36f);
                Transform act = Node("Soltar_Campana_" + i, Up(rocks[i], 0.2f));
                string nombre = CancionDeNoa.Campana(i);
                Set(act.gameObject.AddComponent<AccionSimple>(), ("texto", $"Soltar la cuerda de {nombre}"), ("bandera", flags[i]), ("aviso", ""), ("sonido", "campana"), ("tono", new[] { 0.6f, 0.8f, 1.05f, 1.4f }[i]), ("interactionRadius", 3.4f));
                // La campana llama mientras su cuerda no ha vuelto: reluce y se la oye con el viento.
                var brilloCampana = new GameObject[1];
                Glow("Brillo_Campana_" + i, new[] { (Up(rocks[i], 4.2f), 2.6f + CancionDeNoa.Tamanos[i] * 1.6f, new Color(1f, 0.78f, 0.48f) * 0.5f) }, brilloCampana, 0.5f);
                Set(act.gameObject.AddComponent<SenalDeInteres>(), ("prohibe", flags[i]), ("brillo", brilloCampana[0]), ("voz", Voz(act, Up(rocks[i], 4.6f), "Sfx_Campana", 14f, 140f)),
                    ("cadaCuanto", 9f + i * 1.3f), ("tono", new[] { 0.6f, 0.8f, 1.05f, 1.4f }[i]), ("alcance", 130f));

                Vector3 rope = BahiaMapa.Cuerdas + new Vector3(i * 1.7f - 2.5f, 0f, i * 0.4f);
                GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                line.name = "Cuerda_" + i;
                Object.DestroyImmediate(line.GetComponent<Collider>());
                line.transform.SetParent(raiz, false);
                line.transform.position = Up(rope, 3.6f);
                line.transform.localScale = new Vector3(0.06f + (3 - i) * 0.03f, 3.6f, 0.06f + (3 - i) * 0.03f);
                line.GetComponent<MeshRenderer>().sharedMaterial = matAlma;
                Transform cord = Node("Cuerda_Tirar_" + i, rope);
                // Campanita al extremo de la cuerda, del tamaño de su campana: se reconoce sin leer nada.
                GameObject campanita = Prop("Prop_Campana", Up(rope, 1.0f), 0f, cord, matAlma);
                campanita.transform.localScale = Vector3.one * (0.22f + 0.34f * CancionDeNoa.Tamanos[i]);
                var cuerda = cord.gameObject.AddComponent<CuerdaCampana>();
                Set(cuerda, ("cancion", cancion), ("nota", i), ("visual", line), ("campanita", campanita.transform), ("requiresFlag", flags[i]), ("interactionRadius", 1.5f));

                // Hilo de luz: al soltar la campana, la cuerda baja por el aire hasta aquí y se queda unida a ella.
                Transform hiloNodo = Node("Hilo_Campana_" + i, Vector3.zero);
                var hilo = hiloNodo.gameObject.AddComponent<LineRenderer>();
                hilo.sharedMaterial = matHilo;
                hilo.widthMultiplier = 0.09f + (3 - i) * 0.02f;
                hilo.positionCount = 0;
                hilo.useWorldSpace = true;
                hilo.numCapVertices = 2;
                hilo.shadowCastingMode = ShadowCastingMode.Off;
                hilo.receiveShadows = false;
                var hiloDeLuz = hiloNodo.gameObject.AddComponent<CuerdaDeLuz>();
                Set(hiloDeLuz, ("bandera", flags[i]), ("campana", b.transform), ("destino", Up(rope, 7.2f)), ("hilo", hilo),
                    ("cuerda", cuerda), ("cuerdaVisual", line), ("particulas", matParticula), ("tono", new[] { 0.6f, 0.8f, 1.05f, 1.4f }[i]), ("todas", flags), ("miradorPuesto", BahiaMapa.Noa + new Vector3(0f, 1.6f, -3f)));
                hilosNota[i] = hiloDeLuz;
            }
            Page("pagina5", BahiaMapa.Pagina_Campanario);
            Set(cancion, ("hilos", hilosNota), ("partitura", PuestoDeNoa()));

            // Cuando vuelve el viento, las corrientes unen los peñascos y las telas se alzan.
            var wind = new GameObject[1];
            var cards = new List<(Vector3, float, Color)>();
            for (int i = 0; i < 40; i++)
            {
                float t = i / 39f;
                cards.Add((Vector3.Lerp(Up(BahiaMapa.Isla_Noa, 3f), Up(BahiaMapa.Campana_4, 3f), t) + new Vector3(Mathf.Sin(t * 19f) * 8f, Mathf.Sin(t * 7f) * 3f, Mathf.Cos(t * 15f) * 8f), 0.7f, new Color(0.6f, 0.76f, 1f) * 0.8f));
            }
            Glow("Corrientes_de_Viento", cards, wind, 1f);
            React(BahiaIds.Cancion, new[] { wind[0] });
        }

        // ------------------------------------------------------------------ Galerías

        static void Galerias()
        {
            GameObject reja = Prop("Prop_Reja", BahiaMapa.Reja, 0f, raiz, rock);
            var box = reja.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 2.9f, 0f);
            box.size = new Vector3(7f, 5.8f, 0.6f);
            Set(reja.AddComponent<AccesoGalerias>(), ("hierro", AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/Sfx_Muros.ogg")));

            Transform player = GameObject.FindWithTag("Player").transform;
            var llama = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            llama.name = "Ascua_Llama";
            Object.DestroyImmediate(llama.GetComponent<Collider>());
            llama.transform.SetParent(player, false);
            llama.transform.localPosition = new Vector3(0.32f, 1.05f, 0.34f);
            llama.transform.localScale = Vector3.one * 0.17f;
            llama.GetComponent<MeshRenderer>().sharedMaterial = OrillaBuilder.Mat("M_Orilla_LuzViva", "Huellas/LuzViva");
            Set(player.gameObject.AddComponent<Ascua>(), ("llama", llama), ("hud", hud));

            Niche("Nicho_Ilen", BahiaMapa.Nicho_Ascua, true);
            Niche("Nicho_Uno", new Vector3(704.6f, -55.9f, 214f), false);
            Niche("Nicho_Dos", new Vector3(708.6f, -55.9f, 150f), false);
            Niche("Nicho_Tres", new Vector3(709.6f, -55.9f, 100f), false);

            Draft("Corriente_Uno", new Vector3(702f, -54f, 222f), new Vector3(16f, 16f, 40f), new Vector3(705.5f, -55f, 214f), Vector3.forward * -1f, 0f);
            Draft("Corriente_Dos", new Vector3(704f, -55f, 150f), new Vector3(16f, 12f, 30f), new Vector3(706.5f, -55f, 150f), Vector3.forward, 4f);
            Draft("Corriente_Tres", new Vector3(707f, -55f, 92f), new Vector3(16f, 12f, 30f), new Vector3(710.5f, -55f, 100f), Vector3.forward * -1f, 8f);

            GameObject r1 = Prop("Alma_Eco", new Vector3(690f, -40f, 270f), 150f, raiz, matRelieve);
            r1.transform.localScale = new Vector3(1.8f, 1.8f, 0.06f);
            Clue("relieve1", new Vector3(692f, -41f, 268f), radius: 4f, requires: BahiaIds.AscuaTomada);
            GameObject r2 = Prop("Alma_Eco", new Vector3(709f, -55f, 183f), 90f, raiz, matRelieve);
            r2.transform.localScale = new Vector3(1.8f, 1.8f, 0.06f);
            Clue("relieve2", new Vector3(706f, -56f, 183f), radius: 4f, requires: BahiaIds.AscuaTomada);
            GameObject r3 = Prop("Alma_Eco", new Vector3(712f, -55f, 118f), 90f, raiz, matRelieve);
            r3.transform.localScale = new Vector3(2.2f, 2.2f, 0.06f);
            Clue("relieve3", new Vector3(709f, -56f, 118f), radius: 4f, requires: BahiaIds.AscuaTomada);

            // Bruma, encogida en su ramal.
            GameObject sentada = Soul("bruma", "Alma_Bruma", Up(BahiaMapa.Cueva_Bruma, -1.9f), 90f, 3.2f, "", BahiaIds.BrumaLuz);
            GameObject pie = Soul("", "Alma_Bruma_Pie", Up(BahiaMapa.Cueva_Bruma, -1.9f), 90f);
            Set(pie.AddComponent<SiguePies>(), ("bandera", BahiaIds.BrumaLuz), ("parar", Ids.Despedidas));
            React(BahiaIds.BrumaLuz, new[] { pie }, new[] { sentada });

            // Grieta.
            Transform g = Node("Grieta", Up(BahiaMapa.Grieta, -2f));
            Set(g.gameObject.AddComponent<GrietaDorada>(), ("requiresFlag", BahiaIds.AscuaTomada), ("forbidsFlag", BahiaIds.GrietaEncendida), ("interactionRadius", 6.5f));
            var cards = new List<(Vector3, float, Color)>();
            for (int i = 0; i < 18; i++)
                cards.Add((new Vector3(712f, -50f + i * 9.5f, 60f), 9f, new Color(1f, 0.72f, 0.36f) * 0.7f));
            var col = new GameObject[1];
            Glow("Columna_Dorada", cards, col, 0.12f);
            GameObject light = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            light.name = "Columna_Nucleo";
            Object.DestroyImmediate(light.GetComponent<Collider>());
            light.transform.SetParent(raiz, false);
            light.transform.position = new Vector3(712f, 32f, 60f);
            light.transform.localScale = new Vector3(4.4f, 84f, 4.4f);
            light.GetComponent<MeshRenderer>().sharedMaterial = matHaz;
            React(BahiaIds.GrietaEncendida, new[] { col[0], light });

            Transform lift = Node("Columna_Luz", new Vector3(712f, -52f, 60f));
            Set(lift.gameObject.AddComponent<ColumnaDeLuz>(), ("requiere", BahiaIds.GrietaEncendida), ("destino", BahiaMapa.Salida_Grieta + Vector3.up * 0.6f), ("hud", hud));
        }

        static void Niche(string name, Vector3 position, bool first)
        {
            Prop("Prop_Nicho", position, 0f, raiz, matCueva);
            var brasa = new GameObject[1];
            Glow(name + "_Brasa", new[] { (Up(position, 1.25f), 1.1f, new Color(1f, 0.62f, 0.28f) * 1.6f) }, brasa, 0.4f);
            Transform t = Node(name, position);
            Set(t.gameObject.AddComponent<NichoAscua>(), ("primero", first), ("brasa", brasa[0]), ("interactionRadius", 3f));
        }

        static void Draft(string name, Vector3 center, Vector3 size, Vector3 refuge, Vector3 dir, float phase)
        {
            Transform t = Node(name, center);
            ParticleSystem dust = LightBurstLike(t, size);
            Set(t.gameObject.AddComponent<CorrienteCueva>(), ("zona", new Bounds(center, size)), ("refugios", new[] { new Bounds(refuge, new Vector3(5f, 6f, 6f)) }), ("polvo", dust), ("direccion", dir), ("desfase", phase), ("calma", 13f));
        }

        /// <summary>Polvo en suspensión: muestra hacia dónde corre el aire.</summary>
        static ParticleSystem LightBurstLike(Transform parent, Vector3 size)
        {
            var go = new GameObject("Polvo");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = 4f;
            main.startSpeed = 0f;
            main.startSize = 0.06f;
            main.startColor = new Color(0.9f, 0.8f, 0.62f, 0.6f);
            main.maxParticles = 70;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 16f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(5f, 3.5f, size.z);
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = 0f; v.y = 0f; v.z = 0f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticula;
            return ps;
        }

        // ------------------------------------------------------------------ Cabo y faro

        static void Cabo()
        {
            Trigger(BahiaIds.CaboLlegada, BahiaMapa.Salida_Grieta, 14f, BahiaIds.GrietaEncendida, "El Cabo del Faro");

            Vector3 center = BahiaMapa.Terraza;
            var ritual = Node("Rito_del_Faro", center).gameObject.AddComponent<LighthouseRitual>();
            var destinos = new[]
            {
                BahiaMapa.Reloj + Vector3.up * 66f, BahiaMapa.Arbol_Rocio + Vector3.up * 4f, BahiaMapa.Campana_4 + Vector3.up * 5f, BahiaMapa.Despertar,
                new Vector3(112f, 60f, 300f), BahiaMapa.Piedra_Puerto, new Vector3(578f, 104f, 270f), new Vector3(340f, 60f, -250f),
            };
            string[] places = { "la torre del reloj", "el árbol de Rocío", "el campanario", "la Orilla", "la marisma", "el puerto", "el acueducto", "el farallón del sur" };
            var landmarks = new List<(string, int)>();
            for (int i = 0; i < places.Length; i++)
                landmarks.Add((places[i], i));

            RitualMirror Mirror(string label, float angle, int correct, int start, float pitch, Vector3[] targets)
            {
                Vector3 p = center + new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad)) * 21f;
                Prop("Prop_Espejo_Pie", p, 0f, raiz, rock);
                Transform head = Node("Cabeza_" + label, Up(p, 1.5f));
                GameObject moon = Prop("Prop_Espejo_Luna", Up(p, 0f), 180f, head, matAlma);
                moon.transform.localPosition = new Vector3(0f, -1.5f, 0f);
                GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beam.name = "Haz";
                Object.DestroyImmediate(beam.GetComponent<Collider>());
                beam.transform.SetParent(head, false);
                beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                beam.transform.localScale = new Vector3(0.7f, 340f, 0.7f);
                beam.transform.localPosition = new Vector3(0f, 0f, 340f);
                beam.GetComponent<MeshRenderer>().sharedMaterial = matHaz;
                beam.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                Transform t = Node("Espejo_" + label, p);
                var m = t.gameObject.AddComponent<RitualMirror>();
                Set(m, ("ritual", ritual), ("displayName", "espejo de " + label), ("correctStep", correct), ("step", start), ("head", head), ("beam", beam.GetComponent<MeshRenderer>()), ("pitch", pitch), ("destinos", targets), ("interactionRadius", 3f));
                return m;
            }

            RitualBrazier Brazier(RitualMirror mirror, float angle)
            {
                Vector3 p = center + new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad)) * 16.5f;
                Prop("Prop_Brasero", p, 0f, raiz, rock);
                var flame = new GameObject[1];
                Glow("Llama_" + mirror.name, new[] { (Up(p, 1.5f), 1.3f, new Color(1f, 0.64f, 0.3f) * 1.8f) }, flame, 0.4f);
                Transform t = Node("Brasero_" + mirror.name, p);
                var b = t.gameObject.AddComponent<RitualBrazier>();
                Set(b, ("ritual", ritual), ("mirror", mirror), ("flame", flame[0]), ("interactionRadius", 2.4f));
                return b;
            }

            RitualMirror espera = Mirror("quien espera", 158f, 0, 3, 0f, destinos);
            RitualMirror vuelve = Mirror("quien vuelve", 128f, 1, 5, 0f, destinos);
            RitualMirror parte = Mirror("quien parte", 98f, 2, 6, 0f, destinos);
            RitualMirror huella = Mirror("la huella", 8f, 2, 6, 34f, null);
            var order = new[] { Brazier(espera, 158f), Brazier(vuelve, 128f), Brazier(parte, 98f) };

            var so = new SerializedObject(ritual);
            SerializedProperty list = so.FindProperty("landmarks");
            list.arraySize = landmarks.Count;
            for (int i = 0; i < landmarks.Count; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = landmarks[i].Item1;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("step").intValue = landmarks[i].Item2;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Transform lensCenter = Node("Lente", BahiaMapa.Faro + Vector3.up * 186f);
            Set(ritual, ("correctOrder", order), ("fourthMirror", huella), ("hud", hud), ("particleMaterial", matParticula), ("lensCenter", lensCenter), ("solvedBanner", "Las tres luces arden sobre la bahía"));
            Transform lens = Node("Lente_Accion", center + new Vector3(15f, 0f, 2f));
            Set(lens.gameObject.AddComponent<RitualLens>(), ("ritual", ritual), ("requiresFlag", Ids.RitoTres), ("forbidsFlag", Ids.FaroEncendido), ("interactionRadius", 3.4f));

            // Quienes vienen a despedirse, y la subida.
            GameObject g = Soul("guardian_umbral", "Alma_Guardian", BahiaMapa.Guardian_Final, 230f, 4f, Ids.FaroEncendido);
            GameObject e = Soul("eloy_final", "Alma_Eloy", center + new Vector3(-16f, 0f, 13f), 120f, 3f);
            GameObject a = Soul("alba_final", "Alma_Alba", center + new Vector3(-19f, 0f, 6f), 90f, 3f);
            GameObject b2 = Soul("bruma_final", "Alma_Bruma_Pie", center + new Vector3(-12f, 0f, 18f), 150f, 3f, BahiaIds.BrumaLuz);
            React(Ids.FaroEncendido, new[] { g }, null, 0f, false);
            React(Ids.Despedidas, new[] { e, a, b2 });

            var steps = new List<(Vector3, float, Color)>();
            var path = new List<Vector3>();
            Vector3 from = Up(BahiaMapa.Guardian_Final, 0.3f) + new Vector3(4f, 0f, 4f), to = BahiaMapa.Umbral + new Vector3(0f, 0.6f, -6f);
            for (int i = 0; i <= 40; i++)
            {
                float t = i / 40f;
                Vector3 p = Vector3.Lerp(from, to, t) + new Vector3(Mathf.Sin(t * 6.2f) * 26f, 0f, Mathf.Cos(t * 6.2f) * 26f - 26f) * Mathf.Sin(t * Mathf.PI);
                path.Add(p);
                steps.Add((p, 2.4f, new Color(1f, 0.86f, 0.6f) * 1.1f));
            }
            var ladder = new GameObject[1];
            Glow("Escalera_de_Luz", steps, ladder, 0.15f);
            React(BahiaIds.EscaleraAbierta, new[] { ladder[0] });
            Transform up = Node("Subida_Final", path[0]);
            Set(up.gameObject.AddComponent<SubidaFinal>(), ("peldanos", path.ToArray()), ("requiresFlag", BahiaIds.EscaleraAbierta), ("forbidsFlag", Ids.Completo), ("interactionRadius", 5f));
        }

        // ------------------------------------------------------------------ Velas

        static void Velas()
        {
            string file = OrillaBuilder.Mats + "/Ventanas.txt";
            if (!File.Exists(file))
                return;
            string[] flags = { BahiaIds.AguaLlega, BahiaIds.Cancion, BahiaIds.RelojMarcha, Ids.FaroEncendido };
            var groups = new List<(Vector3, float, Color)>[4];
            for (int i = 0; i < 4; i++)
                groups[i] = new List<(Vector3, float, Color)>();
            int k = 0;
            foreach (string line in File.ReadAllLines(file))
            {
                string[] c = line.Split(' ');
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                groups[k++ % 4].Add((new Vector3(float.Parse(c[0], inv), float.Parse(c[1], inv), float.Parse(c[2], inv)), 3.4f, new Color(1f, 0.62f, 0.3f) * 1.05f));
            }
            for (int i = 0; i < 4; i++)
            {
                var holder = new GameObject[1];
                Glow("Velas_" + i, groups[i], holder, 0.3f);
                React(flags[i], new[] { holder[0] });
            }
        }

        // ------------------------------------------------------------------ Secuencias

        static CameraShot Shot(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float seconds, string caption = "") =>
            new CameraShot { from = from, to = to, lookFrom = lookFrom, lookTo = lookTo, seconds = seconds, caption = caption };

        static void Sequences()
        {
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Haz_del_Faro";
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            Transform pivot = Node("Linterna", BahiaMapa.Faro + Vector3.up * 186f);
            beam.transform.SetParent(pivot, false);
            beam.transform.localRotation = Quaternion.Euler(92f, 0f, 0f);
            beam.transform.localScale = new Vector3(16f, 900f, 16f);
            beam.transform.localPosition = new Vector3(0f, -30f, 900f);
            beam.GetComponent<MeshRenderer>().sharedMaterial = matHaz;
            Set(pivot.gameObject.AddComponent<SlowSpin>(), ("degreesPerSecond", 9f));

            Vector3 faro = BahiaMapa.Faro;
            var secuencias = Child<BahiaSecuencias>("Secuencias");
            Set(secuencias, ("hud", hud), ("haz", pivot.gameObject), ("interactor", interactor));
            var so = new SerializedObject(secuencias);
            Shots(so.FindProperty("intro"), new[]
            {
                Shot(new Vector3(-20f, 5f, -4f), new Vector3(-16f, 4.6f, -3f), new Vector3(330f, 60f, 100f), new Vector3(330f, 44f, 100f), 9f),
                Shot(new Vector3(-8f, 3f, 6f), new Vector3(-5f, 2.4f, 5f), Up(faro, 200f), Up(faro, 120f), 6f),
            });
            Shots(so.FindProperty("cascadas"), new[]
            {
                Shot(new Vector3(470f, 40f, 170f), new Vector3(500f, 30f, 190f), new Vector3(560f, 90f, 280f), new Vector3(560f, 10f, 280f), 8f),
            });
            Shots(so.FindProperty("marea"), new[]
            {
                Shot(new Vector3(300f, 60f, 200f), new Vector3(340f, 70f, 170f), new Vector3(352f, 150f, 318f), new Vector3(560f, -8f, 100f), 10f),
            });
            Shots(so.FindProperty("faro"), new[]
            {
                Shot(Up(faro, 300f) + new Vector3(90f, 0f, 90f), Up(faro, 340f) + new Vector3(60f, 0f, 70f), Up(faro, 190f), Up(faro, 196f), 7f),
                Shot(new Vector3(440f, 180f, 110f), new Vector3(360f, 150f, 80f), new Vector3(352f, 110f, 318f), Up(faro, 180f), 9f),
            });
            Shots(so.FindProperty("escalera"), new[]
            {
                Shot(Up(BahiaMapa.Terraza, 8f) + new Vector3(30f, 0f, 0f), Up(BahiaMapa.Terraza, 20f) + new Vector3(40f, 0f, -10f), BahiaMapa.Umbral, BahiaMapa.Umbral, 6f),
            });
            so.ApplyModifiedPropertiesWithoutUndo();

            var llamada = Child<Llamada>("Llamada");
            var emitter = new GameObject("Estrellas").AddComponent<ParticleSystem>();
            emitter.transform.SetParent(llamada.transform, false);
            ParticleSystem.MainModule main = emitter.main;
            main.startLifetime = 2.4f;
            main.startSpeed = 0.2f;
            main.startSize = 0.2f;
            main.startColor = new Color(1f, 0.82f, 0.46f);
            main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule e = emitter.emission;
            e.enabled = false;
            emitter.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticula;
            Set(llamada, ("hud", hud), ("estrellas", emitter));
        }

        static void Shots(SerializedProperty p, CameraShot[] shots)
        {
            p.arraySize = shots.Length;
            for (int i = 0; i < shots.Length; i++)
            {
                SerializedProperty e = p.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("from").vector3Value = shots[i].from;
                e.FindPropertyRelative("to").vector3Value = shots[i].to;
                e.FindPropertyRelative("lookFrom").vector3Value = shots[i].lookFrom;
                e.FindPropertyRelative("lookTo").vector3Value = shots[i].lookTo;
                e.FindPropertyRelative("seconds").floatValue = shots[i].seconds;
                e.FindPropertyRelative("caption").stringValue = shots[i].caption;
            }
        }

        static void Musica()
        {
            Set(Child<MusicaDeZona>("Musica"),
                ("centros", new[] { BahiaMapa.Despertar, new Vector3(320f, 88f, 268f), new Vector3(570f, 106f, 335f), new Vector3(490f, 110f, 235f), BahiaMapa.Terraza }),
                ("radios", new[] { 240f, 150f, 110f, 95f, 240f }),
                ("temas", new[] { "despertar", "archivo", "bosque", "islas", "faro" }));
        }

        /// <summary>El menú principal abre el mundo nuevo.</summary>
        static void PatchMenu()
        {
            var active = EditorSceneManager.GetActiveScene();
            var menu = EditorSceneManager.OpenScene("Assets/00_Scenes/Menu_Principal.unity", OpenSceneMode.Additive);
            var main = Object.FindAnyObjectByType<UI.MainMenu>();
            if (main != null)
                Set(main, ("worldScene", GameState.DefaultScene));
            EditorSceneManager.SaveScene(menu);
            EditorSceneManager.CloseScene(menu, true);
            EditorSceneManager.SetActiveScene(active);
        }
    }
}
