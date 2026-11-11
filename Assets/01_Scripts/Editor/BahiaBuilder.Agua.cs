using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.Quests;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// El recorrido del agua de los Jardines: manantial, estanque, canales, poza del árbol, caño, acueducto y cascadas.
    /// El trazado fino de cada canal lo escribe Blender (Canales.txt) para que el agua vaya justo sobre el fondo tallado.
    /// </summary>
    public static partial class BahiaBuilder
    {
        static (Dictionary<string, Vector3[]> canales, Dictionary<string, (Vector3 centro, float bajo, float lleno, float radio)> charcas) LeerCanales()
        {
            var canales = new Dictionary<string, Vector3[]>();
            var charcas = new Dictionary<string, (Vector3, float, float, float)>();
            string file = OrillaBuilder.Mats + "/Canales.txt";
            if (!File.Exists(file))
            {
                Debug.LogError("BAHIA falta Canales.txt: regenera bahia_zonas.py");
                return (canales, charcas);
            }
            foreach (string line in File.ReadAllLines(file))
            {
                string[] p = line.Split(' ');
                if (p.Length < 3)
                    continue;
                float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                if (p[0] == "canal")
                {
                    var pts = new List<Vector3>();
                    for (int i = 2; i + 2 < p.Length; i += 3)
                        pts.Add(new Vector3(F(i), F(i + 2), F(i + 1)));
                    canales[p[1]] = pts.ToArray();
                }
                else if (p[0] == "charca")
                    charcas[p[1]] = (new Vector3(F(2), F(5), F(3)), F(4), F(5), F(6));
            }
            return (canales, charcas);
        }

        static float Largo(Vector3[] pts)
        {
            float l = 0f;
            for (int i = 0; i + 1 < pts.Length; i++)
                l += Vector3.Distance(pts[i], pts[i + 1]);
            return l;
        }

        static void AguaDeLosJardines()
        {
            (Dictionary<string, Vector3[]> trazos, var charcas) = LeerCanales();
            var red = Node("Red_de_Agua", BahiaMapa.Partidor_P1).gameObject.AddComponent<RedDeAgua>();
            var tramos = new List<(string nombre, Renderer agua, float minimo, float subida, float tiempo)>();

            // Manantial: corre siempre, cae entre las rocas al estanque.
            Vector3 m = BahiaMapa.Manantial, centro = BahiaMapa.Estanque_Centro;
            Vector3 u = centro - m;
            u.y = 0f;
            u.Normalize();
            float lleno = charcas.TryGetValue("Estanque", out var est) ? est.lleno : 118.85f;
            Ribbon("Agua_Manantial", new[] { m + u * -0.6f, m, m + u * 0.8f + Vector3.down * 0.15f, m + u * 1.6f + Vector3.down * 0.9f, m + u * 2.3f + Vector3.down * 2.6f, new Vector3(0f, lleno - m.y, 0f) + m + u * 2.9f }, 0.9f);
            Glow("Rocio_Manantial", new[] { (m + u * 2.9f + Vector3.down * (m.y - lleno), 3.2f, new Color(0.5f, 0.62f, 0.9f) * 0.35f) });

            foreach (var (nombre, ch) in charcas)
            {
                // El estanque sube; la poza, a ras de suelo, se extiende desde el centro.
                bool sube = ch.lleno - ch.bajo > 0.01f;
                GameObject agua = Charca("Agua_" + nombre, new Vector3(ch.centro.x, ch.lleno, ch.centro.z), ch.radio, !sube);
                bool estanque = nombre == "Estanque";
                tramos.Add((nombre, agua.GetComponent<Renderer>(), estanque ? 0.25f : 0f, sube ? ch.lleno - ch.bajo : 0f, estanque ? 6f : 3.2f));
            }
            foreach (var (nombre, pts) in trazos)
            {
                GameObject agua = Ribbon("Agua_" + nombre, pts, nombre == "Acueducto" ? 3.2f : 1.1f);
                tramos.Add((nombre, agua.GetComponent<Renderer>(), 0f, 0f, Mathf.Clamp(Largo(pts) / 16f, 1.2f, 4.5f)));
            }

            // Cascadas de los tres destinos que dan al vacío: el tramo caído del acueducto y los dos desagües.
            Vector3 finAcueducto = trazos.TryGetValue("Acueducto", out var acu) ? acu[acu.Length - 1] : new Vector3(553.6f, 104.22f, 281.2f);
            GameObject fall1 = Ribbon("Agua_Cascada_Acueducto", new[] { finAcueducto, finAcueducto + new Vector3(1.6f, -1.2f, -0.6f), new Vector3(557f, 90f, 281f), new Vector3(560f, 50f, 280f), new Vector3(561f, -6f, 279.5f) }, 3.6f, new Vector3(0.93f, 0f, 0.37f), 1f);
            tramos.Add(("Cascada_Acueducto", fall1.GetComponent<Renderer>(), 0f, 0f, 2.4f));
            Vector3 p2 = trazos.TryGetValue("P2_Desague", out var d2) ? d2[d2.Length - 1] : new Vector3(578f, 106.2f, 300f);
            GameObject fall2 = Ribbon("Agua_Cascada_P2", new[] { p2, p2 + new Vector3(0.6f, -1.6f, -1.2f), new Vector3(581f, 94f, 294f), new Vector3(586f, 40f, 288f), new Vector3(588f, -8f, 286f) }, 2.2f, new Vector3(0.9f, 0f, 0.43f), 1f);
            tramos.Add(("Cascada_P2", fall2.GetComponent<Renderer>(), 0f, 0f, 2.4f));
            Vector3 p4 = trazos.TryGetValue("P4_Desague", out var d4) ? d4[d4.Length - 1] : new Vector3(486.8f, 105.8f, 320.6f);
            GameObject fall4 = Ribbon("Agua_Cascada_P4", new[] { p4, p4 + new Vector3(-1.2f, -2.2f, -0.4f), new Vector3(483.5f, 92f, 319.5f), new Vector3(480.5f, 60f, 318.5f), new Vector3(478.5f, 34f, 318f), new Vector3(477.8f, 25f, 317.8f) }, 2.2f, new Vector3(0f, 0f, 1f), 1f);
            tramos.Add(("Cascada_P4", fall4.GetComponent<Renderer>(), 0f, 0f, 2.4f));

            var so = new SerializedObject(red);
            SerializedProperty list = so.FindProperty("canales");
            list.arraySize = tramos.Count;
            for (int i = 0; i < tramos.Count; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("nombre").stringValue = tramos[i].nombre;
                e.FindPropertyRelative("agua").objectReferenceValue = tramos[i].agua;
                e.FindPropertyRelative("minimo").floatValue = tramos[i].minimo;
                e.FindPropertyRelative("subida").floatValue = tramos[i].subida;
                e.FindPropertyRelative("tiempo").floatValue = tramos[i].tiempo;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var wheels = new[]
            {
                Wheel("P1", BahiaMapa.Partidor_P1, red, 1, BahiaMapa.Canal_P1_Arbol[1], BahiaMapa.Canal_P1_T1[1]),
                Wheel("P2", BahiaMapa.Partidor_P2, red, 1, BahiaMapa.Canal_P2_Desague[1], BahiaMapa.Canal_P2_T2[1]),
                Wheel("P3", BahiaMapa.Partidor_P3, red, 1, BahiaMapa.Canal_P3_Acueducto[1], BahiaMapa.Canal_P3_Arbol[1]),
                Wheel("P4", BahiaMapa.Partidor_P4, red, 1, BahiaMapa.Canal_P4_Desague[1], BahiaMapa.Canal_P4_Acueducto[1]),
            };
            Set(red, ("partidores", wheels), ("hud", hud));

            // Bruma donde las cascadas tocan el mar: aparece con el agua de vuelta.
            var mist = new GameObject[1];
            Glow("Bruma_Cascadas", new[] { (new Vector3(561f, -2f, 279f), 34f, new Color(0.34f, 0.42f, 0.62f) * 0.6f) }, mist, 0.15f);
            React(BahiaIds.AguaLlega, new[] { mist[0] }, null, 0.4f, false);

            ArbolDeRocio(red);
        }

        /// <summary>El árbol seco de Rocío y sus hojas, que brotan rama a rama cuando la poza desborda.</summary>
        static void ArbolDeRocio(RedDeAgua red)
        {
            Prop("Prop_Arbol_Muerto", BahiaMapa.Arbol_Rocio, 0f, raiz, rock);
            GameObject hojas = Prop("Prop_Arbol_Hojas", BahiaMapa.Arbol_Rocio, 0f, raiz, matAlma);
            if (PrefabUtility.IsPartOfPrefabInstance(hojas))
                PrefabUtility.UnpackPrefabInstance(hojas, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var brotes = new List<Transform>();
            foreach (MeshFilter f in hojas.GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name))
            {
                // Cada ramillete crece desde su propio centro, no desde el pie del árbol.
                Transform brote = new GameObject("Brote_" + f.name).transform;
                brote.SetParent(hojas.transform, false);
                brote.position = f.transform.TransformPoint(f.sharedMesh.bounds.center);
                f.transform.SetParent(brote, true);
                brotes.Add(brote);
            }
            Transform t = Node("Arbol_Que_Revive", BahiaMapa.Arbol_Rocio);
            Set(t.gameObject.AddComponent<ArbolQueRevive>(), ("red", red), ("ramilletes", brotes.ToArray()));
            React(BahiaIds.AguaLlega, new[] { OrillaFlowers() }, null, 2.5f, true);
        }

        /// <summary>Superficie de agua quieta, redonda: estanque y poza. Sube con su nivel.</summary>
        static GameObject Charca(string name, Vector3 centro, float radio, bool radial)
        {
            const int lados = 40, anillos = 5;
            var verts = new List<Vector3> { Vector3.zero };
            var uv = new List<Vector2> { Vector2.zero };
            var q = new List<Vector2> { new Vector2(0f, -1f) };
            var tris = new List<int>();
            for (int a = 1; a <= anillos; a++)
            {
                float r = a / (float)anillos;
                for (int k = 0; k < lados; k++)
                {
                    float g = k / (float)lados * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)) * radio * r);
                    uv.Add(new Vector2(radial ? r * 0.98f : 0f, 0f));
                    q.Add(new Vector2(r, -1f));
                }
            }
            for (int k = 0; k < lados; k++)
                tris.AddRange(new[] { 0, 1 + (k + 1) % lados, 1 + k });
            for (int a = 1; a < anillos; a++)
                for (int k = 0; k < lados; k++)
                {
                    int i0 = 1 + (a - 1) * lados + k, i1 = 1 + (a - 1) * lados + (k + 1) % lados;
                    int o0 = i0 + lados, o1 = i1 + lados;
                    tris.AddRange(new[] { i0, i1, o1, i0, o1, o0 });
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, q);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.up * 2f);
            string path = $"{OrillaBuilder.Mats}/Cinta_{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            Transform t = Node(name, centro);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = t.gameObject.AddComponent<MeshRenderer>();
            rend.sharedMaterial = matAgua;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            return t.gameObject;
        }
    }
}
