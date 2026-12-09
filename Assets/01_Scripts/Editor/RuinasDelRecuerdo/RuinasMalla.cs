using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>
    /// Acumulador de geometría en coordenadas del mundo (metros; +X este, +Y arriba, +Z norte).
    /// Cada vértice lleva: color (rgb) + oclusión (a), uv0 libre y uv1 = (emisión, eco, balanceo, altura normalizada).
    /// Caras planas (vértices sin compartir) salvo en las mallas suaves (rocas, telas), que comparten vértices.
    /// El "pincel" (Col, Emision, Eco, Balanceo, Ao) se aplica a todo lo que se añade mientras esté puesto.
    /// </summary>
    public class Malla
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> U0 = new List<Vector2>();
        public readonly List<Vector4> U1 = new List<Vector4>();
        public readonly List<int> T = new List<int>();
        public readonly bool Suave;

        public Color Col = new Color(0.21f, 0.31f, 0.42f);
        public float Emision;
        public float Eco;
        public float Balanceo;
        public float Ao = 1f;
        /// <summary>Altura del suelo para oscurecer el pie de los muros (oclusión horneada). NaN = sin oclusión por altura.</summary>
        public float Suelo = float.NaN;
        public float AlturaOclusion = 1.6f;
        /// <summary>Variación aleatoria del color por cara (0..1): rompe la uniformidad sin texturas.</summary>
        public float Jitter = 0.05f;

        System.Random azar = new System.Random(11);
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

        // ------------------------------------------------------------------ vértices y caras

        float OclusionPorAltura(Vector3 p, Vector3 n)
        {
            float ao = Ao;
            if (n.y < -0.6f)
                ao *= 0.55f;
            if (!float.IsNaN(Suelo) && Mathf.Abs(n.y) < 0.7f)
                ao *= Mathf.Lerp(0.5f, 1f, Mathf.Clamp01((p.y - Suelo) / AlturaOclusion));
            return ao;
        }

        int Vert(Vector3 p, Vector3 n, Color c, Vector2 uv)
        {
            if (Suave && compartidos.TryGetValue(p, out int i))
                return i;
            int k = V.Count;
            V.Add(p);
            c.a = OclusionPorAltura(p, n);
            C.Add(c);
            U0.Add(uv);
            U1.Add(new Vector4(Emision, Eco, Balanceo, 0f));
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

        /// <summary>Triángulo; si su normal se opone a <paramref name="haciaFuera"/>, se invierte.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 haciaFuera, Vector2 ua = default, Vector2 ub = default, Vector2 uc = default)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f)
                return;
            if (haciaFuera != Vector3.zero && Vector3.Dot(n, haciaFuera) < 0f)
            {
                (b, c) = (c, b);
                (ub, uc) = (uc, ub);
                n = -n;
            }
            n.Normalize();
            Color col = ColorCara();
            T.Add(Vert(a, n, col, ua));
            T.Add(Vert(b, n, col, ub));
            T.Add(Vert(c, n, col, uc));
        }

        /// <summary>Cuadrilátero a-b-c-d (en orden alrededor del borde).</summary>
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
                n = -n;
            }
            n.Normalize();
            Color col = ColorCara();
            int ia = Vert(a, n, col, ua), ib = Vert(b, n, col, ub), ic = Vert(c, n, col, uc), id = Vert(d, n, col, ud);
            T.Add(ia); T.Add(ib); T.Add(ic);
            T.Add(ia); T.Add(ic); T.Add(id);
        }

        /// <summary>Triángulo con color y balanceo por vértice (briznas, hojas): sin variación ni oclusión por altura.</summary>
        public void TriVivo(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, float sa, float sb, float sc, Vector3 haciaFuera)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f)
                return;
            if (haciaFuera != Vector3.zero && Vector3.Dot(n, haciaFuera) < 0f)
            {
                (b, c) = (c, b);
                (cb, cc) = (cc, cb);
                (sb, sc) = (sc, sb);
            }
            int k = V.Count;
            V.Add(a); V.Add(b); V.Add(c);
            ca.a = Ao; cb.a = Ao; cc.a = Ao;
            C.Add(ca); C.Add(cb); C.Add(cc);
            U0.Add(Vector2.zero); U0.Add(Vector2.zero); U0.Add(Vector2.zero);
            U1.Add(new Vector4(Emision, Eco, sa, 0)); U1.Add(new Vector4(Emision, Eco, sb, 0)); U1.Add(new Vector4(Emision, Eco, sc, 0));
            T.Add(k); T.Add(k + 1); T.Add(k + 2);
        }

        /// <summary>Cuadrilátero con color y balanceo por vértice.</summary>
        public void QuadVivo(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd,
            float sa, float sb, float sc, float sd, Vector3 haciaFuera)
        {
            TriVivo(a, b, c, ca, cb, cc, sa, sb, sc, haciaFuera);
            TriVivo(a, c, d, ca, cc, cd, sa, sc, sd, haciaFuera);
        }

        /// <summary>Cuadrilátero de dos caras (hojas, telas finas, papel).</summary>
        public void QuadDoble(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua = default, Vector2 ub = default, Vector2 uc = default, Vector2 ud = default)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            Quad(a, b, c, d, n, ua, ub, uc, ud);
            Quad(a, d, c, b, -n, ua, ud, uc, ub);
        }

        // ------------------------------------------------------------------ primitivas

        /// <summary>Caja orientada: centro y tres semiejes (vectores ya girados).</summary>
        public void Caja(Vector3 c, Vector3 ex, Vector3 ey, Vector3 ez, bool tapaAbajo = true)
        {
            Vector3 P(int sx, int sy, int sz) => c + ex * sx + ey * sy + ez * sz;
            Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), ey);    // arriba
            if (tapaAbajo)
                Quad(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), -ey);
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), -ez);
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), ez);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), -ex);
            Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), ex);
        }

        /// <summary>Caja alineada con los ejes del mundo, girada <paramref name="giroY"/> grados.</summary>
        public void Caja(Vector3 centro, Vector3 tam, float giroY = 0f, bool tapaAbajo = true)
        {
            Quaternion q = Quaternion.Euler(0f, giroY, 0f);
            Caja(centro, q * Vector3.right * tam.x * 0.5f, Vector3.up * tam.y * 0.5f, q * Vector3.forward * tam.z * 0.5f, tapaAbajo);
        }

        public void CajaMinMax(Vector3 min, Vector3 max, bool tapaAbajo = true)
        {
            Caja((min + max) * 0.5f, max - min, 0f, tapaAbajo);
        }

        /// <summary>Caja en un marco local.</summary>
        public void Caja(Marco m, Vector3 centroLocal, Vector3 tam, bool tapaAbajo = true)
        {
            Caja(m.P(centroLocal), m.X * tam.x * 0.5f, m.Y * tam.y * 0.5f, m.Z * tam.z * 0.5f, tapaAbajo);
        }

        /// <summary>Prisma: polígono (en un plano horizontal, sentido cualquiera) extruido de y0 a y1.</summary>
        public void Prisma(IList<Vector2> poligono, float y0, float y1, bool tapaArriba = true, bool tapaAbajo = false)
        {
            int n = poligono.Count;
            Vector2 centro = Vector2.zero;
            foreach (Vector2 p in poligono)
                centro += p;
            centro /= n;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poligono[i], b = poligono[(i + 1) % n];
                Vector2 mid = (a + b) * 0.5f;
                Vector2 normal2 = new Vector2(b.y - a.y, a.x - b.x);
                Vector2 fuera = Vector2.Dot(normal2, mid - centro) >= 0 ? normal2 : -normal2;
                if (Area(poligono) != 0f)
                    fuera = Area(poligono) > 0 ? new Vector2(b.y - a.y, a.x - b.x) : new Vector2(a.y - b.y, b.x - a.x);
                Quad(new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(b.x, y1, b.y), new Vector3(a.x, y1, a.y),
                    new Vector3(fuera.x, 0f, fuera.y));
            }
            if (tapaArriba || tapaAbajo)
            {
                List<int> tri = Triangular(poligono);
                for (int k = 0; k < tri.Count; k += 3)
                {
                    Vector2 a = poligono[tri[k]], b = poligono[tri[k + 1]], c = poligono[tri[k + 2]];
                    if (tapaArriba)
                        Tri(new Vector3(a.x, y1, a.y), new Vector3(b.x, y1, b.y), new Vector3(c.x, y1, c.y), Vector3.up);
                    if (tapaAbajo)
                        Tri(new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(c.x, y0, c.y), Vector3.down);
                }
            }
        }

        /// <summary>Superficie de revolución alrededor de un eje vertical: perfil (radio, altura) de abajo arriba.</summary>
        public void Torno(Vector3 centro, IList<Vector2> perfil, int lados, float giro = 0f, System.Func<float, float, float> modulo = null,
            bool tapaArriba = false, Marco? marco = null)
        {
            Marco m = marco ?? new Marco(centro, Quaternion.identity);
            if (marco.HasValue)
                m = new Marco(m.P(Vector3.zero), m.Rot);
            int filas = perfil.Count;
            var anillo = new Vector3[filas, lados + 1];
            for (int k = 0; k < filas; k++)
                for (int i = 0; i <= lados; i++)
                {
                    float a = giro * Mathf.Deg2Rad + i * Mathf.PI * 2f / lados;
                    float r = perfil[k].x * (modulo != null ? modulo(a, perfil[k].y) : 1f);
                    anillo[k, i] = m.P(new Vector3(Mathf.Cos(a) * r, perfil[k].y, Mathf.Sin(a) * r));
                }
            Vector3 eje = m.P(Vector3.zero);
            for (int k = 0; k < filas - 1; k++)
                for (int i = 0; i < lados; i++)
                {
                    Vector3 a = anillo[k, i], b = anillo[k, i + 1], c = anillo[k + 1, i + 1], d = anillo[k + 1, i];
                    Vector3 medio = (a + b + c + d) * 0.25f;
                    Vector3 axial = eje + m.Y * Vector3.Dot(medio - eje, m.Y);
                    Vector3 fuera = medio - axial;
                    // Si el anillo se cierra en un punto (radio 0) la normal sale de la tangente del perfil.
                    if (fuera.sqrMagnitude < 1e-8f)
                        fuera = m.Y * (perfil[k + 1].y >= perfil[k].y ? 1f : -1f);
                    else
                    {
                        float dr = perfil[k + 1].x - perfil[k].x, dy = perfil[k + 1].y - perfil[k].y;
                        fuera = fuera.normalized * dy - m.Y * dr;
                    }
                    Quad(a, b, c, d, fuera);
                }
            if (tapaArriba)
            {
                Vector3 tope = m.P(new Vector3(0f, perfil[filas - 1].y, 0f));
                for (int i = 0; i < lados; i++)
                    Tri(tope, anillo[filas - 1, i], anillo[filas - 1, i + 1], m.Y);
            }
        }

        /// <summary>Tubo que sigue una línea, con radio por punto.</summary>
        public void Tubo(IList<Vector3> pts, IList<float> radios, int lados = 6, bool tapas = true)
        {
            int n = pts.Count;
            if (n < 2)
                return;
            var anillos = new Vector3[n, lados + 1];
            Vector3 refUp = Vector3.up;
            for (int k = 0; k < n; k++)
            {
                Vector3 t = (k == 0 ? pts[1] - pts[0] : k == n - 1 ? pts[n - 1] - pts[n - 2] : pts[k + 1] - pts[k - 1]).normalized;
                Vector3 u = Mathf.Abs(Vector3.Dot(t, refUp)) > 0.95f ? Vector3.right : refUp;
                Vector3 a = Vector3.Cross(t, u).normalized, b = Vector3.Cross(a, t).normalized;
                for (int i = 0; i <= lados; i++)
                {
                    float ang = i * Mathf.PI * 2f / lados;
                    anillos[k, i] = pts[k] + (a * Mathf.Cos(ang) + b * Mathf.Sin(ang)) * radios[k];
                }
            }
            for (int k = 0; k < n - 1; k++)
                for (int i = 0; i < lados; i++)
                {
                    Vector3 medio = (anillos[k, i] + anillos[k, i + 1] + anillos[k + 1, i + 1] + anillos[k + 1, i]) * 0.25f;
                    Quad(anillos[k, i], anillos[k, i + 1], anillos[k + 1, i + 1], anillos[k + 1, i], medio - (pts[k] + pts[k + 1]) * 0.5f);
                }
            if (tapas)
            {
                for (int i = 0; i < lados; i++)
                {
                    Tri(pts[0], anillos[0, i], anillos[0, i + 1], pts[0] - pts[1]);
                    Tri(pts[n - 1], anillos[n - 1, i], anillos[n - 1, i + 1], pts[n - 1] - pts[n - 2]);
                }
            }
        }

        public void Tubo(IList<Vector3> pts, float radio, int lados = 6, bool tapas = true)
        {
            var r = new float[pts.Count];
            for (int i = 0; i < r.Length; i++)
                r[i] = radio;
            Tubo(pts, r, lados, tapas);
        }

        /// <summary>
        /// Barrido de un perfil cerrado o abierto (coordenadas (lado, arriba) del marco de cada punto) a lo largo de un camino.
        /// <paramref name="arriba"/> da la dirección "arriba" del perfil en cada punto (por ejemplo, hacia fuera de un arco).
        /// </summary>
        public void Barrido(IList<Vector2> perfil, IList<Vector3> camino, IList<Vector3> arriba, bool cerrado = true, bool tapas = true)
        {
            int n = camino.Count, m = perfil.Count;
            var secc = new Vector3[n, m];
            var centros = new Vector3[n];
            for (int k = 0; k < n; k++)
            {
                Vector3 t = (k == 0 ? camino[1] - camino[0] : k == n - 1 ? camino[n - 1] - camino[n - 2] : camino[k + 1] - camino[k - 1]).normalized;
                Vector3 up = Vector3.ProjectOnPlane(arriba[k], t).normalized;
                Vector3 lado = Vector3.Cross(up, t).normalized;
                Vector3 c = Vector3.zero;
                for (int j = 0; j < m; j++)
                {
                    secc[k, j] = camino[k] + lado * perfil[j].x + up * perfil[j].y;
                    c += secc[k, j];
                }
                centros[k] = c / m;
            }
            int lim = cerrado ? m : m - 1;
            for (int k = 0; k < n - 1; k++)
                for (int j = 0; j < lim; j++)
                {
                    int j2 = (j + 1) % m;
                    Vector3 a = secc[k, j], b = secc[k, j2], c = secc[k + 1, j2], d = secc[k + 1, j];
                    Vector3 medio = (a + b + c + d) * 0.25f;
                    Quad(a, b, c, d, medio - (centros[k] + centros[k + 1]) * 0.5f);
                }
            if (tapas && cerrado)
            {
                for (int j = 1; j < m - 1; j++)
                {
                    Tri(secc[0, 0], secc[0, j], secc[0, j + 1], camino[0] - camino[1]);
                    Tri(secc[n - 1, 0], secc[n - 1, j], secc[n - 1, j + 1], camino[n - 1] - camino[n - 2]);
                }
            }
        }

        /// <summary>Rejilla (i, j) de puntos dados: superficies curvas (rocas, telas, terreno).</summary>
        public void Rejilla(Vector3[,] p, Vector3 haciaFuera, Color[,] colores = null, System.Func<int, int, Vector3> fueraEn = null)
        {
            int n = p.GetLength(0), m = p.GetLength(1);
            Color guardado = Col;
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < m - 1; j++)
                {
                    if (colores != null)
                        Col = colores[i, j];
                    Vector3 fuera = fueraEn != null ? fueraEn(i, j) : haciaFuera;
                    Quad(p[i, j], p[i + 1, j], p[i + 1, j + 1], p[i, j + 1], fuera);
                }
            Col = guardado;
        }

        // ------------------------------------------------------------------ utilidades

        public static float Area(IList<Vector2> p)
        {
            float a = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 u = p[i], v = p[(i + 1) % p.Count];
                a += u.x * v.y - v.x * u.y;
            }
            return a * 0.5f;
        }

        /// <summary>Triangulación por orejas de un polígono simple.</summary>
        public static List<int> Triangular(IList<Vector2> p)
        {
            var res = new List<int>();
            int n = p.Count;
            if (n < 3)
                return res;
            var idx = new List<int>();
            bool ccw = Area(p) > 0;
            for (int i = 0; i < n; i++)
                idx.Add(ccw ? i : n - 1 - i);
            int guarda = 0;
            while (idx.Count > 3 && guarda++ < 10000)
            {
                bool cortada = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int a = idx[(i + idx.Count - 1) % idx.Count], b = idx[i], c = idx[(i + 1) % idx.Count];
                    Vector2 pa = p[a], pb = p[b], pc = p[c];
                    float cruz = (pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x);
                    if (cruz <= 1e-7f)
                        continue;
                    bool dentro = false;
                    foreach (int k in idx)
                    {
                        if (k == a || k == b || k == c)
                            continue;
                        if (DentroTri(p[k], pa, pb, pc))
                        {
                            dentro = true;
                            break;
                        }
                    }
                    if (dentro)
                        continue;
                    res.Add(a); res.Add(b); res.Add(c);
                    idx.RemoveAt(i);
                    cortada = true;
                    break;
                }
                if (!cortada)
                    break;
            }
            if (idx.Count == 3)
            {
                res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]);
            }
            return res;
        }

        static bool DentroTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        public void Anadir(Malla otra)
        {
            int b = V.Count;
            V.AddRange(otra.V);
            C.AddRange(otra.C);
            U0.AddRange(otra.U0);
            U1.AddRange(otra.U1);
            foreach (int t in otra.T)
                T.Add(t + b);
        }

        /// <summary>Malla de Unity en el espacio local de <paramref name="pivote"/> (las coordenadas acumuladas son del mundo).</summary>
        public Mesh Construir(string nombre, Matrix4x4 pivote)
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
            float alto = Mathf.Max(maxY - minY, 0.01f);
            for (int i = 0; i < U1.Count; i++)
            {
                Vector4 u = U1[i];
                u.w = (local[i].y - minY) / alto;
                u1.Add(u);
            }
            mesh.SetVertices(local);
            mesh.SetColors(C);
            mesh.SetUVs(0, U0);
            mesh.SetUVs(1, u1);
            mesh.SetTriangles(T, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Marco local: origen y giro. P() lleva un punto local al mundo.</summary>
    public struct Marco
    {
        public Vector3 O;
        public Quaternion Rot;

        public Marco(Vector3 origen, Quaternion giro)
        {
            O = origen;
            Rot = giro;
        }

        public Marco(Vector3 origen, float giroY) : this(origen, Quaternion.Euler(0f, giroY, 0f)) { }

        /// <summary>Marco que mira de <paramref name="desde"/> hacia <paramref name="hacia"/> en horizontal.</summary>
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
        public Marco Mover(float x, float y, float z) => new Marco(P(x, y, z), Rot);
        public Marco Girar(float grados) => new Marco(O, Rot * Quaternion.Euler(0f, grados, 0f));
        public Matrix4x4 Matriz => Matrix4x4.TRS(O, Rot, Vector3.one);
    }
}
