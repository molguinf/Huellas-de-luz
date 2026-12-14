using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>Materiales compartidos del Mundo 6.</summary>
    public enum MatR
    {
        Suelo,       // relieve: musgo, tierra del sendero, cauce
        Roca,        // paredes y peñascos (estratos húmedos, musgo de cumbre)
        Corteza,     // troncos, raíces, troncos caídos, puentes de tronco
        Copa,        // copas altas (luz a través de las hojas)
        Planta,      // helechos, hierba, arbustos: se apartan al paso
        Flor,        // flores con brillo propio que reaccionan al paso
        Luz,         // luz propia fija (motas, cristales de agua)
        Agua,        // arroyos y pozas siempre llenos
        Cascada,     // cascadas siempre vivas
        Niebla,
        Rayo,
        Lejos,       // montañas y bosque lejanos
        Alma,
        Madera,      // objetos hechos a mano (corteza lisa)
        Piedra,      // arquitectura blanca y marfil: el Gran Puente, el santuario, templetes, bancos
        Pelaje,      // los perritos (contorno de luz, como las almas)
        Nube,        // cúmulos
        MarNube,     // el mar de nubes
    }

    /// <summary>
    /// Una pieza con nombre: un GameObject con pivote, submallas por material y colisión simplificada. La geometría se
    /// acumula en coordenadas del mundo y se guarda en el espacio local del pivote.
    /// </summary>
    public class Pieza
    {
        public readonly string Nombre;
        public Matrix4x4 Pivote;
        public readonly Malla Colision = new Malla(false) { Jitter = 0f };
        readonly List<Material> orden = new List<Material>();
        readonly Dictionary<Material, Malla> mallas = new Dictionary<Material, Malla>();
        readonly int semilla;
        public bool Sombras = true;
        public bool Estatico = true;
        public Transform GrupoColision;
        public bool Activa = true;
        /// <summary>Distancia (fracción de pantalla) a la que la pieza deja de dibujarse; 0 = siempre.</summary>
        public float CulloPantalla;

        public Pieza(string nombre, Vector3 pivote, Quaternion giro, int semilla = 0)
        {
            Nombre = nombre;
            Pivote = Matrix4x4.TRS(pivote, giro, Vector3.one);
            this.semilla = semilla != 0 ? semilla : nombre.GetHashCode();
        }

        public Pieza(string nombre, Vector3 pivote, float giroY = 0f) : this(nombre, pivote, Quaternion.Euler(0f, giroY, 0f)) { }

        public Malla this[MatR m] => this[Obra.Materiales[m], m == MatR.Roca || m == MatR.Alma || m == MatR.Lejos || m == MatR.Copa || m == MatR.Pelaje || m == MatR.Nube, m != MatR.Suelo && m != MatR.Roca && m != MatR.Corteza && m != MatR.Madera && m != MatR.Lejos];

        public Malla this[Material mat, bool suave = false, bool sinJitter = true]
        {
            get
            {
                if (!mallas.TryGetValue(mat, out Malla malla))
                {
                    malla = new Malla(suave, semilla + orden.Count * 7919);
                    if (sinJitter) malla.Jitter = 0f;
                    mallas[mat] = malla;
                    orden.Add(mat);
                }
                return malla;
            }
        }

        public bool Vacia
        {
            get
            {
                foreach (Malla m in mallas.Values)
                    if (!m.Vacia) return false;
                return Colision.Vacia;
            }
        }

        public int Triangulos
        {
            get
            {
                int t = 0;
                foreach (Malla m in mallas.Values) t += m.T.Count / 3;
                return t;
            }
        }

        public IEnumerable<KeyValuePair<Material, Malla>> Mallas
        {
            get
            {
                foreach (Material m in orden)
                    if (!mallas[m].Vacia)
                        yield return new KeyValuePair<Material, Malla>(m, mallas[m]);
            }
        }
    }

    /// <summary>Contexto de construcción de una zona: materiales, mallas como subrecursos y jerarquía de grupos.</summary>
    public class Obra
    {
        public static readonly Dictionary<MatR, Material> Materiales = new Dictionary<MatR, Material>();
        /// <summary>Materiales cuyas submallas proyectan sombra.</summary>
        public static readonly HashSet<Material> ConSombra = new HashSet<Material>();
        public static Material MatHalo;
        public static Mesh QuadHalo;
        public static string CarpetaMateriales;
        public static readonly List<string> Registro = new List<string>();
        public static int TriangulosTotales;

        public readonly string Id;
        public readonly Transform Raiz;
        readonly string rutaMallas;
        readonly List<Mesh> pendientes = new List<Mesh>();
        bool archivoCreado;
        readonly Dictionary<string, Transform> grupos = new Dictionary<string, Transform>();
        public int Triangulos;

        public static readonly string[] GruposZona =
        {
            "Terreno", "Rocas", "Flora", "Plantas", "Agua", "Acertijos", "Personajes", "Luces", "Atmosfera",
            "Colisiones", "Camaras", "Checkpoints", "Puntos",
        };

        public Obra(string id, Transform padre, string carpetaMallas)
        {
            Id = id;
            Raiz = new GameObject(id).transform;
            Raiz.SetParent(padre, false);
            rutaMallas = $"{carpetaMallas}/{id}_Mallas.asset";
            AssetDatabase.DeleteAsset(rutaMallas);
            foreach (string g in GruposZona)
                Grupo(g);
        }

        public Transform Grupo(string ruta)
        {
            if (grupos.TryGetValue(ruta, out Transform t))
                return t;
            int barra = ruta.LastIndexOf('/');
            Transform padre = barra < 0 ? Raiz : Grupo(ruta.Substring(0, barra));
            string nombre = barra < 0 ? ruta : ruta.Substring(barra + 1);
            t = padre.Find(nombre);
            if (t == null)
            {
                t = new GameObject(nombre).transform;
                t.SetParent(padre, false);
            }
            grupos[ruta] = t;
            return t;
        }

        /// <summary>Cierra la pieza: GameObject con sus mallas y su colisión, bajo <paramref name="grupo"/>.</summary>
        public GameObject Cerrar(Pieza p, string grupo, bool colisionEnGrupo = true)
        {
            Transform padre = Grupo(grupo);
            var go = new GameObject(p.Nombre);
            go.transform.SetParent(padre, false);
            Vector3 pos = p.Pivote.GetColumn(3);
            go.transform.SetPositionAndRotation(pos, p.Pivote.rotation);

            var lista = new List<KeyValuePair<Material, Malla>>(p.Mallas);
            if (lista.Count > 0)
            {
                Mesh mesh = Combinar(p.Nombre, lista, p.Pivote);
                Guardar(mesh);
                Triangulos += p.Triangulos;
                TriangulosTotales += p.Triangulos;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                var mats = new Material[lista.Count];
                bool sombra = false;
                for (int i = 0; i < lista.Count; i++)
                {
                    mats[i] = lista[i].Key;
                    if (ConSombra.Contains(mats[i])) sombra = true;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = sombra && p.Sombras ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (p.CulloPantalla > 0f)
                {
                    var lod = go.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(p.CulloPantalla, new Renderer[] { r }) });
                    lod.RecalculateBounds();
                }
            }
            if (!p.Colision.Vacia)
            {
                Mesh col = p.Colision.Construir(p.Nombre + "_Colision", p.Pivote);
                Guardar(col);
                GameObject destino;
                if (p.GrupoColision != null)
                {
                    destino = new GameObject("COL_" + p.Nombre);
                    destino.transform.SetParent(p.GrupoColision, false);
                    destino.transform.SetPositionAndRotation(pos, p.Pivote.rotation);
                }
                else if (colisionEnGrupo && p.Estatico)
                {
                    destino = new GameObject("COL_" + p.Nombre);
                    destino.transform.SetParent(Grupo("Colisiones"), false);
                    destino.transform.SetPositionAndRotation(pos, p.Pivote.rotation);
                }
                else
                {
                    destino = new GameObject("Colision");
                    destino.transform.SetParent(go.transform, false);
                }
                destino.AddComponent<MeshCollider>().sharedMesh = col;
            }
            if (p.Estatico)
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            go.SetActive(p.Activa);
            return go;
        }

        static Mesh Combinar(string nombre, List<KeyValuePair<Material, Malla>> lista, Matrix4x4 pivote)
        {
            var total = new Malla(false);
            var limites = new List<(int ini, int fin)>();
            foreach (var kv in lista)
            {
                int ini = total.T.Count;
                total.Anadir(kv.Value);
                limites.Add((ini, total.T.Count));
            }
            Mesh mesh = total.Construir(nombre, pivote, false);
            mesh.subMeshCount = lista.Count;
            for (int i = 0; i < lista.Count; i++)
                mesh.SetTriangles(total.T.GetRange(limites[i].ini, limites[i].fin - limites[i].ini), i, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Guardar(Mesh mesh)
        {
            if (!archivoCreado)
            {
                AssetDatabase.CreateAsset(mesh, rutaMallas);
                archivoCreado = true;
            }
            else
                AssetDatabase.AddObjectToAsset(mesh, rutaMallas);
            pendientes.Add(mesh);
        }

        public void GuardarMallas()
        {
            if (pendientes.Count == 0)
                return;
            AssetDatabase.SaveAssets();
            Registro.Add($"{Id}: {pendientes.Count} mallas, {Triangulos / 1000}k triángulos ({rutaMallas})");
            pendientes.Clear();
        }

        // ------------------------------------------------------------------ marcadores y luces

        public Transform Punto(string grupo, string nombre, Vector3 pos, Vector3? mira = null)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(Grupo(grupo), false);
            t.position = pos;
            if (mira.HasValue && (mira.Value - pos).sqrMagnitude > 1e-4f)
                t.rotation = Quaternion.LookRotation(mira.Value - pos);
            return t;
        }

        public Transform PuntoSuelo(string grupo, string nombre, Vector3 pos, Vector3 mira)
        {
            Vector3 d = mira - pos;
            d.y = 0f;
            var t = Punto(grupo, nombre, pos);
            if (d.sqrMagnitude > 1e-4f)
                t.rotation = Quaternion.LookRotation(d);
            return t;
        }

        public Light LuzPuntual(string nombre, Vector3 pos, Color color, float alcance, float intensidad, string grupo = "Luces", Transform padre = null)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre != null ? padre : Grupo(grupo), false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = alcance;
            l.intensity = intensidad;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
            return l;
        }

        public GameObject Halo(string nombre, Vector3 pos, float tam, Color color, string grupo = "Luces", Transform padre = null)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre != null ? padre : Grupo(grupo), false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * tam;
            go.AddComponent<MeshFilter>().sharedMesh = QuadHalo;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = HaloColor(color);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        static readonly Dictionary<Color, Material> halos = new Dictionary<Color, Material>();

        public static Material HaloColor(Color c)
        {
            if (halos.TryGetValue(c, out Material m))
                return m;
            string ruta = $"{CarpetaMateriales}/M_Reino_Halo_{ColorUtility.ToHtmlStringRGB(c)}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(MatHalo);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.CopyPropertiesFromMaterial(MatHalo);
            m.SetColor("_Color", c);
            EditorUtility.SetDirty(m);
            halos[c] = m;
            return m;
        }

        public static void ReiniciarHalos() => halos.Clear();
    }
}
