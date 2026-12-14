using System.IO;
using System.Linq;
using System.Text;
using HuellasDeLuz.Player;
using HuellasDeLuz.Rescoldo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// A0 — diagnóstico de solo lectura: abre la escena, mide el suelo de la Senda de Amparo, los huecos de las costras
    /// y el entorno de Amparo, y lista cámaras, audio y componentes. No guarda la escena.
    /// Uso: -executeMethod HuellasDeLuz.EditorTools.RescoldoA0Diagnostico.Ejecutar
    /// </summary>
    public static class RescoldoA0Diagnostico
    {
        const string Ruta = "Docs/Revisiones/Rescoldo/A0_2026-11-27/diagnostico_inicial.txt";

        public static void Ejecutar()
        {
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
            var s = new StringBuilder();
            Transform pj = Object.FindAnyObjectByType<PlayerController>().transform;
            s.AppendLine("== Raíces");
            foreach (GameObject g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                s.AppendLine($"{g.name} activo={g.activeSelf}");
                foreach (Transform c in g.transform)
                    s.AppendLine($"   {c.name} activo={c.gameObject.activeSelf} comps=[{string.Join(",", c.GetComponents<Component>().Select(k => k.GetType().Name))}]");
            }
            s.AppendLine("== Protagonista: " + pj.position + " comps=" + string.Join(",", pj.GetComponents<Component>().Select(k => k.GetType().Name)));
            var cc = pj.GetComponent<CharacterController>();
            s.AppendLine($"   cápsula h={cc.height} r={cc.radius} centro={cc.center} pendiente={cc.slopeLimit} paso={cc.stepOffset}");
            s.AppendLine("== Cámaras");
            foreach (var c in Object.FindObjectsByType<Unity.Cinemachine.CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                s.AppendLine($"   {c.name} prioridad={c.Priority.Value} pos={c.transform.position}");
            s.AppendLine("== Audio");
            foreach (var a in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                s.AppendLine($"   {a.name} clip={(a.clip ? a.clip.name : "-")}");
            s.AppendLine("== Costras (centro: golpes)");
            for (int i = 0; i < RescoldoMapa.Costras_A0.Length; i++)
            {
                Vector3 c = RescoldoMapa.Costras_A0[i];
                s.AppendLine($"   {i} {c} r={RescoldoMapa.Costras_A0_Radio[i]} centro:{Golpes(c, pj)}  borde+1.2:{Golpes(c + Vector3.right * (RescoldoMapa.Costras_A0_Radio[i] + 1.2f), pj)}");
            }
            s.AppendLine("== Amparo " + RescoldoMapa.Amparo + " golpes:" + Golpes(RescoldoMapa.Amparo, pj));
            foreach (Collider k in Physics.OverlapSphere(RescoldoMapa.Amparo + Vector3.up, 4f))
                s.AppendLine("   cerca: " + k.name + " " + k.GetType().Name + " " + k.bounds.center);
            foreach (MeshFilter f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (f.sharedMesh == null || !f.name.Contains("Almas")) continue;
                Vector3[] v = f.sharedMesh.vertices;
                int dentro = 0; float min = 99f;
                Vector2 a2 = new Vector2(RescoldoMapa.Amparo.x, RescoldoMapa.Amparo.z);
                foreach (Vector3 lv in v)
                {
                    Vector3 w = f.transform.TransformPoint(lv);
                    float d = Vector2.Distance(new Vector2(w.x, w.z), a2);
                    if (d < 1.6f) dentro++;
                    else if (d < min) min = d;
                }
                s.AppendLine($"   malla {f.name} ({v.Length} v): {dentro} vértices a <1,6 m de Amparo; el siguiente vértice está a {min:0.00} m; legible={f.sharedMesh.isReadable}");
            }
            s.AppendLine("== Senda de Amparo (cada 3 m): distancia, punto, golpes");
            Vector3[] senda = RescoldoMapa.Senda_Amparo;
            float total = 0f;
            for (int i = 0; i < senda.Length - 1; i++)
            {
                float largo = Vector3.Distance(senda[i], senda[i + 1]);
                for (float d = 0; d < largo; d += 3f)
                {
                    Vector3 p = Vector3.Lerp(senda[i], senda[i + 1], d / largo);
                    s.AppendLine($"   {total + d,6:0} {p.x,7:0.0} {p.z,7:0.0} :{Golpes(p, pj)}");
                }
                total += largo;
            }
            s.AppendLine("   largo total " + total.ToString("0.0"));
            s.AppendLine("== LimiteDeVista: " + (pj.GetComponent<LimiteDeVista>() is LimiteDeVista l ? $"centro {l.Centro} radio {l.Radio}" : "no"));
            Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
            File.WriteAllText(Ruta, s.ToString());
            Debug.Log("RESCOLDO_A0_DIAG escrito " + Ruta);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static string Golpes(Vector3 p, Transform pj)
        {
            var s = new StringBuilder();
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, 40f, p.z), Vector3.down, 90f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (!h.collider.transform.IsChildOf(pj)) s.Append($" {h.collider.name}@{h.point.y:0.00}(n{h.normal.y:0.00})");
            return s.ToString();
        }
    }
}
