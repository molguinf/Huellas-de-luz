using System.Collections.Generic;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Pulido integral de la Bahía (2026-11-27): colisiones de la playa, el puesto de Noa con su partitura,
    /// la Puerta del Viento, señales de los puntos importantes, interfaz propia, ayuda progresiva y los planos
    /// que enseñan qué cambia tras cada acertijo. Todo se calcula con la física de la escena ya construida.
    /// </summary>
    public static partial class BahiaBuilder
    {
        const string FuentesUI = "Assets/Resources/Huellas/Fuentes";

        static void Pulido()
        {
            Physics.SyncTransforms();
            Senales();
            Titulos();
            Interfaz();
            var ayuda = Child<AyudaProgresiva>("Ayuda_Progresiva");
            Set(ayuda, ("hud", hud), ("llamada", Object.FindAnyObjectByType<Llamada>()));
            PlanosDeConsecuencia();
        }

        static float SueloEn(Vector3 p, float desde = 20f)
        {
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * desde, Vector3.down, desde + 40f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<Player.PlayerController>() == null)
                    return h.point.y;
            return p.y;
        }

        static float SueloMasAlto(Vector3 p)
        {
            float mejor = float.NegativeInfinity;
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<Player.PlayerController>() == null)
                    mejor = Mathf.Max(mejor, h.point.y);
            return float.IsNegativeInfinity(mejor) ? p.y : mejor;
        }

        /// <summary>Fuente de sonido en un punto del mundo: se oye antes de verse.</summary>
        static AudioSource Voz(Transform padre, Vector3 donde, string clip, float cerca, float lejos)
        {
            var go = new GameObject("Voz");
            go.transform.SetParent(padre, false);
            go.transform.position = donde;
            var a = go.AddComponent<AudioSource>();
            a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{clip}.ogg");
            a.playOnAwake = false;
            a.loop = false;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = cerca;
            a.maxDistance = lejos;
            a.dopplerLevel = 0f;
            return a;
        }

        // ------------------------------------------------------------------ Playa

        /// <summary>
        /// Las rocas y el arco roto del primer plano de la playa no tenían colisión: se atravesaban. Las medidas son
        /// las de bahia_hitos.py (piedras y arco_roto).
        /// </summary>
        static void RocasDeLaPlaya()
        {
            Physics.SyncTransforms();
            Transform grupo = Node("Colision_Playa", Vector3.zero);
            var rocas = new (float x, float z, float r)[] { (-6, 24, 5.0f), (-13, 13, 2.8f), (6, 30, 3.0f), (3, -27, 3.4f), (-7, -17, 2.0f), (12, -34, 2.2f), (-15, 34, 6.0f), (20, 34, 2.0f), (17, -15, 3.4f), (22, -11, 1.5f), (-36, -28, 7f), (-52, -16, 10f) };
            foreach ((float x, float z, float r) in rocas)
            {
                float y = SueloEn(new Vector3(x, 0f, z));
                var go = new GameObject($"Roca_{x:0}_{z:0}");
                go.transform.SetParent(grupo, false);
                go.transform.position = new Vector3(x, y, z);
                var c = go.AddComponent<CapsuleCollider>();
                c.radius = r * 0.82f;
                c.height = Mathf.Max(r * 1.25f + r * 0.3f, c.radius * 2f);
                c.center = new Vector3(0f, c.height * 0.5f - r * 0.3f, 0f);
            }
            // Arco roto: dos pilares de 3,2 m.
            float ax = -30f, az = 26f;
            foreach ((float s, float alto) in new[] { (-1f, 15.5f), (1f, 9f) })
            {
                Vector3 p = new Vector3(ax + s * 7.5f * 0.5f, 0f, az + s * 7.5f * 0.86f);
                p.y = SueloEn(p) - 0.5f;
                var go = new GameObject("Pilar_Arco");
                go.transform.SetParent(grupo, false);
                go.transform.position = p + Vector3.up * alto * 0.5f;
                go.AddComponent<BoxCollider>().size = new Vector3(3.3f, alto, 3.3f);
            }
        }

        // ------------------------------------------------------------------ Puesto de Noa

        /// <summary>
        /// Un travesaño del que cuelgan las cuatro cuerdas y, delante, una piedra inclinada con seis marcas: la
        /// partitura. Cada marca tiene el tamaño de su campana. Devuelve las marcas en el orden de la canción.
        /// </summary>
        static Renderer[] PuestoDeNoa()
        {
            Vector3 c = BahiaMapa.Cuerdas;
            float suelo = SueloEn(c + new Vector3(0f, 0f, -2.6f));
            Transform puesto = Node("Puesto_de_Noa", c);
            // Travesaño y postes: las cuerdas cuelgan de algo.
            Vector3 izq = c + new Vector3(-3.4f, 0f, -0.1f), der = c + new Vector3(3.2f, 0f, 1.3f);
            foreach (Vector3 p in new[] { izq, der })
            {
                float y = SueloEn(p);
                Caja(puesto, "Poste", new Vector3(p.x, y + 3.8f, p.z), new Vector3(0.3f, 7.6f, 0.3f), Quaternion.identity, matCueva, true);
            }
            Vector3 a = new Vector3(izq.x, SueloEn(izq) + 7.45f, izq.z), b = new Vector3(der.x, SueloEn(der) + 7.45f, der.z);
            Caja(puesto, "Travesano", (a + b) * 0.5f, new Vector3((b - a).magnitude + 0.5f, 0.26f, 0.26f), Quaternion.FromToRotation(Vector3.right, b - a), matCueva, false);

            // Partitura: piedra inclinada hacia quien llega desde Noa.
            Vector3 centro = new Vector3(c.x + 0.1f, suelo, c.z - 2.6f);
            Quaternion inclinada = Quaternion.LookRotation(Vector3.back, Vector3.up) * Quaternion.Euler(-38f, 0f, 0f);
            Caja(puesto, "Pie_Partitura", centro + Vector3.up * 0.4f, new Vector3(3.6f, 0.8f, 0.5f), Quaternion.identity, matCueva, true);
            Vector3 losa = centro + Vector3.up * 1.0f;
            Caja(puesto, "Partitura", losa, new Vector3(4.6f, 0.95f, 0.18f), inclinada, matCueva, false);
            var mat = OrillaBuilder.Mat("M_Bahia_Partitura", "Universal Render Pipeline/Unlit");
            var marcas = new Renderer[CancionDeNoa.Melodia.Length];
            for (int i = 0; i < marcas.Length; i++)
            {
                int nota = CancionDeNoa.Melodia[i];
                float x = (i - 2.5f) * 0.68f + (i >= CancionDeNoa.Principio ? 0.12f : -0.12f);
                GameObject d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                d.name = $"Marca_{i}_{CancionDeNoa.Nombres[nota]}";
                Object.DestroyImmediate(d.GetComponent<Collider>());
                d.transform.SetParent(puesto, false);
                float r = 0.1f + 0.2f * CancionDeNoa.Tamanos[nota];
                d.transform.rotation = inclinada * Quaternion.Euler(90f, 0f, 0f);
                // Cara visible: la que mira a quien llega desde Noa (+Z local de la losa).
                d.transform.position = losa + inclinada * new Vector3(x, 0f, 0.11f);
                d.transform.localScale = new Vector3(r * 2f, 0.03f, r * 2f);
                var mr = d.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                marcas[i] = mr;
            }
            // Una raya separa lo que recuerda Noa de lo que guarda el carillón.
            Caja(puesto, "Separacion", losa + inclinada * new Vector3(0f, 0f, 0.1f), new Vector3(0.04f, 0.8f, 0.03f), inclinada, matAlma, false);
            return marcas;
        }

        static GameObject Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, Quaternion giro, Material mat, bool solida)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = nombre;
            if (!solida)
                Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(padre, false);
            g.transform.SetPositionAndRotation(pos, giro);
            g.transform.localScale = tam;
            var mr = g.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        // ------------------------------------------------------------------ Puerta del Viento

        /// <summary>
        /// Entrada de la bajada al puerto: cuatro postes con farolillos y cordeles de banderines, como en una fiesta de
        /// peregrinos, que cruzan la puerta y bajan por los dos lados del camino. Se ve desde la plaza.
        /// </summary>
        static void PuertaDelViento(DescensoDelViento descenso, Vector3[] ruta)
        {
            Physics.SyncTransforms();
            Transform raizPuerta = Node("Puerta_del_Viento", ruta[0]);
            Vector3 P(float s, float lado, out Vector3 adelante)
            {
                // Punto a s metros por la ruta (sin suavizar), desplazado a un lado.
                float resto = s;
                for (int i = 0; i + 1 < ruta.Length; i++)
                {
                    float l = Vector3.Distance(ruta[i], ruta[i + 1]);
                    if (resto <= l || i + 2 == ruta.Length)
                    {
                        Vector3 d = ruta[i + 1] - ruta[i];
                        adelante = new Vector3(d.x, 0f, d.z).normalized;
                        Vector3 q = Vector3.Lerp(ruta[i], ruta[i + 1], Mathf.Clamp01(resto / l)) + Vector3.Cross(Vector3.up, adelante) * lado;
                        q.y = SueloMasAlto(q);
                        return q;
                    }
                    resto -= l;
                }
                adelante = Vector3.forward;
                return ruta[0];
            }

            var postes = new List<(Vector3 pie, Vector3 alto)>();
            foreach ((float s, float lado, float h) in new[] { (0.5f, -4.0f, 7.2f), (0.5f, 4.0f, 7.2f), (15f, -4.4f, 5.6f), (15f, 4.4f, 5.6f) })
            {
                Vector3 pie = P(s, lado, out _);
                Caja(raizPuerta, "Poste_Viento", pie + Vector3.up * h * 0.5f, new Vector3(0.38f, h, 0.38f), Quaternion.identity, rock, true);
                postes.Add((pie, pie + Vector3.up * h));
            }
            var quietos = new List<(Vector3, float, Color)>();
            var vivos = new List<(Vector3, float, Color)>();
            foreach (var poste in postes)
            {
                Vector3 alto = poste.alto;
                quietos.Add((alto + Vector3.up * 0.4f, 1.1f, new Color(0.5f, 0.62f, 0.95f) * 0.6f));
                vivos.Add((alto + Vector3.up * 0.4f, 1.7f, new Color(1f, 0.74f, 0.42f) * 1.3f));
            }
            var holder = new GameObject[1];
            Glow("Farolillos_Quietos", quietos, holder, 0.3f);
            GameObject farolesQuietos = holder[0];
            Glow("Farolillos_Vivos", vivos, holder, 0.3f);
            GameObject farolesVivos = holder[0];
            farolesQuietos.transform.SetParent(raizPuerta, true);
            farolesVivos.transform.SetParent(raizPuerta, true);

            // Cordeles: cruzando la puerta, cruzando abajo, y a lo largo de la ladera por los dos lados.
            var cordeles = new (Vector3 a, Vector3 b)[]
            {
                (postes[0].alto, postes[1].alto), (postes[2].alto, postes[3].alto), (postes[0].alto, postes[2].alto), (postes[1].alto, postes[3].alto),
            };
            var banderines = new List<Transform>();
            Color[] telas = { new Color(0.86f, 0.84f, 0.78f), new Color(0.46f, 0.56f, 0.80f), new Color(0.80f, 0.66f, 0.46f), new Color(0.62f, 0.70f, 0.86f) };
            int k = 0;
            foreach ((Vector3 a, Vector3 b) in cordeles)
            {
                float largo = Vector3.Distance(a, b);
                int n = Mathf.Max(4, Mathf.RoundToInt(largo / 0.95f));
                var puntos = new Vector3[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    puntos[i] = Vector3.Lerp(a, b, t) + Vector3.down * largo * 0.09f * 4f * t * (1f - t);
                }
                var cuerda = new GameObject("Cordel").AddComponent<LineRenderer>();
                cuerda.transform.SetParent(raizPuerta, false);
                cuerda.useWorldSpace = true;
                cuerda.positionCount = puntos.Length;
                cuerda.SetPositions(puntos);
                cuerda.widthMultiplier = 0.035f;
                cuerda.sharedMaterial = matHilo;
                cuerda.startColor = cuerda.endColor = new Color(0.7f, 0.74f, 0.85f, 0.6f);
                cuerda.shadowCastingMode = ShadowCastingMode.Off;
                for (int i = 1; i < n; i++)
                {
                    Vector3 dir = (puntos[i + 1] - puntos[i - 1]).normalized;
                    var go = new GameObject("Banderin");
                    go.transform.SetParent(raizPuerta, false);
                    go.transform.position = puntos[i];
                    // X local a lo largo del cordel; el triángulo cuelga hacia -Y.
                    go.transform.rotation = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up).normalized, Vector3.Cross(Vector3.Cross(dir, Vector3.up), dir).normalized);
                    go.AddComponent<MeshFilter>().sharedMesh = Banderin(telas[k++ % telas.Length]);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = matAlma;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    banderines.Add(go.transform);
                }
            }

            // Corriente: motas de luz que bajan por la ladera cuando sopla el viento.
            var cor = new GameObject("Corriente_Ladera");
            cor.transform.SetParent(raizPuerta, false);
            Vector3 c0 = P(2f, 0f, out Vector3 adelante0);
            cor.transform.position = c0 + Vector3.up * 1.6f;
            cor.transform.rotation = Quaternion.LookRotation(adelante0 + Vector3.down * 0.5f);
            var ps = cor.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new Color(0.85f, 0.9f, 1f, 0.7f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(7f, 2.5f, 1f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.85f, 0.6f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var pr = cor.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = matParticula;
            pr.shadowCastingMode = ShadowCastingMode.Off;

            AudioSource silbido = Voz(raizPuerta, c0 + Vector3.up * 2f, "Amb_Viento", 6f, 60f);
            silbido.loop = true;
            Set(raizPuerta.gameObject.AddComponent<PuertaDelViento>(), ("requiere", BahiaIds.RelojMarcha), ("banderines", banderines.ToArray()),
                ("farolesQuietos", farolesQuietos), ("farolesVivos", farolesVivos), ("corriente", ps), ("silbido", silbido));
        }

        /// <summary>Banderín triangular, con colores por vértice para el sombreador de las almas (perla, azul, ocre).</summary>
        static Mesh Banderin(Color color)
        {
            string path = $"{OrillaBuilder.Mats}/Banderin_{ColorUtility.ToHtmlStringRGB(color)}.asset";
            var existente = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existente != null)
                return existente;
            var m = new Mesh { name = "Banderin" };
            m.vertices = new[] { new Vector3(-0.28f, 0f, 0f), new Vector3(0.28f, 0f, 0f), new Vector3(0f, -0.62f, 0f) };
            m.colors = new[] { color, color, color * 0.85f };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back };
            m.uv = new[] { Vector2.zero, Vector2.right, Vector2.up };
            m.triangles = new[] { 0, 1, 2 };
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ------------------------------------------------------------------ Señales y títulos

        /// <summary>Los puntos que hacen falta relucen mientras hacen falta. El dorado marca solo la ruta y lo pendiente.</summary>
        static void Senales()
        {
            Color oro = new Color(1f, 0.76f, 0.44f) * 0.55f;
            foreach (Partidor p in Object.FindObjectsByType<Partidor>(FindObjectsSortMode.None))
            {
                var b = new GameObject[1];
                Glow("Brillo_" + p.name, new[] { (p.transform.position + Vector3.up * 1.4f, 2.2f, oro) }, b, 0.5f);
                Set(p.gameObject.AddComponent<SenalDeInteres>(), ("requiere", "alba.cuenta"), ("prohibe", BahiaIds.AguaLlega), ("brillo", b[0]));
            }
            ArgollaBarca argolla = Object.FindAnyObjectByType<ArgollaBarca>();
            if (argolla != null)
            {
                var b = new GameObject[1];
                Glow("Brillo_Argolla", new[] { (argolla.transform.position + Vector3.up * 0.6f, 1.6f, oro) }, b, 0.5f);
                Set(argolla.gameObject.AddComponent<SenalDeInteres>(), ("requiere", BahiaIds.MuralMarea), ("prohibe", BahiaIds.BarcaAmarrada), ("brillo", b[0]),
                    ("voz", Voz(argolla.transform, argolla.transform.position, "Sfx_Muros", 6f, 60f)), ("cadaCuanto", 14f), ("tono", 1.6f), ("alcance", 50f));
            }
            foreach (NichoAscua n in Object.FindObjectsByType<NichoAscua>(FindObjectsSortMode.None))
                if (n.name == "Nicho_Ilen")
                    Set(n.gameObject.AddComponent<SenalDeInteres>(), ("requiere", BahiaIds.RejaAbierta), ("prohibe", BahiaIds.AscuaTomada),
                        ("voz", Voz(n.transform, n.transform.position + Vector3.up, "Sfx_Brasero", 4f, 40f)), ("cadaCuanto", 7f), ("alcance", 45f));
        }

        static void Titulos()
        {
            Trigger("zona.paso", BahiaMapa.Paso[4], 10f, BahiaIds.GuardianInicio, "El Paso de los Caminantes");
            Trigger("zona.marisma", BahiaMapa.Tadeo, 9f, "", "La Marisma de la Niebla");
            Trigger("zona.jardines", BahiaMapa.Subida_Jardines[6], 10f, "", "Los Jardines del Acueducto");
            Trigger("zona.campanario", BahiaMapa.Escala_Cima, 9f, "", "El Campanario de los Vientos");
            Trigger("zona.galerias", BahiaMapa.Galeria[3], 9f, BahiaIds.RejaAbierta, "Las Galerías del Eco");
        }

        static void Interfaz()
        {
            Font F(string n) => AssetDatabase.LoadAssetAtPath<Font>($"{FuentesUI}/{n}.ttf");
            Set(hud.gameObject.AddComponent<InterfazBahia>(), ("hud", hud), ("texto", F("CormorantGaramond-latin-600-normal")),
                ("cursiva", F("CormorantGaramond-latin-500-italic")), ("nombres", F("CormorantGaramond-latin-700-normal")));
        }

        // ------------------------------------------------------------------ Planos

        /// <summary>
        /// Lo que cambia tras la canción, la reja y el reloj, filmado desde sitios libres. Si un plano no encuentra
        /// sitio, se avisa en el registro: no se deja una cámara metida en la roca.
        /// </summary>
        static void PlanosDeConsecuencia()
        {
            var secuencias = Object.FindAnyObjectByType<BahiaSecuencias>();
            var so = new SerializedObject(secuencias);

            // Canción: las corrientes vuelven entre los peñascos, vistas desde fuera del campanario.
            Vector3 campanario = (BahiaMapa.Isla_Noa + BahiaMapa.Campana_4) * 0.5f + Vector3.up * 6f;
            Vector3 c1 = EncuadreSeguro.Buscar(campanario, new Vector3(-1f, 0f, -0.8f), 52f, 14f, campanario, BahiaMapa.Cuerdas + Vector3.up * 4f);
            Vector3 c2 = EncuadreSeguro.Buscar(campanario, new Vector3(-1f, 0f, -0.4f), 44f, 10f, campanario);
            Plan(so, "cancion", EncuadreSeguro.Plano(c1, c2, BahiaMapa.Cuerdas + Vector3.up * 5f, campanario, 6.5f));

            // Reja: se levanta al otro lado de la bahía, y el fondo descubierto lleva hasta ella.
            Vector3 reja = BahiaMapa.Reja + Vector3.up * 4f;
            Vector3 r1 = EncuadreSeguro.Buscar(reja, new Vector3(-0.6f, 0f, -1f), 26f, 7f, reja);
            Vector3 r2 = EncuadreSeguro.Buscar(reja, new Vector3(-0.8f, 0f, -0.7f), 20f, 5f, reja);
            Vector3 bajamar = BahiaMapa.Bajamar[4] + Vector3.up * 2f;
            Vector3 r3 = EncuadreSeguro.Buscar(bajamar, new Vector3(-0.2f, 0f, -1f), 40f, 20f, bajamar, reja);
            Plan(so, "reja", EncuadreSeguro.Plano(r1, r2, reja, reja + Vector3.up * 3f, 5.5f),
                EncuadreSeguro.Plano(r3, r3 + new Vector3(10f, 0f, 0f), BahiaMapa.Bajamar[1], reja, 5f));

            // Puerta del Viento: desde la plaza, con los banderines y la bajada al fondo.
            Vector3 puerta = BahiaMapa.Bajada_Puerto[0] + Vector3.up * 3f;
            Vector3 hacia = BahiaMapa.Bajada_Puerto[0] - BahiaMapa.Bajada_Puerto[2];
            Vector3 p1 = EncuadreSeguro.Buscar(puerta, hacia, 16f, 4f, puerta, BahiaMapa.Bajada_Puerto[2]);
            Vector3 p2 = EncuadreSeguro.Buscar(puerta, hacia, 11f, 3f, puerta, BahiaMapa.Bajada_Puerto[2]);
            Plan(so, "puerta", EncuadreSeguro.Plano(p1, p2, puerta, BahiaMapa.Bajada_Puerto[3], 5f));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Plan(SerializedObject so, string campo, params CameraShot[] planos)
        {
            for (int i = 0; i < planos.Length; i++)
            {
                CameraShot s = planos[i];
                if (EncuadreSeguro.PlanoLibre(s))
                    continue;
                // Primero sin desplazarse; después mirando solo a lo principal; si nada sirve, se avisa.
                CameraShot quieto = s;
                quieto.to = s.from;
                CameraShot fijo = quieto;
                fijo.lookTo = s.lookFrom;
                if (EncuadreSeguro.PlanoLibre(quieto)) planos[i] = quieto;
                else if (EncuadreSeguro.PlanoLibre(fijo)) planos[i] = fijo;
                else
                {
                    CameraShot alto = fijo;
                    alto.from = alto.to = EncuadreSeguro.Buscar(s.lookFrom, s.from - s.lookFrom, Vector3.Distance(s.from, s.lookFrom), 6f, s.lookFrom);
                    planos[i] = alto;
                    if (!EncuadreSeguro.PlanoLibre(alto))
                        Debug.LogWarning($"BAHIA plano «{campo}» sin sitio libre: {alto.from}");
                }
                Debug.Log($"BAHIA plano «{campo}» {i} corregido: {planos[i].from} → {planos[i].to}");
            }
            Shots(so.FindProperty(campo), planos);
        }
    }
}
