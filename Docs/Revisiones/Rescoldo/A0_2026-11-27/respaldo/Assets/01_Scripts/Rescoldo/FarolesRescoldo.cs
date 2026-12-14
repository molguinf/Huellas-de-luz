using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// Rediseño artístico (2026-11-25): los faroles de cristal de El Rescoldo dan luz cálida.
    /// - Publica para los sombreadores de El Rescoldo los 16 faroles más cercanos a la cámara (_RC_Faroles).
    /// - Coloca dos luces puntuales reales en los faroles más cercanos a la protagonista (su material es URP Lit):
    ///   así se ilumina de cálido al pasar junto a uno, que es justo donde la composición la lleva.
    /// Solo aspecto: no guarda nada ni consulta sistemas de la Bahía. Las posiciones las escribe RescoldoArte.
    /// </summary>
    [ExecuteAlways]
    public class FarolesRescoldo : MonoBehaviour
    {
        const int Max = 16;
        [SerializeField] Vector4[] faroles = new Vector4[0];
        [SerializeField] Color color = new Color(1.0f, 0.68f, 0.42f);
        [Tooltip("Alcance de la luz de cada farol sobre la piedra y la ceniza (m).")]
        [SerializeField] float alcance = 9f;
        [SerializeField] float fuerza = 0.55f;
        [SerializeField] Transform protagonista = null;
        [SerializeField] float fuerzaSobreProtagonista = 1.4f;

        static readonly int Faroles = Shader.PropertyToID("_RC_Faroles"), FarolColor = Shader.PropertyToID("_RC_FarolColor");
        readonly Vector4[] publicados = new Vector4[Max];
        readonly Light[] luces = new Light[2];

        public void Configurar(Vector4[] posiciones, Transform protagonista)
        {
            faroles = posiciones;
            this.protagonista = protagonista;
        }

        void OnEnable() => Publicar(Camera.main != null ? Camera.main.transform.position : transform.position);
        void OnDisable()
        {
            for (int i = 0; i < luces.Length; i++)
                if (luces[i] != null)
                {
                    if (Application.isPlaying) Destroy(luces[i].gameObject); else DestroyImmediate(luces[i].gameObject);
                    luces[i] = null;
                }
            System.Array.Clear(publicados, 0, Max);
            Shader.SetGlobalVectorArray(Faroles, publicados);
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            Publicar(cam != null ? cam.transform.position : transform.position);
        }

        /// <summary>Publica los faroles más cercanos a `desde`. Las capturas lo llaman con su propia cámara.</summary>
        public void Publicar(Vector3 desde)
        {
            System.Array.Clear(publicados, 0, Max);
            var dist = new float[Max];
            for (int k = 0; k < Max; k++) dist[k] = float.MaxValue;
            foreach (Vector4 f in faroles)
            {
                float d = (new Vector3(f.x, f.y, f.z) - desde).sqrMagnitude;
                int peor = 0;
                for (int k = 1; k < Max; k++) if (dist[k] > dist[peor]) peor = k;
                if (d < dist[peor])
                {
                    dist[peor] = d;
                    publicados[peor] = new Vector4(f.x, f.y, f.z, f.w * fuerza);
                }
            }
            Shader.SetGlobalVectorArray(Faroles, publicados);
            Shader.SetGlobalVector(FarolColor, new Vector4(color.r, color.g, color.b, alcance));
            LucesDeLaProtagonista();
        }

        void LucesDeLaProtagonista()
        {
            if (protagonista == null) return;
            Vector3 p = protagonista.position;
            int a = -1, b = -1;
            float da = 196f, db = 196f;           // solo faroles a menos de 14 m
            for (int i = 0; i < faroles.Length; i++)
            {
                float d = (new Vector3(faroles[i].x, faroles[i].y, faroles[i].z) - p).sqrMagnitude;
                if (d < da) { b = a; db = da; a = i; da = d; }
                else if (d < db) { b = i; db = d; }
            }
            int[] elegidos = { a, b };
            for (int k = 0; k < 2; k++)
            {
                if (luces[k] == null)
                {
                    var go = new GameObject("Luz_Farol_Rescoldo_" + k) { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
                    go.transform.SetParent(transform, false);
                    luces[k] = go.AddComponent<Light>();
                    luces[k].type = LightType.Point;
                    luces[k].shadows = LightShadows.None;
                }
                Light l = luces[k];
                l.enabled = elegidos[k] >= 0;
                if (!l.enabled) continue;
                Vector4 f = faroles[elegidos[k]];
                l.transform.position = new Vector3(f.x, f.y, f.z);
                l.color = color;
                l.range = 7f;
                l.intensity = fuerzaSobreProtagonista * f.w;
            }
        }
    }
}
