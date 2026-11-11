using System.Collections.Generic;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Procedural;
using HuellasDeLuz.Quests;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.Rendering;
using Growth = HuellasDeLuz.Procedural.ScatterField.Growth;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    public static partial class Mundo1Builder
    {
        static readonly Color CrystalColor = new Color(0.4f, 0.72f, 0.95f);
        static readonly Color Warm = new Color(1f, 0.76f, 0.46f);
        static readonly Color Cold = new Color(0.5f, 0.75f, 1f);

        // Hitos del mapa (Docs/MUNDO_1_DISENO.md §2).
        static readonly Vector3 TorreCenter = new Vector3(-40f, 8f, 88f);
        static readonly Vector3 CampanarioCenter = new Vector3(-200f, 17f, 146f);
        static readonly Vector3 ArbolCenter = new Vector3(178f, 14f, 135f);
        static readonly Vector3 FaroCenter = new Vector3(0f, 30f, 262f);
        static readonly Vector3 UmbralCenter = new Vector3(0f, 100f, 372f);
        const float TerraceHeight = 76f;

        static void BuildRegions(Transform world)
        {
            ProceduralIsland despertar = BuildDespertar(Group("Sector_Despertar", world));
            ProceduralIsland archivo = BuildArchivo(Group("Sector_Archivo", world));
            BuildViento(Group("Sector_Viento", world));
            BuildBosque(Group("Sector_Bosque", world));
            BuildFaro(Group("Sector_Faro", world));
            BuildUmbral(Group("Sector_Umbral", world));
            BuildBridges(Group("Puentes", world));
            BuildSpiritSky(Group("Reino_Espiritual", world));
            BuildCave(Group("Cueva_del_Eco", world));
            BuildDrift(Group("Isla_Errante_Grupo", world));
            BuildBackground(Group("Fondo", world));
            BuildAtmosphere(new Vector3(0f, 8f, 118f), new Vector3(-130f, 14f, 125f), new Vector3(150f, 14f, 118f), FaroCenter, UmbralCenter);
            BuildNarrative(world);
        }

        // ------------------------------------------------------------------ Piezas comunes

        static Checkpoint Stone(string id, string displayName, Vector3 position, float yaw, Transform parent)
        {
            GameObject stone = Kit("Piedra_Luz", position, yaw, parent, Solid.Box);
            stone.name = "Piedra_" + id;
            Transform spawn = Group("Reaparicion", stone.transform);
            spawn.position = position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.2f, 2.4f);
            spawn.rotation = Quaternion.Euler(0f, yaw, 0f);
            Light glow = PointLight("Luz", position + Vector3.up * 2f, Warm, 7f, 0.5f, stone.transform);
            return Configure(stone.AddComponent<Checkpoint>(), ("id", id), ("displayName", displayName), ("spawnPoint", spawn), ("glow", glow), ("particleMaterial", matParticle));
        }

        static GameObject Soul(string model, string speaker, Vector3 position, float yaw, Transform parent, float radius = 3f, float wings = 0f, Vector3? scale = null)
        {
            var root = new GameObject("Alma_" + speaker);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            GameObject body = Kit(model, position, yaw, root.transform, Solid.None, scale, matSoul);
            body.name = "Modelo";
            PointLight("Luz", position + Vector3.up * 1f, Cold, 6f, 1.3f, root.transform);
            Configure(root.AddComponent<TalkingSoul>(), ("speakerKey", speaker), ("interactionRadius", radius));
            Configure(root.AddComponent<SoulMotion>(), ("model", body.transform), ("wingFlap", wings));
            return root;
        }

        static ClueObject Clue(string key, Vector3 position, Transform parent, float radius = 2.4f, bool consumed = false, string requires = "", string forbids = "",
            GameObject visual = null, string sound = "pista")
        {
            ClueObject clue = Add<ClueObject>("Pista_" + key, parent, ("readableKey", key), ("interactionRadius", radius), ("consumed", consumed),
                ("requiresFlag", requires), ("forbidsFlag", forbids), ("visual", visual), ("sound", sound), ("particleMaterial", matParticle));
            clue.transform.position = position;
            return clue;
        }

        /// <summary>Objeto brillante que se puede recoger (página, cascabel, huella).</summary>
        static ClueObject Glimmer(string key, Vector3 position, Transform parent, Color color, string requires = "", string model = null)
        {
            var visual = new GameObject("Brillo");
            visual.transform.SetParent(parent, false);
            visual.transform.position = position;
            if (model != null)
            {
                GameObject m = Kit(model, position + Vector3.up * 0.1f, 0f, visual.transform, Solid.None, Vector3.one * 0.55f);
            }
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.transform.SetParent(visual.transform, false);
            orb.transform.position = position + Vector3.up * 0.75f;
            orb.transform.localScale = Vector3.one * 0.32f;
            orb.GetComponent<MeshRenderer>().sharedMaterial = matGlow;
            PointLight("Luz", position + Vector3.up * 0.9f, color, 5f, 1.5f, visual.transform);
            return Clue(key, position, parent, 2.2f, true, requires, "", visual);
        }

        static FlagToggle Toggle(string name, Transform parent, string flag, GameObject[] show, GameObject[] hide = null, float delay = 0f, bool animate = true)
        {
            return Add<FlagToggle>(name, parent, ("flag", flag), ("show", show), ("hide", hide), ("delay", delay), ("animate", animate));
        }

        static void Bridge(string name, Vector3 from, Vector3 to, Transform parent, string flag)
        {
            List<Transform> slabs = SlabRamp(name, from, to, parent);
            Add<FlagBridge>(name + "_Reaccion", parent, ("flag", flag), ("slabs", slabs.ToArray()), ("particleMaterial", matParticle));
        }

        static void Wave(string name, Vector3 center, float radius, string flag, Transform parent, float duration = 7f)
        {
            RestorationWave wave = Add<RestorationWave>(name, parent, ("flag", flag), ("radius", radius), ("duration", duration), ("particleMaterial", matParticle));
            wave.transform.position = center;
        }

        static GameObject Beam(string name, Vector3 baseCenter, float height, float width, Color color, Transform parent)
        {
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = name;
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(parent, false);
            beam.transform.position = baseCenter + Vector3.up * height * 0.5f;
            beam.transform.localScale = new Vector3(width, height * 0.5f, width);
            var renderer = beam.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = matBeam;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return beam;
        }

        static void FogSheet(Vector3 center, float size, Transform parent)
        {
            GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = "Niebla";
            Object.DestroyImmediate(sheet.GetComponent<Collider>());
            sheet.transform.SetParent(parent, false);
            sheet.transform.position = center;
            sheet.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            sheet.transform.localScale = Vector3.one * size;
            var renderer = sheet.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = matFog;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static List<Vector3> Zones(ProceduralIsland island, params (float x, float z, float r)[] world)
        {
            var list = new List<Vector3>();
            Vector3 c = island.transform.position;
            foreach ((float x, float z, float r) in world)
                list.Add(new Vector3(x - c.x, z - c.z, r));
            return list;
        }

        static void Rocks(ProceduralIsland island, Transform parent, int count, List<Vector3> avoid, Vector2 scale)
        {
            string[] models = { "Roca_A", "Roca_B", "Roca_C" };
            Vector3 c = island.transform.position;
            for (int i = 0; i < count * 8 && count > 0; i++)
            {
                float a = (float)rng.NextDouble() * 6.283f, r = Mathf.Sqrt((float)rng.NextDouble()) * island.radius;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (!island.Inside(x, z, 2f) || island.PathFactor(x, z) < 1.6f || Blocked(avoid, x, z, 1.5f))
                    continue;
                float s = Mathf.Lerp(scale.x, scale.y, (float)rng.NextDouble());
                GameObject rock = Kit(models[rng.Next(3)], c + new Vector3(x, island.Height(x, z) + s * 0.1f, z), (float)rng.NextDouble() * 360f, parent, Solid.Mesh, Vector3.one * s);
                avoid.Add(new Vector3(x, z, s + 1f));
                count--;
            }
        }

        static bool Blocked(List<Vector3> zones, float x, float z, float margin)
        {
            foreach (Vector3 v in zones)
                if ((new Vector2(v.x, v.y) - new Vector2(x, z)).magnitude < v.z + margin)
                    return true;
            return false;
        }

        // ------------------------------------------------------------------ Isla del Despertar

        static ProceduralIsland BuildDespertar(Transform parent)
        {
            ProceduralIsland island = NewIsland("Isla_Despertar", parent, Vector3.zero, 38f, 101, 58f, resolution: 2.2f);
            Palette(island, new Color(0.23f, 0.31f, 0.29f), new Color(0.31f, 0.31f, 0.25f), new Color(0.52f, 0.5f, 0.46f), new Color(0.32f, 0.33f, 0.38f), CrystalColor);
            island.mounds = new List<ProceduralIsland.Mound>
            {
                new ProceduralIsland.Mound { center = new Vector2(-15f, 10f), radius = 13f, height = 4.2f },
                new ProceduralIsland.Mound { center = new Vector2(21f, -6f), radius = 11f, height = 3.2f },
            };
            island.flats = new List<ProceduralIsland.Flat>
            {
                new ProceduralIsland.Flat { center = new Vector2(0f, -24f), radius = 7f, height = 0.1f },
                new ProceduralIsland.Flat { center = new Vector2(0f, 30f), radius = 7f, height = 0.1f },
            };
            island.paths = new List<ProceduralIsland.Path>
            {
                new ProceduralIsland.Path { points = new[] { new Vector2(0f, -25f), new Vector2(-3f, -12f), new Vector2(-9f, 1f), new Vector2(-12f, 8f) }, width = 3f },
                new ProceduralIsland.Path { points = new[] { new Vector2(-3f, -12f), new Vector2(4f, 6f), new Vector2(0f, 22f), new Vector2(0f, 34f) }, width = 3f },
            };
            Finish(island);

            Stone("despertar", "El Despertar", Ground(island, 5f, -21f), 200f, parent);
            Kit("Arco_Ojival", Ground(island, 0f, 30f), 0f, parent);
            Kit("Pilar_Roto", Ground(island, -9f, -19f), 40f, parent);
            Kit("Pilar_Alto", Ground(island, 10f, -9f), 10f, parent);
            Kit("Pilar_Roto", Ground(island, 9f, 18f), 120f, parent);
            Kit("Muro_Roto", Ground(island, 16f, 13f), 70f, parent);
            Kit("Muro_Roto", Ground(island, -22f, -12f), 110f, parent);
            Kit("Pilar_Alto", Ground(island, -4f, 27f), 0f, parent);
            Kit("Pilar_Alto", Ground(island, 4f, 27f), 0f, parent);

            // Luces que señalan el camino hacia el Guardián.
            foreach (Vector2 p in new[] { new Vector2(-1f, -17f), new Vector2(-5f, -8f), new Vector2(-8.5f, -1f) })
            {
                Kit("Cristales_Frios", Ground(island, p.x, p.y) + Vector3.left * 1.8f, p.x * 30f, parent, Solid.None, Vector3.one * 0.5f);
                PointLight("Guia", Ground(island, p.x, p.y) + new Vector3(-1.8f, 1f, 0f), Cold, 7f, 1.1f, parent);
            }

            List<Vector3> zones = Zones(island, (0f, -24f, 6f), (5f, -21f, 3f), (-15f, 10f, 6f), (0f, 30f, 5f));
            Rocks(island, parent, 9, zones, new Vector2(0.6f, 1.7f));
            Scatter(island, 11, zones,
                Layer("Coral", 0.9f, new Vector2(0.7f, 1.5f), Growth.Always, 0.5f, "Coral_Luz"),
                Layer("Faroles", 0.16f, new Vector2(0.8f, 1.4f), Growth.Always, 0.6f, "Farol_Flor"),
                Layer("Hierba seca", 13f, new Vector2(0.8f, 1.5f), Growth.DiesWhenRestored, 0.3f, "Hierba_Seca"),
                Layer("Hierba", 20f, new Vector2(0.8f, 1.6f), Growth.AppearsWhenRestored, 0.25f, "Hierba_Viva"),
                Layer("Flores", 3.2f, new Vector2(0.9f, 1.6f), Growth.AppearsWhenRestored, 0.5f, "Flor_Celeste", "Flor_Dorada"),
                Layer("Rocas", 0.8f, new Vector2(0.14f, 0.4f), Growth.Always, 0.4f, "Roca_A", "Roca_B", "Roca_C"));
            FogSheet(new Vector3(0f, -9f, 0f), 130f, parent);
            return island;
        }

        // ------------------------------------------------------------------ Ruinas del Archivo

        static ProceduralIsland BuildArchivo(Transform parent)
        {
            ProceduralIsland island = NewIsland("Isla_Archivo", parent, new Vector3(0f, 8f, 118f), 62f, 202, 70f, 0.09f, 0.3f, 2.6f);
            Palette(island, new Color(0.3f, 0.3f, 0.23f), new Color(0.37f, 0.33f, 0.24f), new Color(0.62f, 0.57f, 0.47f), new Color(0.36f, 0.34f, 0.34f), new Color(0.95f, 0.7f, 0.3f));
            island.flats = new List<ProceduralIsland.Flat> { new ProceduralIsland.Flat { center = Vector2.zero, radius = 55f, height = 0f } };
            island.paths = new List<ProceduralIsland.Path>
            {
                new ProceduralIsland.Path { points = new[] { new Vector2(0f, -58f), new Vector2(0f, -34f), new Vector2(-1f, -14f) }, width = 5f },
                new ProceduralIsland.Path { points = new[] { new Vector2(0f, -32f), new Vector2(-30f, -30f) }, width = 4f },
                new ProceduralIsland.Path { points = new[] { new Vector2(0f, -32f), new Vector2(24f, -44f) }, width = 4f },
                new ProceduralIsland.Path { points = new[] { new Vector2(-32f, -2f), new Vector2(-58f, 0f) }, width = 4f },
                new ProceduralIsland.Path { points = new[] { new Vector2(32f, -2f), new Vector2(58f, 0f) }, width = 4f },
                new ProceduralIsland.Path { points = new[] { new Vector2(0f, 24f), new Vector2(0f, 54f) }, width = 5f },
                new ProceduralIsland.Path { points = new[] { new Vector2(-32f, -2f), new Vector2(-32f, -28f), new Vector2(0f, -32f), new Vector2(32f, -30f), new Vector2(32f, -2f), new Vector2(32f, 24f), new Vector2(0f, 26f), new Vector2(-32f, 24f), new Vector2(-32f, -2f) }, width = 3.4f },
            };
            Finish(island);
            const float y = 8f;

            Stone("archivo", "Plaza del Archivo", new Vector3(7f, y, 74f), 300f, parent);

            // Plaza y reloj de la noche.
            for (int x = -1; x <= 1; x++)
                for (int z = 0; z <= 1; z++)
                    Kit("Losas", new Vector3(x * 8f, y + 0.08f, 80f + z * 8f), z * 90f, parent, Solid.None);
            Kit("Reloj_Noche", new Vector3(0f, y + 0.1f, 84f), 180f, parent, Solid.Box);
            Clue("reloj", new Vector3(0f, y, 84f), parent, 5.4f);
            foreach (float x in new[] { -11f, 11f })
                for (int k = 0; k < 3; k++)
                    Kit(k == 1 ? "Pilar_Roto" : "Pilar_Alto", new Vector3(x, y, 74f + k * 8f), 0f, parent);

            // Torre del Archivo: la puerta y la ventana miran a la plaza.
            Kit("Torre_Archivo", TorreCenter, 90f, parent);
            Glimmer("pagina1", TorreCenter + new Vector3(-1f, 0.24f, 1f), parent, Warm);

            // Casas en ruinas con azoteas transitables, para la misión de Tizón.
            float[] houses = { 72f, 82.2f, 92.4f };
            foreach (float z in houses)
                Kit("Casa_Ruina", new Vector3(32f, y, z), 0f, parent);
            SlabRamp("Rampa_Azotea", new Vector3(13f, y + 0.05f, 72f), new Vector3(28.4f, y + 5.3f, 72f), parent);
            Kit("Muro_Roto", new Vector3(16f, y, 96f), 20f, parent);

            // Muros cambiantes: 6 x 4 celdas de 9 m. La malla interior la decide RuinMaze.
            BuildMaze(parent, y);

            // Salidas del recinto.
            Kit("Arco_Ojival", new Vector3(-50f, y, 118f), 90f, parent);
            Kit("Arco_Ojival", new Vector3(50f, y, 118f), 90f, parent);
            Kit("Arco_Ojival", new Vector3(0f, y, 160f), 0f, parent);

            List<Vector3> zones = Zones(island, (0f, 84f, 15f), (-40f, 88f, 9f), (32f, 82f, 13f), (0f, 122f, 40f), (20f, 72f, 8f), (7f, 74f, 3f), (-50f, 118f, 5f), (50f, 118f, 5f), (0f, 160f, 5f));
            Rocks(island, parent, 6, zones, new Vector2(0.5f, 1.2f));
            Scatter(island, 22, zones,
                Layer("Coral", 0.9f, new Vector2(0.7f, 1.5f), Growth.Always, 0.5f, "Coral_Luz"),
                Layer("Faroles", 0.16f, new Vector2(0.8f, 1.4f), Growth.Always, 0.6f, "Farol_Flor"),
                Layer("Hierba seca", 7f, new Vector2(0.8f, 1.4f), Growth.DiesWhenRestored, 0.45f, "Hierba_Seca"),
                Layer("Hierba", 13f, new Vector2(0.8f, 1.5f), Growth.AppearsWhenRestored, 0.4f, "Hierba_Viva"),
                Layer("Flores", 2.2f, new Vector2(0.9f, 1.5f), Growth.AppearsWhenRestored, 0.5f, "Flor_Dorada", "Flor_Rosa"),
                Layer("Rocas", 0.7f, new Vector2(0.14f, 0.36f), Growth.Always, 0.4f, "Roca_A", "Roca_C"));
            FogSheet(new Vector3(0f, -4f, 118f), 200f, parent);

            // Paso de la isla hacia el oeste.
            ProceduralIsland balcon = NewIsland("Balcon_Oeste", parent, new Vector3(-66f, y, 118f), 8f, 203, 18f, 0.1f, 0.1f, 1.8f);
            Palette(balcon, island.ground, island.groundAlt, island.path, island.cliff, island.vein);
            balcon.flats = new List<ProceduralIsland.Flat> { new ProceduralIsland.Flat { center = Vector2.zero, radius = 9f, height = 0f } };
            Finish(balcon);
            Kit("Pilar_Roto", new Vector3(-71f, y, 113f), 30f, parent);
            return island;
        }

        static void BuildMaze(Transform parent, float y)
        {
            const int columns = 6, rows = 4;
            const float cell = 9f, x0 = -27f, z0 = 104f;
            Transform root = Group("Muros_Cambiantes", parent);
            var scale = new Vector3(2.24f, 1f, 1f);

            var vertical = new List<Transform>();
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns - 1; c++)
                    vertical.Add(Kit("Muro_Laberinto", new Vector3(x0 + cell * (c + 1), y, z0 + cell * (r + 0.5f)), 90f, root, Solid.Box, scale).transform);
            var horizontal = new List<Transform>();
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < columns; c++)
                    horizontal.Add(Kit("Muro_Laberinto", new Vector3(x0 + cell * (c + 0.5f), y, z0 + cell * (r + 1)), 0f, root, Solid.Box, scale).transform);

            // Perímetro fijo, con entradas al sur y al norte.
            for (int c = 0; c < columns; c++)
            {
                if (c != 2)
                    Kit("Muro_Laberinto", new Vector3(x0 + cell * (c + 0.5f), y, z0), 0f, parent, Solid.Box, scale);
                if (c != 3)
                    Kit("Muro_Laberinto", new Vector3(x0 + cell * (c + 0.5f), y, z0 + cell * rows), 0f, parent, Solid.Box, scale);
            }
            for (int r = 0; r < rows; r++)
            {
                Kit("Muro_Laberinto", new Vector3(x0, y, z0 + cell * (r + 0.5f)), 90f, parent, Solid.Box, scale);
                Kit("Muro_Laberinto", new Vector3(x0 + cell * columns, y, z0 + cell * (r + 0.5f)), 90f, parent, Solid.Box, scale);
            }

            Add<RuinMaze>("Muros_Control", parent, ("columns", columns), ("rows", rows), ("verticalWalls", vertical.ToArray()), ("horizontalWalls", horizontal.ToArray()),
                ("stageFlags", new[] { Ids.TizonDone, Ids.NoaDone, Ids.AlbaDone }));

            // Pistas dentro: el mural en la celda (3, 2) y una página en la celda (0, 3).
            Vector3 mural = new Vector3(x0 + cell * 3.5f, y, z0 + cell * 2.5f);
            Kit("Mural_Glifos", mural, 180f, parent, Solid.Box, new Vector3(0.66f, 0.8f, 0.8f));
            PointLight("Luz_Mural", mural + new Vector3(0f, 3f, -2.6f), Warm, 8f, 1.5f, parent);
            Clue("mural", mural, parent, 3.6f);
            Glimmer("pagina4", new Vector3(x0 + cell * 0.5f, y, z0 + cell * 3.5f), parent, Warm);
        }

        // ------------------------------------------------------------------ Islas del Viento

        static SkyPlatform Platform(string name, Transform parent, int seed)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            ProceduralIsland visual = NewIsland("Visual", root.transform, Vector3.zero, 2f, seed, 7f, 0.08f, 0.05f, 0.9f);
            Palette(visual, new Color(0.3f, 0.36f, 0.42f), new Color(0.26f, 0.34f, 0.38f), new Color(0.5f, 0.5f, 0.5f), new Color(0.32f, 0.35f, 0.42f), CrystalColor);
            visual.transform.localPosition = Vector3.zero;
            Finish(visual);
            Kit("Cristales_Frios", root.transform.position + new Vector3(0.9f, 0f, 0.6f), seed * 40f, root.transform, Solid.None, Vector3.one * 0.32f);
            return Configure(root.AddComponent<SkyPlatform>(), ("visual", visual.transform), ("baseRadius", 2f));
        }

        static void BuildViento(Transform parent)
        {
            ProceduralIsland cornisa = NewIsland("Isla_Cornisa", parent, new Vector3(-122f, 12f, 122f), 13f, 301, 28f, 0.1f, 0.2f, 1.9f);
            Palette(cornisa, new Color(0.28f, 0.36f, 0.34f), new Color(0.36f, 0.38f, 0.36f), new Color(0.55f, 0.55f, 0.54f), new Color(0.36f, 0.38f, 0.44f), CrystalColor);
            cornisa.flats = new List<ProceduralIsland.Flat> { new ProceduralIsland.Flat { center = Vector2.zero, radius = 10f, height = 0f } };
            Finish(cornisa);
            Stone("cornisa", "La Cornisa", new Vector3(-124f, 12f, 126f), 90f, parent);
            Kit("Muro_Oculo", new Vector3(-118f, 12f, 116f), 20f, parent);
            Glimmer("pagina3", new Vector3(-119.5f, 12f, 113f), parent, Warm);

            ProceduralIsland torre = NewIsland("Isla_Campanario", parent, CampanarioCenter, 17f, 302, 40f, 0.1f, 0.2f, 2f);
            Palette(torre, cornisa.ground, cornisa.groundAlt, cornisa.path, cornisa.cliff, CrystalColor);
            torre.flats = new List<ProceduralIsland.Flat> { new ProceduralIsland.Flat { center = Vector2.zero, radius = 13f, height = 0f } };
            Finish(torre);
            Kit("Campanario", CampanarioCenter + new Vector3(-3f, 0f, 3f), 20f, parent);
            Stone("campanario", "Campanario del Viento", CampanarioCenter + new Vector3(9f, 0f, -6f), 120f, parent);
            GameObject noa = Soul("Alma_Garza", "noa", CampanarioCenter + new Vector3(4f, 0f, 3f), 120f, parent, 3.4f);

            List<Vector3> zones = new List<Vector3> { new Vector3(-3f, 3f, 6f), new Vector3(9f, -6f, 3f), new Vector3(4f, 3f, 3f) };
            Scatter(torre, 32, zones,
                Layer("Coral", 0.9f, new Vector2(0.7f, 1.5f), Growth.Always, 0.5f, "Coral_Luz"),
                Layer("Faroles", 0.16f, new Vector2(0.8f, 1.4f), Growth.Always, 0.6f, "Farol_Flor"),
                Layer("Hierba seca", 8f, new Vector2(0.8f, 1.3f), Growth.DiesWhenRestored, 0.3f, "Hierba_Seca"),
                Layer("Hierba", 14f, new Vector2(0.8f, 1.5f), Growth.AppearsWhenRestored, 0.3f, "Hierba_Viva"),
                Layer("Flores", 3f, new Vector2(0.9f, 1.5f), Growth.AppearsWhenRestored, 0.4f, "Flor_Celeste"));

            // Dos tramos procedurales entre anclas fijas.
            Transform anchorWest = Group("Ancla_Balcon", parent);
            anchorWest.position = new Vector3(-66f, 8f, 118f);
            Transform anchorCornisa = Group("Ancla_Cornisa", parent);
            anchorCornisa.position = cornisa.transform.position;
            Transform anchorTower = Group("Ancla_Campanario", parent);
            anchorTower.position = CampanarioCenter;

            var first = new SkyPlatform[6];
            var second = new SkyPlatform[9];
            for (int i = 0; i < first.Length; i++)
                first[i] = Platform($"Isla_Ruta_A{i}", parent, 310 + i);
            for (int i = 0; i < second.Length; i++)
                second[i] = Platform($"Isla_Ruta_B{i}", parent, 320 + i);

            Add<SkyRoute>("Ruta_del_Viento", parent, ("segments", new[]
            {
                new SkyRoute.Segment { name = "Balcón a Cornisa", from = anchorWest, fromRadius = 7f, to = anchorCornisa, toRadius = 11.5f, platforms = first },
                new SkyRoute.Segment { name = "Cornisa a Campanario", from = anchorCornisa, fromRadius = 11.5f, to = anchorTower, toRadius = 15f, platforms = second },
            }), ("hardFlag", Ids.NoaDone), ("metricsSource", player), ("particleMaterial", matParticle));

            // Campanas sobre tres plataformas de la ruta: siguen sobre ellas aunque la ruta cambie.
            Bell("campana1", first[3], Ids.NoaC1);
            Bell("campana2", second[2], Ids.NoaC2);
            Bell("campana3", second[6], Ids.NoaC3);

            // Tras la partida de Noa: desaparece y una corriente permite volver sin repetir la ruta.
            Transform destination = Group("Destino_Corriente", parent);
            destination.SetPositionAndRotation(new Vector3(-60f, 8.2f, 118f), Quaternion.Euler(0f, 90f, 0f));
            WindCurrent current = Add<WindCurrent>("Corriente_de_Viento", parent, ("destination", destination), ("interactionRadius", 3f), ("requiresFlag", Ids.NoaDone));
            current.transform.position = CampanarioCenter + new Vector3(8f, 0f, 6f);
            GameObject swirl = Beam("Corriente_Luz", current.transform.position, 12f, 2.4f, Cold, parent);
            Toggle("Partida_de_Noa", parent, Ids.NoaDone, new[] { swirl }, new[] { noa }, 0.4f, false);
        }

        static void Bell(string key, SkyPlatform platform, string flag)
        {
            GameObject bell = Kit("Campana_Viento", platform.transform.position + new Vector3(-0.7f, 0f, -0.3f), 40f, platform.transform, Solid.None, Vector3.one * 0.8f);
            PointLight("Luz", bell.transform.position + Vector3.up * 1.9f, Warm, 5f, 1.1f, platform.transform);
            ClueObject clue = Clue(key, platform.transform.position, platform.transform, 3f, false, "", flag, null, "campana");
            clue.transform.SetParent(platform.transform, true);
        }

        // ------------------------------------------------------------------ Bosque de Ceniza

        static void BuildBosque(Transform parent)
        {
            ProceduralIsland island = NewIsland("Isla_Bosque", parent, new Vector3(150f, 14f, 118f), 68f, 401, 66f, 0.12f, 0.6f, 2.8f);
            Palette(island, new Color(0.2f, 0.3f, 0.17f), new Color(0.3f, 0.3f, 0.2f), new Color(0.44f, 0.4f, 0.32f), new Color(0.28f, 0.27f, 0.27f), new Color(0.5f, 0.85f, 0.5f));
            island.flats = new List<ProceduralIsland.Flat>
            {
                new ProceduralIsland.Flat { center = new Vector2(-55f, 0f), radius = 10f, height = 0f },
                new ProceduralIsland.Flat { center = new Vector2(-46f, -6f), radius = 8f, height = 0f },
                new ProceduralIsland.Flat { center = new Vector2(28f, 17f), radius = 15f, height = 0f },
            };
            island.mounds = new List<ProceduralIsland.Mound>
            {
                new ProceduralIsland.Mound { center = new Vector2(10f, 42f), radius = 20f, height = 6.5f },
                new ProceduralIsland.Mound { center = new Vector2(-14f, -32f), radius = 15f, height = 3f },
                new ProceduralIsland.Mound { center = new Vector2(40f, -28f), radius = 16f, height = 4.5f },
            };
            island.paths = new List<ProceduralIsland.Path>
            {
                new ProceduralIsland.Path { points = new[] { new Vector2(-60f, 0f), new Vector2(-40f, -6f), new Vector2(-25f, -38f) }, width = 3f },
                new ProceduralIsland.Path { points = new[] { new Vector2(-25f, -38f), new Vector2(-8f, -8f), new Vector2(8f, 34f) }, width = 2.6f },
                new ProceduralIsland.Path { points = new[] { new Vector2(8f, 34f), new Vector2(22f, 14f) }, width = 2.6f },
                new ProceduralIsland.Path { points = new[] { new Vector2(-40f, -6f), new Vector2(-8f, -8f) }, width = 2.6f },
            };
            Finish(island);

            Stone("bosque", "Linde del Bosque", Ground(island, 100f, 124f), 250f, parent);

            GameObject alba = Soul("Alma_Cierva", "alba", Ground(island, 106f, 110f), 90f, parent, 3.2f);

            // Tocón del sur, rocas altas y Árbol Madre: lo que nombran las huellas.
            Vector3 stump = Ground(island, 125f, 80f);
            Kit("Arbol_Ceniza_A", stump, 30f, parent, Solid.Capsule, new Vector3(2.4f, 0.26f, 2.4f));
            Vector3 h1 = Ground(island, 128f, 77f), h2 = Ground(island, 158f, 150f), h3 = ArbolCenter + new Vector3(-6f, 0f, -5f);
            Glimmer("huella1", h1, parent, Cold, Ids.AlbaMet);
            Glimmer("huella2", h2, parent, Cold, Ids.AlbaH1);
            Glimmer("huella3", h3, parent, Cold, Ids.AlbaH2);
            Kit("Roca_Grande", Ground(island, 166f, 158f), 40f, parent, Solid.Mesh, Vector3.one * 1.1f);
            Kit("Roca_Grande", Ground(island, 152f, 164f), 150f, parent, Solid.Mesh, new Vector3(0.9f, 1.4f, 0.9f));

            // Árbol Madre: la copa aparece al ayudar a Alba.
            Vector3 arbolScale = new Vector3(1.8f, 1.1f, 1.8f);
            Kit("Arbol_Madre", ArbolCenter, 40f, parent, Solid.Mesh, arbolScale);
            GameObject crown = Kit("Arbol_Madre_Copa", ArbolCenter, 40f, parent, Solid.None, arbolScale, matFoliage);
            Toggle("Copa_Arbol", parent, Ids.AlbaDone, new[] { crown }, null, 2f);
            Glimmer("pagina2", Ground(island, 160f, 160f) + Vector3.up * 0.1f, parent, Warm);

            // Bosque: árboles con colisión, colocados por semilla y lejos de rutas y pistas.
            List<Vector3> zones = Zones(island, (100f, 124f, 5f), (106f, 110f, 7f), (128f, 77f, 5f), (158f, 150f, 6f), (178f, 135f, 13f), (160f, 160f, 8f), (96f, 118f, 8f));
            Transform trees = Group("Arboles", parent);
            string[] kinds = { "Arbol_Ceniza_A", "Arbol_Ceniza_B" };
            int placed = 0;
            for (int i = 0; i < 700 && placed < 68; i++)
            {
                float a = (float)rng.NextDouble() * 6.283f, r = Mathf.Sqrt((float)rng.NextDouble()) * island.radius;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (!island.Inside(x, z, 3f) || island.PathFactor(x, z) < 1.8f || Blocked(zones, x, z, 2f))
                    continue;
                float s = 0.8f + (float)rng.NextDouble() * 0.8f;
                Kit(kinds[rng.Next(2)], island.transform.position + new Vector3(x, island.Height(x, z) - 0.1f, z), (float)rng.NextDouble() * 360f, trees, Solid.Capsule, Vector3.one * s);
                zones.Add(new Vector3(x, z, 2.6f));
                placed++;
            }

            List<Vector3> plants = Zones(island, (100f, 124f, 4f), (106f, 110f, 3f), (178f, 135f, 8f));
            Scatter(island, 41, plants,
                Layer("Coral", 0.9f, new Vector2(0.7f, 1.5f), Growth.Always, 0.5f, "Coral_Luz"),
                Layer("Faroles", 0.16f, new Vector2(0.8f, 1.4f), Growth.Always, 0.6f, "Farol_Flor"),
                Layer("Hierba seca", 9f, new Vector2(0.8f, 1.5f), Growth.DiesWhenRestored, 0.3f, "Hierba_Seca"),
                Layer("Hierba", 15f, new Vector2(0.8f, 1.7f), Growth.AppearsWhenRestored, 0.3f, "Hierba_Viva"),
                Layer("Setas", 1.3f, new Vector2(0.9f, 1.8f), Growth.Always, 0.6f, "Seta_Luz"),
                Layer("Flores", 2.4f, new Vector2(0.9f, 1.6f), Growth.AppearsWhenRestored, 0.5f, "Flor_Rosa", "Flor_Dorada"),
                Layer("Arboles vivos", 0.34f, new Vector2(0.8f, 1.3f), Growth.AppearsWhenRestored, 0.2f, "Arbol_Vivo_A", "Arbol_Vivo_B"),
                Layer("Rocas", 0.6f, new Vector2(0.14f, 0.4f), Growth.Always, 0.4f, "Roca_A", "Roca_B"));
            FogSheet(new Vector3(150f, 7f, 118f), 190f, parent);
        }

        // ------------------------------------------------------------------ Faro

        static void BuildFaro(Transform parent)
        {
            ProceduralIsland island = NewIsland("Isla_Faro", parent, FaroCenter, 38f, 501, 90f, 0.1f, 0.25f, 2.4f);
            Palette(island, new Color(0.28f, 0.31f, 0.25f), new Color(0.34f, 0.32f, 0.26f), new Color(0.6f, 0.56f, 0.48f), new Color(0.34f, 0.33f, 0.36f), new Color(0.95f, 0.7f, 0.3f));
            island.flats = new List<ProceduralIsland.Flat>
            {
                new ProceduralIsland.Flat { center = Vector2.zero, radius = 25f, height = 0f },
                new ProceduralIsland.Flat { center = new Vector2(0f, -29f), radius = 8f, height = 0f },
            };
            Finish(island);

            Kit("Faro", FaroCenter, 180f, parent);
            Kit("Faro_Rampa", FaroCenter, 180f, parent);
            Stone("faro_base", "Pie del Faro", new Vector3(9f, FaroCenter.y, 232f), 330f, parent);
            Kit("Mural_Glifos", new Vector3(-9f, FaroCenter.y, 236f), 0f, parent, Solid.Box, new Vector3(0.5f, 0.7f, 0.6f));
            Clue("inscripcion", new Vector3(-9f, FaroCenter.y, 234f), parent, 3.4f);

            BuildRitual(parent);

            List<Vector3> zones = Zones(island, (0f, 262f, 19f), (9f, 232f, 3f), (-9f, 236f, 4f));
            Scatter(island, 51, zones,
                Layer("Coral", 0.9f, new Vector2(0.7f, 1.5f), Growth.Always, 0.5f, "Coral_Luz"),
                Layer("Faroles", 0.16f, new Vector2(0.8f, 1.4f), Growth.Always, 0.6f, "Farol_Flor"),
                Layer("Hierba seca", 6f, new Vector2(0.8f, 1.4f), Growth.DiesWhenRestored, 0.3f, "Hierba_Seca"),
                Layer("Hierba", 12f, new Vector2(0.8f, 1.5f), Growth.AppearsWhenRestored, 0.3f, "Hierba_Viva"),
                Layer("Flores", 3f, new Vector2(0.9f, 1.5f), Growth.AppearsWhenRestored, 0.4f, "Flor_Dorada"));
            FogSheet(new Vector3(0f, 16f, 262f), 130f, parent);
        }

        static Vector3 OnTerrace(float bearing, float radius)
        {
            Vector3 d = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
            return new Vector3(FaroCenter.x, TerraceHeight, FaroCenter.z) + d * radius;
        }

        static RitualMirror Mirror(string displayName, string glyph, float bearing, int correct, LighthouseRitual ritual, Transform parent, float pitch = 0f)
        {
            Vector3 p = OnTerrace(bearing, 12.4f);
            var root = new GameObject("Espejo_" + glyph);
            root.transform.SetParent(parent, false);
            root.transform.position = p;
            GameObject model = Kit("Espejo", p, 0f, root.transform, Solid.None);
            Transform modelHead = FindChild(model.transform, "Espejo_Cabezal");

            Transform head = Group("Cabezal", root.transform);
            head.position = p + Vector3.up * 2.5f;
            modelHead.SetParent(head, true);

            GameObject beam = Beam("Haz", head.position, 1f, 1f, Warm, head);
            beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            const float length = 420f;
            beam.transform.localScale = new Vector3(1.1f, length * 0.5f, 1.1f);
            beam.transform.localPosition = new Vector3(0f, 0f, length * 0.5f);

            GameObject plate = Kit(glyph, p + new Vector3(0f, 0.02f, 0f), bearing + 180f, root.transform, Solid.None, Vector3.one * 0.6f);
            plate.transform.position = p + (FaroCenter - p).normalized * 1.25f + Vector3.up * 0.1f;
            plate.transform.position = new Vector3(plate.transform.position.x, TerraceHeight + 0.1f, plate.transform.position.z);

            return Configure(root.AddComponent<RitualMirror>(), ("ritual", ritual), ("displayName", displayName), ("correctStep", correct), ("head", head),
                ("beam", beam.GetComponent<Renderer>()), ("pitch", pitch), ("interactionRadius", 2.6f));
        }

        static RitualBrazier Brazier(RitualMirror mirror, float bearing, LighthouseRitual ritual, Transform parent)
        {
            Vector3 p = OnTerrace(bearing, 8.9f);
            GameObject model = Kit("Brasero", p, 0f, parent, Solid.Box);
            Light fire = PointLight("Fuego", p + Vector3.up * 1.7f, new Color(1f, 0.6f, 0.26f), 9f, 2.6f, model.transform);
            GameObject flame = Kit("Cristal_Alto", p + Vector3.up * 1.2f, 0f, model.transform, Solid.None, new Vector3(0.22f, 0.3f, 0.22f), matBeam);
            return Configure(model.AddComponent<RitualBrazier>(), ("ritual", ritual), ("mirror", mirror), ("fire", fire), ("flame", flame), ("interactionRadius", 2.2f));
        }

        static void BuildRitual(Transform parent)
        {
            Transform root = Group("Rito_del_Faro", parent);
            LighthouseRitual ritual = Add<LighthouseRitual>("Rito", root, ("hud", hud), ("particleMaterial", matParticle));

            Stone("faro_terraza", "Terraza de la Lente", OnTerrace(75f, 13.4f), 255f, root);

            // Las direcciones correctas salen de la geometría real del mapa: paso de 45° desde el centro del faro.
            int Bearing(Vector3 target)
            {
                Vector3 d = target - FaroCenter;
                float deg = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f);
                return Mathf.RoundToInt(deg / 45f) % 8;
            }

            RitualMirror ojo = Mirror("Espejo del Ojo", "Glifo_Espera", 125f, Bearing(TorreCenter), ritual, root);
            RitualMirror huella = Mirror("Espejo de la Huella", "Glifo_Vuelve", 180f, Bearing(ArbolCenter), ritual, root);
            RitualMirror ala = Mirror("Espejo del Ala", "Glifo_Parte", 235f, Bearing(CampanarioCenter), ritual, root);
            RitualMirror busca = Mirror("Espejo de la Huella Pequeña", "Glifo_Busca", 300f, 4, ritual, root, 25f);

            RitualBrazier b1 = Brazier(ojo, 125f, ritual, root);
            RitualBrazier b2 = Brazier(huella, 180f, ritual, root);
            RitualBrazier b3 = Brazier(ala, 235f, ritual, root);

            Toggle("Cuarto_Espejo", root, Ids.RitoTres, new[] { busca.gameObject }, null, 1f);

            RitualLens lens = Add<RitualLens>("Lente", root, ("ritual", ritual), ("requiresFlag", Ids.RitoTres), ("forbidsFlag", Ids.FaroEncendido), ("interactionRadius", 9.8f));
            lens.transform.position = new Vector3(FaroCenter.x, TerraceHeight, FaroCenter.z);
            Transform lensTop = Group("Centro_Lente", root);
            lensTop.position = lens.transform.position + Vector3.up * 5f;

            Configure(ritual,
                ("correctOrder", new[] { b2, b1, b3 }),
                ("fourthMirror", busca),
                ("lensCenter", lensTop),
                ("landmarks", new[]
                {
                    new LighthouseRitual.Landmark { name = "la Torre del Archivo", step = Bearing(TorreCenter) },
                    new LighthouseRitual.Landmark { name = "el Árbol Madre", step = Bearing(ArbolCenter) },
                    new LighthouseRitual.Landmark { name = "el Campanario del Viento", step = Bearing(CampanarioCenter) },
                    new LighthouseRitual.Landmark { name = "el Monolito Negro", step = 2 },
                    new LighthouseRitual.Landmark { name = "el Arco Roto", step = 6 },
                    new LighthouseRitual.Landmark { name = "la Garra de Piedra", step = 7 },
                }));
        }

        // ------------------------------------------------------------------ El Umbral

        static void BuildUmbral(Transform parent)
        {
            ProceduralIsland island = NewIsland("Isla_Umbral", parent, UmbralCenter, 30f, 601, 50f, 0.08f, 0.25f, 2.2f);
            Palette(island, new Color(0.42f, 0.5f, 0.3f), new Color(0.55f, 0.5f, 0.32f), new Color(0.82f, 0.74f, 0.58f), new Color(0.56f, 0.52f, 0.5f), new Color(1f, 0.8f, 0.45f));
            island.flats = new List<ProceduralIsland.Flat>
            {
                new ProceduralIsland.Flat { center = Vector2.zero, radius = 24f, height = 0f },
                new ProceduralIsland.Flat { center = new Vector2(0f, -24f), radius = 7f, height = 0f },
            };
            island.paths = new List<ProceduralIsland.Path> { new ProceduralIsland.Path { points = new[] { new Vector2(0f, -30f), new Vector2(0f, 20f) }, width = 4f } };
            Finish(island);

            Stone("umbral", "El Umbral", UmbralCenter + new Vector3(8f, 0f, -14f), 300f, parent);
            Vector3 door = UmbralCenter + new Vector3(0f, 0f, 20f);
            Kit("Puerta_Umbral", door, 0f, parent);
            GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = "Luz_Puerta";
            Object.DestroyImmediate(sheet.GetComponent<Collider>());
            sheet.transform.SetParent(parent, false);
            sheet.transform.position = door + Vector3.up * 6.5f;
            sheet.transform.localScale = new Vector3(6.6f, 13f, 1f);
            sheet.GetComponent<MeshRenderer>().sharedMaterial = matGlow;
            PointLight("Luz_Umbral", door + new Vector3(0f, 6f, -3f), Warm, 26f, 5f, parent);
            Clue("puerta", door + Vector3.back * 1.5f, parent, 4.5f, false, Ids.Despedidas, Ids.Completo);

            foreach (float x in new[] { -9f, 9f })
                for (int k = 0; k < 3; k++)
                    Kit("Pilar_Alto", UmbralCenter + new Vector3(x, 0f, -8f + k * 9f), 0f, parent);

            List<Vector3> zones = Zones(island, (0f, 392f, 7f), (8f, 358f, 3f));
            Scatter(island, 61, zones,
                Layer("Hierba", 16f, new Vector2(0.8f, 1.6f), Growth.AppearsWhenRestored, 0.2f, "Hierba_Viva"),
                Layer("Flores", 7f, new Vector2(1f, 1.7f), Growth.AppearsWhenRestored, 0.2f, "Flor_Dorada", "Flor_Rosa", "Flor_Celeste"));

        }

        // ------------------------------------------------------------------ Puentes

        /// <summary>
        /// Rampa que termina sobre la superficie de una isla: sube hasta su borde real y continúa en llano unos metros.
        /// Si entrara por debajo del borde, el protagonista acabaría dentro de la isla.
        /// </summary>
        static List<Transform> RampOnto(string name, Vector3 from, ProceduralIsland island, Transform parent, float width = 1f)
        {
            Vector3 center = island.transform.position;
            Vector3 inward = (new Vector3(center.x, 0f, center.z) - new Vector3(from.x, 0f, from.z)).normalized;
            Vector3 edge = island.EdgePoint(-inward);
            Vector3 onEdge = edge + inward * 0.5f;
            Vector3 inside = edge + inward * 9f;
            float top = center.y + island.Height(inside.x - center.x, inside.z - center.z) + 0.1f;
            onEdge.y = top;
            inside.y = top;

            List<Transform> slabs = SlabRamp(name, from, onEdge, parent, width);
            slabs.AddRange(SlabRamp(name + "_Llano", onEdge, inside, parent, width));
            return slabs;
        }

        const float BridgeCameraDelay = 2.5f;

        static void BuildBridges(Transform parent)
        {
            ProceduralIsland archivo = GameObject.Find("Isla_Archivo").GetComponent<ProceduralIsland>();
            ProceduralIsland bosque = GameObject.Find("Isla_Bosque").GetComponent<ProceduralIsland>();
            ProceduralIsland faro = GameObject.Find("Isla_Faro").GetComponent<ProceduralIsland>();
            ProceduralIsland umbral = GameObject.Find("Isla_Umbral").GetComponent<ProceduralIsland>();

            // El puente antiguo se forma cuando el Guardián termina de hablar.
            List<Transform> antiguo = RampOnto("Puente_Antiguo", new Vector3(0f, 0.12f, 31f), archivo, parent);
            Add<FlagBridge>("Puente_Antiguo_Reaccion", parent, ("flag", Ids.GuardianIntro), ("slabs", antiguo.ToArray()), ("interval", 0.05f), ("particleMaterial", matParticle));

            // Acceso al bosque, siempre disponible.
            RampOnto("Puente_Raices", new Vector3(50f, 8.05f, 118f), bosque, parent);

            // Puente del Faro: un tramo por cada alma ayudada.
            // Empieza en el borde real del Archivo y los tramos se reparten solo sobre el vacío: si no, el primero
            // quedaría sobre tierra y ayudar a Tizón no cambiaría nada visible.
            Vector3 archivoEdge = archivo.EdgePoint(Vector3.forward) - Vector3.forward * 1.5f;
            archivoEdge.y = archivo.transform.position.y + archivo.Height(archivoEdge.x - archivo.transform.position.x, archivoEdge.z - archivo.transform.position.z) + 0.05f;
            List<Transform> slabs = RampOnto("Puente_Faro", archivoEdge, faro, parent);
            int overGap = slabs.FindLastIndex(t => t.position.z < faro.EdgePoint(Vector3.back).z) + 1;
            int third = overGap / 3;
            string[] flags = { Ids.TizonDone, Ids.NoaDone, Ids.AlbaDone };
            for (int i = 0; i < 3; i++)
            {
                List<Transform> part = slabs.GetRange(i * third, i == 2 ? slabs.Count - 2 * third : third);
                Add<FlagBridge>("Tramo_Puente_" + i, parent, ("flag", flags[i]), ("slabs", part.ToArray()), ("particleMaterial", matParticle),
                    ("startDelay", BridgeCameraDelay + 2.2f), ("interval", 0.2f));
                Vector3 mid = part[part.Count / 2].position;
                CameraShot[] shot = { Shot(mid + new Vector3(30f, 6f, -14f), mid + new Vector3(26f, 9f, 6f), mid, part[part.Count - 1].position, 7f, "El puente hacia el faro empieza a recordar su forma") };
                Add<FlagCinematic>("Puente_" + flags[i], parent, ("flag", flags[i]), ("shots", shot), ("delay", BridgeCameraDelay));
            }

            // Escalera de Luz desde la abertura norte de la terraza.
            List<Transform> stairs = RampOnto("Escalera_de_Luz", new Vector3(0f, TerraceHeight + 0.02f, FaroCenter.z + 13f), umbral, parent, 1.1f);
            Add<FlagBridge>("Escalera_Reaccion", parent, ("flag", Ids.FaroEncendido), ("slabs", stairs.ToArray()), ("interval", 0.04f), ("particleMaterial", matParticle));
        }

        // ------------------------------------------------------------------ Reino de los espíritus

        /// <summary>
        /// Lo que hace que el lugar no sea la Tierra: la roca flota, la luz cae de las islas como agua y
        /// los hitos llevan anillos en órbita. Todo es decorado sin colisión, fuera de la superficie transitable.
        /// </summary>
        static void BuildSpiritSky(Transform parent)
        {
            string[] islands = { "Isla_Despertar", "Isla_Archivo", "Isla_Cornisa", "Isla_Campanario", "Isla_Bosque", "Isla_Faro", "Isla_Umbral" };
            for (int i = 0; i < islands.Length; i++)
                IslandAura(GameObject.Find(islands[i]).GetComponent<ProceduralIsland>(), parent, 1000 + i);

            Orbit(FaroCenter + new Vector3(0f, TerraceHeight - FaroCenter.y + 15f, 0f), 13f, new Vector3(14f, 0f, 8f), 7f, parent);
            Orbit(FaroCenter + new Vector3(0f, TerraceHeight - FaroCenter.y + 15f, 0f), 17.5f, new Vector3(-10f, 30f, 12f), -4.5f, parent);
            Orbit(TorreCenter + Vector3.up * 30f, 8.5f, new Vector3(12f, 0f, -6f), 9f, parent);
            Orbit(UmbralCenter + new Vector3(0f, 20f, 20f), 15f, new Vector3(80f, 0f, 0f), 5f, parent);
        }

        static void Orbit(Vector3 center, float radius, Vector3 tilt, float speed, Transform parent)
        {
            GameObject ring = Kit("Anillo_Astral", center, 0f, parent, Solid.None, Vector3.one * radius);
            ring.transform.rotation = Quaternion.Euler(tilt) * ring.transform.rotation;
            foreach (MeshRenderer r in ring.GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = ShadowCastingMode.Off;
            Configure(ring.AddComponent<SlowSpin>(), ("axis", Vector3.up), ("degreesPerSecond", speed));
        }

        static void IslandAura(ProceduralIsland island, Transform parent, int seed)
        {
            var random = new System.Random(seed);
            float U(float a, float b) => a + (float)random.NextDouble() * (b - a);
            Transform group = Group("Aura_" + island.name, parent);
            float radius = island.radius;

            var floating = new List<Transform>();
            int rocks = Mathf.RoundToInt(radius * 0.45f);
            string[] models = { "Roca_A", "Roca_B", "Roca_C", "Cristal_Alto" };
            for (int i = 0; i < rocks; i++)
            {
                float angle = U(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 position = island.EdgePoint(dir) + dir * U(2f, 16f) + Vector3.down * U(2f, 26f);
                float size = U(0.5f, 2.6f);
                GameObject rock = Kit(models[random.Next(models.Length)], position, U(0f, 360f), group, Solid.None, Vector3.one * size);
                foreach (MeshRenderer r in rock.GetComponentsInChildren<MeshRenderer>())
                    r.shadowCastingMode = ShadowCastingMode.Off;
                floating.Add(rock.transform);
            }
            Add<LevitationField>("Levitacion", group, ("items", floating.ToArray()));

            int veils = Mathf.Clamp(Mathf.RoundToInt(radius * 0.13f), 2, 8);
            for (int i = 0; i < veils; i++)
            {
                float angle = (i + U(0f, 0.7f)) / veils * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float height = U(45f, 85f), width = U(8f, 18f);
                GameObject veil = GameObject.CreatePrimitive(PrimitiveType.Quad);
                veil.name = "Velo_de_Luz";
                Object.DestroyImmediate(veil.GetComponent<Collider>());
                veil.transform.SetParent(group, false);
                veil.transform.position = island.EdgePoint(dir) + dir * 0.6f + Vector3.down * (height * 0.5f + 0.6f);
                veil.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                veil.transform.localScale = new Vector3(width, height, 1f);
                var renderer = veil.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = matVeil;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------------ Secretos

        static void BuildCave(Transform parent)
        {
            // Salientes que bajan desde el borde oeste real de la Isla del Despertar.
            ProceduralIsland despertar = GameObject.Find("Isla_Despertar").GetComponent<ProceduralIsland>();
            Vector3 west = new Vector3(-1f, 0f, -0.25f).normalized;
            Vector3 edge = despertar.EdgePoint(west);
            Vector3 first = edge + west * 3.6f + Vector3.down * 0.9f;
            Vector3[] steps = { first, first + new Vector3(-5f, -1f, -3.6f), first + new Vector3(-7.6f, -2f, -9.6f) };
            for (int i = 0; i < steps.Length; i++)
            {
                ProceduralIsland s = NewIsland("Saliente_" + i, parent, steps[i], 2.6f, 701 + i, 6f, 0.08f, 0.04f, 0.9f);
                Palette(s, new Color(0.26f, 0.3f, 0.3f), new Color(0.3f, 0.3f, 0.28f), new Color(0.5f, 0.5f, 0.46f), new Color(0.3f, 0.31f, 0.36f), CrystalColor);
                Finish(s);
            }

            Vector3 center = steps[2] + new Vector3(-2f, -0.7f, -14f);
            ProceduralIsland floor = NewIsland("Suelo_Cueva", parent, center, 11f, 710, 20f, 0.1f, 0.15f, 1.6f);
            Palette(floor, new Color(0.2f, 0.22f, 0.26f), new Color(0.24f, 0.24f, 0.27f), new Color(0.4f, 0.4f, 0.42f), new Color(0.24f, 0.25f, 0.3f), CrystalColor);
            Finish(floor);

            // Paredes y bóveda de roca, con una abertura hacia los salientes.
            for (int i = 0; i < 9; i++)
            {
                float a = 40f + i * 34f;
                Vector3 p = center + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 10.5f;
                Kit("Roca_Grande", p + Vector3.up * 1f, a * 2f, parent, Solid.Mesh, new Vector3(1.2f, 1.3f, 1.2f));
            }
            Kit("Roca_Grande", center + Vector3.up * 11f, 80f, parent, Solid.None, new Vector3(3.2f, 0.7f, 3.2f));

            Soul("Alma_Liebre", "bruma", center + new Vector3(-2f, 0f, -3f), 40f, parent, 2.6f);
            Vector3[] crystals = { center + new Vector3(6f, 0f, -3f), center + new Vector3(-6f, 0f, 2f), center + new Vector3(0f, 0f, -7f) };
            string[] keys = { "cristal1", "cristal2", "cristal3" };
            string[] flags = { Ids.BrumaC1, Ids.BrumaC2, Ids.BrumaC3 };
            for (int i = 0; i < 3; i++)
            {
                Kit("Cristales_Frios", crystals[i], i * 60f, parent, Solid.None, Vector3.one * 0.9f);
                Clue(keys[i], crystals[i], parent, 2.6f, false, Ids.BrumaMet, flags[i], null, "checkpoint");
                Light l = PointLight("Luz_Cristal", crystals[i] + Vector3.up * 1.4f, Cold, 11f, 2.2f, parent);
                Toggle("Cristal_" + i, parent, flags[i], new[] { l.gameObject }, null, 0f, false);
            }
            Wave("Restauracion_Cueva", center, 20f, Ids.BrumaDone, parent, 3f);
        }

        static void BuildDrift(Transform parent)
        {
            // Salientes unidos al borde real de cada isla; junto a ellos flota la Isla Errante.
            string[] hosts = { "Isla_Despertar", "Isla_Bosque", "Isla_Cornisa", "Isla_Faro" };
            Vector3[] directions = { Vector3.right, Vector3.back, Vector3.forward, Vector3.right };
            var stubs = new Vector3[hosts.Length];
            for (int i = 0; i < hosts.Length; i++)
                stubs[i] = GameObject.Find(hosts[i]).GetComponent<ProceduralIsland>().EdgePoint(directions[i]) + directions[i] * 2.2f;
            var positions = new Vector3[stubs.Length];
            for (int i = 0; i < stubs.Length; i++)
            {
                ProceduralIsland s = NewIsland("Saliente_Errante_" + i, parent, stubs[i], 4.2f, 730 + i, 9f, 0.06f, 0.03f, 1f);
                Palette(s, new Color(0.3f, 0.36f, 0.3f), new Color(0.33f, 0.34f, 0.28f), new Color(0.5f, 0.5f, 0.46f), new Color(0.32f, 0.33f, 0.38f), CrystalColor);
                Finish(s);
                positions[i] = stubs[i] + directions[i] * 14f;
            }

            var root = new GameObject("Isla_Errante");
            root.transform.SetParent(parent, false);
            root.transform.position = positions[0];
            ProceduralIsland island = NewIsland("Roca", root.transform, positions[0], 7.5f, 740, 16f, 0.08f, 0.1f, 1.4f);
            Palette(island, new Color(0.25f, 0.4f, 0.28f), new Color(0.3f, 0.38f, 0.24f), new Color(0.5f, 0.5f, 0.42f), new Color(0.33f, 0.33f, 0.36f), new Color(0.5f, 0.9f, 0.6f));
            Finish(island);
            Soul("Alma_Tortuga", "musgo", positions[0] + new Vector3(0f, 0.1f, 1f), 200f, root.transform, 4.2f);
            Configure(root.AddComponent<DriftingIsland>(), ("positions", positions), ("stageFlags", new[] { Ids.TizonDone, Ids.NoaDone, Ids.AlbaDone }));
        }

        // ------------------------------------------------------------------ Fondo y cielo

        static void BuildBackground(Transform parent)
        {
            // Hitos señuelo que se ven desde la terraza del faro.
            Hito("Arco_Roto", "Hito_Arco_Roto", new Vector3(-250f, 30f, 262f), 22f, 90f, parent, 801);
            Hito("Monolito", "Hito_Monolito", new Vector3(250f, 26f, 262f), 18f, 0f, parent, 802);
            GameObject garra = Hito("Garra", "Roca_Grande", new Vector3(-190f, 40f, 452f), 20f, 30f, parent, 803);
            garra.transform.localScale = new Vector3(4f, 7f, 3f);

            // Archipiélago lejano y montañas suspendidas, con semilla y fuera de las zonas de juego.
            var random = new System.Random(4242);
            Vector3[] keepOut = { Vector3.zero, new Vector3(0f, 0f, 118f), new Vector3(-130f, 0f, 125f), new Vector3(150f, 0f, 118f), FaroCenter, UmbralCenter };
            int created = 0;
            for (int i = 0; i < 400 && created < 26; i++)
            {
                float a = (float)random.NextDouble() * 6.283f, d = 270f + (float)random.NextDouble() * 400f;
                var p = new Vector3(Mathf.Cos(a) * d, -30f + (float)random.NextDouble() * 110f, 170f + Mathf.Sin(a) * d);
                bool clear = true;
                foreach (Vector3 k in keepOut)
                    clear &= Vector2.Distance(new Vector2(p.x, p.z), new Vector2(k.x, k.z)) > 150f;
                if (!clear)
                    continue;
                float radius = 16f + (float)random.NextDouble() * 34f;
                bool mountain = created % 3 == 0;
                ProceduralIsland island = NewIsland("Isla_Lejana", parent, p, radius, 900 + i, radius * (mountain ? 2.8f : 1.5f), 0.22f, 2f, 7f, false);
                Palette(island, new Color(0.26f, 0.3f, 0.3f), new Color(0.32f, 0.31f, 0.3f), new Color(0.4f, 0.4f, 0.4f), new Color(0.3f, 0.31f, 0.37f), CrystalColor);
                if (mountain)
                    island.mounds = new List<ProceduralIsland.Mound> { new ProceduralIsland.Mound { center = Vector2.zero, radius = radius * 0.85f, height = radius * 1.5f } };
                Finish(island);
                created++;
            }

            // Mar de nubes.
            GameObject clouds = GameObject.CreatePrimitive(PrimitiveType.Quad);
            clouds.name = "Mar_de_Nubes";
            Object.DestroyImmediate(clouds.GetComponent<Collider>());
            clouds.transform.SetParent(parent, false);
            clouds.transform.position = new Vector3(0f, -46f, 170f);
            clouds.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            clouds.transform.localScale = Vector3.one * 3000f;
            clouds.GetComponent<MeshRenderer>().sharedMaterial = matCloud;
            clouds.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Constelación de la Huella: a la distancia infinita, al sur, 25° sobre el horizonte.
            Transform sky = Group("Constelacion_Huella", parent);
            sky.gameObject.AddComponent<SkyAnchor>();
            Vector3 centerDirection = Quaternion.Euler(-25f, 180f, 0f) * Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, centerDirection).normalized, up = Vector3.Cross(centerDirection, right).normalized;
            const float distance = 1000f;
            (float x, float y, float s)[] stars =
            {
                (0f, -60f, 9f), (-46f, -44f, 7f), (46f, -44f, 7f), (0f, -96f, 7f), (-30f, -84f, 6f), (30f, -84f, 6f),
                (-78f, 18f, 8f), (-30f, 64f, 8f), (30f, 64f, 8f), (78f, 18f, 8f),
            };
            foreach ((float x, float y, float s) in stars)
            {
                GameObject star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                star.name = "Estrella";
                Object.DestroyImmediate(star.GetComponent<Collider>());
                star.transform.SetParent(sky, false);
                star.transform.position = centerDirection * distance + right * x + up * y;
                star.transform.localScale = Vector3.one * s;
                var renderer = star.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = matGlow;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static GameObject Hito(string name, string model, Vector3 center, float radius, float yaw, Transform parent, int seed)
        {
            ProceduralIsland island = NewIsland("Isla_" + name, parent, center, radius, seed, radius * 2f, 0.14f, 0.4f, 4f, false);
            Palette(island, new Color(0.26f, 0.3f, 0.28f), new Color(0.3f, 0.3f, 0.27f), new Color(0.4f, 0.4f, 0.4f), new Color(0.3f, 0.31f, 0.37f), CrystalColor);
            Finish(island);
            GameObject hito = Kit(model, center, yaw, parent, Solid.None);
            hito.name = "Hito_" + name;
            return hito;
        }

        // ------------------------------------------------------------------ Narrativa

        static CameraShot Shot(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float seconds, string caption = "")
        {
            return new CameraShot { from = from, to = to, lookFrom = lookFrom, lookTo = lookTo, seconds = seconds, caption = caption };
        }

        static void BuildNarrative(Transform world)
        {
            Transform root = Group("Narrativa", world);
            ProceduralIsland despertar = GameObject.Find("Isla_Despertar").GetComponent<ProceduralIsland>();

            // Guardián en sus tres momentos.
            GameObject inicio = Guardian("guardian_inicio", Ground(despertar, -15f, 10f), 160f, root);
            GameObject terraza = Guardian("guardian_terraza", OnTerrace(30f, 12f), 210f, root);
            GameObject final = Guardian("guardian_final", UmbralCenter + new Vector3(-4f, 0f, 8f), 150f, root);
            Toggle("Guardian_a_Terraza", root, Ids.TresAlmas, new[] { terraza }, new[] { inicio }, 0f, false);
            Toggle("Guardian_al_Umbral", root, Ids.FaroEncendido, new[] { final }, new[] { terraza }, 0f, false);

            // Tizón: guía hasta el cascabel y después vuelve a su ventana.
            const float y = 8f;
            Vector3 tizonStart = TorreCenter + new Vector3(10f, 0f, 1f);
            GameObject tizon = Soul("Alma_Gato", "tizon", tizonStart, 90f, root, 2.8f);
            Configure(tizon.AddComponent<SoulGuide>(), ("startFlag", Ids.TizonSigue), ("finishedFlag", Ids.TizonDone), ("motion", tizon.GetComponent<SoulMotion>()),
                ("waypoints", new[]
                {
                    tizonStart, new Vector3(0f, y, 74f), new Vector3(13f, y, 72f), new Vector3(29f, y + 5.3f, 72f), new Vector3(32f, y + 5.3f, 75f),
                    new Vector3(32f, y + 5.3f, 82f), new Vector3(32f, y + 5.3f, 90f),
                }));
            Glimmer("cascabel", new Vector3(34f, y + 5.27f, 93f), root, Warm, Ids.TizonSigue);
            GameObject window = Soul("Alma_Gato", "tizon", TorreCenter + new Vector3(4.9f, 14.95f, 0f), 90f, root, 0.1f);
            Object.DestroyImmediate(window.GetComponent<TalkingSoul>());
            Toggle("Tizon_a_la_Ventana", root, Ids.TizonDone, new[] { window }, new[] { tizon }, 0.5f, false);

            // Restauración de cada zona y faros visibles desde la terraza.
            Wave("Restauracion_Archivo", TorreCenter + new Vector3(30f, 0f, 10f), 92f, Ids.TizonDone, root);
            Wave("Restauracion_Viento", CampanarioCenter, 150f, Ids.NoaDone, root);
            Wave("Restauracion_Bosque", ArbolCenter, 112f, Ids.AlbaDone, root);
            Wave("Restauracion_Mundo", FaroCenter + Vector3.up * 40f, 760f, Ids.FaroEncendido, root, 14f);

            GameObject torreBeam = Beam("Haz_Torre", TorreCenter + Vector3.up * 28f, 170f, 3f, Warm, root);
            GameObject campanarioBeam = Beam("Haz_Campanario", CampanarioCenter + Vector3.up * 18f, 170f, 3f, Warm, root);
            GameObject arbolBeam = Beam("Haz_Arbol", ArbolCenter + Vector3.up * 30f, 170f, 3f, Warm, root);
            Toggle("Faro_Torre", root, Ids.TizonDone, new[] { torreBeam }, null, 3f, false);
            Toggle("Faro_Campanario", root, Ids.NoaDone, new[] { campanarioBeam }, null, 3f, false);
            Toggle("Faro_Arbol", root, Ids.AlbaDone, new[] { arbolBeam }, null, 3f, false);

            // Despedidas en la terraza.
            GameObject t = Soul("Alma_Gato", "despedida_tizon", OnTerrace(140f, 5.9f), 320f, root, 2.8f);
            GameObject a = Soul("Alma_Cierva", "despedida_alba", OnTerrace(175f, 6.6f), 355f, root, 3f);
            GameObject n = Soul("Alma_Garza", "despedida_noa", OnTerrace(210f, 6.4f), 30f, root, 3f);
            Toggle("Despedidas", root, Ids.FaroEncendido, new[] { t, a, n }, null, 2f, true);

            Add<Mundo1Sequences>("Secuencias", root, ("hud", hud),
                ("introShots", new[]
                {
                    Shot(new Vector3(0f, 2.4f, -19f), new Vector3(0f, 2.8f, -23f), new Vector3(0f, 420f, -930f), new Vector3(0f, 400f, -930f), 7f, ""),
                    Shot(new Vector3(-20f, 12f, -36f), new Vector3(-6f, 8f, -30f), new Vector3(0f, 60f, 262f), new Vector3(0f, 30f, 150f), 9f, ""),
                }),
                ("guardianShots", new[] { Shot(new Vector3(-12f, 9f, 18f), new Vector3(-4f, 14f, 30f), new Vector3(0f, 62f, 262f), new Vector3(0f, 74f, 262f), 7f, "El Faro de las Huellas, apagado") }),
                ("lighthouseShots", new[]
                {
                    Shot(new Vector3(74f, 94f, 210f), new Vector3(50f, 102f, 232f), new Vector3(0f, 86f, 262f), new Vector3(0f, 80f, 262f), 7f, ""),
                    Shot(new Vector3(-30f, 40f, 40f), new Vector3(-10f, 60f, 110f), new Vector3(0f, 80f, 262f), new Vector3(0f, 70f, 262f), 10f, ""),
                    Shot(new Vector3(34f, 92f, 300f), new Vector3(24f, 98f, 330f), new Vector3(0f, 84f, 300f), new Vector3(0f, 100f, 372f), 7f, "La Escalera de Luz sube hacia el Umbral"),
                }));

            // Haz principal del faro encendido.
            GameObject lanternBeam = Beam("Haz_Faro", FaroCenter + new Vector3(0f, TerraceHeight - FaroCenter.y + 4f, 0f), 900f, 7f, Warm, root);
            Light lanternLight = PointLight("Luz_Faro", new Vector3(0f, TerraceHeight + 5f, FaroCenter.z), Warm, 60f, 9f, root);
            var sequences = Object.FindAnyObjectByType<Mundo1Sequences>();
            Set(sequences, "lanternBeam", lanternBeam);
            Set(sequences, "lanternLight", lanternLight);
        }

        static GameObject Guardian(string speaker, Vector3 position, float yaw, Transform parent)
        {
            var root = new GameObject("Guardian_" + speaker);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            GameObject body = Kit("Guardian", position, yaw, root.transform, Solid.None, null, matCharacter);
            body.name = "Cuerpo";
            Light lantern = PointLight("Luz_Farol", position + Vector3.up * 3.4f, Warm, 12f, 3f, body.transform);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.6f, 0f);
            capsule.height = 3.2f;
            capsule.radius = 0.7f;
            Configure(root.AddComponent<TalkingSoul>(), ("speakerKey", speaker), ("interactionRadius", 3.6f));
            Configure(root.AddComponent<GuardianPresence>(), ("body", body.transform), ("ring", FindChild(body.transform, "Anillo")),
                ("cage", FindChild(body.transform, "Jaula")), ("core", FindChild(body.transform, "Nucleo")), ("lantern", lantern));
            return root;
        }
    }
}
