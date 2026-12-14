using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Señales físicas de la terraza y guía de las dos interacciones de la Huella.</summary>
    internal sealed class IndicacionesFaro : MonoBehaviour
    {
        public static readonly Vector3 Constelacion = new Vector3(3000f, 2227f, 0f);
        static readonly Color Laton = new Color(0.97f, 0.77f, 0.43f);
        static readonly Color Marfil = new Color(0.91f, 0.91f, 0.84f);
        static readonly Vector2[] Huella =
        {
            new Vector2(0f, -0.32f), new Vector2(-0.46f, 0.08f), new Vector2(-0.17f, 0.33f),
            new Vector2(0.18f, 0.33f), new Vector2(0.48f, 0.08f)
        };
        public static IndicacionesFaro Instancia { get; private set; }
        public bool Alineada => espejo != null && espejo.Aligned;

        RitualMirror espejo;
        Material piedra, laton, luz;
        Transform placaRito, baliza, marcaHuella;
        TextMesh cartelLente;
        Renderer cristal;
        LineRenderer columna;

        internal void Preparar(RitualBrazier[] braseros, RitualMirror cuarto, Vector3 accionLente)
        {
            Instancia = this;
            espejo = cuarto;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            piedra = new Material(shader) { color = new Color(0.23f, 0.24f, 0.29f) };
            laton = new Material(shader) { color = new Color(0.53f, 0.39f, 0.23f) };
            luz = new Material(shader) { color = Laton };

            Vector3 rumbo = new Vector3(Mathf.Cos(5.6f), 0f, Mathf.Sin(5.6f));
            Vector3 pared = BahiaMapa.Terraza + rumbo * 14.18f;
            placaRito = Placa("Inscripción de Ilen en la pared", pared, -rumbo, 5.9f, 2.18f, 2.12f);
            Pieza(placaRito, PrimitiveType.Cube, Vector3.forward * .31f, new Vector3(5.9f, 2.18f, .63f), piedra);
            Texto(placaRito, "Devuelve cada luz a su hogar.\nLuego enciéndelas en el orden\nen que Ilen recorría la bahía.", new Vector3(0, 0.27f, -0.11f), 0.27f);
            for (int i = 0; i < braseros.Length; i++)
            {
                Vector3 p = braseros[i].transform.position;
                Glifo(placaRito, i, new Vector3((i - 1) * 1.25f, -0.65f, -0.12f), 0.56f);
                Transform ficha = Placa("Orden del brasero", p - Radial(p) * 0.86f, Radial(p), 0.75f, 0.72f, 0.76f);
                Glifo(ficha, i, new Vector3(0f, 0.13f, -0.11f), 0.52f);
                Texto(ficha, (i + 1).ToString(), new Vector3(0, -0.21f, -0.11f), 0.22f);
            }

            Vector3 posicionEspejo = espejo.transform.position;
            marcaHuella = Placa("Constelación de la Huella", posicionEspejo - Radial(posicionEspejo) * 0.8f, Radial(posicionEspejo), 1.8f, 1.15f, 2.55f);
            Glifo(marcaHuella, 3, new Vector3(0f, 0.17f, -0.11f), 0.72f);
            Texto(marcaHuella, "Huella · Este", new Vector3(0f, -0.33f, -0.11f), 0.23f);

            baliza = new GameObject("Pedestal de la lente").transform;
            baliza.SetParent(transform, false);
            baliza.SetPositionAndRotation(accionLente, Quaternion.LookRotation(-Radial(accionLente)));
            Pieza(baliza, PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(1.45f, 0.12f, 1.45f), piedra);
            Pieza(baliza, PrimitiveType.Cylinder, new Vector3(0, 0.64f, 0), new Vector3(0.7f, 0.52f, 0.7f), piedra);
            Pieza(baliza, PrimitiveType.Cylinder, new Vector3(0, 1.16f, 0), new Vector3(1.05f, 0.12f, 1.05f), laton);
            cristal = Pieza(baliza, PrimitiveType.Sphere, Vector3.up * 1.58f, new Vector3(0.85f, 0.85f, 0.22f), luz);
            cartelLente = Texto(baliza, "", new Vector3(0, 2.48f, -0.58f), 0.30f);
            columna = Trazo(baliza, 0.032f, new Vector3(0, 2.04f, 0), new Vector3(0, 2.27f, 0));
            Actualizar();
        }

        void LateUpdate()
        {
            if (espejo != null)
                Actualizar();
        }

        void Actualizar()
        {
            bool tres = GameState.Has(Ids.RitoTres), encendido = GameState.Has(Ids.FaroEncendido);
            placaRito.gameObject.SetActive(!tres);
            marcaHuella.gameObject.SetActive(tres && !encendido);
            cartelLente.gameObject.SetActive(tres && !encendido);
            columna.enabled = tres && Alineada && !encendido;
            cristal.sharedMaterial = tres && Alineada ? luz : laton;
            string rotulo = Alineada ? "Lente del faro\n[E] Encender" : "Lente del faro";
            if (cartelLente.text != rotulo)
                cartelLente.text = rotulo;
        }

        static Vector3 Radial(Vector3 p)
        {
            Vector3 d = p - BahiaMapa.Terraza;
            d.y = 0f;
            return d.normalized;
        }

        Transform Placa(string nombre, Vector3 p, Vector3 normal, float ancho, float alto, float elevacion = 1.32f)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(transform, false);
            t.SetPositionAndRotation(p + Vector3.up * elevacion, Quaternion.LookRotation(normal));
            Pieza(t, PrimitiveType.Cube, Vector3.zero, new Vector3(ancho, alto, 0.18f), piedra);
            foreach (float lado in new[] { -1f, 1f })
                Pieza(t, PrimitiveType.Cube, new Vector3(0, lado * (alto * 0.5f - 0.045f), -0.095f), new Vector3(ancho, 0.045f, 0.025f), laton);
            if (elevacion < 2f)
                Pieza(t, PrimitiveType.Cube, Vector3.down * ((elevacion + alto * 0.5f) * 0.5f),
                    new Vector3(0.22f, Mathf.Max(0.09f, elevacion - alto * 0.5f + 0.1f), 0.24f), piedra);
            return t;
        }

        static Renderer Pieza(Transform padre, PrimitiveType tipo, Vector3 p, Vector3 tam, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = p;
            go.transform.localScale = tam;
            go.GetComponent<Collider>().enabled = false;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            return r;
        }

        static TextMesh Texto(Transform padre, string texto, Vector3 p, float talla)
        {
            var go = new GameObject("Grabado");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = p;
            var m = go.AddComponent<TextMesh>();
            m.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            m.GetComponent<MeshRenderer>().sharedMaterial = m.font.material;
            m.fontSize = 64;
            m.characterSize = talla / 6.4f;
            m.anchor = TextAnchor.MiddleCenter;
            m.alignment = TextAlignment.Center;
            m.color = Marfil;
            m.text = texto;
            return m;
        }

        LineRenderer Trazo(Transform padre, float ancho, params Vector3[] puntos)
        {
            var go = new GameObject("Incrustación");
            go.transform.SetParent(padre, false);
            var trazo = go.AddComponent<LineRenderer>();
            trazo.useWorldSpace = false;
            trazo.widthMultiplier = ancho;
            trazo.sharedMaterial = luz;
            trazo.positionCount = puntos.Length;
            trazo.SetPositions(puntos);
            return trazo;
        }

        void Glifo(Transform padre, int i, Vector3 p, float escala)
        {
            if (i == 0)
            {
                var aro = new Vector3[17];
                for (int j = 0; j < aro.Length; j++)
                    aro[j] = p + new Vector3(Mathf.Cos(j * Mathf.PI / 8), Mathf.Sin(j * Mathf.PI / 8), 0) * escala * 0.44f;
                Trazo(padre, 0.038f, aro);
                Trazo(padre, 0.038f, p + Vector3.up * escala * 0.3f, p, p + Vector3.right * escala * 0.22f);
            }
            else if (i == 1)
            {
                Trazo(padre, 0.038f, p + new Vector3(0, -0.46f)*escala, p + Vector3.up * escala * 0.4f);
                Trazo(padre, 0.038f, p + new Vector3(-0.43f, 0.24f)*escala, p - Vector3.up * escala * 0.02f, p + new Vector3(0.43f, 0.24f)*escala);
            }
            else if (i == 2)
            {
                Trazo(padre, 0.038f, p + new Vector3(-0.47f, -0.25f)*escala, p + new Vector3(-0.29f, 0.28f)*escala, p + Vector3.up * escala * 0.45f,
                    p + new Vector3(0.29f, 0.28f)*escala, p + new Vector3(0.47f, -0.25f)*escala, p + new Vector3(-0.47f, -0.25f)*escala);
                Trazo(padre, 0.045f, p + Vector3.down * escala * 0.26f, p + Vector3.down * escala * 0.44f);
            }
            else
                foreach (Vector2 estrella in Huella)
                    Pieza(padre, PrimitiveType.Sphere, p + (Vector3)estrella * escala, Vector3.one * 0.095f, luz);
        }

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            Destroy(piedra);
            Destroy(laton);
            Destroy(luz);
        }
    }
}
