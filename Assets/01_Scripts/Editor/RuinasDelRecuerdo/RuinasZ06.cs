using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public static partial class Mundo3
    {
        // Medidas interiores del Archivo (muros de 1,4 m centrados en los bordes del Mapa).
        const float ArX0 = -133.6f, ArX1 = -86.4f, ArZ0 = 441.2f, ArZ1 = 498.6f;
        const float ColO = -119.3f, ColE = -100.7f, AleroY = 87f, CumbreY = 96f;

        // =====================================================================================================
        // Z06 · Archivo de los Recuerdos (A4 · las páginas perdidas)
        // Nave central con dos naves laterales; galería a +73 en U (oeste, norte, este) con dos escaleras; tres
        // nichos (nube: planta baja oeste; puerta: galería este; casa vacía: ábside norte), atril central con tres
        // ranuras I–III, puerta exterior (A3) y puerta al Palacio en la galería norte (A3 + A4).
        // =====================================================================================================
        public static void Z06_Archivo(Obra o)
        {
            float y = Mapa.ArchivoY, yg = Mapa.GaleriaY;
            // ---------------------------------------------------------------- terrazas: patio de entrada y mirador norte
            var t = new Pieza("Z06_Terraza", Mapa.Archivo);
            Vector2[] ter = Rect(-140, 424, -74, 503);
            Terraza(t, ter, y, 601, 12f);
            PretilBorde(t, ter, y, new[] { Hueco(-74, 429.2f, 3.4f) }, true);
            var tn = new Pieza("Z06_MiradorNorte", V(-110, yg, 504));
            Vector2[] norte = Rect(-118, 500, -102, 510);
            Terraza(tn, norte, yg, 602, 8f);
            PretilBorde(tn, norte, yg, new[] { Hueco(-110, 500, 3.2f), Hueco(-106.4f, 510, 3.2f) }, true);
            o.Cerrar(tn, "Escenario");
            // Patio: calle clara desde la ruta hasta la puerta, faroles, árboles y estatuas.
            Calle(t, new[] { V(-76, y, 430.5f), V(-96, y, 433.5f), V(-110, y, 436.6f) }, 3.6f);
            Kit.Farol(t, V(-92, y, 430.6f), Kit.TipoFarol.Poste, V(0, 0, 1));
            Kit.Farol(t, V(-100, y, 437.6f), Kit.TipoFarol.Poste, V(0, 0, -1));
            Kit.Farol(t, V(-118, y, 434.5f), Kit.TipoFarol.Poste, V(1, 0, 0));
            Kit.Arbol(t, V(-130, y, 431), 7.5f, 1, 611, Mat.Liso, new Color(0.18f, 0.2f, 0.3f));
            Kit.Arbol(t, V(-80, y, 440), 6.5f, 2, 612, Mat.Liso, new Color(0.2f, 0.2f, 0.32f));
            Estatua(t, V(-121, y, 434.5f), V(0.3f, 0, -1), 2.6f, Pose.Leyendo, 613);
            o.Cerrar(t, "Escenario");
            var vegT = new Pieza("Z06_Vegetacion", Mapa.Archivo) { Capa = CapaVegetacion, Sombras = false };
            Jardin(vegT, Rect(-138, 426, -122, 438), y, 0.5f, 614, 0.35f, new[] { new Vector3(-130, 431, 1.2f) });
            Jardin(vegT, Rect(-90, 438, -76, 448), y, 0.5f, 615, 0.35f, new[] { new Vector3(-80, 440, 1.2f) });
            Jardin(vegT, Rect(-138, 500.6f, -120, 502.3f), y, 0.8f, 616, 0.3f);
            o.Cerrar(vegT, "Vegetacion");

            // ---------------------------------------------------------------- muros exteriores, cubierta y puertas
            var ed = new Pieza("Z06_Edificio", V(-110, y, 470));
            ed.Piedra.Suelo = y;
            // Oeste y este: planta baja maciza (estanterías dentro), alto con ventanales; contrafuertes por fuera.
            foreach (int s in new[] { -1, 1 })
            {
                float x = s < 0 ? -134.3f : -85.7f;
                var m = new Marco(V(x, y, 469.9f), Quaternion.LookRotation(V(s, 0, 0)));
                Kit.Muro(ed, m, 59.8f, yg - y, 1.4f, true, Mat.Piedra, Kit.PiedraAzul, false);
                Kit.MuroVentanas(ed, m.Mover(0, yg - y, 0), 59.8f, AleroY - yg, 1.4f, 6, 2.4f, 2.2f, 6.0f, TipoArco.Lobulado);
                for (int k = 0; k <= 6; k++)
                {
                    float z = 440.5f + k * 9.8f;
                    var b = new Vector2(x + s * 0.7f, z);
                    ed.Piedra.Col = Kit.PiedraAzul;
                    ed.Piedra.Prisma(new[] { new Vector2(b.x, z - 0.9f), new Vector2(b.x + s * 2.2f, z - 0.6f), new Vector2(b.x + s * 2.2f, z + 0.6f), new Vector2(b.x, z + 0.9f) }, y, AleroY - 3f, true, false);
                    Kit.Pinaculo(ed, V(b.x + s * 1.1f, AleroY - 3f, z), 4.5f, 1f);
                }
                ed.Piedra.Col = Kit.PiedraClara;
                ed.Piedra.CajaMinMax(V(Mathf.Min(x - 1.1f, x + 1.1f), AleroY, 439.6f), V(Mathf.Max(x - 1.1f, x + 1.1f), AleroY + 0.5f, 500.4f));
            }
            // Norte (bajo la galería, el ábside del nicho 3) y sur (fachada con la puerta del patio).
            Kit.Muro(ed, new Marco(V(-110, y, 499.3f), 0f), 50.2f, yg - y, 1.4f, true, Mat.Piedra, Kit.PiedraAzul, false);
            Puerta(o, ed, "A4_PUERTA_PALACIO", Marco.Mirando(V(-110, yg, 499.3f), V(-110, yg, 507f)), 4.4f, 7f, 50.2f, AleroY - yg, 1.4f, "pagina", "A3 + A4 (atril central). Sale al mirador norte y a la ruta del Palacio.");
            Puerta(o, ed, "A3_PUERTA_ARCHIVO", Marco.Mirando(V(-110, y, 440.5f), V(-110, y, 450f)), 5f, 8f, 50.2f, AleroY - y, 1.4f, "hoja", "A3 (fuente del jardín): interior del Archivo.");
            foreach (float z in new[] { 440.5f, 499.3f })
            {
                // Hastial con rosetón.
                var tri = new List<Vector2> { new Vector2(-25.1f, 0), new Vector2(25.1f, 0), new Vector2(0, CumbreY - AleroY) };
                ed.Piedra.Col = Kit.PiedraAzul;
                Kit.ExtruirXY(ed.Piedra, new Marco(V(-110, AleroY + 0.5f, z), 0f), tri, -0.7f, 0.7f);
                Kit.Relieve(ed, new Marco(V(-110, AleroY + 3.6f, z < 470 ? z - 0.72f : z + 0.72f), Quaternion.LookRotation(z < 470 ? Vector3.forward : Vector3.back)), "pagina", 1.3f, true);
            }
            // Cubierta a dos aguas sobre cerchas, con huecos derrumbados por donde entra la luz.
            var techoRoto = new HashSet<int> { 3, 7, 12 };
            for (int k = 0; k < 15; k++)
            {
                float z0 = 440f + k * 4f, z1 = z0 + 4f;
                foreach (int s in new[] { -1, 1 })
                {
                    if (techoRoto.Contains(k) && s < 0 || (k == 9 && s > 0))
                        continue;
                    Vector3 alero = V(-110 + s * 25.6f, AleroY + 0.5f, (z0 + z1) * 0.5f), cumbre = V(-110, CumbreY + 0.5f, (z0 + z1) * 0.5f);
                    Vector3 c = (alero + cumbre) * 0.5f;
                    ed.Piedra.Col = new Color(0.30f, 0.29f, 0.43f);
                    ed.Piedra.Caja(c, (cumbre - alero) * 0.5f, Vector3.Cross((cumbre - alero).normalized, Vector3.forward) * -s * 0.22f, V(0, 0, 2.02f));
                }
            }
            ed.Liso.Col = Kit.Madera;
            for (int k = 0; k <= 10; k++)
            {
                float z = 442f + k * 5.6f;
                ed.Liso.Caja(V(-110, AleroY + 0.2f, z), new Vector3(49f, 0.45f, 0.4f));
                foreach (int s in new[] { -1, 1 })
                    ed.Liso.Tubo(new[] { V(-110 + s * 24.5f, AleroY + 0.4f, z), V(-110, CumbreY - 0.1f, z) }, 0.22f, 4);
                ed.Liso.Tubo(new[] { V(-110, AleroY + 0.4f, z), V(-110, CumbreY - 0.1f, z) }, 0.18f, 4);
            }
            ed.Piedra.Suelo = float.NaN;
            o.Cerrar(ed, "Escenario");

            // ---------------------------------------------------------------- columnas, galería en U y escaleras
            var nave = new Pieza("Z06_Nave", V(-110, yg, 470));
            for (float z = 446f; z <= 494f; z += 6f)
                foreach (float x in new[] { ColO, ColE })
                {
                    Kit.Columna(nave, V(x, y, z), yg - y - 0.8f, 0.5f);
                    Kit.Columna(nave, V(x, yg, z), 11.2f, 0.42f);
                    if (z < 494f)
                    {
                        nave.Piedra.Col = Kit.PiedraClara;
                        nave.Piedra.CajaMinMax(V(x - 0.4f, yg + 11.2f, z), V(x + 0.4f, yg + 12.1f, z + 6f));
                    }
                }
            // Vigas bajo el borde de la galería.
            nave.Piedra.Col = Kit.PiedraAzul;
            nave.Piedra.CajaMinMax(V(-120f, yg - 0.8f, 446f), V(ColO + 0.4f, yg - 0.6f, 494f));
            nave.Piedra.CajaMinMax(V(ColE - 0.4f, yg - 0.8f, 446f), V(-100f, yg - 0.6f, 494f));
            nave.Piedra.CajaMinMax(V(ColO, yg - 0.8f, 493f), V(ColE, yg - 0.6f, 493.8f));
            Vector2[] galeria = Poli(ArX0, 458, -120, 458, -120, 493, -100, 493, -100, 458, ArX1, 458, ArX1, ArZ1, ArX0, ArZ1);
            Kit.Plataforma(nave, galeria, yg, yg - 0.8f);
            var bal = new[]
            {
                V(-120.35f, yg, 458.35f), V(-120.35f, yg, 492.65f), V(-99.65f, yg, 492.65f), V(-99.65f, yg, 458.35f),
            };
            Kit.Pretil(nave, bal, true);
            Kit.Pretil(nave, new[] { V(ArX0 + 0.35f, yg, 458.35f), V(-128.9f, yg, 458.35f) }, true);
            Kit.Pretil(nave, new[] { V(-125.1f, yg, 458.35f), V(-120.35f, yg, 458.35f) }, true);
            Kit.Pretil(nave, new[] { V(-99.65f, yg, 458.35f), V(-94.9f, yg, 458.35f) }, true);
            Kit.Pretil(nave, new[] { V(-91.1f, yg, 458.35f), V(ArX1 - 0.35f, yg, 458.35f) }, true);
            foreach (float x in new[] { -127f, -93f })
                Kit.Escalera(nave, V(x, y, 444f), V(x, yg, 458f), 3f, true, y);
            for (float z = 462f; z < 492f; z += 10f)
            {
                Kit.Farol(nave, V(-120.35f, yg + 1.1f, z), Kit.TipoFarol.Pie, V(1, 0, 0), 0.8f);
                Kit.Farol(nave, V(-99.65f, yg + 1.1f, z + 5f), Kit.TipoFarol.Pie, V(-1, 0, 0), 0.8f);
            }
            foreach (float z in new[] { 449f, 467f, 485f })
            {
                Kit.Farol(nave, V(ColO + 0.62f, y + 4.6f, z), Kit.TipoFarol.Pared, V(1, 0, 0));
                Kit.Farol(nave, V(ColE - 0.62f, y + 4.6f, z), Kit.TipoFarol.Pared, V(-1, 0, 0));
            }
            o.Cerrar(nave, "Escenario");

            // ---------------------------------------------------------------- estanterías (colisión simple por tramo)
            var est = new Pieza("Z06_Estanterias", V(-110, y, 470));
            var rng = new System.Random(620);
            Estantes(est, V(ArX0, y, 0), Vector3.right, 444f, 475f, 6.6f, rng);
            Estantes(est, V(ArX0, y, 0), Vector3.right, 481f, 496f, 6.6f, rng);
            Estantes(est, V(ArX1, y, 0), Vector3.left, 444f, 496f, 6.6f, rng);
            Estantes(est, V(ArX0, yg, 0), Vector3.right, 459f, 497.8f, 2.1f, rng, true);
            Estantes(est, V(ArX1, yg, 0), Vector3.left, 459f, 478.6f, 2.1f, rng, true);
            Estantes(est, V(ArX1, yg, 0), Vector3.left, 485.4f, 497.8f, 2.1f, rng, true);
            EstantesX(est, ArZ1, Vector3.back, ArX0 + 0.9f, -121.2f, y, 6.6f, rng);
            EstantesX(est, ArZ1, Vector3.back, -98.8f, ArX1 - 0.9f, y, 6.6f, rng);
            EstantesX(est, ArZ0, Vector3.forward, ArX0 + 0.9f, -129.2f, y, 6.6f, rng);
            EstantesX(est, ArZ0, Vector3.forward, -90.8f, ArX1 - 0.9f, y, 6.6f, rng);
            EstantesX(est, ArZ0, Vector3.forward, -123.6f, -113.4f, y, 6.6f, rng);
            EstantesX(est, ArZ0, Vector3.forward, -106.6f, -96.4f, y, 6.6f, rng);
            // Libros caídos y atriles volcados en el suelo.
            est.Liso.Col = Kit.Madera;
            for (int i = 0; i < 26; i++)
            {
                float x = Mathf.Lerp(-131f, -89f, (float)rng.NextDouble()), z = Mathf.Lerp(446f, 492f, (float)rng.NextDouble());
                if (x > -121f && x < -99f && Mathf.Abs(z - 470f) < 7f)
                    continue;
                est.Liso.Col = Color.Lerp(new Color(0.24f, 0.28f, 0.42f), new Color(0.46f, 0.36f, 0.5f), (float)rng.NextDouble());
                est.Liso.Caja(V(x, y + 0.04f, z), new Vector3(0.3f, 0.07f, 0.22f), (float)rng.NextDouble() * 180f);
            }
            o.Cerrar(est, "Escenario");

            // ---------------------------------------------------------------- atril central A4_ATRIL con tres ranuras
            AtrilCentral(o, Mapa.A4Atril);
            Habitante(o, "Silas", Mapa.Silas, V(-112, y, 452), Personajes.Silas, Personajes.AccSilas, "Archivero. Junto al atril central, mirando hacia la entrada.");

            // ---------------------------------------------------------------- los tres nichos con su página y su eco
            Nicho(o, "A4_NICHO_AVISO", Mapa.Nicho1, Vector3.right, "nube", "A4_PAGINA_AVISO", "I · Aviso de la crecida",
                new[]
                {
                    new Recordado(V(-126.4f, y, 479.6f), V(-129.6f, y, 478.2f), Pose.Senalando, 1.76f),
                    new Recordado(V(-129.4f, y, 476.6f), V(-126.4f, y, 479.6f), Pose.DePie, 1.66f),
                    new Recordado(V(-129.2f, y, 480.9f), V(-126.4f, y, 479.6f), Pose.Nino, 1.12f),
                    new Recordado(V(-127.6f, y, 475.4f), V(-126.4f, y, 479.6f), Pose.Recibiendo, 1.7f, Personajes.Carta),
                }, V(-122.4f, y + 2.4f, 472.6f), V(-128f, y + 1.1f, 478.4f));
            Nicho(o, "A4_NICHO_EVACUACION", Mapa.Nicho2, Vector3.left, "puerta", "A4_PAGINA_EVACUACION", "II · Evacuación de los habitantes",
                new[]
                {
                    new Recordado(V(-93.2f, yg, 485.2f), V(-93.2f, yg, 470f), Pose.Cargando, 1.72f, Personajes.Hatillo),
                    new Recordado(V(-95.2f, yg, 483f), V(-95.2f, yg, 470f), Pose.Caminando, 1.68f, Personajes.FarolMano),
                    new Recordado(V(-92.6f, yg, 481.6f), V(-92.6f, yg, 470f), Pose.Nino, 1.1f),
                    new Recordado(V(-94.8f, yg, 487.2f), V(-94.8f, yg, 470f), Pose.MirandoAtras, 1.64f, Personajes.Hatillo),
                }, V(-97.6f, yg + 2.6f, 474.8f), V(-93.4f, yg + 1f, 484f));
            Nicho(o, "A4_NICHO_ABANDONO", Mapa.Nicho3, Vector3.back, "casa_vacia", "A4_PAGINA_ABANDONO", "III · La ciudad abandonada",
                new[]
                {
                    new Recordado(V(-112.8f, y, 488.6f), V(-112.8f, y, 476f), Pose.MirandoAtras, 1.7f),
                    new Recordado(V(-107.6f, y, 486.4f), V(-103f, y, 476f), Pose.Caminando, 1.62f, Personajes.Hatillo),
                }, V(-104.6f, y + 2.6f, 481.4f), V(-110f, y + 1.4f, 491f));

            // ---------------------------------------------------------------- luz que entra por la cubierta rota
            var rayos = new Pieza("Z06_Rayos", V(-110, 80, 470)) { Sombras = false, Estatico = true };
            foreach (var (k, largo) in new[] { (3, 18f), (7, 34f), (12, 40f) })
                Rayo(rayos[Mat.Rayo], V(-122f, CumbreY - 4f, 442f + k * 4f), largo, 4.6f);
            Rayo(rayos[Mat.Rayo], V(-98f, CumbreY - 4f, 478f), 24f, 3.6f);
            o.Cerrar(rayos, "Atmosfera");
            foreach (Vector3 q in new[] { V(-110, y + 6f, 452f), V(-110, y + 6f, 482f), V(-127, yg + 4f, 478f), V(-93, yg + 4f, 478f), V(-127, y + 4f, 464f), V(-93, y + 4f, 464f) })
                o.LuzPuntual("Luz_Archivo", q, new Color(0.6f, 0.86f, 1f), 16f, 1.1f);

            // ---------------------------------------------------------------- rutas exteriores
            var rpa = new Pieza("Z06_RutaPlaza", V(-54, 56, 408));
            Kit.Camino(rpa, Mapa.RutaPlazaArchivo, 5f, true, true, Kit.FondoNiebla, 0.14f, true);
            foreach (int i in new[] { 1, 3 })
                Kit.Farol(rpa, Mapa.RutaPlazaArchivo[i] + V(0, 0, -2.2f), Kit.TipoFarol.Pie, V(0, 0, 1), 0.9f);
            o.Cerrar(rpa, "Escenario");
            var rap = new Pieza("Z06_RutaPalacio", V(-84, 86, 540));
            Kit.Camino(rap, Mapa.RutaArchivoPalacio, 5f, true, true, Kit.FondoNiebla, 0.14f, true);
            foreach (int i in new[] { 1, 3, 5 })
                Kit.Farol(rap, Mapa.RutaArchivoPalacio[i] + V(2.2f, 0, -0.5f), Kit.TipoFarol.Pie, V(-1, 0, 0), 0.9f);
            o.Cerrar(rap, "Escenario");

            // ---------------------------------------------------------------- puntos para Codex
            Checkpoint(o, "CP_Z06_Patio", V(-84, y, 431.5f), Mapa.PuertaArchivo, "Llegada al patio del Archivo.");
            Checkpoint(o, "CP_Z06_Puerta", V(-110, y, 436f), Mapa.PuertaArchivo, "Ante la puerta (requiere A3).");
            Checkpoint(o, "CP_Z06_Atril", V(-110, y, 462f), Mapa.A4Atril, "Dentro, frente al atril.");
            Checkpoint(o, "CP_Z06_Galeria", V(-110, yg, 495.6f), Mapa.A4PuertaPalacio, "Galería norte, ante la puerta del Palacio.");
            Checkpoint(o, "CP_Z06_Mirador", V(-110, yg, 505f), Mapa.RutaArchivoPalacio[1], "Mirador norte, salida al Palacio.");
            Camara(o, "Z06_CAM_Fachada", V(-84, y + 4f, 424f), V(-110, y + 10f, 444f), "La fachada del Archivo desde el patio.");
            Camara(o, "A4_CAM_Nave", V(-110, y + 3.2f, 446f), V(-110, y + 5f, 490f), "La nave, el atril y el ábside.");
            Camara(o, "A4_CAM_Atril", V(-106f, y + 2.9f, 464.2f), Mapa.A4Atril + V(0, 1.2f, 0), "Las tres ranuras del atril.");
            Camara(o, "A4_CAM_Galerias", V(-110, yg + 3f, 494f), V(-110, y + 2f, 455f), "Desde la galería norte: nichos y atril a la vista.");
            Conexiones.Add(("Z06", "Plaza (A2_PUERTA_ARCHIVO)", "Patio del Archivo", "A2", "Ruta con dos tramos de escalera."));
            Conexiones.Add(("Z06", "Patio", "Interior", "A3", "A3_PUERTA_ARCHIVO."));
            Conexiones.Add(("Z06", "Planta baja", "Galería (+73)", "—", "Dos escaleras de 3 m en las naves laterales."));
            Conexiones.Add(("Z06", "Galería norte", "Ruta del Palacio", "A3 + A4", "A4_PUERTA_PALACIO → mirador norte."));
            Recorridos.Add(("Plaza → Archivo", Mapa.RutaPlazaArchivo));
            Recorridos.Add(("Archivo · interior", new[] { V(-110, y, 437f), V(-110, y, 446f), V(-110, y, 466f), V(-124, y, 470f), V(-128.6f, y, 478f), V(-124, y, 470f), V(-124, y, 446f), V(-127, y, 443.5f), V(-127, yg, 458.6f), V(-127, yg, 478f), V(-127, yg, 495.5f), V(-110, yg, 495.5f), V(-93, yg, 495.5f), V(-93, yg, 478f), V(-90.4f, yg, 482f), V(-93, yg, 478f), V(-93, yg, 495.5f), V(-110, yg, 495.5f), V(-110, yg, 504f) }));
            Recorridos.Add(("Archivo → Palacio", Mapa.RutaArchivoPalacio));
            HalosYLuces(o, 3, 9f, 1.1f);
        }

        /// <summary>Tramo de estanterías contra un muro norte-sur (x fijo), de z0 a z1, en módulos de ~3 m.</summary>
        static void Estantes(Pieza p, Vector3 muro, Vector3 frente, float z0, float z1, float alto, System.Random rng, bool galeria = false)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 3f));
            float w = (z1 - z0) / n;
            for (int i = 0; i < n; i++)
            {
                float z = z0 + w * (i + 0.5f);
                Mueble(p, V(muro.x, muro.y, z), frente, w - 0.08f, alto, rng);
            }
            float x0 = Mathf.Min(muro.x, muro.x + frente.x * 0.8f), x1 = Mathf.Max(muro.x, muro.x + frente.x * 0.8f);
            p.Colision.CajaMinMax(V(x0, muro.y, z0), V(x1, muro.y + alto, z1));
        }

        /// <summary>Tramo de estanterías contra un muro este-oeste (z fijo), de x0 a x1.</summary>
        static void EstantesX(Pieza p, float zMuro, Vector3 frente, float x0, float x1, float y, float alto, System.Random rng)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 3f));
            float w = (x1 - x0) / n;
            for (int i = 0; i < n; i++)
                Mueble(p, V(x0 + w * (i + 0.5f), y, zMuro), frente, w - 0.08f, alto, rng);
            float z0 = Mathf.Min(zMuro, zMuro + frente.z * 0.8f), z1 = Mathf.Max(zMuro, zMuro + frente.z * 0.8f);
            p.Colision.CajaMinMax(V(x0, y, z0), V(x1, y + alto, z1));
        }

        /// <summary>Un mueble de estantería apoyado en el muro (b en la cara del muro), con filas de lomos de libro.</summary>
        static void Mueble(Pieza p, Vector3 b, Vector3 frente, float ancho, float alto, System.Random rng)
        {
            float fondo = 0.75f;
            var m = new Marco(b + frente * fondo, Quaternion.LookRotation(-frente));
            Malla v = p.Liso;
            v.Col = Kit.Madera;
            v.Suelo = b.y;
            v.Caja(m, V(-ancho * 0.5f + 0.06f, alto * 0.5f, fondo * 0.5f), V(0.12f, alto, fondo));
            v.Caja(m, V(ancho * 0.5f - 0.06f, alto * 0.5f, fondo * 0.5f), V(0.12f, alto, fondo));
            v.Caja(m, V(0, alto - 0.08f, fondo * 0.5f), V(ancho + 0.1f, 0.16f, fondo + 0.06f));
            v.Caja(m, V(0, alto * 0.5f, fondo - 0.03f), V(ancho, alto, 0.06f));
            int filas = Mathf.Max(3, Mathf.FloorToInt(alto / 1.05f));
            float hf = (alto - 0.25f) / filas;
            for (int f = 0; f < filas; f++)
            {
                float y0 = 0.1f + f * hf;
                v.Col = Kit.Madera;
                v.Caja(m, V(0, y0, fondo * 0.5f), V(ancho - 0.2f, 0.06f, fondo - 0.06f));
                float x = -ancho * 0.5f + 0.16f;
                while (x < ancho * 0.5f - 0.3f)
                {
                    float wl = 0.25f + (float)rng.NextDouble() * 0.45f;
                    if (rng.NextDouble() < 0.12)
                    {
                        x += wl;
                        continue;
                    }
                    wl = Mathf.Min(wl, ancho * 0.5f - 0.16f - x);
                    float hl = hf * (0.55f + 0.3f * (float)rng.NextDouble());
                    v.Col = Color.Lerp(Color.Lerp(new Color(0.22f, 0.27f, 0.42f), new Color(0.44f, 0.33f, 0.48f), (float)rng.NextDouble()), Kit.Papel, (float)rng.NextDouble() * 0.25f);
                    v.Caja(m, V(x + wl * 0.5f, y0 + 0.03f + hl * 0.5f, fondo * 0.45f), V(wl - 0.03f, hl, fondo * 0.62f));
                    x += wl;
                }
            }
            v.Suelo = float.NaN;
        }

        /// <summary>Haz de luz blanca: dos planos cruzados desde <paramref name="origen"/> en la dirección de la luz.</summary>
        public static void Rayo(Malla v, Vector3 origen, float largo, float ancho)
        {
            Vector3 d = -Mapa.HaciaLaLuz;
            Vector3 fin = origen + d * largo;
            Vector3 l1 = Vector3.Cross(d, Vector3.up).normalized, l2 = Vector3.Cross(d, l1).normalized;
            foreach (Vector3 l in new[] { l1, l2 })
            {
                Vector3 a = l * ancho * 0.5f, b = l * ancho * 0.8f;
                v.Quad(origen - a, fin - b, fin + b, origen + a, Vector3.Cross(l, d), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            }
        }

        /// <summary>Atril central: estrado, pupitre inclinado con tres ranuras numeradas I–III y transformaciones Ranura_1..3.</summary>
        static void AtrilCentral(Obra o, Vector3 pos)
        {
            var p = new Pieza("A4_ATRIL", pos) { Estatico = false };
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Torno(pos, new[] { new Vector2(3.2f, 0f), new Vector2(3.2f, 0.16f), new Vector2(2.9f, 0.18f), new Vector2(2.9f, 0.32f), new Vector2(0.01f, 0.32f) }, 32);
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Caja(pos + V(0, 0.85f, 0.1f), new Vector3(2.2f, 1.1f, 0.8f));
            var top = new Marco(pos + V(0, 1.45f, -0.05f), Quaternion.Euler(-32f, 0f, 0f));
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(top, V(0, 0, 0), V(2.7f, 0.14f, 1.1f));
            var ranuras = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.85f;
                p.Piedra.Col = Kit.PiedraOscura;
                p.Piedra.Caja(top, V(x, 0.075f, 0.05f), V(0.6f, 0.02f, 0.78f));
                var mn = new Marco(top.P(x, 0.09f, -0.45f), top.Rot * Quaternion.Euler(90f, 0f, 0f));
                p.Luz.Col = Kit.Cian;
                p.Luz.Emision = 0.6f;
                p.Luz.Eco = 1f;
                RuinasSimbolos.Numero(p.Luz, mn, new[] { "1", "2", "3" }[i], 0.12f, 0.018f, 0.015f);
            }
            RuinasSimbolos.Tallar(p.Luz, new Marco(pos + V(0, 0.85f, -0.31f), Quaternion.LookRotation(Vector3.forward)), "pagina", 0.32f, 0.05f, 0.03f);
            p.Luz.Emision = 0f;
            p.Luz.Eco = 0f;
            p.Colision.Caja(pos + V(0, 0.16f, 0), new Vector3(6.2f, 0.32f, 6.2f));
            p.Colision.Caja(pos + V(0, 0.9f, 0.1f), new Vector3(2.7f, 1.3f, 1.2f));
            GameObject go = o.Cerrar(p, "Interactivos", false);
            for (int i = 0; i < 3; i++)
            {
                var r = new GameObject($"Ranura_{i + 1}").transform;
                r.SetParent(go.transform, false);
                r.position = top.P((i - 1) * 0.85f, 0.1f, 0.05f);
                r.rotation = top.Rot;
                ranuras[i] = r;
                Registrar(o, "Punto", $"A4_ATRIL/Ranura_{i + 1}", r, i == 0 ? "Página del aviso (nube)." : i == 1 ? "Página de la evacuación (puerta)." : "Página del abandono (casa vacía).");
            }
            var pi = new GameObject("PuntoInteraccion").transform;
            pi.SetParent(go.transform, false);
            pi.position = pos + V(0, 0.32f, -2.2f);
            pi.rotation = Quaternion.LookRotation(Vector3.forward);
            var cam = new GameObject("Camara").transform;
            cam.SetParent(go.transform, false);
            cam.position = pos + V(1.4f, 2.8f, -3.4f);
            cam.rotation = Quaternion.LookRotation(top.O - cam.position);
            o.Halo("Halo", top.O + Vector3.up * 0.4f, 2f, Kit.Cian, "Interactivos", go.transform);
            Registrar(o, "Interactivo", "A4_ATRIL", go.transform, "Atril central: tres ranuras numeradas 1–3 (orden aviso → evacuación → abandono). Estrado de 0,32 m (escalón).");
            Registrar(o, "Punto de interacción", "A4_ATRIL/PuntoInteraccion", pi, "Sobre el estrado, al sur del pupitre.");
            Registrar(o, "Punto de cámara", "A4_ATRIL/Camara", cam, "");
            Obra.HacerPrefab(go, CarpetaPrefabs + "/Interactivos");
        }

        /// <summary>
        /// Nicho de un fragmento: hornacina con arco lobulado y relieve del símbolo, atril con la página independiente
        /// (inactiva hasta su eco), ancla del eco y escena de recuerdo humana.
        /// </summary>
        static void Nicho(Obra o, string id, Vector3 pos, Vector3 frente, string simbolo, string pagina, string titulo, IList<Recordado> figuras, Vector3 camara, Vector3 mira)
        {
            // La hornacina se adosa a la cara interior del muro que queda detrás de pos.
            Vector3 muro;
            if (pos == Mapa.Nicho1)
                muro = V(ArX0, pos.y, pos.z);
            else if (pos == Mapa.Nicho2)
                muro = V(ArX1, pos.y, pos.z);
            else
                muro = V(pos.x, pos.y, ArZ1);
            var m = new Marco(muro + frente * 0.45f, Quaternion.LookRotation(-frente));
            var p = new Pieza(id, muro, Quaternion.LookRotation(frente));
            p.Piedra.Suelo = pos.y;
            Kit.ArcoMuro(p, m, 6.4f, 7.2f, 0.9f, 3.6f, 3.4f, TipoArco.Lobulado, true, Mat.Piedra, false);
            p.Piedra.Col = new Color(0.16f, 0.2f, 0.32f);
            p.Piedra.Caja(m, V(0, 3.4f, 0.43f), V(3.6f, 6.8f, 0.02f));
            Kit.Relieve(p, new Marco(m.P(0, Kit.Clave(TipoArco.Lobulado, 3.6f, 3.4f) + 1.1f, -0.5f), m.Rot), simbolo, 0.5f, true);
            foreach (int s in new[] { -1, 1 })
                Kit.Farol(p, m.P(s * 2.5f, 3.2f, -0.5f), Kit.TipoFarol.Pared, frente);
            // Atril del nicho con el mismo símbolo.
            Vector3 at = muro + frente * 1.4f;
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Torno(at, new[] { new Vector2(0.45f, 0f), new Vector2(0.45f, 0.12f), new Vector2(0.22f, 0.22f), new Vector2(0.18f, 1.0f), new Vector2(0.01f, 1.0f) }, 12);
            var mt = new Marco(at + Vector3.up * 1.08f, Quaternion.LookRotation(-frente) * Quaternion.Euler(-30f, 0, 0));
            p.Piedra.Caja(mt, Vector3.zero, V(0.8f, 0.08f, 0.6f));
            p.Luz.Col = Kit.Cian;
            p.Luz.Emision = 0.6f;
            p.Luz.Eco = 1f;
            RuinasSimbolos.Tallar(p.Luz, new Marco(at + Vector3.up * 0.62f + frente * 0.2f, Quaternion.LookRotation(-frente)), simbolo, 0.13f, 0.025f, 0.02f);
            p.Luz.Emision = 0f;
            p.Luz.Eco = 0f;
            p.Colision.Caja(m, V(0, 3.6f, 0.35f), V(6.4f, 7.2f, 0.7f));
            p.Colision.Caja(at + Vector3.up * 0.5f, new Vector3(0.9f, 1f, 0.9f));
            p.Piedra.Suelo = float.NaN;
            o.Cerrar(p, "Escenario");

            // Página independiente sobre el atril (inactiva: aparece con el eco).
            var pg = new Pieza(pagina, mt.O + mt.Y * 0.05f, mt.Rot) { Estatico = false, Activa = false };
            pg.Liso.Col = Kit.Papel;
            pg.Liso.Caja(new Marco(mt.O + mt.Y * 0.05f, mt.Rot), Vector3.zero, V(0.42f, 0.012f, 0.3f));
            pg.Luz.Col = Kit.Cian;
            pg.Luz.Emision = 0.9f;
            pg.Luz.Eco = 1f;
            RuinasSimbolos.Tallar(pg.Luz, new Marco(mt.O + mt.Y * 0.058f, mt.Rot * Quaternion.Euler(90f, 0, 0)), simbolo, 0.1f, 0.014f, 0.004f);
            GameObject gp = o.Cerrar(pg, "Interactivos", false);
            o.Halo("Halo", mt.O + Vector3.up * 0.15f, 0.7f, Kit.Cian, "Interactivos", gp.transform);
            Registrar(o, "Interactivo", pagina, gp.transform, $"{titulo}. Página independiente (inactiva) sobre el atril del nicho; se recoge y se coloca en A4_ATRIL.");
            Obra.HacerPrefab(gp, CarpetaPrefabs + "/Interactivos");

            // Ancla del eco, a un lado del nicho, mirando hacia quien llega.
            Vector3 lado = Vector3.Cross(Vector3.up, frente);
            Vector3 ancla = muro + frente * 3.4f + lado * 3.6f;
            Ancla(o, id + "_ANCLA", ancla, frente - lado * 0.6f, simbolo, 0.75f, $"Eco del fragmento «{titulo}»: muestra {id}_Recuerdo y la página {pagina}.");
            EscenaRecuerdo(o, id + "_Recuerdo", figuras, camara, mira, titulo);
            var pi = new GameObject(id + "_PuntoPagina").transform;
            pi.SetParent(o.Grupo("Puntos"), false);
            pi.position = muro + frente * 2.4f;
            pi.rotation = Quaternion.LookRotation(-frente);
            Registrar(o, "Punto de interacción", id + "_PuntoPagina", pi, $"Frente al atril del nicho para recoger {pagina}.");
        }
    }
}
