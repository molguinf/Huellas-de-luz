using System.Text;
using UnityEngine;
using static HuellasDeLuz.Jardines.MundoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>Diagnóstico: alturas (natural y tallada) a lo largo de líneas, en el registro. Sin tocar la escena.</summary>
    public static class JardinesPerfil
    {
        public static void Batch()
        {
            var sb = new StringBuilder("JARDINES PERFIL\n");
            sb.Append("z=425.4: ");
            for (float x = -12f; x <= 18f; x += 0.5f) sb.Append($"{x:0}:{Natural(x, 425.4f):0.0}/{Altura(x, 425.4f):0.0} ");
            sb.Append("\nx=-3 (z 415..432): ");
            for (float z = 415f; z <= 432f; z += 1f) sb.Append($"{z:0}:{Natural(-3f, z):0.0}/{Altura(-3f, z):0.0} ");
            sb.Append("\nx=14 (z 418..432): ");
            for (float z = 418f; z <= 432f; z += 1f) sb.Append($"{z:0}:{Natural(14f, z):0.0}/{Altura(14f, z):0.0} ");
            sb.Append("\nz=426.9 (acequia del arco): ");
            for (float x = -4f; x <= 16f; x += 1f) sb.Append($"{x:0}:{Natural(x, 426.9f):0.0}/{Altura(x, 426.9f):0.0} ");
            // Poza: de la orilla del Fondo al primer nenúfar, entre nenúfares y del último a la grieta.
            sb.Append("\nPoza (x,z: natural/tallado): ");
            var ruta = new System.Collections.Generic.List<Vector2> { new Vector2(-3f, 360f), new Vector2(-2.2f, 366.6f) };
            foreach (Vector3 n in Nenufares) ruta.Add(new Vector2(n.x, n.z));
            ruta.Add(new Vector2(6.2f, 398.8f)); ruta.Add(new Vector2(5.4f, 410f));
            for (int i = 0; i + 1 < ruta.Count; i++)
                for (float t = 0; t < 1f; t += 0.25f)
                {
                    Vector2 q = Vector2.Lerp(ruta[i], ruta[i + 1], t);
                    sb.Append($"({q.x:0.0},{q.y:0.0}):{Natural(q.x, q.y):0.00}/{Altura(q.x, q.y):0.00} ");
                }
            Debug.Log(sb.ToString());
            UnityEditor.EditorApplication.Exit(0);
        }
    }
}
