using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Bahia;
using Unity.Cinemachine;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class PasoRescoldo : MonoBehaviour
    {
        public const string Cantera = "rescoldo.a2.cantera", Fuelles = "rescoldo.a3.fuelles";
        public const string A2 = "rescoldo.a2.completado", A3 = "rescoldo.a3.completado", Pie = "rescoldo.a3.pie";
        const string CpCantera = "rescoldo.cp.cantera", CpFuelles = "rescoldo.cp.fuelles", CpPie = "rescoldo.cp.escala";
        static readonly Vector3 Mirador = RescoldoMapa.Celdas_Pie + new Vector3(-3f, 74.05f, 28.35f);
        // La llegada queda delante de los bancales empinados y sobre el suelo de la terraza norte.
        internal static readonly Vector3 Entrada = RescoldoMapa.Obsidiana_Entrada + new Vector3(-18f, 0.3f, 0f);
        internal static readonly Vector3[] TrazadoOriental = Unir(
            new[] { Mirador, new Vector3(-269, 80.05f, 3), new Vector3(-254, 79, 9), new Vector3(-224, 73, 3) },
            RecortarPuente(), new[] {
                new Vector3(-38, 90.16f, 0), new Vector3(-29, 90.16f, 0),
                new Vector3(-29, 90.16f, -16), new Vector3(-17, 90.16f, -28),
                new Vector3(0, 90.16f, -32), new Vector3(17, 90.16f, -28),
                new Vector3(29, 90.16f, -16), new Vector3(29, 90.16f, 0),
                new Vector3(38, 90.16f, 0)
            }, LlegadaCantera(), new[] { Entrada + Vector3.right * 3f });
        internal static readonly Vector3 Taller = RescoldoMapa.Fuelles + Vector3.up * 0.4f;
        internal static readonly Vector3[] TrazadoCornisa = Unir(
            new[] { Mirador, Mirador + new Vector3(0, 0, 1.1f), new Vector3(-279, 80, 13) },
            PrimerosNodosCornisa(), new[] {
                new Vector3(-250.30f, 131.74f, 180.52f),
                new Vector3(-245.84f, 135.89f, 185.25f),
                new Vector3(-240.91f, 140.32f, 190.26f),
                new Vector3(-235.50f, 145.17f, 195.52f),
                new Vector3(-230.40f, 145.17f, 200.29f),
                new Vector3(-227.63f, 145.17f, 202.81f),
                new Vector3(-224f, 145.24f, 194f),
                new Vector3(-218f, 145.30f, 188.5f),
                new Vector3(-207f, 145.35f, 191f),
                new Vector3(-198f, 145.40f, 198f),
                new Vector3(-195f, 145.40f, 204f), Taller
            });
        internal static readonly Vector3 PieEscala = RescoldoMapa.Pie_Escala;
        public RescoldoSesion Sesion { get; private set; }
        public ProgresoRescoldo Estado => Sesion.Progreso;
        public bool Activo => Estado.Tiene(ContenidoRescoldo.A1);
        internal Material Piedra, Hierro, Brasa, Alma;
        readonly List<UnityEngine.Object> recursos = new List<UnityEngine.Object>();
        static Vector3[] cornisa => TrazadoCornisa;
        static Vector3[] oriental => TrazadoOriental;
        GameObject puente, senda, toboganCantera, toboganFuelles;
        GameObject bocaCantera, bocaFuelles;
        Vector3[] descensoCantera, descensoFuelles;
        Vector3 llegadaCanal;
        internal Vector3 Desembarco => llegadaCanal;
        GameObject canalEnUso;
        CinemachineCamera camaraCanal;
        ParticleSystem estelaCanal;
        AudioSource vientoCanal;
        readonly RaycastHit[] choquesCamara = new RaycastHit[12];
        Mesh piedraPuente;
        Material materialPuente;
        ObsidianaA2 cantera;
        FuellesA3 fuelles;
        FinalRescoldo final;
        ExtrasRescoldo extras;
        bool viajando;
        Vector3 puntoPie;
        internal Vector3 PuntoPie => puntoPie;

        public void Conectar(RescoldoSesion sesion)
        {
            Sesion = sesion;
            // Reutiliza los shaders de escena y da a estas piezas sus propios colores.
            Piedra = MaterialNuevo("Basalto", new Color(0.25f, 0.21f, 0.24f), 0.19f);
            Hierro = MaterialNuevo("Hierro de las galerías", new Color(0.18f, 0.14f, 0.12f), 0.46f);
            Brasa = MaterialNuevo("Brasa", new Color(0.64f, 0.25f, 0.07f), 0.3f, new Color(1.4f, 0.43f, 0.10f));
            Shader shaderAlma = Shader.Find("Huellas/CalderaAlma");
            Alma = shaderAlma != null ? new Material(shaderAlma) : Piedra;
            if (Alma != Piedra) recursos.Add(Alma);
            PrepararPiedraPuente();

            puente = CrearPasoOriental();
            senda = new GameObject("Cornisa del Viento");
            senda.transform.SetParent(transform, false);
            var piedraCornisa = MaterialNuevo("Sillería de la Cornisa", new Color(.34f, .29f, .32f), .18f);
            for (int i = 1; i <= 3; i++)
                ConstruirVanos(senda.transform, cornisa[i - 1], cornisa[i], piedraCornisa, piedraCornisa);
            SueloContinuo(senda, cornisa, 5.2f);
            cantera = new GameObject("A2 - Obsidiana").AddComponent<ObsidianaA2>();
            cantera.transform.SetParent(transform, false);
            cantera.Conectar(this);
            fuelles = new GameObject("A3 - Fuelles").AddComponent<FuellesA3>();
            fuelles.transform.SetParent(transform, false);
            fuelles.Conectar(this);

            puntoPie = PieEscala;
            if (SendaRescoldo.Suelo(puntoPie, sesion.Protagonista.transform, out Vector3 suelo)) puntoPie = suelo;
            llegadaCanal = puntoPie + new Vector3(9f, 0f, -9f);
            if (SendaRescoldo.Suelo(llegadaCanal, sesion.Protagonista.transform, out Vector3 sueloCanal))
                llegadaCanal = sueloCanal + Vector3.up * .07f;
            descensoCantera = CurvaCanal(new[] { Entrada + new Vector3(21, 0, 13), new Vector3(209, 82, 89),
                new Vector3(173, 29, 147), new Vector3(158, 6, 207), llegadaCanal });
            descensoFuelles = CurvaCanal(new[] { fuelles.Salida, new Vector3(-152, 124, 226),
                new Vector3(-75, 83, 225), new Vector3(33, 42, 212), new Vector3(115, 8, 214), llegadaCanal });
            toboganCantera = CrearCanal("Canal de la Cantera", descensoCantera);
            toboganFuelles = CrearCanal("Canal de los Fuelles", descensoFuelles);
            bocaCantera = CrearBocaCanal(descensoCantera);
            bocaFuelles = CrearBocaCanal(descensoFuelles);
            var desembarco = new GameObject("Desembarco fuera del rellano");
            desembarco.transform.SetParent(transform, false);
            BloquePuente(desembarco.transform, "Umbral del canal", llegadaCanal - Vector3.up*.14f,
                new Vector3(3.6f,.28f,3.6f), Piedra, true);
            Accion(transform, llegadaCanal, () => "Remontar a la Cantera",
                VolverCantera, () => Activo && Estado.Tiene(A2) && !Estado.Tiene(A3) && !viajando);
            Checkpoint(CpCantera, Entrada, Vector3.right);
            Checkpoint(CpFuelles, Taller, Vector3.back);
            Checkpoint(CpPie, llegadaCanal, puntoPie - llegadaCanal);
            final = new GameObject("Cierre de El Rescoldo").AddComponent<FinalRescoldo>();
            final.transform.SetParent(transform, false);
            final.Conectar(this);
            extras = new GameObject("Exploración de El Rescoldo").AddComponent<ExtrasRescoldo>();
            extras.transform.SetParent(transform, false);
            extras.Conectar(this);
            Estado.Cambio += Cambio;
            Estado.Restaurado += Aplicar;
            Aplicar();
            Physics.SyncTransforms();
        }

        static Vector3[] RecortarPuente()
        {
            Vector3[] original = RescoldoMapa.Puente_Escoria;
            return new[] { original[1], original[2], original[3] };
        }

        static Vector3[] LlegadaCantera()
        {
            Vector3[] original = RescoldoMapa.Puente_Veta;
            return new[] { original[0], original[1], original[2], Entrada };
        }

        static Vector3[] PrimerosNodosCornisa()
        {
            var nodos = new Vector3[13];
            System.Array.Copy(RescoldoMapa.Cornisa_Viento, nodos, nodos.Length);
            return nodos;
        }

        static Vector3[] Unir(params Vector3[][] segmentos)
        {
            var puntos = new List<Vector3>();
            foreach (var segmento in segmentos) puntos.AddRange(segmento);
            return puntos.ToArray();
        }

        GameObject CrearPasoOriental()
        {
            var raiz = new GameObject("Puente oriental");
            raiz.transform.SetParent(transform, false);
            // Una rasante común une el mirador, el puente y ambos accesos a la Fragua.
            SueloContinuo(raiz, oriental, 5.72f);
            var silleria = MaterialNuevo("Sillería del acueducto", new Color(.35f, .30f, .34f), .18f);
            var canto = MaterialNuevo("Piedra labrada", new Color(.43f, .37f, .40f), .21f);
            // Un único rellano abre el paso hacia la Cornisa frente al mirador de Lía.
            BloquePuente(raiz.transform, "Rellano del Viento", new Vector3(-273.75f, 79.62f, 5.65f),
                new Vector3(14.5f, .86f, 17f), silleria, true);
            for (int i = 2; i < oriental.Length; i++)
            {
                Vector3 a = oriental[i - 1], b = oriental[i];
                // La estructura original sostiene los vanos largos. El piso y el pretil nuevos los unifican.
                if (Mathf.Abs(a.x) < 40f && Mathf.Abs(b.x) < 40f) continue;
                bool arcosExistentes = i == 5 || i == 6 || i == 17 || i == 18;
                ConstruirVanos(raiz.transform, a, b, silleria, canto, arcosExistentes);
            }
            CrearApoyoFragua(raiz.transform);
            return raiz;
        }

        void PrepararPiedraPuente()
        {
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (r.name != "Puentes_Piedra_Solido") continue;
                Color[] colores = r.GetComponent<MeshFilter>().sharedMesh.colors;
                if (colores.Length == 0) return;
                Color medio = Color.clear;
                foreach (Color color in colores) medio += color;
                medio /= colores.Length;
                var plantilla = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piedraPuente = Instantiate(plantilla.GetComponent<MeshFilter>().sharedMesh);
                Destroy(plantilla);
                var tintes = new Color[piedraPuente.vertexCount];
                Array.Fill(tintes, medio);
                piedraPuente.colors = tintes;
                piedraPuente.uv2 = new Vector2[piedraPuente.vertexCount];
                materialPuente = r.sharedMaterial;
                recursos.Add(piedraPuente);
                return;
            }
        }

        Transform BloquePuente(Transform raiz, string nombre, Vector3 p, Vector3 escala, Material respaldo, bool solido = false)
        {
            var pieza = Pieza(raiz, nombre, p, escala, respaldo, solido);
            if (piedraPuente != null)
            {
                pieza.GetComponent<MeshFilter>().sharedMesh = piedraPuente;
                var r = pieza.GetComponent<MeshRenderer>();
                r.sharedMaterial = materialPuente;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return pieza;
        }

        void ConstruirVanos(Transform raiz, Vector3 a, Vector3 b, Material silleria, Material canto, bool arcosExistentes = false)
        {
            Vector3 d = b - a;
            Vector3 lateral = Vector3.Cross(Vector3.up, d).normalized;
            Quaternion eje = Quaternion.LookRotation(d);
            int losas = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 3f));
            for (int i = 0; i < losas; i++)
            {
                Vector3 centro = Vector3.Lerp(a, b, (i + .5f) / losas);
                BloquePuente(raiz, "Losa del puente", centro - Vector3.up * (arcosExistentes ? .49f : .55f),
                    new Vector3(5.7f, 1.08f, d.magnitude / losas + .025f), silleria).rotation = eje;
            }
            if (d.magnitude < 5f) return;
            int vanos = Mathf.CeilToInt(d.magnitude / 16f);
            for (int vano = 0; vano < vanos; vano++)
            {
                Vector3 inicio = Vector3.Lerp(a, b, vano / (float)vanos);
                Vector3 fin = Vector3.Lerp(a, b, (vano + 1f) / vanos);
                if (!arcosExistentes && (vano > 0 || d.magnitude > 8f))
                {
                    float altura = Physics.Raycast(inicio - Vector3.up * 6f, Vector3.down, out RaycastHit suelo,
                        125f, ~0, QueryTriggerInteraction.Ignore) ? Mathf.Max(8f, inicio.y - suelo.point.y) : 30f;
                    BloquePuente(raiz, "Pila de basalto", inicio - Vector3.up * (altura * .5f + .6f),
                        new Vector3(4.65f, altura, 2.15f), silleria).rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(d, Vector3.up));
                    for (int hilada = 0; hilada < 3; hilada++)
                        BloquePuente(raiz, "Cornisa de la pila", inicio - Vector3.up * (1.25f + hilada * 1.9f),
                            new Vector3(4.95f, .29f, 2.45f), canto).rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(d, Vector3.up));
                }
                Vector3 PuntoArco(float t) => Vector3.Lerp(inicio, fin, t) - Vector3.up * (.77f + 4.6f * (2f * t - 1f) * (2f * t - 1f));
                for (int dovela = 0; !arcosExistentes && dovela < 12; dovela++)
                {
                    Vector3 p = PuntoArco(dovela / 12f);
                    Vector3 q = PuntoArco((dovela + 1f) / 12f);
                    BloquePuente(raiz, "Dovela", (p + q) * .5f, new Vector3(4.9f, .65f, Vector3.Distance(p, q) + .06f),
                        dovela % 3 == 0 ? canto : silleria).rotation = Quaternion.LookRotation(q - p);
                }
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    Vector3 borde = lateral * (lado * 2.61f);
                    float largo = Vector3.Distance(inicio, fin);
                    BloquePuente(raiz, "Pretil de piedra", (inicio + fin) * .5f + borde + Vector3.up * .50f,
                        new Vector3(.37f, 1f, largo), silleria, true).rotation = eje;
                    BloquePuente(raiz, "Remate del pretil", (inicio + fin) * .5f + borde + Vector3.up * 1.03f,
                        new Vector3(.49f, .13f, largo), canto).rotation = eje;
                }
            }
        }

        void SueloContinuo(GameObject raiz, Vector3[] ruta, float ancho)
        {
            var vertices = new Vector3[ruta.Length * 2];
            var caras = new int[(ruta.Length - 1) * 6];
            for (int i = 0; i < ruta.Length; i++)
            {
                Vector3 antes = i == 0 ? ruta[1] - ruta[0] : ruta[i] - ruta[i - 1];
                Vector3 despues = i == ruta.Length - 1 ? antes : ruta[i + 1] - ruta[i];
                Vector3 n0 = Vector3.Cross(Vector3.up, antes).normalized;
                Vector3 n1 = Vector3.Cross(Vector3.up, despues).normalized;
                Vector3 normal = (n0 + n1).normalized;
                Vector3 lado = normal * (ancho * .5f / Mathf.Max(.65f, Vector3.Dot(normal, n1)));
                vertices[i * 2] = ruta[i] - lado;
                vertices[i * 2 + 1] = ruta[i] + lado;
                if (i == 0) continue;
                int v = (i - 1) * 2, c = (i - 1) * 6;
                caras[c] = v;
                caras[c + 1] = v + 2;
                caras[c + 2] = v + 1;
                caras[c + 3] = v + 1;
                caras[c + 4] = v + 2;
                caras[c + 5] = v + 3;

            }
            var suelo = new Mesh { name = raiz.name + " · suelo continuo", vertices = vertices, triangles = caras };
            recursos.Add(suelo);
            raiz.AddComponent<MeshCollider>().sharedMesh = suelo;
        }

        void CrearApoyoFragua(Transform padre)
        {
            // Las juntas de las losas del paseo anular son decorativas.
            const int lados = 96;
            var vertices = new Vector3[lados * 2];
            var caras = new int[lados * 6];
            Vector3 nivel = RescoldoMapa.Fragua + Vector3.up * .06f;
            for (int i = 0; i < lados; i++)
            {
                float angulo = 2f * Mathf.PI * i / lados;
                var radio = new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo));
                int v = i * 2, siguiente = (v + 2) % vertices.Length, c = i * 6;
                vertices[v] = nivel + radio * 2.85f;
                vertices[v + 1] = nivel + radio * 41.20f;
                if (i % 2 == 0)
                {
                    // La entrecalle entre el salón y el paseo exterior recibe una canaleta de basalto.
                    float giro = (i + 1f) * 360f / lados;
                    Vector3 radial = Quaternion.Euler(0, -giro, 0) * Vector3.right;
                    BloquePuente(padre, "Sillería entre anillos", nivel + radial * 19.8f - Vector3.up * .22f,
                        new Vector3(2.68f, .36f, 7.65f), Piedra).rotation = Quaternion.LookRotation(radial);
                }
                caras[c] = v;
                caras[c + 1] = siguiente;
                caras[c + 2] = v + 1;
                caras[c + 3] = v + 1;
                caras[c + 4] = siguiente;
                caras[c + 5] = siguiente + 1;
            }
            var suelo = new Mesh { name = "Apoyo bajo las losas de la Fragua", vertices = vertices, triangles = caras };
            recursos.Add(suelo);
            var anillo = new GameObject(suelo.name);
            anillo.transform.SetParent(padre, false);
            anillo.AddComponent<MeshCollider>().sharedMesh = suelo;
        }

        void Cambio(string id) => Aplicar();
        void Aplicar()
        {
            puente.SetActive(Activo);
            senda.SetActive(Activo && Estado.Tiene(A2));
            bocaCantera.SetActive(Activo && Estado.Tiene(A2));
            bocaFuelles.SetActive(Activo && Estado.Tiene(A3));
            cantera.gameObject.SetActive(Activo);
            fuelles.gameObject.SetActive(Activo && Estado.Tiene(A2));
            if (Activo) cantera.Restaurar();
            if (Estado.Tiene(A2)) fuelles.Restaurar();
            extras.Restaurar();
        }

        void OnDestroy()
        {
            if (Sesion != null && Estado != null)
            {
                Estado.Cambio -= Cambio;
                Estado.Restaurado -= Aplicar;
            }
            foreach (var recurso in recursos) Destroy(recurso);
        }

        void Update()
        {
            if (!Activo || !Sesion.Lista || Sesion.Hud.Modal || !Sesion.Protagonista.IsGrounded) return;
            Vector3 p = Sesion.Protagonista.transform.position;
            if (!Estado.Tiene(Cantera) && Vector3.Distance(p, Entrada) < 8f) Estado.Activar(Cantera, CpCantera);
            if (Estado.Tiene(A2) && !Estado.Tiene(Fuelles) && Vector3.Distance(p, Taller) < 8f) Estado.Activar(Fuelles, CpFuelles);
        }

        public string Zona(Vector3 p)
        {
            if (!Activo) return null;
            if (canalEnUso != null) return "CANAL DE CENIZA";
            if (Estado.Tiene(Pie) && !Estado.Tiene(FinalRescoldo.A4) && Cerca(p, puntoPie, 20f)) return "LA NOCHE DE LA CAÍDA";
            if (final != null && final.Activo && final.Permitido(p) && p.y > 110f)
                return p.y >= 199f ? "GRAN ESCALA" : "EL VADO EN LA CORRIENTE";
            if (Cerca(p, Entrada, 38f)) return "CANTERA DE OBSIDIANA";
            if (Cerca(p, Taller, 35f)) return "LOS FUELLES";
            if (Cerca(p, puntoPie, 15f)) return "PIE DE LA ESCALA";
            return null;
        }

        public string Objetivo()
        {
            if (final != null && final.Activo) return final.Objetivo();
            if (Estado.Tiene(A3)) return "Baja por el tobogán de los Fuelles al Pie de la Escala.";
            if (Estado.Tiene(Fuelles)) return fuelles.Objetivo();
            if (Estado.Tiene(A2))
                return Cerca(Sesion.Protagonista.transform.position, puntoPie, 15f) ?
                    "Regresa por el canal a la Cantera para continuar hacia los Fuelles." :
                    "Vuelve hacia Las Celdas y toma la Cornisa del Viento hacia los Fuelles.";
            if (Estado.Tiene(Cantera)) return cantera.Objetivo();
            return "Cruza los puentes desde el mirador de Las Celdas hasta la Cantera.";
        }

        public Vector3 Destino()
        {
            if (final != null && final.Activo) return final.Destino();
            if (Estado.Tiene(A2) && Cerca(Sesion.Protagonista.transform.position, puntoPie, 15f)) return llegadaCanal;
            if (Estado.Tiene(A3)) return fuelles.Salida;
            if (Estado.Tiene(Fuelles)) return fuelles.Destino();
            if (Estado.Tiene(A2)) return Taller;
            if (Estado.Tiene(Cantera)) return cantera.Destino();
            return Entrada;
        }

        public bool Permitido(Vector3 p) => Activo && ((final != null && final.Permitido(p)) ||
            (extras != null && extras.Permitido(p)) || Cerca(p, Entrada, 38f) || Sobre(p, oriental, 5f) ||
            (Estado.Tiene(A2) && (Cerca(p, Taller, 35f) || Sobre(p, cornisa, 5f))) ||
            (Estado.Tiene(A2) && Cerca(p, puntoPie, 15f)));

        static bool Cerca(Vector3 p, Vector3 c, float radio) => (p - c).sqrMagnitude < radio * radio;

        internal static bool Sobre(Vector3 p, Vector3[] ruta, float radio)
        {
            for (int i = 1; i < ruta.Length; i++)
                if (Cerca(p, Proyectar(p, ruta[i - 1], ruta[i]), radio)) return true;
            return false;
        }

        static Vector3 Proyectar(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            return a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 0.001f));
        }

        public List<Vector3> Ruta(Vector3 p)
        {
            if (!Activo) return null;
            if (final != null && final.Activo && final.Permitido(p)) return new List<Vector3> { p, final.Destino() };
            if (Estado.Tiene(A2) && Cerca(p, puntoPie, 15f)) return new List<Vector3> { p, llegadaCanal };
            if (Estado.Tiene(Fuelles) && Cerca(p, Taller, 35f))
                return new List<Vector3> { p, Destino() };
            if (!Estado.Tiene(A2) && Cerca(p, Entrada, 30f))
                return new List<Vector3> { p, Destino() };
            if (!Permitido(p) && !A1Celdas.Contiene(p)) return null;
            Vector3[] ruta = Estado.Tiene(A2) ? cornisa : oriental;
            bool volver = Estado.Tiene(A2) && !Sobre(p, cornisa, 5f) && (Sobre(p, oriental, 8f) || Cerca(p, Entrada, 40f));
            if (volver) ruta = oriental;
            int tramo = 1;
            Vector3 inicio = ruta[0];
            float menor = float.PositiveInfinity;
            for (int i = 1; i < ruta.Length; i++)
            {
                Vector3 q = Proyectar(p, ruta[i - 1], ruta[i]);
                float d = (p - q).sqrMagnitude;
                if (d < menor) { menor = d; inicio = q; tramo = i; }
            }
            if (menor > 11f * 11f)
                return p.y >= 79f && A1Celdas.Contiene(p) ? new List<Vector3> { p, Mirador } : null;
            var resultado = new List<Vector3> { p, inicio };
            if (volver)
                for (int i = tramo - 1; i >= 0; i--) resultado.Add(ruta[i]);
            else
                for (int i = tramo; i < ruta.Length; i++) resultado.Add(ruta[i]);
            return resultado;
        }

        public void Ayuda()
        {
            if (final != null && final.Activo && final.Permitido(Sesion.Protagonista.transform.position))
            { final.Ayuda(); return; }
            if (Zona(Sesion.Protagonista.transform.position) == "CANTERA DE OBSIDIANA" && !Estado.Tiene(A2)) cantera.Ayuda();
            if (Zona(Sesion.Protagonista.transform.position) == "LOS FUELLES" && !Estado.Tiene(A3)) fuelles.Ayuda();
        }

        internal GameObject Camino(string nombre, Vector3[] nodos, bool sueloSolido = true, bool pretiles = true, int primerPretil = 1)
        {
            var raiz = new GameObject(nombre);
            raiz.transform.SetParent(transform, false);
            for (int i = 1; i < nodos.Length; i++)
            {
                Vector3 a = nodos[i - 1], b = nodos[i];
                if (Vector3.Distance(a,b) < 0.05f) continue;
                Vector3 d = b - a;
                var losa = Pieza(raiz.transform, nombre, (a + b) / 2 - Vector3.up * 0.24f,
                    new Vector3(5.2f, 0.48f, d.magnitude + 0.35f), Piedra, sueloSolido);
                losa.rotation = Quaternion.LookRotation(d);
                if (!pretiles || i < primerPretil) continue;
                Vector3 lado = Vector3.Cross(Vector3.up, d).normalized;
                for (int signo = -1; signo <= 1; signo += 2)
                    Linea(raiz.transform, a + lado * (signo * 2.51f) + Vector3.up * 0.6f,
                        b + lado * (signo * 2.51f) + Vector3.up * 0.6f, Hierro, 0.16f, true);
            }
            return raiz;
        }

        internal void Checkpoint(string id, Vector3 p, Vector3 adelante)
        {
            var go = new GameObject(id);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(p + Vector3.up * 0.1f, Quaternion.LookRotation(adelante));
            go.AddComponent<PuntoSeguroCeniza>().AsignarId(id);
        }

        public void BajarAlPie()
        {
            if (!viajando) StartCoroutine(Deslizar(descensoFuelles, toboganFuelles, () => Estado.Activar(Pie, CpPie)));
        }

        public void BajarCantera()
        {
            if (!viajando) StartCoroutine(Deslizar(descensoCantera, toboganCantera, null));
        }

        void VolverCantera()
        {
            if (viajando) return;
            var vuelta = (Vector3[])descensoCantera.Clone();
            Array.Reverse(vuelta);
            toboganCantera.SetActive(true);
            canalEnUso = toboganCantera;
            StartCoroutine(Descender(vuelta, () =>
            {
                toboganCantera.SetActive(false);
                canalEnUso = null;
                Sesion.RecordarObjetivo();
            }, pausaPorNodo: .025f));
        }

        static Vector3[] CurvaCanal(Vector3[] controles)
        {
            var ruta = new List<Vector3> { controles[0] };
            for (int i = 0; i < controles.Length - 1; i++)
            {
                Vector3 a = controles[Mathf.Max(0, i - 1)], b = controles[i], c = controles[i + 1];
                Vector3 d = controles[Mathf.Min(i + 2, controles.Length - 1)];
                int muestras = Mathf.Max(4, Mathf.CeilToInt(Vector3.Distance(b, c) / 3f));
                for (int j = 1; j <= muestras; j++)
                {
                    float t = j / (float)muestras;
                    Vector3 punto = .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t +
                        (-a + 3f * b - 3f * c + d) * t * t * t);
                    punto.y = Mathf.Clamp(punto.y, Mathf.Min(b.y, c.y), Mathf.Max(b.y, c.y));
                    ruta.Add(punto);
                }
            }
            return ruta.ToArray();
        }

        GameObject CrearCanal(string nombre, Vector3[] ruta)
        {
            var canal = new GameObject(nombre);
            canal.transform.SetParent(transform, false);
            SueloContinuo(canal, ruta, 3.7f);
            var malla = canal.GetComponent<MeshCollider>().sharedMesh;
            malla.RecalculateNormals();
            canal.AddComponent<MeshFilter>().sharedMesh = malla;
            canal.AddComponent<MeshRenderer>().sharedMaterial = MaterialNuevo("Ceniza compacta", new Color(.43f, .36f, .40f), .08f);
            for (int i = 1; i < ruta.Length; i++)
            {
                Vector3 d = ruta[i] - ruta[i - 1];
                Vector3 lateral = Vector3.Cross(Vector3.up, d).normalized;
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    Vector3 orilla = (ruta[i] + ruta[i - 1]) * .5f + lateral * (lado * 1.85f) - Vector3.up * .04f;
                    BloquePuente(canal.transform, "Borde del canal", orilla, new Vector3(.28f,.23f,d.magnitude+.06f), Piedra)
                        .rotation = Quaternion.LookRotation(d);
                }
            }
            canal.SetActive(false);
            return canal;
        }

        GameObject CrearBocaCanal(Vector3[] ruta)
        {
            var boca = new GameObject("Entrada al canal");
            boca.transform.SetParent(transform, false);
            Vector3 lateral = Vector3.Cross(Vector3.up, ruta[1] - ruta[0]).normalized;
            Vector3 rumbo = Vector3.ProjectOnPlane(ruta[1] - ruta[0], Vector3.up).normalized;
            Quaternion giro = Quaternion.LookRotation(rumbo);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = ruta[0] - rumbo * (i * .62f + .21f);
                BloquePuente(boca.transform, "Losa de entrada al canal", p - Vector3.up * .09f,
                    new Vector3(3.62f, .14f, .59f), Piedra).rotation = giro;
                Linea(boca.transform, p - lateral * .25f - rumbo * .10f + Vector3.up*.025f,
                    p + rumbo*.12f + Vector3.up*.025f, Brasa, .045f);
                Linea(boca.transform, p + lateral * .25f - rumbo * .10f + Vector3.up*.025f,
                    p + rumbo*.12f + Vector3.up*.025f, Brasa, .045f);
            }
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 p = ruta[0] + lateral * (lado * 1.85f);
                BloquePuente(boca.transform, "Jamba del canal", p + Vector3.up*.47f, new Vector3(.52f,.94f,.52f), Piedra);
                Pieza(boca.transform, "Luz del canal", p + Vector3.up*1.02f, new Vector3(.17f,.25f,.17f),
                    Brasa, false, PrimitiveType.Sphere);
            }
            return boca;
        }

        void PrepararEfectosCanal()
        {
            if (camaraCanal != null) return;
            camaraCanal = new GameObject("CM Descenso de ceniza").AddComponent<CinemachineCamera>();
            camaraCanal.transform.SetParent(transform, false);
            camaraCanal.Priority = -25;
            var go = new GameObject("Estela de polvo y brasas");
            go.transform.SetParent(transform, false);
            estelaCanal = go.AddComponent<ParticleSystem>();
            estelaCanal.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = estelaCanal.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.26f,.78f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f,.11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f,11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.69f,.60f,.66f,.48f), new Color(1f,.63f,.32f,.75f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var forma = estelaCanal.shape;
            forma.angle = 34f;
            forma.radius = .35f;
            var renderer = estelaCanal.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.1f;
            renderer.velocityScale = .23f;
            renderer.sharedMaterial = MaterialParticulas("Estela del canal");
            vientoCanal = gameObject.AddComponent<AudioSource>();
            vientoCanal.clip = Tono("Viento en el canal", 48f, 3f, 1.4f);
            vientoCanal.loop = true;
            vientoCanal.playOnAwake = false;
        }

        IEnumerator Deslizar(Vector3[] ruta, GameObject canal, Action alLlegar)
        {
            viajando = true;
            canalEnUso = canal;
            PrepararEfectosCanal();
            canal.SetActive(true);
            var jugador = Sesion.Protagonista;
            var postura = jugador.GetComponent<PosturaDeDescenso>();
            if (postura == null) postura = jugador.gameObject.AddComponent<PosturaDeDescenso>();
            jugador.Guiar(true);
            Sesion.EnCinematica = true;
            Sesion.AplicarBloqueos();
            Sesion.Hud.OcultarObjetivo();
            postura.Activar(true);
            Sesion.Hud.Avisar("Descenso por el canal de ceniza");
            estelaCanal.Play();
            vientoCanal.volume = 0f;
            vientoCanal.Play();
            Vector3 inicio = jugador.transform.position;
            var principal = Camera.main;
            camaraCanal.transform.SetPositionAndRotation(principal != null ? principal.transform.position : inicio,
                principal != null ? principal.transform.rotation : jugador.transform.rotation);
            camaraCanal.Priority = 65;
            float velocidad = 8f, progreso = 0f;
            Vector3 desde = inicio;
            for (int i = 0; i < ruta.Length; i++)
            {
                Vector3 destino = ruta[i];
                float largo = Vector3.Distance(desde, destino);
                if (largo < .02f) continue;
                Vector3 rumbo = (destino - desde) / largo;
                for (float s = 0f; s < largo;)
                {
                    float dt = Time.deltaTime;
                    float meta = Mathf.Lerp(11f, 47f, Mathf.Clamp01(progreso / 38f));
                    if (i > ruta.Length - 7) meta = Mathf.Lerp(8f, meta, (ruta.Length - 1 - i) / 6f);
                    velocidad = Mathf.MoveTowards(velocidad, meta, (meta > velocidad ? 12f : 28f) * dt);
                    s = Mathf.Min(largo, s + velocidad * dt);
                    progreso += velocidad * dt;
                    Vector3 p = Vector3.Lerp(desde, destino, s / largo) + Vector3.up * .06f;
                    Vector3 plano = Vector3.ProjectOnPlane(rumbo, Vector3.up).normalized;
                    jugador.transform.SetPositionAndRotation(p, Quaternion.Slerp(jugador.transform.rotation, Quaternion.LookRotation(plano), 12f * dt));
                    jugador.VelocidadGuiada(Vector3.zero);
                    float fuerza = velocidad / 47f;
                    postura.Fuerza = fuerza;
                    estelaCanal.transform.SetPositionAndRotation(p + Vector3.up * .13f, Quaternion.LookRotation(-rumbo));
                    var emision = estelaCanal.emission;
                    emision.rateOverTime = Mathf.Lerp(15f, 92f, fuerza);
                    vientoCanal.volume = Mathf.Lerp(.06f, .62f, fuerza);
                    vientoCanal.pitch = Mathf.Lerp(.84f, 1.25f, fuerza);
                    Vector3 lateral = Vector3.Cross(Vector3.up, plano);
                    float balanceo = Mathf.Sin(progreso * .044f) * fuerza;
                    float alto = 2.25f + fuerza * (1.4f + .64f * Mathf.Sin(progreso * .031f));
                    float distancia = 4.5f + fuerza * (1.6f + .64f * Mathf.Cos(progreso * .033f));
                    Vector3 cam = p - plano * distancia + lateral * (balanceo * 2.15f) + Vector3.up * alto;
                    Vector3 ancla = p + Vector3.up * 1.35f;
                    Vector3 brazo = cam - ancla;
                    float alcance = brazo.magnitude;
                    int choques = Physics.SphereCastNonAlloc(ancla, .24f, brazo / alcance, choquesCamara, alcance,
                        ~0, QueryTriggerInteraction.Ignore);
                    for (int k = 0; k < choques; k++)
                    {
                        Transform objeto = choquesCamara[k].transform;
                        if (objeto.IsChildOf(jugador.transform) || objeto.IsChildOf(canal.transform)) continue;
                        alcance = Mathf.Min(alcance, Mathf.Max(.6f, choquesCamara[k].distance - .17f));
                    }
                    cam = ancla + brazo.normalized * alcance;
                    camaraCanal.transform.position = Vector3.Lerp(camaraCanal.transform.position, cam, 11f * dt);
                    Quaternion encuadre = Quaternion.LookRotation(p + plano * (1.8f + 2.4f * fuerza) +
                        Vector3.up * .9f - camaraCanal.transform.position) * Quaternion.Euler(0f, 0f, balanceo * -4.2f);
                    camaraCanal.transform.rotation = Quaternion.Slerp(camaraCanal.transform.rotation, encuadre, 9f * dt);
                    var lente = camaraCanal.Lens;
                    lente.FieldOfView = Mathf.Lerp(49f, 73f, fuerza);
                    camaraCanal.Lens = lente;
                    yield return null;
                }
                desde = destino;
            }
            postura.Activar(false);
            estelaCanal.Stop();
            vientoCanal.Stop();
            camaraCanal.Priority = -25;
            jugador.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(puntoPie - llegadaCanal, Vector3.up));
            canalEnUso.SetActive(false);
            canalEnUso = null;
            jugador.Guiar(false);
            Sesion.EnCinematica = false;
            Sesion.AplicarBloqueos();
            viajando = false;
            alLlegar?.Invoke();
            Sesion.RecordarObjetivo();
        }

        internal void ViajeFinal(Vector3[] ruta, float velocidad, Action alLlegar)
        {
            if (!viajando) StartCoroutine(Descender(ruta, alLlegar, velocidad, levitar: true));
        }

        IEnumerator Descender(Vector3[] ruta, Action alLlegar, float velocidad = 28f, float pausaPorNodo = .25f, bool levitar = false)
        {
            viajando = true;
            var jugador = Sesion.Protagonista;
            jugador.Guiar(true);
            var postura = levitar ? AnimacionProtagonista.IniciarLevitacion(jugador) : null;
            Vector3 desde = jugador.transform.position;
            foreach (Vector3 siguiente in ruta)
            {
                float segundos = Mathf.Max(pausaPorNodo, Vector3.Distance(desde, siguiente) / velocidad);
                for (float t = 0; t < segundos; t += Time.deltaTime)
                {
                    jugador.transform.position = Vector3.Lerp(desde, siguiente, t / segundos);
                    yield return null;
                }
                desde = siguiente;
            }
            jugador.transform.position = desde + Vector3.up * 0.08f;
            if (postura != null) postura.TerminarLevitacion();
            jugador.Guiar(false);
            viajando = false;
            alLlegar?.Invoke();
        }

        internal Material MaterialNuevo(string nombre, Color color, float brillo, Color? emision = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre, color = color };
            m.SetFloat("_Smoothness", brillo);
            if (emision.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emision.Value);
            }
            recursos.Add(m);
            return m;
        }

        internal Material MaterialParticulas(string nombre)
        {
            var material = new Material(Shader.Find("Huellas/CalderaChispa")) { name = nombre };
            recursos.Add(material);
            return material;
        }

        internal Transform Pieza(Transform padre, string nombre, Vector3 p, Vector3 escala, Material m,
            bool colision = false, PrimitiveType forma = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(forma);
            g.name = nombre;
            g.transform.SetParent(padre, false);
            g.transform.position = p;
            g.transform.localScale = escala;
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.GetComponent<Collider>().enabled = colision;
            return g.transform;
        }

        internal void Linea(Transform padre, Vector3 a, Vector3 b, Material m, float grosor, bool solido = false)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 0.0001f) return;
            Pieza(padre, "Tramo", (a + b) * 0.5f, new Vector3(grosor, grosor, d.magnitude), m, solido).rotation = Quaternion.LookRotation(d);
        }

        internal void Plataforma(Transform padre, string nombre, Vector3 p, Vector2 tam)
        {
            Pieza(padre, nombre, p - Vector3.up * 0.45f, new Vector3(tam.x, 0.9f, tam.y), Piedra, true);
        }

        internal void Accion(Transform padre, Vector3 p, Func<string> texto, Action accion, Func<bool> disponible = null)
        {
            var g = new GameObject("Interacción");
            g.transform.SetParent(padre, false);
            g.transform.position = p + Vector3.up;
            g.AddComponent<InteractuableCeldas>().Conectar(texto, accion, disponible ?? (() => true));
        }

        internal Transform Figura(Transform padre, string nombre, Vector3 p, Color tela, bool velo)
        {
            var raiz = new GameObject(nombre).transform;
            raiz.SetParent(padre, false);
            raiz.position = p;
            var m = new ModeloAmparo.Malla();
            m.Revolucion(Vector3.zero, Quaternion.identity, new[] { new Vector2(.24f, 0), new Vector2(.22f, .75f),
                new Vector2(.3f, 1.21f), new Vector2(.13f, 1.39f) }, tela, 11, ovalZ: .65f);
            m.Elipsoide(new Vector3(0, 1.53f, .02f), new Vector3(.13f, .16f, .12f), new Color(.06f,.048f,.055f));
            for (int i = -1; i <= 1; i += 2)
            {
                m.Tubo(new Vector3(i * .24f, 1.2f, 0), new Vector3(i * .19f, .79f, .09f), .076f, .049f, tela);
                if (!velo) m.Elipsoide(new Vector3(i * .043f, 1.54f, .138f), new Vector3(.011f,.009f,.007f), Color.white, 7, 4, .4f);
            }
            MallaAlma(raiz, m);
            return raiz;
        }

        internal void MallaAlma(Transform raiz, ModeloAmparo.Malla m)
        {
            var mesh = m.Crear(raiz.name);
            recursos.Add(mesh);
            raiz.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            raiz.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Alma;
        }

        internal AudioClip Tono(string nombre, float frecuencia, float duracion, float ruido)
        {
            const int tasa = 22050;
            var datos = new float[Mathf.RoundToInt(tasa * duracion)];
            var azar = new System.Random(324);
            float filtrado = 0f;
            for (int i = 0; i < datos.Length; i++)
            {
                float t = i / (float)tasa;
                filtrado = Mathf.Lerp(filtrado, (float)azar.NextDouble() * 2f - 1f, .11f);
                datos[i] = (Mathf.Sin(t * frecuencia * 2f * Mathf.PI) * .13f + filtrado * ruido)
                    * Mathf.Min(t * 40f, 1f) * Mathf.Exp(-5f * t / duracion);
            }
            AudioClip clip = AudioClip.Create(nombre, datos.Length, 1, tasa, false);
            clip.SetData(datos, 0);
            recursos.Add(clip);
            return clip;
        }
    }
}
