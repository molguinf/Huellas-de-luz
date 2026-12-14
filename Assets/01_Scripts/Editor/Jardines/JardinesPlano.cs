using System.IO;
using System.Text;
using HuellasDeLuz.Jardines;
using UnityEditor;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Plano de comprobación del relieve de Los Jardines de las Almas: altura en color, sombreado, pendientes que no se
    /// pueden subir en rojo y los senderos encima. También mide la pendiente de cada sendero (la protagonista sube hasta
    /// 50°). Escribe Docs/Mundo4/plano_relieve.png y Docs/Mundo4/senderos.txt. No toca la escena.
    /// </summary>
    public static class JardinesPlano
    {
        [MenuItem("Huellas de Luz/Mundo 4/Plano del relieve")]
        public static void Plano()
        {
            Directory.CreateDirectory("Docs/Mundo4");
            const float paso = 0.5f;
            int w = Mathf.RoundToInt((MundoJardines.X1 - MundoJardines.X0) / paso);
            int h = Mathf.RoundToInt((MundoJardines.Z1 - MundoJardines.Z0) / paso);
            var alt = new float[w, h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    alt[i, j] = MundoJardines.Altura(MundoJardines.X0 + i * paso, MundoJardines.Z0 + j * paso);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var px = new Color[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float y = alt[i, j];
                    float dx = (alt[Mathf.Min(i + 1, w - 1), j] - alt[Mathf.Max(i - 1, 0), j]) / (2 * paso);
                    float dz = (alt[i, Mathf.Min(j + 1, h - 1)] - alt[i, Mathf.Max(j - 1, 0)]) / (2 * paso);
                    float pend = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
                    Color c = Color.Lerp(new Color(0.1f, 0.25f, 0.45f), new Color(0.35f, 0.6f, 0.3f), Mathf.InverseLerp(-60f, 10f, y));
                    c = Color.Lerp(c, new Color(0.85f, 0.8f, 0.6f), Mathf.InverseLerp(10f, 75f, y));
                    float luz = Mathf.Clamp01(0.75f + (-dx * 0.4f + dz * 0.6f) * 0.15f);
                    c *= luz;
                    if (pend > 50f) c = Color.Lerp(c, new Color(0.8f, 0.15f, 0.12f), 0.55f);
                    if (Mathf.Repeat(y, 5f) < 0.12f) c *= 0.7f;
                    px[j * w + i] = c;
                }
            void Pintar(Vector3 p, Color c, int r)
            {
                int ci = Mathf.RoundToInt((p.x - MundoJardines.X0) / paso), cj = Mathf.RoundToInt((p.z - MundoJardines.Z0) / paso);
                for (int a = -r; a <= r; a++)
                    for (int b = -r; b <= r; b++)
                    {
                        int ii = ci + a, jj = cj + b;
                        if (ii >= 0 && jj >= 0 && ii < w && jj < h && a * a + b * b <= r * r) px[jj * w + ii] = c;
                    }
            }
            var informe = new StringBuilder();
            informe.AppendLine("Pendientes de los senderos (máximo que la protagonista sube: 50°; cómodo: ≤ 30°)");
            foreach (Sendero s in MundoJardines.Senderos)
            {
                float maxPend = 0f, maxDesvio = 0f; Vector3 dondePend = default, dondeDesvio = default;
                for (int k = 0; k + 1 < s.P.Length; k++)
                {
                    Vector3 a = s.P[k], b = s.P[k + 1];
                    int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.5f));
                    Vector3 prev = a;
                    prev.y = s.Tallar && !s.Puentes.Contains(k) ? MundoJardines.Altura(a.x, a.z) : a.y;
                    for (int q = 1; q <= n; q++)
                    {
                        Vector3 p = Vector3.Lerp(a, b, q / (float)n);
                        bool tallado = s.Tallar && !s.Puentes.Contains(k);
                        float y = tallado ? MundoJardines.Altura(p.x, p.z) : p.y;
                        if (tallado && Mathf.Abs(y - p.y) > maxDesvio) { maxDesvio = Mathf.Abs(y - p.y); dondeDesvio = p; }
                        float horiz = Vector2.Distance(new Vector2(prev.x, prev.z), new Vector2(p.x, p.z));
                        if (horiz > 0.01f)
                        {
                            float pe = Mathf.Atan2(Mathf.Abs(y - prev.y), horiz) * Mathf.Rad2Deg;
                            if (pe > maxPend) { maxPend = pe; dondePend = p; }
                        }
                        prev = new Vector3(p.x, y, p.z);
                        Pintar(p, tallado ? new Color(1f, 0.9f, 0.55f) : new Color(0.55f, 0.95f, 1f), 1);
                    }
                }
                informe.AppendLine($"{s.Id,-14} pendiente máx {maxPend,5:0.0}°   desvío máx respecto a la cota del sendero {maxDesvio,5:0.00} m   {(maxPend > 40f ? "<< REVISAR" : "")}  en ({dondePend.x:0.0}, {dondePend.z:0.0}) · desvío en ({dondeDesvio.x:0.0}, {dondeDesvio.z:0.0})");
            }
            foreach (Vector2 p in new[] { MundoJardines.Brote1, MundoJardines.Brote2, MundoJardines.Brote3, MundoJardines.Semilla1, MundoJardines.Semilla2, MundoJardines.Semilla3 })
                Pintar(new Vector3(p.x, 0, p.y), new Color(0.3f, 1f, 0.5f), 4);
            foreach (Vector3 p in new[] { MundoJardines.Lirio1, MundoJardines.Lirio2 })
                Pintar(p, new Color(0.3f, 0.7f, 1f), 4);
            Pintar(new Vector3(MundoJardines.MuroRaices.x, 0, MundoJardines.MuroRaices.y), new Color(1f, 0.4f, 0.9f), 5);
            Pintar(MundoJardines.Arbol, new Color(1f, 1f, 1f), 6);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes("Docs/Mundo4/plano_relieve.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            informe.AppendLine();
            foreach (var (nombre, p) in new (string, Vector2)[]
            {
                ("Llegada", MundoJardines.Llegada), ("Brote1", MundoJardines.Brote1), ("Brote2", MundoJardines.Brote2), ("Brote3", MundoJardines.Brote3),
                ("MuroRaices", MundoJardines.MuroRaices), ("Lirio1", new Vector2(MundoJardines.Lirio1.x, MundoJardines.Lirio1.z)),
                ("Lirio2", new Vector2(MundoJardines.Lirio2.x, MundoJardines.Lirio2.z)), ("Semilla1", MundoJardines.Semilla1),
                ("Semilla2", MundoJardines.Semilla2), ("Semilla3", MundoJardines.Semilla3), ("Contemplacion", MundoJardines.Contemplacion),
            })
                informe.AppendLine($"{nombre,-14} y = {MundoJardines.Altura(p.x, p.y):0.00}");
            File.WriteAllText("Docs/Mundo4/senderos.txt", informe.ToString(), new UTF8Encoding(false));
            Debug.Log("JARDINES plano escrito: Docs/Mundo4/plano_relieve.png\n" + informe);
        }

        public static void PlanoBatch()
        {
            try { Plano(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogError("JARDINES " + e); EditorApplication.Exit(1); }
        }
    }
}
