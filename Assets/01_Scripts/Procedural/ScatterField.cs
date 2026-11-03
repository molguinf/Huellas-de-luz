using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Procedural
{
    /// <summary>
    /// Dispersa vegetación y rocas sobre una isla con semilla y combina el resultado en pocas mallas.
    /// Respeta zonas protegidas (rutas, personajes, pistas) y laderas. La capa «restaurada» guarda el pivote
    /// de cada planta: el shader la hace crecer cuando llega la onda de restauración, sin objetos adicionales.
    /// </summary>
    [ExecuteAlways]
    public class ScatterField : MonoBehaviour
    {
        public enum Growth { Always = 0, AppearsWhenRestored = 1, DiesWhenRestored = -1 }

        [Serializable]
        public class Layer
        {
            public string name = "Capa";
            public Mesh[] meshes;
            [Tooltip("Elementos por cada 100 m².")]
            public float density = 2f;
            public Vector2 scale = new Vector2(0.8f, 1.3f);
            public Growth growth = Growth.Always;
            [Tooltip("Pendiente mínima (normal Y) para colocar.")]
            public float minUp = 0.82f;
            public bool avoidPaths = true;
            [Tooltip("Agrupa en manchas según ruido (0: uniforme).")]
            [Range(0f, 1f)] public float clumping = 0.4f;
        }

        const float CellSize = 45f;

        public int seed = 1;
        public ProceduralIsland island;
        public Material material;
        public List<Layer> layers = new List<Layer>();
        [Tooltip("Zonas protegidas: x, z locales de la isla y radio.")]
        public List<Vector3> protectedZones = new List<Vector3>();

        readonly List<GameObject> chunks = new List<GameObject>();

        public int InstanceCount { get; private set; }

        void OnEnable() => Generate();
        void OnDisable() => Clear();

        void Clear()
        {
            foreach (GameObject go in chunks)
            {
                if (go == null)
                    continue;
                Mesh m = go.GetComponent<MeshFilter>().sharedMesh;
                if (Application.isPlaying)
                {
                    Destroy(m);
                    Destroy(go);
                }
                else
                {
                    DestroyImmediate(m);
                    DestroyImmediate(go);
                }
            }
            chunks.Clear();
        }

        class Chunk
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<Vector2> Uv0 = new List<Vector2>();
            public readonly List<Vector4> Uv1 = new List<Vector4>();
            public readonly List<int> Triangles = new List<int>();
        }

        class Source
        {
            public Vector3[] Vertices, Normals;
            public Color[] Colors;
            public Vector2[] Uv;
            public int[] Triangles;
        }

        public void Generate()
        {
            Clear();
            InstanceCount = 0;
            if (island == null || material == null)
                return;

            var random = new System.Random(seed);
            var cells = new Dictionary<Vector2Int, Chunk>();
            float area = Mathf.PI * island.radius * island.radius;
            float noiseOffset = (float)random.NextDouble() * 500f;
            var sources = new Dictionary<Mesh, Source>();

            foreach (Layer layer in layers)
            {
                if (layer.meshes == null || layer.meshes.Length == 0)
                    continue;

                int wanted = Mathf.RoundToInt(area / 100f * layer.density);
                for (int i = 0; i < wanted; i++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float r = Mathf.Sqrt((float)random.NextDouble()) * island.radius * 1.15f;
                    float x = Mathf.Cos(angle) * r, z = Mathf.Sin(angle) * r;
                    float rotation = (float)random.NextDouble() * 360f;
                    float scale = Mathf.Lerp(layer.scale.x, layer.scale.y, (float)random.NextDouble());
                    Mesh mesh = layer.meshes[random.Next(layer.meshes.Length)];
                    float clump = (float)random.NextDouble();

                    if (!island.Inside(x, z, 1.2f) || IsProtected(x, z))
                        continue;
                    if (layer.clumping > 0f && Mathf.PerlinNoise(noiseOffset + x * 0.07f, noiseOffset - z * 0.07f) < layer.clumping * clump)
                        continue;
                    if (layer.avoidPaths && island.PathFactor(x, z) < 1.25f)
                        continue;

                    float h = island.Height(x, z);
                    float dx = island.Height(x + 0.8f, z) - h, dz = island.Height(x, z + 0.8f) - h;
                    if (new Vector3(-dx, 0.8f, -dz).normalized.y < layer.minUp)
                        continue;

                    if (!sources.TryGetValue(mesh, out Source source))
                    {
                        if (!mesh.isReadable)
                        {
                            Debug.LogWarning($"ScatterField: la malla {mesh.name} no es legible.", this);
                            continue;
                        }
                        source = new Source { Vertices = mesh.vertices, Normals = mesh.normals, Colors = mesh.colors, Uv = mesh.uv, Triangles = mesh.triangles };
                        sources[mesh] = source;
                    }

                    var cell = new Vector2Int(Mathf.FloorToInt(x / CellSize), Mathf.FloorToInt(z / CellSize));
                    if (!cells.TryGetValue(cell, out Chunk chunk))
                        cells[cell] = chunk = new Chunk();
                    Append(chunk, source, new Vector3(x, h - 0.04f, z), Quaternion.Euler(0f, rotation, 0f), scale, layer.growth);
                    InstanceCount++;
                }
            }

            foreach (KeyValuePair<Vector2Int, Chunk> pair in cells)
                Build(pair.Key, pair.Value);
        }

        bool IsProtected(float x, float z)
        {
            foreach (Vector3 zone in protectedZones)
            {
                float dx = x - zone.x, dz = z - zone.y;
                if (dx * dx + dz * dz < zone.z * zone.z)
                    return true;
            }
            return false;
        }

        void Append(Chunk chunk, Source s, Vector3 position, Quaternion rotation, float scale, Growth growth)
        {
            int start = chunk.Vertices.Count;
            Vector3 world = transform.TransformPoint(position);
            // Códigos del shader (HL_Deform): 2 crece, 3 desaparece, 0 sin cambios.
            float code = growth == Growth.AppearsWhenRestored ? 2f : growth == Growth.DiesWhenRestored ? 3f : 0f;
            var pivot = new Vector4(world.x, world.y, world.z, code);
            for (int i = 0; i < s.Vertices.Length; i++)
            {
                chunk.Vertices.Add(position + rotation * (s.Vertices[i] * scale));
                chunk.Normals.Add(rotation * s.Normals[i]);
                chunk.Colors.Add(s.Colors.Length > 0 ? s.Colors[i] : Color.white);
                chunk.Uv0.Add(s.Uv.Length > 0 ? s.Uv[i] : Vector2.zero);
                chunk.Uv1.Add(pivot);
            }
            foreach (int t in s.Triangles)
                chunk.Triangles.Add(start + t);
        }

        void Build(Vector2Int cell, Chunk chunk)
        {
            var mesh = new Mesh { name = $"Dispersion_{cell.x}_{cell.y}", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(chunk.Vertices);
            mesh.SetNormals(chunk.Normals);
            mesh.SetColors(chunk.Colors);
            mesh.SetUVs(0, chunk.Uv0);
            mesh.SetUVs(1, chunk.Uv1);
            mesh.SetTriangles(chunk.Triangles, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(mesh.name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            chunks.Add(go);
        }
    }
}
