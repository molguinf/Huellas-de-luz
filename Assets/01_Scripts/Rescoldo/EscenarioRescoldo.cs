using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// Detalles visuales del escenario de El Rescoldo que no necesitan reconstruir la escena:
    /// - Da a las piezas nuevas de los modelos de El Rescoldo (cascadas de ceniza, detalles del Ojo) el material de las
    ///   piezas que ya tenían al lado, porque los FBX de esta carpeta se importan sin materiales.
    /// - E5: cierra poco a poco la columna de llegada: se estrecha hacia su eje y se apaga. Solo cambia su aspecto, con un
    ///   bloque de propiedades en su propio renderer; el material compartido, la llegada y la cámara no se tocan.
    /// No guarda nada ni consulta sistemas de la Bahía.
    /// </summary>
    [ExecuteAlways]
    public class EscenarioRescoldo : MonoBehaviour
    {
        [Header("Columna de llegada (E5)")]
        [SerializeField] string nombreColumna = "Rescoldo_Luz_Ojo";
        [Tooltip("Segundos tras terminar la secuencia de llegada antes de que empiece a cerrarse. La llegada se ve " +
                 "siempre con la columna abierta: es la luz que recorta a la protagonista al salir.")]
        [SerializeField] float espera = 2.0f;
        [Tooltip("Segundos que tarda en cerrarse del todo.")]
        [SerializeField] float duracion = 8.0f;

        static readonly int Cierre = Shader.PropertyToID("_Cierre"), CentroXZ = Shader.PropertyToID("_CentroXZ");
        const string PrefijoPieza = "Rescoldo_", PrefijoMaterial = "M_Rescoldo_";

        MeshRenderer columna;
        MaterialPropertyBlock bloque;
        Vector2 eje;
        float inicio = -1f;
        bool cerrada;
        LlegadaRescoldo llegada;

        void OnEnable()
        {
            AsignarMateriales();
            BuscarColumna();
            inicio = -1f;
            llegada = FindAnyObjectByType<LlegadaRescoldo>();
            cerrada = false;
            if (Application.isPlaying && (LlegadaRescoldo.Saltar || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-rescoldotest") >= 0))
                cerrada = true;
            Aplicar(cerrada ? 1f : 0f);
        }

        void OnDisable() => Aplicar(0f);

        void Update()
        {
            if (!Application.isPlaying || columna == null)
                return;
            if (!cerrada && llegada != null && llegada.Omitida) cerrada = true;
            if (!cerrada && inicio < 0f)
            {
                if (llegada != null && !llegada.Terminada) { Aplicar(0f); return; }
                inicio = Time.time;
            }
            float t = cerrada ? 1f : Mathf.Clamp01((Time.time - inicio - espera) / Mathf.Max(duracion, 0.01f));
            Aplicar(t * t * (3f - 2f * t));
        }

        void BuscarColumna()
        {
            columna = null;
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>())
                if (r.gameObject.scene == gameObject.scene && r.name == nombreColumna)
                {
                    columna = r;
                    Bounds b = r.bounds;
                    eje = new Vector2(b.center.x, b.center.z);
                    break;
                }
        }

        void Aplicar(float cierre)
        {
            if (columna == null)
                return;
            bloque ??= new MaterialPropertyBlock();
            columna.GetPropertyBlock(bloque);
            bloque.SetFloat(Cierre, cierre);
            bloque.SetVector(CentroXZ, new Vector4(eje.x, eje.y, 0f, 0f));
            columna.SetPropertyBlock(bloque);
        }

        /// <summary>Piezas «Rescoldo_*» sin material propio: reciben el de su hermana, sin sombras, como las demás.</summary>
        void AsignarMateriales()
        {
            var porPadre = new Dictionary<Transform, Material>();
            var pendientes = new List<MeshRenderer>();
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>())
            {
                if (r.gameObject.scene != gameObject.scene || !r.name.StartsWith(PrefijoPieza) || r.transform.parent == null)
                    continue;
                Material m = r.sharedMaterial;
                if (m != null && m.name.StartsWith(PrefijoMaterial))
                    porPadre[r.transform.parent] = m;
                else
                    pendientes.Add(r);
            }
            foreach (MeshRenderer r in pendientes)
                if (porPadre.TryGetValue(r.transform.parent, out Material m))
                {
                    r.sharedMaterial = m;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
        }
    }
}
