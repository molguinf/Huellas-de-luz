using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public static partial class Mundo3
    {
        const int CapaVegetacion = 2; // Ignore Raycast: la cámara no choca con hierba ni flores

        // =====================================================================================================
        // Z01 · Atrio del Silencio (A0 · El primer eco)
        // =====================================================================================================
        public static void Z01_Atrio(Obra o)
        {
            // ---------------------------------------------------------------- terraza, vestíbulo y escalera de llegada
            var t = new Pieza("Z01_Terraza", Mapa.Atrio);
            Vector2[] atrio = Poli(-34, -24, -23, -24, -23, -46, 23, -46, 23, -24, 34, -24, 34, 20, -34, 20);
            Terraza(t, atrio, 0f, 101);
            Kit.Plataforma(t, Rect(-16, -44, 16, -26), Mapa.AtrioVestibuloY, -0.5f);
            Kit.Escalera(t, V(0, 4, -26), V(0, 0, -18), 10f, true, -0.5f);
            PretilBorde(t, Rect(-16, -44, 16, -26), 4f, new[] { Hueco(0, -26, 5.7f) }, true);
            // Pretiles del patio y de la ampliación sur (las torres).
            Kit.Pretil(t, new[] { V(-33.6f, 0, -23.6f), V(-33.6f, 0, 19.6f) }, true);
            Kit.Pretil(t, new[] { V(33.6f, 0, -23.6f), V(33.6f, 0, 19.6f) }, true);
            Kit.Pretil(t, new[] { V(-33.6f, 0, -23.6f), V(-23f, 0, -23.6f) }, true);
            Kit.Pretil(t, new[] { V(23f, 0, -23.6f), V(33.6f, 0, -23.6f) }, true);
            Kit.Pretil(t, new[] { V(-22.6f, 0, -45.6f), V(-22.6f, 0, -24f), V(-16.4f, 0, -24f) });
            Kit.Pretil(t, new[] { V(22.6f, 0, -45.6f), V(22.6f, 0, -24f), V(16.4f, 0, -24f) });
            Kit.Pretil(t, new[] { V(-22.6f, 0, -45.6f), V(22.6f, 0, -45.6f) });
            // Borde de la grieta: pretil salvo en la arcada y en el rellano de la escalera de regreso.
            Kit.Pretil(t, new[] { V(-27.4f, 0, 19.6f), V(-2.6f, 0, 19.6f) }, true);
            Kit.Pretil(t, new[] { V(2.6f, 0, 19.6f), V(33.6f, 0, 19.6f) }, true);
            o.Cerrar(t, "Escenario");

            // ---------------------------------------------------------------- Gran Arco de llegada y torres
            var arco = new Pieza("Z01_GranArco", V(0, 4, -30));
            var mArco = new Marco(V(0, 4, -30), 0f);
            Kit.ArcoMuro(arco, mArco, 30f, 26f, 3f, 12f, 13f, TipoArco.Lobulado);
            foreach (int s in new[] { -1, 1 })
            {
                Kit.Columna(arco, V(s * 7.7f, 4, -27.9f), 15f, 0.62f);
                Kit.Columna(arco, V(s * 11.6f, 4, -27.9f), 12f, 0.5f);
                Kit.Farol(arco, V(s * 7.7f, 12.5f, -27.1f), Kit.TipoFarol.Pared, V(0, 0, 1));
                Torre(arco, V(s * 19.5f, 0, -30f), 6f, 36f, 202 + s);
            }
            Kit.Relieve(arco, new Marco(V(0, 4 + Kit.Clave(TipoArco.Lobulado, 12f, 13f) + 2.4f, -31.6f), Quaternion.LookRotation(Vector3.forward)), "circulo", 1.1f, true);
            // Umbral de llegada: un anillo de luz en el suelo, donde aparece la protagonista.
            arco.Luz.Col = Kit.Cian;
            arco.Luz.Emision = 0.35f;
            arco.Luz.Eco = 1f;
            var anillo = new List<Vector2>();
            for (int i = 0; i <= 32; i++)
                anillo.Add(new Vector2(Mathf.Cos(i / 32f * Mathf.PI * 2f), Mathf.Sin(i / 32f * Mathf.PI * 2f)));
            RuinasSimbolos.Trazo(arco.Luz, new Marco(V(0, 4.015f, -37f), Quaternion.Euler(90f, 0f, 0f)), anillo, 1.7f, 0.08f, 0.02f);
            arco.Luz.Emision = 0f;
            arco.Luz.Eco = 0f;
            Kit.Pinaculo(arco, V(-13.8f, 30, -30), 6f, 1.6f);
            Kit.Pinaculo(arco, V(13.8f, 30, -30), 6f, 1.6f);
            o.Cerrar(arco, "Escenario");

            // ---------------------------------------------------------------- patio: parterres, columnatas, estatuas, faroles
            var patio = new Pieza("Z01_Patio", Mapa.Atrio);
            var veg = new Pieza("Z01_Vegetacion", Mapa.Atrio) { Capa = CapaVegetacion, Sombras = false };
            var rng = new System.Random(1201);
            foreach (int s in new[] { -1, 1 })
            {
                Vector2[] parterre = s < 0 ? Rect(-27, -14, -7, 13) : Rect(7, -14, 27, 13);
                Parterre(patio, parterre, 0f);
                Jardin(veg, Inset(parterre, 0.5f), 0.32f, 1.6f, 1210 + s, 0.4f);
                Kit.Arbol(patio, V(s * 21, 0.32f, -6), 7.5f, 1, 1220 + s, Mat.Liso, new Color(0.18f, 0.2f, 0.3f));
                Kit.Arbol(patio, V(s * 13, 0.32f, 7), 6f, 2, 1230 + s, Mat.Liso, new Color(0.2f, 0.2f, 0.32f));
                // Columnata (algunas rotas) con arquitrabe y enredaderas.
                float[] zs = { -18, -12, -6, 0, 6, 12, 18 };
                for (int i = 0; i < zs.Length; i++)
                {
                    bool rota = (s < 0 && i == 2) || (s > 0 && i == 5);
                    Kit.Columna(patio, V(s * 30, 0, zs[i]), 10f, 0.5f, rota ? 0.42f : -1f);
                    if (!rota && i + 1 < zs.Length && !((s < 0 && i + 1 == 2) || (s > 0 && i + 1 == 5)))
                    {
                        patio.Piedra.Col = Kit.PiedraAzul;
                        patio.Piedra.Caja(V(s * 30, 10.45f, zs[i] + 3f), new Vector3(1.6f, 0.9f, 6.6f));
                        patio.Piedra.Col = Kit.PiedraClara;
                        patio.Piedra.Caja(V(s * 30, 11.05f, zs[i] + 3f), new Vector3(1.9f, 0.3f, 6.9f));
                        Kit.Enredadera(veg.Follaje, V(s * 29.4f, 10f, zs[i] + 2f + (float)rng.NextDouble() * 2f), V(s * 29.4f, 4.5f + (float)rng.NextDouble() * 3f, zs[i] + 2.5f), V(-s, 0, 0), 5f, rng);
                    }
                    if (i % 2 == 0)
                        Kit.Enredadera(veg.Follaje, V(s * 30 - s * 0.55f, 9.2f, zs[i]), V(s * 30 - s * 0.55f, 1.5f, zs[i]), V(-s, 0, 0), 4f, rng);
                }
                Estatua(patio, V(s * 11.5f, 0, 16.5f), V(-s * 0.6f, 0, -1f), 2.7f, s < 0 ? Pose.Senalando : Pose.DePie, 1240 + s);
                foreach (float z in new[] { -14f, -6f, 2f, 10f })
                    Kit.Farol(patio, V(s * 4.4f, 0, z), Kit.TipoFarol.Poste, V(-s, 0, 0));
                // Columna caída en el parterre.
                patio.Piedra.Col = Kit.PiedraAzul;
                var caida = new Marco(V(s * 17, 0.62f, -11), Quaternion.Euler(0f, 70f * s, 90f));
                patio.Piedra.Torno(Vector3.zero, new[] { new Vector2(0.5f, -3f), new Vector2(0.5f, 3f) }, 16, 0f, (a, y) => 1f - 0.05f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 12f), 3f), true, caida);
            }
            Kit.Escombros(patio, V(-29, 0, -6), 3f, 8, 1251);
            Kit.Escombros(patio, V(29, 0, 12), 3f, 8, 1252);
            // Hierba en las grietas del pavimento.
            for (int i = 0; i < 70; i++)
            {
                Vector3 c = V(-30 + (float)rng.NextDouble() * 60, 0, -22 + (float)rng.NextDouble() * 40);
                if (Mathf.Abs(c.x) < 3.2f)
                    continue;
                Kit.Hierba(veg.Follaje, c, 0.3f, 6, 0.35f, rng);
            }
            o.Cerrar(patio, "Escenario");
            o.Cerrar(veg, "Vegetacion");

            // ---------------------------------------------------------------- la grieta (A0) y la escalera de regreso
            var g = new Pieza("Z01_Grieta", V(0, Mapa.GrietaFondoY, 23));
            Kit.Plataforma(g, Rect(-34, Mapa.GrietaSurZ, 34, Mapa.GrietaNorteZ), Mapa.GrietaFondoY, -14f);
            Kit.Mesa(g, Rect(-34, Mapa.GrietaSurZ, 34, Mapa.GrietaNorteZ), -13.4f, -95f, 0.1f, 3f, 131, false, false, false);
            Kit.Pretil(g, new[] { V(-33.6f, -3.5f, 20.2f), V(-33.6f, -3.5f, 25.8f) });
            Kit.Pretil(g, new[] { V(33.6f, -3.5f, 20.2f), V(33.6f, -3.5f, 25.8f) });
            // Escalera de regreso pegada al muro sur, con un muro alto que impide saltar hacia la otra orilla.
            Kit.Escalera(g, V(-19.5f, -3.5f, 21.25f), V(-28f, 0f, 21.25f), 2.3f, false, -3.6f);
            Kit.Plataforma(g, Rect(-31.6f, 20f, -27.9f, 22.4f), 0f, -3.5f);
            Kit.Muro(g, new Marco(V(-25.5f, -3.5f, 22.75f), 0f), 12.4f, 6.4f, 0.7f, true, Mat.Piedra, Kit.PiedraAzul);
            Kit.Relieve(g, new Marco(V(-25.5f, 1.4f, 22.38f), Quaternion.LookRotation(Vector3.forward)), "circulo", 0.6f);
            Kit.Escombros(g, V(0, -3.5f, 23), 2.6f, 16, 1301, 0.7f, true);
            Kit.Escombros(g, V(-9, -3.5f, 22), 2f, 6, 1302, 0.5f);
            Kit.Escombros(g, V(12, -3.5f, 24), 2f, 7, 1303, 0.6f);
            o.Cerrar(g, "Escenario");

            // ---------------------------------------------------------------- A0: la arcada recordada (presente / eco / restaurado)
            Variantes(o, "A0_ARCADA", V(0, 0, 23), Quaternion.identity, ArcadaRuina, ArcadaForma,
                "Umbral de 6 m sobre la grieta (z 20–26), tablero a y = 0, encaja con ambos bordes. Activa la colisión del eco al materializar.");
            Ancla(o, "A0_ANCLA", Mapa.A0Ancla, V(-0.55f, 0, -1f), "circulo", 1f, "Activar tras hablar con Iriel; reconstruye A0_ARCADA.");
            Habitante(o, "Iriel", Mapa.Iriel, V(0, 0, 4), Personajes.Iriel, Personajes.AccIriel, "Guardián de los recuerdos. Junto a la arcada derrumbada.");

            // Plataformas de inicio y final del umbral: anillos tallados en el suelo.
            var marcas = new Pieza("Z01_MarcasUmbral", V(0, 0, 23));
            foreach (Vector3 c in new[] { Mapa.A0Inicio, Mapa.A0Final })
            {
                marcas.Luz.Col = Kit.Cian;
                marcas.Luz.Emision = 0.25f;
                marcas.Luz.Eco = 1f;
                RuinasSimbolos.Trazo(marcas.Luz, new Marco(c + Vector3.up * 0.012f, Quaternion.Euler(90f, 0f, 0f)), anillo, 1.4f, 0.06f, 0.02f);
            }
            o.Cerrar(marcas, "Escenario");

            // ---------------------------------------------------------------- terraza norte y gran escalinata al puente
            var tn = new Pieza("Z01_TerrazaNorte", V(0, 0, 29));
            Terraza(tn, Rect(-14, 26, 14, 32), 0f, 141);
            Kit.Pretil(tn, new[] { V(-13.6f, 0, 26.4f), V(-2.6f, 0, 26.4f) }, true);
            Kit.Pretil(tn, new[] { V(2.6f, 0, 26.4f), V(13.6f, 0, 26.4f) }, true);
            Kit.Pretil(tn, new[] { V(-13.6f, 0, 26.4f), V(-13.6f, 0, 31.6f), V(-5.6f, 0, 31.6f) }, true);
            Kit.Pretil(tn, new[] { V(13.6f, 0, 26.4f), V(13.6f, 0, 31.6f), V(5.6f, 0, 31.6f) }, true);
            Kit.Farol(tn, V(-7f, 0, 30.5f), Kit.TipoFarol.Poste, V(1, 0, 0));
            Kit.Farol(tn, V(7f, 0, 30.5f), Kit.TipoFarol.Poste, V(-1, 0, 0));
            o.Cerrar(tn, "Escenario");

            var es = new Pieza("Z01_Escalinata", V(0, 6, 44));
            Kit.Escalera(es, Mapa.EscalinataA, Mapa.EscalinataRellano, 10f, true, -70f);
            Kit.Plataforma(es, Rect(-7.5f, 42.5f, 7.5f, 46.5f), 6f, -70f);
            Kit.Escalera(es, Mapa.EscalinataRellano2, Mapa.EscalinataB, 10f, true, -70f);
            Kit.Pretil(es, new[] { V(-7.1f, 6, 42.9f), V(-7.1f, 6, 46.1f) }, true);
            Kit.Pretil(es, new[] { V(7.1f, 6, 42.9f), V(7.1f, 6, 46.1f) }, true);
            foreach (int s in new[] { -1, 1 })
            {
                Pilono(es, V(s * 6.6f, 6, 44.5f), 9f, V(-s, 0, 0));
            }
            o.Cerrar(es, "Escenario");

            // ---------------------------------------------------------------- puntos para Codex
            Checkpoint(o, "CP_Z01_Entrada", Mapa.Llegada, V(0, 4, 0), "Llegada desde El Rescoldo (vestíbulo, y = 4).");
            Checkpoint(o, "CP_Z01_Patio", V(0, 0, 12f), V(0, 0, 23), "Antes de la grieta.");
            Checkpoint(o, "CP_Z01_RegresoGrieta", V(-29.7f, 0, 21.2f), V(-29.7f, 0, 10f), "Rellano de la escalera de regreso (por si cae a la grieta).");
            Checkpoint(o, "CP_Z01_Salida", Mapa.A0Final, V(0, 0, 40), "Al otro lado de la arcada.");
            PuntoInteres(o, "A0_PlataformaInicio", Mapa.A0Inicio, V(0, 0, 26), "Suelo firme antes del umbral.");
            PuntoInteres(o, "A0_PlataformaFinal", Mapa.A0Final, V(0, 0, 40), "Suelo firme después del umbral: aquí se registra A0.");
            PuntoInteres(o, "A0_PortalSalida", V(0, 0, 31.5f), V(0, 12, 60), "Pie de la gran escalinata hacia el Puente.");
            PuntoInteres(o, "Z01_Llegada", Mapa.Llegada, V(0, 4, 0), "Aparición de la protagonista (anillo de luz).");
            Camara(o, "Z01_CAM_Panorama", V(0, 7.5f, -41f), V(0, 30f, 300f), "Panorama inicial: arco, patio, puente, ciudad y Palacio al fondo.");
            Camara(o, "Z01_CAM_Patio", V(-18, 5, -16), V(0, 2, 12), "Vista del patio y de Iriel.");
            Camara(o, "A0_CAM_Observacion", V(6.5f, 2.6f, 13.5f), V(0, 1.5f, 23), "Desde el ancla: la arcada completa en el encuadre.");
            Camara(o, "A0_CAM_Lateral", V(14f, 4f, 21f), V(0, 1f, 23), "Lateral de la arcada sobre la grieta.");
            Camara(o, "Z01_CAM_Escalinata", V(9f, 8f, 28f), V(0, 10f, 58f), "La escalinata y el arco del puente.");
            Conexiones.Add(("Z01", "Atrio (grieta)", "Terraza norte / Puente", "A0", "La arcada restaurada es el paso permanente."));
            Recorridos.Add(("Atrio", new[] { Mapa.Llegada + V(0, 0, 3), V(0, 4, -27), V(0, 0, -17.5f), V(0, 0, 16), V(0, 0, 23), Mapa.A0Final, Mapa.EscalinataA, Mapa.EscalinataRellano, Mapa.EscalinataRellano2, Mapa.EscalinataB }));
            HalosYLuces(o, 2, 9f, 1.2f);
        }

        static void ArcadaRuina(Pieza p)
        {
            foreach (float z in new[] { 20.6f, 25.4f })
            {
                Kit.Losa(p, new Marco(V(0, 0, z), 0f), 4.4f, 1.2f, 0.7f);
                foreach (int s in new[] { -1, 1 })
                    Kit.Columna(p, V(s * 1.95f, 0, z < 23 ? 20.45f : 25.55f), 4.2f, 0.28f, 0.45f + (z < 23 ? 0.1f : 0f) * s, false);
            }
            Kit.Escombros(p, V(0, Mapa.GrietaFondoY, 23), 2.2f, 10, 1311, 0.8f, true);
            p.Piedra.Col = Kit.PiedraClara;
            // Un trozo de arco lobulado caído, apoyado en el fondo.
            var tmp = new Pieza("tmp", V(0, 0, 0), 0f);
            Kit.ArcoMuro(tmp, new Marco(V(0.8f, Mapa.GrietaFondoY + 0.25f, 22.4f), Quaternion.Euler(-82f, 25f, 0f)), 2.8f, 2.6f, 0.35f, 1.9f, 1.1f, TipoArco.Lobulado, true, Mat.Piedra, false);
            p.Piedra.Anadir(tmp.Piedra);
        }

        static void ArcadaForma(Pieza p)
        {
            // Tablero: de z = 19,98 a 26,02 (solapa 2 cm con cada borde), cara superior a y = 0.
            Kit.Losa(p, new Marco(V(0, 0, 23), 0f), 4.6f, 6.04f, 0.7f);
            // Arcos de apoyo bajo el tablero (desde el fondo de la grieta).
            foreach (int s in new[] { -1, 1 })
                Kit.ArcoMuro(p, new Marco(V(s * 2.15f, Mapa.GrietaFondoY, 23), Quaternion.LookRotation(V(s, 0, 0))), 6.04f, 2.8f, 0.45f, 4.2f, 0.8f, TipoArco.Apuntado, true, Mat.Piedra, false);
            // Arcadas laterales: dos vanos lobulados por lado, con balaustrada.
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { 21.49f, 24.51f })
                    Kit.ArcoMuro(p, new Marco(V(s * 2.15f, 0, z), Quaternion.LookRotation(V(s, 0, 0))), 3.02f, 4.2f, 0.35f, 2.1f, 2.2f, TipoArco.Lobulado, true, Mat.Piedra, true);
                Kit.Pretil(p, new[] { V(s * 1.9f, 0, 20.25f), V(s * 1.9f, 0, 25.75f) }, true);
            }
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(V(0, 4.38f, 23), new Vector3(4.9f, 0.36f, 6.3f));
            p.Piedra.Col = Kit.PiedraLavanda;
            p.Piedra.Caja(V(0, 4.68f, 23), new Vector3(3.6f, 0.24f, 5f));
            foreach (int sx in new[] { -1, 1 })
                foreach (float z in new[] { 20.1f, 25.9f })
                    Kit.Pinaculo(p, V(sx * 2.25f, 4.56f, z), 1.8f, 0.45f);
            Kit.Relieve(p, new Marco(V(0, 3.2f, 19.85f), Quaternion.LookRotation(Vector3.forward)), "circulo", 0.35f, true);
        }

        /// <summary>Parterre con bordillo de 0,35 m y tierra azulada a 0,32 m.</summary>
        static void Parterre(Pieza p, Vector2[] r, float y)
        {
            float x0 = r[0].x, z0 = r[0].y, x1 = r[2].x, z1 = r[2].y;
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(V((x0 + x1) * 0.5f, y + 0.18f, z0), new Vector3(x1 - x0, 0.36f, 0.4f));
            p.Piedra.Caja(V((x0 + x1) * 0.5f, y + 0.18f, z1), new Vector3(x1 - x0, 0.36f, 0.4f));
            p.Piedra.Caja(V(x0, y + 0.18f, (z0 + z1) * 0.5f), new Vector3(0.4f, 0.36f, z1 - z0));
            p.Piedra.Caja(V(x1, y + 0.18f, (z0 + z1) * 0.5f), new Vector3(0.4f, 0.36f, z1 - z0));
            p.Roca.Col = new Color(0.10f, 0.13f, 0.2f);
            p.Roca.Prisma(Inset(r, 0.2f), y, y + 0.32f, true, false);
            p.Colision.Prisma(r, y - 0.5f, y + 0.34f, true, false);
        }

        public static Vector2[] Inset(Vector2[] r, float d)
        {
            float x0 = Mathf.Min(r[0].x, r[2].x) + d, x1 = Mathf.Max(r[0].x, r[2].x) - d;
            float z0 = Mathf.Min(r[0].y, r[2].y) + d, z1 = Mathf.Max(r[0].y, r[2].y) - d;
            return Rect(x0, z0, x1, z1);
        }

        /// <summary>Torre esbelta con ventanas lobuladas, cornisas y pináculos.</summary>
        static void Torre(Pieza p, Vector3 b, float lado, float alto, int semilla, bool rota = false)
        {
            p.Piedra.Suelo = b.y;
            float h1 = alto * 0.55f, h2 = alto * 0.3f;
            for (int k = 0; k < 4; k++)
            {
                var m = new Marco(b, k * 90f).Mover(0, 0, lado * 0.5f);
                Kit.MuroVentanas(p, m, lado, h1, 0.8f, 1, 1.4f, h1 * 0.55f, h1 * 0.55f + 1.5f, TipoArco.Lobulado, Mat.Piedra, false);
                var m2 = new Marco(b + Vector3.up * h1, k * 90f).Mover(0, 0, lado * 0.42f);
                Kit.ArcoMuro(p, m2, lado * 0.84f, h2, 0.6f, lado * 0.42f, h2 * 0.55f, TipoArco.Lobulado);
            }
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(b + Vector3.up * (h1 + 0.2f), new Vector3(lado + 0.6f, 0.4f, lado + 0.6f));
            p.Piedra.Caja(b + Vector3.up * (h1 + h2 + 0.25f), new Vector3(lado * 0.84f + 0.6f, 0.5f, lado * 0.84f + 0.6f));
            p.Piedra.Caja(b + Vector3.up * (h1 * 0.5f), new Vector3(lado, h1 * 0.98f, lado) * 0.92f);
            if (!rota)
                Kit.Cupula(p, b + Vector3.up * (h1 + h2 + 0.5f), lado * 0.42f, lado * 0.75f);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Kit.Pinaculo(p, b + new Vector3(sx * lado * 0.5f, h1 + 0.4f, sz * lado * 0.5f), 3f, 0.6f);
            p.Colision.Caja(b + Vector3.up * h1 * 0.5f, new Vector3(lado, h1, lado));
            p.Piedra.Suelo = float.NaN;
        }

        /// <summary>Pilono con farol en lo alto (escalinatas, estribos).</summary>
        static void Pilono(Pieza p, Vector3 b, float alto, Vector3 hacia)
        {
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Caja(b + Vector3.up * 0.5f, new Vector3(1.5f, 1f, 1.5f));
            p.Piedra.Caja(b + Vector3.up * (alto * 0.5f), new Vector3(1.1f, alto, 1.1f));
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(b + Vector3.up * (alto + 0.15f), new Vector3(1.4f, 0.3f, 1.4f));
            Kit.Pinaculo(p, b + Vector3.up * (alto + 0.3f), 2.4f, 0.7f);
            Kit.Farol(p, b + Vector3.up * (alto - 1.2f) + hacia.normalized * 0.55f, Kit.TipoFarol.Pared, hacia);
            p.Colision.Caja(b + Vector3.up * alto * 0.5f, new Vector3(1.5f, alto, 1.5f));
        }

        // =====================================================================================================
        // Z02 · Puente Quebrado (A1 · El puente ausente)
        // =====================================================================================================
        public static void Z02_Puente(Obra o)
        {
            float y = Mapa.PuenteY;
            // ---------------------------------------------------------------- estribo sur, arco del puente, Elian
            var es = new Pieza("Z02_EstriboSur", V(0, y, 61.5f));
            Kit.Plataforma(es, Rect(-8, Mapa.EstriboSurZ0, 8, Mapa.EstriboSurZ1), y, -70f);
            Pila(es, V(0, 0, 61.5f), 18f, 11f);
            Kit.Pretil(es, new[] { V(-7.6f, y, 57.4f), V(-7.6f, y, 65.6f), V(-3.2f, y, 65.6f) }, true);
            Kit.Pretil(es, new[] { V(7.6f, y, 57.4f), V(7.6f, y, 65.6f), V(3.2f, y, 65.6f) }, true);
            Kit.Pretil(es, new[] { V(-7.6f, y, 57.4f), V(-5.6f, y, 57.4f) }, true);
            Kit.Pretil(es, new[] { V(7.6f, y, 57.4f), V(5.6f, y, 57.4f) }, true);
            Kit.ArcoMuro(es, new Marco(V(0, y, Mapa.ArcoPuenteZ), 0f), 16f, 20f, 2.4f, 7.5f, 8.5f, TipoArco.Lobulado);
            Kit.Relieve(es, new Marco(V(0, y + Kit.Clave(TipoArco.Lobulado, 7.5f, 8.5f) + 2f, Mapa.ArcoPuenteZ - 1.32f), Quaternion.LookRotation(Vector3.forward)), "puente", 0.9f, true);
            foreach (int s in new[] { -1, 1 })
            {
                Kit.Columna(es, V(s * 5.1f, y, Mapa.ArcoPuenteZ - 1.9f), 10f, 0.45f);
                Pilono(es, V(s * 6.6f, y, 64.9f), 8f, V(-s, 0, 0.3f));
            }
            o.Cerrar(es, "Escenario");
            Habitante(o, "Elian", Mapa.Elian, V(-1f, y, 57.5f), Personajes.Elian, Personajes.AccElian, "Antiguo constructor. Antes del primer tramo, mirando a quien llega.");

            // ---------------------------------------------------------------- descansos firmes sobre sus pilas
            for (int k = 0; k < 2; k++)
            {
                float z0 = Mapa.DescansoZ0[k], z1 = z0 + 6f, zc = z0 + 3f;
                var d = new Pieza($"Z02_Descanso{k + 1}", V(0, y, zc));
                Kit.Plataforma(d, Rect(-3, z0, 3, z1), y, 7.4f);
                Pila(d, V(0, 0, zc), 7.4f, 7.4f);
                foreach (int s in new[] { -1, 1 })
                {
                    Kit.Pretil(d, new[] { V(s * 2.75f, y, z0 + 0.3f), V(s * 2.75f, y, z1 - 0.3f) }, true);
                    Kit.Farol(d, V(s * 2.75f, y + 1.1f, z0 + 0.3f), Kit.TipoFarol.Pie, V(-s, 0, 0), 0.8f);
                    Kit.Farol(d, V(s * 2.75f, y + 1.1f, z1 - 0.3f), Kit.TipoFarol.Pie, V(-s, 0, 0), 0.8f);
                }
                o.Cerrar(d, "Escenario");
                Checkpoint(o, $"CP_Z02_Descanso{k + 1}", V(-0.6f, y, zc), V(0, y, z1 + 5), $"Descanso firme {k + 1} (6 × 6 m): recuperación de caídas del tramo {k + 2}.");
            }

            // ---------------------------------------------------------------- los tres tramos (presente / eco / restaurado)
            for (int k = 0; k < 3; k++)
            {
                float z0 = Mapa.TramoZ0[k], z1 = Mapa.TramoZ1[k];
                int kk = k;
                Variantes(o, $"A1_TRAMO_0{k + 1}", V(0, y, (z0 + z1) * 0.5f), Quaternion.identity,
                    p => TramoPuente(p, z0, z1, true, kk), p => TramoPuente(p, z0, z1, false, kk),
                    $"Tramo {k + 1}: z {z0}–{z1} ({z1 - z0} m), tablero 6 m a y = {y}. Encaja con los descansos.");
            }
            Ancla(o, "A1_TRAMO_01_ANCLA", V(4.4f, y, 64.6f), V(-1, 0, -0.25f), "puente", 0.8f, "Desde el estribo sur. Reconstruye A1_TRAMO_01.");
            Ancla(o, "A1_TRAMO_02_ANCLA", V(1.95f, y, 82.6f), V(-1, 0, -0.2f), "puente", 0.62f, "Desde el descanso 1. Reconstruye A1_TRAMO_02.");
            Ancla(o, "A1_TRAMO_03_ANCLA", V(1.95f, y, 100.6f), V(-1, 0, -0.2f), "puente", 0.62f, "Desde el descanso 2. Reconstruye A1_TRAMO_03.");

            // ---------------------------------------------------------------- cabeza norte, orilla, sello y puerta del barrio
            var cn = new Pieza("Z02_CabezaNorte", V(0, y, 118));
            Kit.Plataforma(cn, Rect(-8, Mapa.CabezaNorteZ0, 8, Mapa.CabezaNorteZ1), y, -70f);
            Pila(cn, V(0, 0, 118), 8f, 9f);
            Kit.Pretil(cn, new[] { V(-3.2f, y, 114.4f), V(-7.6f, y, 114.4f), V(-7.6f, y, 121.8f) }, true);
            Kit.Pretil(cn, new[] { V(3.2f, y, 114.4f), V(7.6f, y, 114.4f), V(7.6f, y, 121.8f) }, true);
            foreach (int s in new[] { -1, 1 })
                Pilono(cn, V(s * 6.6f, y, 115.2f), 8f, V(-s, 0, -0.3f));
            o.Cerrar(cn, "Escenario");

            var orilla = new Pieza("Z02_OrillaNorte", V(-6, y, 138));
            Vector2[] cabo = Poli(-29, 122, 16, 122, 19, 141, 0, 157, -31, 151);
            Cabo(orilla, cabo, y, 221);
            var vegO = new Pieza("Z02_Vegetacion", V(-6, y, 138)) { Capa = CapaVegetacion, Sombras = false };
            Jardin(vegO, cabo, y, 0.45f, 2211, 0.3f, new[] { new Vector3(0, 127.5f, 4f), new Vector3(-12, 132, 4f), new Vector3(0, 120, 3.5f), new Vector3(-22, 136, 4f) });
            Kit.Arbol(orilla, V(9, y, 140), 8f, 1, 2212, Mat.Liso, new Color(0.18f, 0.2f, 0.3f));
            Kit.Arbol(orilla, V(-14, y, 147), 6.5f, 2, 2213, Mat.Liso, new Color(0.2f, 0.2f, 0.32f));
            Kit.Escombros(orilla, V(8, y, 128), 3f, 7, 2214, 0.7f);
            PretilBorde(orilla, cabo, y, new[] { Hueco(0, 122, 9f), Hueco(-27f, 137f, 5f) }, false);
            foreach (Vector3 q in new[] { V(-4, y, 123.5f), V(4, y, 123.5f), V(-10, y, 131), V(-18, y, 134) })
                Kit.Farol(orilla, q, Kit.TipoFarol.Poste, V(0, 0, 1));
            Puerta(o, orilla, "Puerta_Barrio", Marco.Mirando(Mapa.PuertaBarrio, Mapa.RutaPuenteBarrio[1]), 4.6f, 7f, 12f, 10.5f, 1.6f, "puente", "A1 (sello de Elian)");
            o.Cerrar(orilla, "Escenario");
            o.Cerrar(vegO, "Vegetacion");

            // El sello de Elian: altar circular con el disco que estabiliza los tramos.
            var sello = new Pieza("A1_SELLO", Mapa.A1Sello) { Estatico = false };
            sello.Piedra.Col = Kit.PiedraClara;
            sello.Piedra.Torno(Mapa.A1Sello, new[] { new Vector2(1.9f, 0f), new Vector2(1.9f, 0.2f), new Vector2(1.5f, 0.3f), new Vector2(1.1f, 0.4f), new Vector2(0.95f, 0.85f), new Vector2(1.25f, 1.0f), new Vector2(1.25f, 1.12f), new Vector2(0.01f, 1.12f) }, 24);
            sello.Colision.Caja(Mapa.A1Sello + Vector3.up * 0.56f, new Vector3(2.4f, 1.12f, 2.4f));
            GameObject goS = o.Cerrar(sello, "Interactivos", false);
            var disco = new Pieza("Disco", Mapa.A1Sello + Vector3.up * 1.12f) { Estatico = false };
            disco.Luz.Col = Kit.Cian;
            disco.Luz.Emision = 0.5f;
            disco.Luz.Eco = 1f;
            RuinasSimbolos.Tallar(disco.Luz, new Marco(Mapa.A1Sello + Vector3.up * 1.13f, Quaternion.Euler(90f, 0f, 0f)), "puente", 0.75f, 0.07f, 0.03f);
            RuinasSimbolos.Trazo(disco.Luz, new Marco(Mapa.A1Sello + Vector3.up * 1.13f, Quaternion.Euler(90f, 0f, 0f)), Circulo(32), 1.08f, 0.06f, 0.03f);
            GameObject goD = o.Cerrar(disco, "Interactivos", false);
            goD.transform.SetParent(goS.transform, true);
            var pi = new GameObject("PuntoInteraccion").transform;
            pi.SetParent(goS.transform, false);
            pi.position = Mapa.A1Sello + V(0, 0, -2.4f);
            pi.rotation = Quaternion.LookRotation(Vector3.forward);
            Registrar(o, "Interactivo", "A1_SELLO", goS.transform, "Sello de Elian: estabiliza los tres tramos (restaurado) y desbloquea Puerta_Barrio. Hijo «Disco» para encender o girar.");
            Registrar(o, "Punto de interacción", "A1_SELLO/PuntoInteraccion", pi, "");
            Obra.HacerPrefab(goS, CarpetaPrefabs + "/Interactivos");

            // ---------------------------------------------------------------- senda del acantilado hacia el barrio
            var senda = new Pieza("Z02_SendaBarrio", V(-45, 18, 158));
            Kit.Camino(senda, Mapa.RutaPuenteBarrio, 5f, true, true, -70f);
            foreach (int i in new[] { 1, 3 })
            {
                Vector3 q = Mapa.RutaPuenteBarrio[i];
                Kit.Farol(senda, q + V(2.2f, 0, -1.2f), Kit.TipoFarol.Pie, V(-1, 0, 0), 0.9f);
            }
            o.Cerrar(senda, "Escenario");

            // ---------------------------------------------------------------- puntos para Codex
            Checkpoint(o, "CP_Z02_EstriboSur", V(-0.5f, y, 64f), V(0, y, 80), "Antes del tramo 1: recuperación de caídas del tramo 1.");
            Checkpoint(o, "CP_Z02_CabezaNorte", V(0, y, 118.5f), V(0, y, 127), "Al cruzar el tramo 3.");
            Checkpoint(o, "CP_Z02_Salida", V(-20.5f, y, 134.5f), V(-31, y, 141.5f), "Tras el sello, ante la Puerta_Barrio.");
            Camara(o, "A1_CAM_Acceso", V(1.5f, y + 3.2f, 62.2f), V(0, y, 110), "Desde el estribo: el extremo opuesto y los tres anclajes a la vista.");
            Camara(o, "A1_CAM_LateralOeste", V(-34, y + 8, 90), V(0, y - 2, 90), "Vista lateral del puente y los tramos.");
            Camara(o, "A1_CAM_LateralEste", V(34, y + 6, 96), V(0, y - 2, 92), "Vista lateral (este).");
            for (int k = 0; k < 3; k++)
                Camara(o, $"A1_CAM_Tramo0{k + 1}", V(-1.5f, y + 2.6f, Mapa.TramoZ0[k] - 3.2f), V(0, y, Mapa.TramoZ1[k] + 1), $"Encuadre del tramo {k + 1} desde su suelo firme.");
            Camara(o, "A1_CAM_Sello", V(5f, y + 3f, 121f), Mapa.A1Sello + V(0, 1, 0), "El sello con los tramos detrás.");
            Conexiones.Add(("Z02", "Atrio (escalinata)", "Estribo sur", "A0", "Arco del puente; Elian espera aquí."));
            Conexiones.Add(("Z02", "Estribo sur", "Cabeza norte", "A1 (eco de cada tramo)", "Orden físico 1 → 2 → 3 desde suelo firme; tramos de 12 m."));
            Conexiones.Add(("Z02", "Orilla norte", "Barrio", "A1 (sello)", "Puerta_Barrio; senda del acantilado (+12 → +25)."));
            Recorridos.Add(("Puente", new[] { V(0, y, 58), V(0, y, 63.5f), V(0, y, 81), V(0, y, 99), V(0, y, 118), V(-8, y, 126), Mapa.PuertaBarrio }));
            Recorridos.Add(("Senda al barrio", Mapa.RutaPuenteBarrio));
            HalosYLuces(o, 2, 9f, 1.2f);
        }

        /// <summary>Pila maciza bajo un estribo o descanso, con contrafuertes, hasta el mar de niebla.</summary>
        static void Pila(Pieza p, Vector3 c, float yTop, float lado)
        {
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Suelo = float.NaN;
            p.Piedra.CajaMinMax(V(c.x - lado * 0.5f - 0.3f, -75f, c.z - lado * 0.5f - 0.3f), V(c.x + lado * 0.5f + 0.3f, yTop - 0.4f, c.z + lado * 0.5f + 0.3f), false);
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.CajaMinMax(V(c.x - lado * 0.5f - 0.5f, yTop - 0.45f, c.z - lado * 0.5f - 0.5f), V(c.x + lado * 0.5f + 0.5f, yTop, c.z + lado * 0.5f + 0.5f));
            p.Piedra.Col = Kit.PiedraAzul;
            foreach (int s in new[] { -1, 1 })
            {
                // Tajamar (contrafuerte en punta) a cada lado.
                Vector3 b = V(c.x + s * (lado * 0.5f + 0.3f), -75f, c.z);
                var poli = new[] { new Vector2(0, -lado * 0.35f), new Vector2(s * 2.4f, 0), new Vector2(0, lado * 0.35f) };
                var abs = new Vector2[3];
                for (int i = 0; i < 3; i++)
                    abs[i] = new Vector2(b.x + poli[i].x, b.z + poli[i].y);
                p.Piedra.Prisma(abs, -75f, yTop - 3f, true, false);
            }
        }

        static List<Vector2> Circulo(int n)
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= n; i++)
                l.Add(new Vector2(Mathf.Cos(i / (float)n * Mathf.PI * 2f), Mathf.Sin(i / (float)n * Mathf.PI * 2f)));
            return l;
        }

        /// <summary>Un tramo del puente: arco de medio punto rebajado, tímpanos, tablero y pretiles; o sus restos.</summary>
        static void TramoPuente(Pieza p, float z0, float z1, bool ruina, int k)
        {
            float y = Mapa.PuenteY;
            float luz = z1 - z0, zc = (z0 + z1) * 0.5f;
            float arranque = y - 7f, flecha = 4.4f, rosca = 1.2f, bajoTablero = y - 1.2f;
            float R = (luz * luz * 0.25f + flecha * flecha) / (2f * flecha);
            float cy = arranque + flecha - R;
            float a0 = Mathf.Asin((luz * 0.5f) / R);
            int n = 18;
            var arcoPts = new List<Vector3>();
            var arriba = new List<Vector3>();
            float desde = ruina ? 0f : 0f, hasta = 1f;
            for (int i = 0; i <= n; i++)
            {
                float t = Mathf.Lerp(desde, hasta, i / (float)n);
                float a = Mathf.Lerp(-a0, a0, t);
                arcoPts.Add(V(0, cy + Mathf.Cos(a) * R, zc + Mathf.Sin(a) * R));
                arriba.Add(V(0, Mathf.Cos(a), Mathf.Sin(a)));
            }
            var perfil = new[] { new Vector2(-2.8f, 0f), new Vector2(2.8f, 0f), new Vector2(2.8f, rosca), new Vector2(-2.8f, rosca) };
            p.Piedra.Col = Kit.PiedraClara;
            if (!ruina)
            {
                p.Piedra.Barrido(perfil, arcoPts, arriba, true, true);
                // Tímpanos a cada lado: entre el trasdós del arco y el tablero.
                foreach (int s in new[] { -1, 1 })
                {
                    var poli = new List<Vector2> { new Vector2(-luz * 0.5f, bajoTablero) };
                    for (int i = 0; i <= n; i++)
                    {
                        Vector3 q = arcoPts[i] + arriba[i] * rosca;
                        poli.Add(new Vector2(q.z - zc, Mathf.Min(q.y, bajoTablero - 0.05f)));
                    }
                    poli.Add(new Vector2(luz * 0.5f, bajoTablero));
                    p.Piedra.Col = Kit.PiedraAzul;
                    Kit.ExtruirXY(p.Piedra, new Marco(V(0, 0, zc), Quaternion.Euler(0f, -90f, 0f)), poli, s < 0 ? 2.4f : -3.0f, s < 0 ? 3.0f : -2.4f);
                }
                // Tablero (de z0 - 0,02 a z1 + 0,02) con la cara superior a y.
                Kit.Losa(p, new Marco(V(0, y, zc), 0f), Mapa.AnchoTablero, luz + 0.04f, 1.2f);
                p.Piedra.Col = Kit.PiedraClara;
                p.Piedra.Caja(V(0, y - 1.3f, zc), new Vector3(Mapa.AnchoTablero + 0.5f, 0.3f, luz));
                foreach (int s in new[] { -1, 1 })
                    Kit.Pretil(p, new[] { V(s * 2.75f, y, z0 + 0.05f), V(s * 2.75f, y, z1 - 0.05f) }, true);
                Kit.Relieve(p, new Marco(V(-3.12f, y - 3.4f, zc), Quaternion.LookRotation(Vector3.right)), "puente", 0.55f, true, (k + 1).ToString());
                Kit.Relieve(p, new Marco(V(3.12f, y - 3.4f, zc), Quaternion.LookRotation(Vector3.left)), "puente", 0.55f, true, (k + 1).ToString());
                return;
            }
            // Ruina: solo los arranques del arco y de los tímpanos, por debajo del tablero, con el borde quebrado.
            foreach (int lado in new[] { 0, 1 })
            {
                var pts = new List<Vector3>();
                var up = new List<Vector3>();
                for (int i = 0; i <= 4; i++)
                {
                    int idx = lado == 0 ? i : n - 4 + i;
                    pts.Add(arcoPts[idx]);
                    up.Add(arriba[idx]);
                }
                p.Piedra.Col = Kit.PiedraClara;
                p.Piedra.Barrido(perfil, pts, up, true, true);
                float zs = lado == 0 ? z0 : z1;
                float sig = lado == 0 ? 1f : -1f;
                p.Piedra.Col = Kit.PiedraAzul;
                foreach (int s in new[] { -1, 1 })
                {
                    var poli = new List<Vector2>
                    {
                        new Vector2(zs - zc, arranque - 0.2f), new Vector2(zs - zc + sig * 2.6f, arranque + 1.4f),
                        new Vector2(zs - zc + sig * 2.1f, bajoTablero - 1.9f), new Vector2(zs - zc + sig * 1.2f, bajoTablero - 1.1f),
                        new Vector2(zs - zc + sig * 0.5f, bajoTablero - 1.6f), new Vector2(zs - zc, bajoTablero - 0.9f),
                    };
                    if (Malla.Area(poli) < 0) poli.Reverse();
                    Kit.ExtruirXY(p.Piedra, new Marco(V(0, 0, zc), Quaternion.Euler(0f, -90f, 0f)), poli, s < 0 ? 2.4f : -3.0f, s < 0 ? 3.0f : -2.4f);
                }
            }
        }
    }
}
