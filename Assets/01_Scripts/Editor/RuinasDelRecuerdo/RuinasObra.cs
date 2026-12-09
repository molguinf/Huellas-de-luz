using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>Materiales del mundo 3. El orden fija el orden de las submallas.</summary>
    public enum Mat
    {
        Piedra,      // piedra azul tallada (sillería, losas)
        Roca,        // roca natural de los acantilados (sin juntas)
        Liso,        // metal, madera, cerámica, papel, estatuas: sin juntas
        Restaurado,  // piedra con vetas cian (estado restaurado)
        Follaje,     // hierba, flores, enredaderas, hojas
        Luz,         // cristal de faroles, símbolos y núcleos encendidos
        Eco,         // arquitectura recordada (espectral)
        EcoFigura,   // personas recordadas (espectral, sin juntas)
        Alma,        // habitantes
        Agua,
        Cascada,
        Velo,        // niebla
        Rayo,        // rayos de luz
        Montana,     // montañas lejanas
    }

    /// <summary>
    /// Una pieza con nombre propio: un GameObject con su pivote, sus submallas por material y su colisión simplificada.
    /// La geometría se acumula en coordenadas del mundo y se guarda en el espacio local del pivote, así las variantes
    /// presente/eco/restaurado construidas con el mismo pivote coinciden exactamente.
    /// </summary>
    public class Pieza
    {
        public readonly string Nombre;
        public Matrix4x4 Pivote;
        public readonly Malla Colision = new Malla(false) { Jitter = 0f };
        readonly Dictionary<Mat, Malla> mallas = new Dictionary<Mat, Malla>();
        readonly int semilla;
        public bool Sombras = true;
        public bool Estatico = true;
        /// <summary>Dónde va la colisión: null = hijo "Colision" de la propia pieza (variantes, objetos móviles).</summary>
        public Transform GrupoColision;
        public int Capa = 0;
        public bool Activa = true;

        public Pieza(string nombre, Vector3 pivote, Quaternion giro, int semilla = 0)
        {
            Nombre = nombre;
            Pivote = Matrix4x4.TRS(pivote, giro, Vector3.one);
            this.semilla = semilla != 0 ? semilla : nombre.GetHashCode();
        }

        public Pieza(string nombre, Vector3 pivote, float giroY = 0f) : this(nombre, pivote, Quaternion.Euler(0f, giroY, 0f)) { }

        public Malla this[Mat m]
        {
            get
            {
                if (!mallas.TryGetValue(m, out Malla malla))
                {
                    bool suave = m == Mat.Roca || m == Mat.Montana || m == Mat.Alma || m == Mat.EcoFigura;
                    malla = new Malla(suave, semilla + (int)m * 7919);
                    if (m == Mat.Follaje || m == Mat.Luz || m == Mat.Velo || m == Mat.Rayo || m == Mat.Agua || m == Mat.Cascada)
                        malla.Jitter = 0f;
                    mallas[m] = malla;
                }
                return malla;
            }
        }

        public Malla Piedra => this[Mat.Piedra];
        public Malla Roca => this[Mat.Roca];
        public Malla Liso => this[Mat.Liso];
        public Malla Follaje => this[Mat.Follaje];
        public Malla Luz => this[Mat.Luz];
        public bool Vacia
        {
            get
            {
                foreach (Malla m in mallas.Values)
                    if (!m.Vacia)
                        return false;
                return Colision.Vacia;
            }
        }

        public IEnumerable<KeyValuePair<Mat, Malla>> Mallas
        {
            get
            {
                for (int i = 0; i <= (int)Mat.Montana; i++)
                    if (mallas.TryGetValue((Mat)i, out Malla m) && !m.Vacia)
                        yield return new KeyValuePair<Mat, Malla>((Mat)i, m);
            }
        }

        /// <summary>Copia toda la geometría de estilo de una malla a otro material (por ejemplo, para hacer el eco de lo restaurado).</summary>
        public void CopiarA(Pieza destino, Mat de, Mat a)
        {
            if (mallas.TryGetValue(de, out Malla m))
                destino[a].Anadir(m);
        }
    }

    /// <summary>
    /// Contexto de construcción de una zona: materiales, guardado de mallas como subrecursos y jerarquía de grupos.
    /// </summary>
    public class Obra
    {
        public static Dictionary<Mat, Material> Materiales = new Dictionary<Mat, Material>();
        public static Material MatHalo;
        public static Mesh QuadHalo;

        public readonly string Id;
        public readonly Transform Raiz;
        readonly string rutaMallas;
        readonly List<Mesh> pendientes = new List<Mesh>();
        bool archivoCreado;
        readonly Dictionary<string, Transform> grupos = new Dictionary<string, Transform>();
        public readonly List<GameObject> Prefabs = new List<GameObject>();
        public static readonly List<string> Registro = new List<string>();

        public static readonly string[] GruposZona =
        {
            "Escenario", "Presente", "EcoTemporal", "Restaurado", "Interactivos", "Anclas", "Personajes", "Recuerdos",
            "Vegetacion", "Luces", "Atmosfera", "Colisiones", "Camaras", "Checkpoints", "Puntos",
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
            t = new GameObject(nombre).transform;
            t.SetParent(padre, false);
            grupos[ruta] = t;
            return t;
        }

        /// <summary>Cierra la pieza: crea su GameObject con sus mallas y su colisión, bajo <paramref name="grupo"/>.</summary>
        public GameObject Cerrar(Pieza p, string grupo, bool colisionEnGrupo = true)
        {
            Transform padre = Grupo(grupo);
            var go = new GameObject(p.Nombre);
            go.transform.SetParent(padre, false);
            Vector3 pos = p.Pivote.GetColumn(3);
            go.transform.SetPositionAndRotation(pos, p.Pivote.rotation);
            go.layer = p.Capa;

            var lista = new List<KeyValuePair<Mat, Malla>>(p.Mallas);
            if (lista.Count > 0)
            {
                Mesh mesh = Combinar(p.Nombre, lista, p.Pivote);
                Guardar(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                var mats = new Material[lista.Count];
                bool sombra = false;
                for (int i = 0; i < lista.Count; i++)
                {
                    mats[i] = Materiales[lista[i].Key];
                    Mat k = lista[i].Key;
                    if (k == Mat.Piedra || k == Mat.Roca || k == Mat.Liso || k == Mat.Restaurado || k == Mat.Alma)
                        sombra = true;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = sombra && p.Sombras ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            if (!p.Colision.Vacia)
            {
                Mesh col = p.Colision.Construir(p.Nombre + "_Colision", p.Pivote);
                Guardar(col);
                GameObject destino;
                if (colisionEnGrupo && p.GrupoColision == null && p.Estatico)
                {
                    destino = new GameObject("COL_" + p.Nombre);
                    destino.transform.SetParent(Grupo("Colisiones"), false);
                    destino.transform.SetPositionAndRotation(pos, p.Pivote.rotation);
                }
                else if (p.GrupoColision != null)
                {
                    destino = new GameObject("COL_" + p.Nombre);
                    destino.transform.SetParent(p.GrupoColision, false);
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

        static Mesh Combinar(string nombre, List<KeyValuePair<Mat, Malla>> lista, Matrix4x4 pivote)
        {
            var total = new Malla(false);
            var limites = new List<(int ini, int fin)>();
            foreach (var kv in lista)
            {
                int ini = total.T.Count;
                total.Anadir(kv.Value);
                limites.Add((ini, total.T.Count));
            }
            Mesh mesh = total.Construir(nombre, pivote);
            // Las mallas suaves (rocas, telas) comparten vértices: se recalculan sus normales por separado.
            mesh.subMeshCount = lista.Count;
            for (int i = 0; i < lista.Count; i++)
                mesh.SetTriangles(total.T.GetRange(limites[i].ini, limites[i].fin - limites[i].ini), i, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Guarda la malla en el archivo de la zona en el acto: los prefabs que se crean después ya la referencian
        /// como recurso persistente (si no, el prefab perdería la malla).
        /// </summary>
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

        /// <summary>Escribe en disco el archivo de mallas de la zona.</summary>
        public void GuardarMallas()
        {
            if (pendientes.Count == 0)
                return;
            AssetDatabase.SaveAssets();
            Registro.Add($"{Id}: {pendientes.Count} mallas en {rutaMallas}");
            pendientes.Clear();
        }

        // ------------------------------------------------------------------ marcadores y luces

        /// <summary>Transform vacío (punto de cámara, llegada, interacción, checkpoint) que mira hacia <paramref name="mira"/>.</summary>
        public Transform Punto(string grupo, string nombre, Vector3 pos, Vector3? mira = null)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(Grupo(grupo), false);
            t.position = pos;
            if (mira.HasValue && (mira.Value - pos).sqrMagnitude > 1e-4f)
                t.rotation = Quaternion.LookRotation(mira.Value - pos);
            return t;
        }

        /// <summary>Punto de suelo que mira en horizontal (llegadas, checkpoints, NPC).</summary>
        public Transform PuntoSuelo(string grupo, string nombre, Vector3 pos, Vector3 mira)
        {
            Vector3 d = mira - pos;
            d.y = 0f;
            var t = Punto(grupo, nombre, pos);
            if (d.sqrMagnitude > 1e-4f)
                t.rotation = Quaternion.LookRotation(d);
            return t;
        }

        public Light LuzPuntual(string nombre, Vector3 pos, Color color, float alcance, float intensidad, string grupo = "Luces")
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(Grupo(grupo), false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = alcance;
            l.intensity = intensidad;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        /// <summary>Halo luminoso que mira a la cámara (faroles, anclas, cristales).</summary>
        public GameObject Halo(string nombre, Vector3 pos, float tam, Color color, string grupo = "Luces", Transform padre = null)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre != null ? padre : Grupo(grupo), false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * tam;
            go.AddComponent<MeshFilter>().sharedMesh = QuadHalo;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MatHalo;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var mpb = new MaterialPropertyBlock();
            // El color se guarda en los vértices: los halos de distinto color comparten la misma malla con tinte por material.
            if (color != Color.white)
            {
                r.sharedMaterial = HaloColor(color);
            }
            return go;
        }

        static readonly Dictionary<Color, Material> halos = new Dictionary<Color, Material>();
        public static string CarpetaMateriales;

        static Material HaloColor(Color c)
        {
            if (halos.TryGetValue(c, out Material m))
                return m;
            string ruta = $"{CarpetaMateriales}/M_Ruinas_Halo_{ColorUtility.ToHtmlStringRGB(c)}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(MatHalo);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.SetColor("_Color", c);
            EditorUtility.SetDirty(m);
            halos[c] = m;
            return m;
        }

        public static void ReiniciarHalos() => halos.Clear();

        /// <summary>Convierte un objeto de la escena en prefab y lo deja conectado.</summary>
        public static GameObject HacerPrefab(GameObject go, string carpeta)
        {
            System.IO.Directory.CreateDirectory(carpeta);
            string ruta = $"{carpeta}/{go.name}.prefab";
            bool activo = go.activeSelf;
            go.SetActive(true);
            GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(go, ruta, InteractionMode.AutomatedAction);
            go.SetActive(activo);
            return prefab;
        }
    }
}
