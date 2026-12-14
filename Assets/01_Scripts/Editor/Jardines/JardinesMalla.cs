using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Acumulador de geometría del Mundo 4 en coordenadas del mundo (copia adaptada de la Malla del Mundo 3, sin
    /// depender de ella). Cada vértice lleva: color (rgb) + luz que llega (a); uv0 libre; uv1 = (emisión, balanceo,
    /// marca del Corazón, altura normalizada); uv2 = (pivote de la planta, retraso de crecimiento) o (0,0,0,−1).
    /// El «pincel» (Col, Emision, Balanceo, Corazon, Luz, Pivote, Retraso) se aplica a todo lo que se añade.
    /// </summary>
    public class Malla
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> U0 = new List<Vector2>();
        public readonly List<Vector4> U1 = new List<Vector4>();
        public readonly List<Vector4> U2 = new List<Vector4>();
        public readonly List<int> T = new List<int>();
        public readonly bool Suave;

        public Color Col = new Color(0.3f, 0.4f, 0.25f);
        public float Emision;
        public float Balanceo;
        public float Corazon;
        /// <summary>Luz del sol que llega (0..1): bajo las copas es poca; en los claros, toda.</summary>
        public float Luz = 1f;
        public Vector3? Pivote;
        public float Retraso;
        public float Jitter = 0.05f;
        public Vector2? UV;

        System.Random azar;
        readonly Dictionary<Vector3, int> compartidos = new Dictionary<Vector3, int>();

        public Malla(bool suave = false, int semilla = 11)
        {
            Suave = suave;
            azar = new System.Random(semilla);
        }

        public int Vertices => V.Count;
        public bool Vacia => T.Count == 0;
        public float Azar() => (float)azar.NextDouble();
        public float Azar(float a, float b) => a + (b - a) * (float)azar.NextDouble();

        Vector4 PivoteActual => Pivote.HasValue ? new Vector4(Pivote.Value.x, Pivote.Value.y, Pivote.Value.z, Mathf.Max(0f, Retraso)) : new Vector4(0, 0, 0, -1);

        int Vert(Vector3 p, Color c, Vector2 uv, float luz)
        {
            if (Suave && compartidos.TryGetValue(p, out int i))
                return i;
            int k = V.Count;
            V.Add(p);
            c.a = luz;
            C.Add(c);
            U0.Add(UV ?? uv);
            U1.Add(new Vector4(Emision, Balanceo, Corazon, 0f));
            U2.Add(PivoteActual);
            if (Suave)
                compartidos[p] = k;
            return k;
        }

        Color ColorCara()
        {
            if (Jitter <= 0f)
                return Col;
            float j = 1f + (Azar() - 0.5f) * 2f * Jitter;
            return new Color(Col.r * j, Col.g * j, Col.b * j, 1f);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 haciaFuera, Vector2 ua = default, Vector2 ub = default, Vector2 uc = default)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f)
                return;
            if (haciaFuera != Vector3.zero && Vector3.Dot(n, haciaFuera) < 0f)
            {
                (b, c) = (c, b);
                (ub, uc) = (uc, ub);
            }
            Color col = ColorCara();
            T.Add(Vert(a, col, ua, Luz));
            T.Add(Vert(b, col, ub, Luz));
            T.Add(Vert(c, col, uc, Luz));
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 haciaFuera,
            Vector2 ua = default, Vector2 ub = default, Vector2 uc = default, Vector2 ud = default)
        {
            Vector3 n = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            if (n.sqrMagnitude < 1e-12f)
                return;
            if (haciaFuera != Vector3.zero && Vector3.Dot(n, haciaFuera) < 0f)
            {
                (b, d) = (d, b);
                (ub, ud) = (ud, ub);
            }
            Color col = ColorCara();
            int ia = Vert(a, col, ua, Luz), ib = Vert(b, col, ub, Luz), ic = Vert(c, col, uc, Luz), id = Vert(d, col, ud, Luz);
            T.Add(ia); T.Add(ib); T.Add(ic);
            T.Add(ia); T.Add(ic); T.Add(id);
        }

        /// <summary>Triángulo con color y balanceo por vértice (briznas, hojas, pétalos).</summary>
        public void TriVivo(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, float sa, float sb, float sc)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f)
                return;
            int k = V.Count;
            V.Add(a); V.Add(b); V.Add(c);
            ca.a = Luz; cb.a = Luz; cc.a = Luz;
            C.Add(ca); C.Add(cb); C.Add(cc);
            Vector2 u = UV ?? Vector2.zero;
            U0.Add(u); U0.Add(u); U0.Add(u);
            U1.Add(new Vector4(Emision, sa, Corazon, 0)); U1.Add(new Vector4(Emision, sb, Corazon, 0)); U1.Add(new Vector4(Emision, sc, Corazon, 0));
            Vector4 p = PivoteActual;
            U2.Add(p); U2.Add(p); U2.Add(p);
            T.Add(k); T.Add(k + 1); T.Add(k + 2);
        }

        public void QuadVivo(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, float sa, float sb, float sc, float sd)
        {
            TriVivo(a, b, c, ca, cb, cc, sa, sb, sc);
            TriVivo(a, c, d, ca, cc, cd, sa, sc, sd);
        }

        // ------------------------------------------------------------------ primitivas

        public void Caja(Vector3 c, Vector3 ex, Vector3 ey, Vector3 ez, bool tapaAbajo = true)
        {
            Vector3 P(int sx, int sy, int sz) => c + ex * sx + ey * sy + ez * sz;
            Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), ey);
            if (tapaAbajo)
                Quad(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), -ey);
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), -ez);
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), ez);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), -ex);
            Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), ex);
        }

        public void Caja(Vector3 centro, Vector3 tam, float giroY = 0f, bool tapaAbajo = true)
        {
            Quaternion q = Quaternion.Euler(0f, giroY, 0f);
            Caja(centro, q * Vector3.right * tam.x * 0.5f, Vector3.up * tam.y * 0.5f, q * Vector3.forward * tam.z * 0.5f, tapaAbajo);
        }

        /// <summary>Superficie de revolución (perfil radio, altura) alrededor de un eje; el módulo deforma el radio.</summary>
        public void Torno(IList<Vector2> perfil, int lados, Marco m, System.Func<float, float, float> modulo = null, bool tapaArriba = false, bool uvMetros = false)
        {
            int filas = perfil.Count;
            var anillo = new Vector3[filas, lados + 1];
            var uvs = new Vector2[filas, lados + 1];
            for (int k = 0; k < filas; k++)
                for (int i = 0; i <= lados; i++)
                {
                    float a = i * Mathf.PI * 2f / lados;
                    float r = perfil[k].x * (modulo != null ? modulo(a, perfil[k].y) : 1f);
                    anillo[k, i] = m.P(new Vector3(Mathf.Cos(a) * r, perfil[k].y, Mathf.Sin(a) * r));
                    uvs[k, i] = uvMetros ? new Vector2(i / (float)lados * Mathf.PI * 2f * Mathf.Max(perfil[k].x, 0.3f), perfil[k].y) : new Vector2(i / (float)lados, k / (float)(filas - 1));
                }
            Vector3 eje = m.P(Vector3.zero);
            for (int k = 0; k < filas - 1; k++)
                for (int i = 0; i < lados; i++)
                {
                    Vector3 a = anillo[k, i], b = anillo[k, i + 1], c = anillo[k + 1, i + 1], d = anillo[k + 1, i];
                    Vector3 medio = (a + b + c + d) * 0.25f;
                    Vector3 axial = eje + m.Y * Vector3.Dot(medio - eje, m.Y);
                    Vector3 fuera = medio - axial;
                    if (fuera.sqrMagnitude < 1e-8f)
                        fuera = m.Y * (perfil[k + 1].y >= perfil[k].y ? 1f : -1f);
                    else
                    {
                        float dr = perfil[k + 1].x - perfil[k].x, dy = perfil[k + 1].y - perfil[k].y;
                        fuera = fuera.normalized * dy - m.Y * dr;
                    }
                    Quad(a, b, c, d, fuera, uvs[k, i], uvs[k, i + 1], uvs[k + 1, i + 1], uvs[k + 1, i]);
                }
            if (tapaArriba)
            {
                Vector3 tope = m.P(new Vector3(0f, perfil[filas - 1].y, 0f));
                for (int i = 0; i < lados; i++)
                    Tri(tope, anillo[filas - 1, i], anillo[filas - 1, i + 1], m.Y);
            }
        }

        /// <summary>Tubo que sigue una línea, con radio por punto. uv: u alrededor (m), v a lo largo (m).</summary>
        public void Tubo(IList<Vector3> pts, IList<float> radios, int lados = 6, bool tapas = true, System.Func<int, int, float> ruido = null)
        {
            int n = pts.Count;
            if (n < 2)
                return;
            var anillos = new Vector3[n, lados + 1];
            var uvs = new Vector2[n, lados + 1];
            float largo = 0f;
            Vector3 refUp = Vector3.up;
            Vector3 aPrev = Vector3.zero;
            for (int k = 0; k < n; k++)
            {
                if (k > 0) largo += Vector3.Distance(pts[k], pts[k - 1]);
                Vector3 t = (k == 0 ? pts[1] - pts[0] : k == n - 1 ? pts[n - 1] - pts[n - 2] : pts[k + 1] - pts[k - 1]).normalized;
                Vector3 u = Mathf.Abs(Vector3.Dot(t, refUp)) > 0.95f ? Vector3.right : refUp;
                Vector3 a = Vector3.Cross(t, u).normalized;
                if (k > 0 && Vector3.Dot(a, aPrev) < 0f) a = -a;
                aPrev = a;
                Vector3 b = Vector3.Cross(a, t).normalized;
                for (int i = 0; i <= lados; i++)
                {
                    float ang = i * Mathf.PI * 2f / lados;
                    float r = radios[k] * (ruido != null ? ruido(k, i % lados) : 1f);
                    anillos[k, i] = pts[k] + (a * Mathf.Cos(ang) + b * Mathf.Sin(ang)) * r;
                    uvs[k, i] = new Vector2(i / (float)lados * Mathf.PI * 2f * Mathf.Max(radios[k], 0.25f), largo);
                }
            }
            for (int k = 0; k < n - 1; k++)
                for (int i = 0; i < lados; i++)
                {
                    Vector3 medio = (anillos[k, i] + anillos[k, i + 1] + anillos[k + 1, i + 1] + anillos[k + 1, i]) * 0.25f;
                    Quad(anillos[k, i], anillos[k, i + 1], anillos[k + 1, i + 1], anillos[k + 1, i], medio - (pts[k] + pts[k + 1]) * 0.5f,
                        uvs[k, i], uvs[k, i + 1], uvs[k + 1, i + 1], uvs[k + 1, i]);
                }
            if (tapas)
                for (int i = 0; i < lados; i++)
                {
                    Tri(pts[0], anillos[0, i], anillos[0, i + 1], pts[0] - pts[1]);
                    Tri(pts[n - 1], anillos[n - 1, i], anillos[n - 1, i + 1], pts[n - 1] - pts[n - 2]);
                }
        }

        /// <summary>Esferoide deformado (copas, arbustos, peñascos): filas × lados, con ruido radial.</summary>
        public void Bola(Vector3 centro, Vector3 radios, int filas, int lados, System.Func<Vector3, float> deformar = null, Quaternion? giro = null)
        {
            Quaternion q = giro ?? Quaternion.identity;
            var p = new Vector3[filas + 1, lados + 1];
            for (int k = 0; k <= filas; k++)
            {
                float lat = Mathf.PI * k / filas - Mathf.PI * 0.5f;
                for (int i = 0; i <= lados; i++)
                {
                    float lon = (i % lados) * Mathf.PI * 2f / lados;
                    Vector3 d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    float f = deformar != null ? deformar(d) : 1f;
                    p[k, i] = centro + q * Vector3.Scale(d, radios) * f;
                }
            }
            for (int k = 0; k < filas; k++)
                for (int i = 0; i < lados; i++)
                {
                    Vector3 a = p[k, i], b = p[k, i + 1], c = p[k + 1, i + 1], d = p[k + 1, i];
                    Vector3 medio = (a + b + c + d) * 0.25f;
                    if (k == 0) Tri(a, c, d, medio - centro);
                    else if (k == filas - 1) Tri(a, b, d, medio - centro);
                    else Quad(a, b, c, d, medio - centro);
                }
        }

        /// <summary>Rejilla de puntos (superficies: cascadas, láminas de agua, velos).</summary>
        public void Rejilla(Vector3[,] p, Vector3 haciaFuera, Vector2[,] uv = null, Color[,] colores = null)
        {
            int n = p.GetLength(0), m = p.GetLength(1);
            Color guardado = Col;
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < m - 1; j++)
                {
                    if (colores != null) Col = colores[i, j];
                    if (uv != null) Quad(p[i, j], p[i + 1, j], p[i + 1, j + 1], p[i, j + 1], haciaFuera, uv[i, j], uv[i + 1, j], uv[i + 1, j + 1], uv[i, j + 1]);
                    else Quad(p[i, j], p[i + 1, j], p[i + 1, j + 1], p[i, j + 1], haciaFuera);
                }
            Col = guardado;
        }

        public void Anadir(Malla otra)
        {
            int b = V.Count;
            V.AddRange(otra.V);
            C.AddRange(otra.C);
            U0.AddRange(otra.U0);
            U1.AddRange(otra.U1);
            U2.AddRange(otra.U2);
            foreach (int t in otra.T)
                T.Add(t + b);
        }

        /// <summary>Malla de Unity en el espacio local de <paramref name="pivote"/> (también los pivotes de las plantas).</summary>
        public Mesh Construir(string nombre, Matrix4x4 pivote, bool normalesPropias = true)
        {
            Matrix4x4 inv = pivote.inverse;
            var mesh = new Mesh { name = nombre };
            if (V.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;
            var local = new List<Vector3>(V.Count);
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (Vector3 v in V)
            {
                Vector3 l = inv.MultiplyPoint3x4(v);
                local.Add(l);
                minY = Mathf.Min(minY, l.y);
                maxY = Mathf.Max(maxY, l.y);
            }
            var u1 = new List<Vector4>(U1.Count);
            var u2 = new List<Vector4>(U2.Count);
            float alto = Mathf.Max(maxY - minY, 0.01f);
            bool conPivotes = false;
            for (int i = 0; i < U1.Count; i++)
            {
                Vector4 u = U1[i];
                u.w = (local[i].y - minY) / alto;
                u1.Add(u);
                Vector4 q = U2[i];
                if (q.w > -0.5f)
                {
                    Vector3 l = inv.MultiplyPoint3x4(new Vector3(q.x, q.y, q.z));
                    q = new Vector4(l.x, l.y, l.z, q.w);
                    conPivotes = true;
                }
                u2.Add(q);
            }
            mesh.SetVertices(local);
            mesh.SetColors(C);
            mesh.SetUVs(0, U0);
            mesh.SetUVs(1, u1);
            if (conPivotes) mesh.SetUVs(2, u2);
            else
            {
                // Sin pivotes: se marca igualmente (w = −1) para que el sombreador no recoja nada hacia el origen.
                mesh.SetUVs(2, u2);
            }
            mesh.SetTriangles(T, 0);
            if (normalesPropias) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Marco local: origen y giro. P() lleva un punto local al mundo.</summary>
    public struct Marco
    {
        public Vector3 O;
        public Quaternion Rot;

        public Marco(Vector3 origen, Quaternion giro) { O = origen; Rot = giro; }
        public Marco(Vector3 origen, float giroY = 0f) : this(origen, Quaternion.Euler(0f, giroY, 0f)) { }

        public static Marco Mirando(Vector3 desde, Vector3 hacia)
        {
            Vector3 d = hacia - desde;
            d.y = 0f;
            return new Marco(desde, d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d) : Quaternion.identity);
        }

        public Vector3 X => Rot * Vector3.right;
        public Vector3 Y => Rot * Vector3.up;
        public Vector3 Z => Rot * Vector3.forward;
        public Vector3 P(Vector3 l) => O + Rot * l;
        public Vector3 P(float x, float y, float z) => O + Rot * new Vector3(x, y, z);
        public Vector3 D(Vector3 l) => Rot * l;
        public Matrix4x4 Matriz => Matrix4x4.TRS(O, Rot, Vector3.one);
    }
}
