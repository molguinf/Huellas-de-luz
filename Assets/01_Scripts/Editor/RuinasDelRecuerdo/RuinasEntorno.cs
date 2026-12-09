using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>
    /// Entorno lejano de las Ruinas: anillo de montañas, agujas de roca con ruinas (siluetas a media distancia),
    /// mar de niebla del abismo, bancos de niebla en los valles entre zonas, haces de luz blanca y motas flotantes.
    /// Nada de esto es superficie de juego: sin colisión.
    /// </summary>
    public static partial class Mundo3
    {
        static readonly Vector3 CentroMundo = new Vector3(0f, 0f, 360f);

        public static void Z00_Entorno(Obra o)
        {
            Montanas(o);
            Agujas(o);
            Nieblas(o);
            Haces(o);
            Motas(o);
        }

        // ------------------------------------------------------------------ montañas

        static void Montanas(Obra o)
        {
            var p = new Pieza("Entorno_Montanas", CentroMundo) { Sombras = false };
            var rng = new System.Random(303);
            Malla m = p[Mat.Montana];
            // Anillo exterior: crestas altas y pálidas. Más bajas al norte, por detrás de la Puerta, para que la luz entre.
            int n = 18;
            for (int i = 0; i < n; i++)
            {
                float a = (i + (float)rng.NextDouble() * 0.5f) / n * Mathf.PI * 2f;
                float r = 1250f + (float)rng.NextDouble() * 450f;
                Vector3 c = CentroMundo + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                float norte = Mathf.Clamp01(Mathf.Cos(a));
                float alto = Mathf.Lerp(330f, 560f, (float)rng.NextDouble()) * Mathf.Lerp(1f, 0.6f, norte);
                float radio = 260f + (float)rng.NextDouble() * 220f;
                Kit.Montana(m, c, radio, alto, 900 + i * 17, -160f);
                // Pico secundario desplazado: macizos con collados en vez de conos sueltos.
                float b = a + ((i & 1) == 0 ? 0.09f : -0.09f);
                Vector3 c2 = CentroMundo + new Vector3(Mathf.Sin(b) * (r - 60f), 0f, Mathf.Cos(b) * (r - 60f));
                Kit.Montana(m, c2, radio * 0.62f, alto * (0.55f + 0.2f * (float)rng.NextDouble()), 1300 + i * 23, -160f);
            }
            // Anillo medio: estribaciones más oscuras que dan escala a los barrancos.
            n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f + (float)rng.NextDouble() * 0.4f) / n * Mathf.PI * 2f;
                float r = 820f + (float)rng.NextDouble() * 220f;
                Vector3 c = CentroMundo + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                Kit.Montana(m, c, 170f + (float)rng.NextDouble() * 110f, 140f + (float)rng.NextDouble() * 150f, 1700 + i * 31, -160f);
            }
            o.Cerrar(p, "Escenario");
        }

        // ------------------------------------------------------------------ agujas de roca con ruinas

        static void Agujas(Obra o)
        {
            // (x, z, cota de la cima, radio): fuera de las rutas, rodeando la ciudad.
            var agujas = new (float x, float z, float y, float r)[]
            {
                (-330f, 60f, 28f, 26f), (-300f, 300f, 46f, 22f), (-340f, 520f, 80f, 30f), (-280f, 760f, 112f, 24f),
                (300f, 80f, 20f, 24f), (330f, 330f, 56f, 28f), (290f, 600f, 92f, 22f), (250f, 840f, 128f, 26f),
                (-150f, -170f, 8f, 20f), (140f, -160f, 14f, 22f), (-90f, 880f, 150f, 22f), (110f, 900f, 140f, 20f),
                (-220f, 120f, 18f, 14f), (220f, 200f, 34f, 14f), (-230f, 640f, 96f, 15f), (200f, 700f, 104f, 16f),
            };
            var p = new Pieza("Entorno_Agujas", CentroMundo) { Sombras = false };
            int k = 0;
            foreach (var a in agujas)
            {
                var rng = new System.Random(500 + k);
                int lados = 7 + rng.Next(3);
                var poli = new List<Vector2>();
                for (int i = 0; i < lados; i++)
                {
                    float ang = i / (float)lados * Mathf.PI * 2f;
                    float rr = a.r * (0.75f + (float)rng.NextDouble() * 0.4f);
                    poli.Add(new Vector2(a.x + Mathf.Cos(ang) * rr, a.z + Mathf.Sin(ang) * rr));
                }
                // El pie se pierde en el mar de niebla: no hace falta bajar más de −60.
                Kit.Mesa(p, poli, a.y, -60f, 0.12f, 5f, 600 + k, false, false, true);
                // Ruinas en la cima: un muro roto, columnas y a veces un arco en pie.
                var m = new Marco(new Vector3(a.x, a.y, a.z), (float)rng.NextDouble() * 360f);
                Kit.MuroRoto(p, m.Mover(0f, 0f, a.r * 0.25f), a.r * 0.9f, 9f + (float)rng.NextDouble() * 6f, 2f, 1.4f, 700 + k, false);
                Kit.Columna(p, m.P(a.r * 0.3f, 0f, -a.r * 0.2f), 9f + (float)rng.NextDouble() * 4f, 0.9f, -1f, false);
                if (k % 3 == 0)
                    Kit.ArcoMuro(p, m.Mover(0f, 0f, -a.r * 0.45f), 9f, 13f, 1.6f, 4.5f, 7f, TipoArco.Lobulado, true, Mat.Piedra, false);
                k++;
            }
            // Siluetas lejanas: nada de colisión (las columnas la añaden por defecto).
            p.Colision.V.Clear();
            p.Colision.C.Clear();
            p.Colision.U0.Clear();
            p.Colision.U1.Clear();
            p.Colision.T.Clear();
            o.Cerrar(p, "Escenario");
        }

        // ------------------------------------------------------------------ niebla

        static void Nieblas(Obra o)
        {
            // Mar de niebla del abismo: dos capas enormes y suaves.
            var mar = new Pieza("Entorno_MarDeNiebla", CentroMundo) { Estatico = true, Sombras = false };
            CapaNiebla(mar[Mat.Velo], new Vector3(0f, -14f, 360f), 2000f, 2200f, 0.85f);
            o.Cerrar(mar, "Atmosfera");

            // Bancos de niebla en los valles: abrazan los pies de los muros sin tapar las rutas (siempre por debajo).
            var bancos = new Pieza("Entorno_BancosDeNiebla", CentroMundo) { Sombras = false };
            var lista = new (Vector3 c, float ancho, float largo, float fuerza)[]
            {
                (new Vector3(0f, -1f, 88f), 150f, 64f, 0.9f),       // abismo bajo el Puente Quebrado
                (new Vector3(-55f, 6f, 160f), 110f, 70f, 0.7f),     // barranco Puente → Barrio
                (new Vector3(-110f, 12f, 225f), 150f, 140f, 0.55f), // bajo la terraza del Barrio
                (new Vector3(110f, 40f, 300f), 70f, 290f, 0.6f),    // valle del Acueducto, entre las pilas
                (new Vector3(55f, 34f, 360f), 60f, 90f, 0.5f),      // barranco Plaza → Acueducto
                (new Vector3(-62f, 38f, 410f), 80f, 70f, 0.55f),    // barranco Plaza → Archivo
                (new Vector3(-110f, 50f, 515f), 80f, 50f, 0.5f),    // bajo el mirador del Archivo
                (new Vector3(70f, 50f, 545f), 90f, 70f, 0.5f),      // barranco Jardines → Palacio
                (new Vector3(0f, 82f, 665f), 90f, 80f, 0.6f),       // bajo la Escalera Final
                (new Vector3(0f, 108f, 775f), 260f, 90f, 0.7f),     // más allá de la Puerta del Perdón
            };
            foreach (var b in lista)
                CapaNiebla(bancos[Mat.Velo], b.c, b.ancho, b.largo, b.fuerza);
            o.Cerrar(bancos, "Atmosfera");
        }

        /// <summary>Plano horizontal de niebla con uv 0–1 (el sombreador desvanece los bordes y el corte con la geometría).</summary>
        static void CapaNiebla(Malla v, Vector3 c, float ancho, float largo, float fuerza)
        {
            Color g = v.Col;
            v.Col = new Color(1f, 1f, 1f, fuerza);
            float x = ancho * 0.5f, z = largo * 0.5f;
            v.Quad(c + new Vector3(-x, 0f, -z), c + new Vector3(x, 0f, -z), c + new Vector3(x, 0f, z), c + new Vector3(-x, 0f, z), Vector3.up,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            v.Col = g;
        }

        // ------------------------------------------------------------------ haces de luz

        static void Haces(Obra o)
        {
            var p = new Pieza("Entorno_HacesDeLuz", CentroMundo) { Sombras = false };
            Malla v = p[Mat.Rayo];
            // (punto que ilumina, largo, ancho): grandes haces que cruzan los barrancos hacia las zonas abiertas.
            var haces = new (Vector3 objetivo, float largo, float ancho)[]
            {
                (new Vector3(-10f, 4f, 60f), 160f, 16f),      // sobre el Puente, visto desde el Atrio
                (new Vector3(30f, 0f, 100f), 140f, 10f),
                (new Vector3(-120f, 25f, 230f), 150f, 14f),   // Barrio
                (new Vector3(110f, 50f, 250f), 170f, 12f),    // entre los arcos del Acueducto
                (new Vector3(5f, 48f, 345f), 160f, 18f),      // Plaza de los Relojes
                (new Vector3(115f, 70f, 470f), 150f, 16f),    // Jardines
                (new Vector3(-30f, 90f, 540f), 170f, 12f),    // barranco ante el Palacio
                (new Vector3(0f, 130f, 735f), 200f, 22f),     // la Puerta del Perdón
            };
            foreach (var h in haces)
            {
                Vector3 origen = h.objetivo + Mapa.HaciaLaLuz * h.largo * 0.7f;
                Rayo(v, origen, h.largo, h.ancho);
            }
            o.Cerrar(p, "Atmosfera");
        }

        // ------------------------------------------------------------------ motas flotantes

        static void Motas(Obra o)
        {
            var zonas = new (string nombre, Vector3 c, Vector3 tam, Color a, Color b)[]
            {
                ("Motas_Atrio", Mapa.Atrio + new Vector3(0f, 6f, 0f), new Vector3(60f, 14f, 70f), Kit.Cian, Kit.Blanco),
                ("Motas_Puente", Mapa.Puente + new Vector3(0f, 2f, -10f), new Vector3(40f, 18f, 70f), Kit.Cian, Kit.Blanco),
                ("Motas_Barrio", Mapa.Barrio + new Vector3(0f, 6f, 0f), new Vector3(90f, 14f, 90f), Kit.Cian, Kit.Malva),
                ("Motas_Acueducto", Mapa.Acueducto + new Vector3(0f, 2f, 20f), new Vector3(30f, 14f, 240f), Kit.Cian, Kit.Blanco),
                ("Motas_Plaza", Mapa.Plaza + new Vector3(0f, 8f, 0f), new Vector3(90f, 16f, 90f), Kit.Blanco, Kit.Cian),
                ("Motas_Archivo", Mapa.Archivo + new Vector3(0f, 10f, 5f), new Vector3(46f, 20f, 56f), Kit.Blanco, Kit.Cian),
                ("Motas_Jardines", Mapa.Jardines + new Vector3(0f, 4f, 0f), new Vector3(80f, 20f, 100f), Kit.Malva, Kit.Blanco),
                ("Motas_Palacio", Mapa.Palacio + new Vector3(0f, 10f, 10f), new Vector3(60f, 24f, 90f), Kit.Blanco, Kit.Cian),
                ("Motas_Puerta", Mapa.Puerta + new Vector3(0f, 10f, 10f), new Vector3(70f, 26f, 60f), Kit.Blanco, Kit.Blanco),
            };
            foreach (var z in zonas)
            {
                var go = new GameObject(z.nombre);
                go.transform.SetParent(o.Grupo("Atmosfera/Motas"), false);
                go.transform.position = z.c;
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.playOnAwake = true;
                main.loop = true;
                main.prewarm = true;
                main.duration = 10f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 15f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
                main.startColor = new ParticleSystem.MinMaxGradient(z.a, z.b);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.gravityModifier = -0.004f;
                main.maxParticles = 220;
                var em = ps.emission;
                em.rateOverTime = 16f;
                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.scale = z.tam;
                var ruido = ps.noise;
                ruido.enabled = true;
                ruido.strength = 0.25f;
                ruido.frequency = 0.15f;
                ruido.quality = ParticleSystemNoiseQuality.Low;
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
                col.color = grad;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = MatParticula;
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.maxParticleSize = 0.05f;
                Registrar(o, "Atmósfera", z.nombre, go.transform, "Motas de luz (partículas, siempre activas).");
            }
        }
    }
}
