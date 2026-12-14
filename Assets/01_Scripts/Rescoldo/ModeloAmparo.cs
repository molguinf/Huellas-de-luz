using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// Mallas de A0, con el lenguaje visual de las almas de El Rescoldo (rostro oscuro, ojos de luz, telas suaves; color
    /// por vértice y emisión en la segunda capa UV, para el sombreador Huellas/CalderaAlma):
    /// - Amparo: anciana encorvada con manto ciruela, chal de ceniza y escoba de ramas, sin cadena (diseño §6). Va en
    ///   piezas articuladas para que AmparoAnimacion la mueva: cuerpo, cadera/torso, cabeza, dos brazos y la escoba.
    /// - Mojón del Umbral: pilar bajo con un farolillo, el que marca el final de la senda de A0.
    /// Lo usa el instalador del editor (que guarda las mallas y el prefab) y, si faltara, la propia escena en ejecución.
    /// Convención local: +Z hacia delante, +Y arriba, pies en el origen.
    /// </summary>
    public static class ModeloAmparo
    {
        public static readonly Color Manto = new Color(0.21f, 0.11f, 0.15f);
        public static readonly Color MantoOscuro = new Color(0.10f, 0.055f, 0.07f);
        public static readonly Color Chal = new Color(0.44f, 0.41f, 0.40f);
        public static readonly Color Rostro = new Color(0.03f, 0.026f, 0.04f);
        public static readonly Color Ojos = new Color(1f, 0.92f, 0.75f);
        public static readonly Color Piel = new Color(0.36f, 0.33f, 0.33f);
        public static readonly Color Palo = new Color(0.24f, 0.15f, 0.08f);
        public static readonly Color Ramas = new Color(0.34f, 0.31f, 0.30f);
        public static readonly Color Brasa = new Color(0.89f, 0.44f, 0.15f);

        // Medidas que comparte con AmparoAnimacion.
        public const float AlturaCadera = 0.84f, LargoTorso = 0.42f, LargoBrazo = 0.28f, LargoAntebrazo = 0.27f, LargoEscoba = 1.36f;
        public static readonly Vector3 HombroDerecho = new Vector3(0.155f, 0.36f, 0.01f);
        public static readonly Vector3 HombroIzquierdo = new Vector3(-0.155f, 0.36f, 0.01f);

        /// <summary>Acumulador de piezas de malla.</summary>
        public class Malla
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Color> c = new List<Color>();
            readonly List<Vector2> e = new List<Vector2>();
            readonly List<int> t = new List<int>();

            /// <summary>Superficie de revolución alrededor de un eje: perfil (radio, altura) de abajo arriba.</summary>
            public void Revolucion(Vector3 origen, Quaternion giro, IList<Vector2> perfil, Color color, int lados = 14,
                                   float emision = 0f, float ovalX = 1f, float ovalZ = 1f, float adelante = 0f,
                                   System.Func<int, float, float> ondula = null, float abertura = 0f)
            {
                int b = v.Count;
                bool abierta = abertura > 0f;
                int segmentos = abierta ? lados - 1 : lados;
                for (int k = 0; k < perfil.Count; k++)
                    for (int i = 0; i < lados; i++)
                    {
                        float a = abertura + i * (Mathf.PI * 2f - abertura * 2f) / segmentos;
                        float r = perfil[k].x * (ondula != null && k == 0 ? ondula(i, a) : 1f);
                        var p = new Vector3(Mathf.Sin(a) * r * ovalX, perfil[k].y, Mathf.Cos(a) * r * ovalZ + adelante * perfil[k].y);
                        v.Add(origen + giro * p);
                        c.Add(color * (0.9f + 0.1f * Mathf.Cos(a * 3f + k)));
                        e.Add(new Vector2(emision, 0f));
                    }
                for (int k = 0; k < perfil.Count - 1; k++)
                    for (int i = 0; i < segmentos; i++)
                    {
                        int j = (i + 1) % lados;
                        int a0 = b + k * lados + i, a1 = b + k * lados + j, b0 = a0 + lados, b1 = a1 + lados;
                        t.AddRange(new[] { a0, b0, b1, a0, b1, a1 });
                    }
                // Tapa superior.
                if (abierta) return;
                int top = v.Count;
                v.Add(origen + giro * new Vector3(0f, perfil[perfil.Count - 1].y, adelante * perfil[perfil.Count - 1].y));
                c.Add(color); e.Add(new Vector2(emision, 0f));
                int ultima = b + (perfil.Count - 1) * lados;
                for (int i = 0; i < lados; i++) t.AddRange(new[] { ultima + i, top, ultima + (i + 1) % lados });
            }

            /// <summary>Tubo entre dos puntos, con radio en cada extremo.</summary>
            public void Tubo(Vector3 a, Vector3 b, float ra, float rb, Color color, int lados = 8, float emision = 0f)
            {
                Vector3 eje = b - a;
                Quaternion giro = Quaternion.FromToRotation(Vector3.up, eje.normalized);
                Revolucion(a, giro, new[] { new Vector2(ra, 0f), new Vector2(rb, eje.magnitude) }, color, lados, emision);
            }

            public void Elipsoide(Vector3 centro, Vector3 radios, Color color, int lados = 12, int anillos = 7, float emision = 0f, Quaternion? giro = null)
            {
                Quaternion g = giro ?? Quaternion.identity;
                int b = v.Count;
                for (int k = 0; k <= anillos; k++)
                {
                    float fi = Mathf.PI * k / anillos;
                    for (int i = 0; i < lados; i++)
                    {
                        float a = i * Mathf.PI * 2f / lados;
                        var p = new Vector3(Mathf.Sin(fi) * Mathf.Sin(a) * radios.x, -Mathf.Cos(fi) * radios.y, Mathf.Sin(fi) * Mathf.Cos(a) * radios.z);
                        v.Add(centro + g * p); c.Add(color); e.Add(new Vector2(emision, 0f));
                    }
                }
                for (int k = 0; k < anillos; k++)
                    for (int i = 0; i < lados; i++)
                    {
                        int j = (i + 1) % lados;
                        int a0 = b + k * lados + i, a1 = b + k * lados + j, b0 = a0 + lados, b1 = a1 + lados;
                        t.AddRange(new[] { a0, b0, b1, a0, b1, a1 });
                    }
            }

            public Mesh Crear(string nombre)
            {
                var m = new Mesh { name = nombre };
                m.SetVertices(v); m.SetColors(c); m.SetUVs(1, e); m.SetTriangles(t, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                return m;
            }
        }

        static Transform Pieza(string nombre, Transform padre, Vector3 local, Mesh malla, Material material)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = local;
            if (malla != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = malla;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
            }
            return go.transform;
        }

        /// <summary>Todas las mallas de Amparo, por nombre de pieza (para guardarlas como asset).</summary>
        public static Dictionary<string, Mesh> Mallas()
        {
            var d = new Dictionary<string, Mesh>();

            // Manto: falda ancha y gastada que toca el suelo; el borde ondula y se oscurece de ceniza.
            var manto = new Malla();
            manto.Revolucion(Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.37f, 0.0f), new Vector2(0.35f, 0.06f), new Vector2(0.31f, 0.35f), new Vector2(0.25f, 0.65f), new Vector2(0.20f, AlturaCadera + 0.04f)
            }, Manto, 20, 0f, 1f, 0.9f, ondula: (_, a) => 1f + 0.065f * Mathf.Cos(a * 5f));
            manto.Revolucion(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.377f, 0.01f), new Vector2(0.354f, 0.06f) },
                MantoOscuro, 20, 0f, 1f, 0.91f, ondula: (_, a) => 1f + 0.065f * Mathf.Cos(a * 5f));
            d["Manto"] = manto.Crear("Amparo_Manto");

            // Torso encorvado (la joroba va hacia atrás) con el chal de ceniza sobre los hombros y un broche de brasa.
            var torso = new Malla();
            torso.Revolucion(Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.19f, 0.0f), new Vector2(0.185f, 0.15f), new Vector2(0.18f, 0.30f), new Vector2(0.14f, LargoTorso), new Vector2(0.07f, LargoTorso + 0.03f)
            }, Manto, 14, 0f, 1.05f, 0.85f, -0.08f);
            torso.Revolucion(new Vector3(0f, 0.22f, -0.01f), Quaternion.identity, new[]
            {
                new Vector2(0.215f, 0.0f), new Vector2(0.22f, 0.08f), new Vector2(0.19f, 0.16f), new Vector2(0.10f, 0.215f)
            }, Chal, 14, 0f, 1.08f, 0.9f, -0.06f);
            torso.Elipsoide(new Vector3(0.083f, 0.24f, 0.146f), new Vector3(0.066f, 0.17f, 0.038f),
                Chal * 0.75f, 8, 6, giro: Quaternion.Euler(0f, 0f, -17f));
            torso.Elipsoide(new Vector3(0.045f, 0.31f, 0.179f), new Vector3(0.025f, 0.028f, 0.012f), Brasa, 8, 5, 0.42f);
            d["Torso"] = torso.Crear("Amparo_Torso");

            // Cabeza: rostro oscuro, ojos de luz y capucha de ceniza que la envuelve.
            var cabeza = new Malla();
            cabeza.Elipsoide(new Vector3(0f, 0.11f, 0.015f), new Vector3(0.095f, 0.115f, 0.1f), Rostro, 12, 8);
            foreach (float lado in new[] { -1f, 1f })
                cabeza.Elipsoide(new Vector3(0.036f * lado, 0.125f, 0.114f), new Vector3(0.013f, 0.0075f, 0.008f), Ojos, 8, 4, 0.55f);
            Vector3 baseCapucha = new Vector3(0f, -0.028f, -0.02f);
            Quaternion giroCapucha = Quaternion.Euler(-9f, 0f, 0f);
            var perfilCapucha = new[]
            {
                new Vector2(0.135f, 0f), new Vector2(0.144f, 0.075f), new Vector2(0.142f, 0.17f),
                new Vector2(0.113f, 0.241f), new Vector2(0.056f, 0.275f), new Vector2(0f, 0.284f)
            };
            const float abertura = 0.76f, inclinacionCapucha = 0.11f;
            cabeza.Revolucion(baseCapucha, giroCapucha, perfilCapucha, Chal * 0.92f, 18,
                adelante: inclinacionCapucha, abertura: abertura);
            foreach (float lado in new[] { -1f, 1f })
            {
                Vector3 BordeCapucha(Vector2 p) => baseCapucha + giroCapucha * new Vector3(
                    lado * Mathf.Sin(abertura) * p.x, p.y, Mathf.Cos(abertura) * p.x + inclinacionCapucha * p.y);
                for (int i = 1; i < perfilCapucha.Length; i++)
                    cabeza.Tubo(BordeCapucha(perfilCapucha[i - 1]), BordeCapucha(perfilCapucha[i]), 0.009f, 0.007f, Chal * 1.14f, 6);
            }
            d["Cabeza"] = cabeza.Crear("Amparo_Cabeza");

            // Brazos: manga ancha que se estrecha; el antebrazo acaba en una mano pequeña, pálida.
            var brazo = new Malla();
            brazo.Tubo(Vector3.zero, Vector3.forward * LargoBrazo, 0.06f, 0.075f, Manto, 9);
            d["Brazo"] = brazo.Crear("Amparo_Brazo");
            var antebrazo = new Malla();
            antebrazo.Tubo(Vector3.zero, Vector3.forward * (LargoAntebrazo - 0.06f), 0.07f, 0.085f, Manto, 9);
            antebrazo.Tubo(Vector3.forward * (LargoAntebrazo - 0.07f), Vector3.forward * (LargoAntebrazo - 0.02f), 0.03f, 0.028f, Piel, 7);
            antebrazo.Elipsoide(Vector3.forward * LargoAntebrazo, new Vector3(0.036f, 0.03f, 0.045f), Piel, 8, 5);
            d["Antebrazo"] = antebrazo.Crear("Amparo_Antebrazo");

            // Escoba de ramas de ceniza: palo torcido y un manojo atado con un cordel de brasa apagada.
            var escoba = new Malla();
            escoba.Tubo(new Vector3(0f, 0.22f, 0f), new Vector3(0.01f, LargoEscoba * 0.6f, 0.012f), 0.018f, 0.017f, Palo, 7);
            escoba.Tubo(new Vector3(0.01f, LargoEscoba * 0.6f, 0.012f), new Vector3(-0.006f, LargoEscoba, 0f), 0.017f, 0.015f, Palo, 7);
            var rnd = new System.Random(52);
            for (int k = 0; k < 22; k++)
            {
                float a = k * Mathf.PI * 2f / 22f + (float)rnd.NextDouble() * 0.2f;
                float r = 0.03f + 0.012f * (float)rnd.NextDouble();
                float abre = 0.10f + 0.06f * (float)rnd.NextDouble();
                Vector3 arriba = new Vector3(Mathf.Cos(a) * r, 0.33f, Mathf.Sin(a) * r * 0.55f);
                Vector3 abajo = new Vector3(Mathf.Cos(a) * (r + abre), 0.0f + 0.02f * (float)rnd.NextDouble(), Mathf.Sin(a) * (r + abre) * 0.45f);
                escoba.Tubo(abajo, arriba, 0.008f, 0.011f, Ramas * (0.8f + 0.35f * (float)rnd.NextDouble()), 4);
            }
            for (int i = 0; i < 3; i++)
            {
                float y = 0.235f + i * 0.019f;
                escoba.Tubo(new Vector3(0f, y, 0f), new Vector3(0f, y + 0.012f, 0f), 0.046f, 0.045f, Brasa * 0.48f, 8);
            }
            d["Escoba"] = escoba.Crear("Amparo_Escoba");
            return d;
        }

        /// <summary>Monta a Amparo con sus piezas. <paramref name="mallas"/> puede venir de un asset guardado.</summary>
        public static GameObject Construir(Material material, Dictionary<string, Mesh> mallas = null)
        {
            mallas ??= Mallas();
            var raiz = new GameObject("Amparo");
            Transform cuerpo = Pieza("Cuerpo", raiz.transform, Vector3.zero, null, material);
            Pieza("Manto", cuerpo, Vector3.zero, mallas["Manto"], material);
            Transform torso = Pieza("Torso", cuerpo, Vector3.up * AlturaCadera, mallas["Torso"], material);
            Transform cuello = Pieza("Cuello", torso, new Vector3(0f, LargoTorso - 0.005f, 0.035f), null, material);
            Pieza("Cabeza", cuello, Vector3.zero, mallas["Cabeza"], material);
            foreach (string lado in new[] { "Izquierdo", "Derecho" })
            {
                Pieza("Brazo_" + lado, raiz.transform, Vector3.zero, mallas["Brazo"], material);
                Pieza("Antebrazo_" + lado, raiz.transform, Vector3.zero, mallas["Antebrazo"], material);
            }
            Pieza("Escoba", raiz.transform, Vector3.zero, mallas["Escoba"], material);
            var capsula = raiz.AddComponent<CapsuleCollider>();
            capsula.center = new Vector3(0f, 0.75f, 0f);
            capsula.height = 1.5f;
            capsula.radius = 0.33f;
            return raiz;
        }

        /// <summary>Mallas del mojón del Umbral: pilar y farolillo (el núcleo va aparte para poder encenderlo).</summary>
        public static (Mesh pilar, Mesh nucleo) Mojon()
        {
            var pilar = new Malla();
            pilar.Revolucion(Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.34f, -0.15f), new Vector2(0.32f, 0.10f), new Vector2(0.24f, 0.18f), new Vector2(0.22f, 1.05f), new Vector2(0.27f, 1.12f), new Vector2(0.27f, 1.2f)
            }, new Color(0.17f, 0.15f, 0.16f), 6);
            foreach (float a in new[] { 0f, 90f, 180f, 270f })
            {
                Quaternion g = Quaternion.Euler(0f, a, 0f);
                pilar.Tubo(new Vector3(0f, 1.2f, 0f) + g * new Vector3(0.12f, 0f, 0.12f), new Vector3(0f, 1.52f, 0f) + g * new Vector3(0.1f, 0f, 0.1f), 0.014f, 0.014f, new Color(0.055f, 0.048f, 0.05f) * 2f, 5);
            }
            pilar.Revolucion(new Vector3(0f, 1.52f, 0f), Quaternion.identity, new[] { new Vector2(0.2f, 0f), new Vector2(0.03f, 0.14f) }, new Color(0.055f, 0.048f, 0.05f) * 2f, 8);
            var nucleo = new Malla();
            nucleo.Elipsoide(new Vector3(0f, 1.36f, 0f), new Vector3(0.085f, 0.11f, 0.085f), new Color(1f, 0.70f, 0.40f), 10, 6, 1f);
            return (pilar.Crear("Mojon_A0_Pilar"), nucleo.Crear("Mojon_A0_Farol"));
        }
    }
}
