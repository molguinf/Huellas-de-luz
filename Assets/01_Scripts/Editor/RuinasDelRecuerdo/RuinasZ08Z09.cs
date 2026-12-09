using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public static partial class Mundo3
    {
        // =====================================================================================================
        // Z08 · Palacio de los Ecos (A5 · tres arcos de memoria y la escalinata final)
        // =====================================================================================================
        public static void Z08_Palacio(Obra o)
        {
            float y = Mapa.PalacioY;
            // ---------------------------------------------------------------- terraza en cruz: salón y alas de llegada
            Vector2[] ter = Poli(-28, 556, 28, 556, 28, 568, 62, 568, 62, 590, 28, 590, 28, 630, -28, 630, -28, 590, -62, 590, -62, 568, -28, 568);
            var t = new Pieza("Z08_Terraza", Mapa.Palacio);
            Terraza(t, ter, y, 801, 14f);
            PretilBorde(t, ter, y, new[] { Hueco(0, 630, 3.9f), Hueco(-62, 579.2f, 3.6f), Hueco(62, 578.2f, 3.6f) }, true);
            Calle(t, new[] { V(-60, y, 579), V(-24, y, 579), V(-6, y, 590), V(0, y, 600) }, 3.6f);
            Calle(t, new[] { V(60, y, 578), V(24, y, 578), V(6, y, 590), V(0, y, 600) }, 3.6f);
            Calle(t, new[] { V(0, y, 600), V(0, y, 629.6f) }, 4f);
            Anillo(t.Piedra, Mapa.Contemplacion, 3.4f, 3.0f, y + 0.012f, Kit.Blanco);
            Anillo(t.Piedra, Mapa.Contemplacion, 1.2f, 1.0f, y + 0.012f, Kit.Blanco);
            foreach (int s in new[] { -1, 1 })
            {
                for (float x = 34f; x <= 58f; x += 8f)
                    Kit.Farol(t, V(s * x, y, s < 0 ? 575.2f : 574.2f), Kit.TipoFarol.Poste, V(0, 0, 1));
                Estatua(t, V(s * 44f, y, 586.5f), V(0, 0, -1), 2.8f, s < 0 ? Pose.Leyendo : Pose.Senalando, 810 + s);
            }
            o.Cerrar(t, "Escenario");

            // ---------------------------------------------------------------- muros, torres, columnatas y cubiertas laterales
            var ed = new Pieza("Z08_Salon", V(0, y + 12, 595));
            ed.Piedra.Suelo = y;
            float hMuro = 26f;
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 24.6f;
                float zPuerta = s < 0 ? 579.2f : 578.2f;
                Quaternion rot = Quaternion.LookRotation(V(s, 0, 0));
                // Tramo sur, puerta (arco de 14 m con vano de 6), tramo norte con ventanales.
                float zs0 = 560f, zs1 = zPuerta - 7f, zn0 = zPuerta + 7f, zn1 = 630f;
                Kit.MuroVentanas(ed, new Marco(V(x, y, (zs0 + zs1) * 0.5f), rot), zs1 - zs0, hMuro, 1.2f, 1, 2.6f, 6f, 6f, TipoArco.Lobulado);
                Kit.ArcoMuro(ed, new Marco(V(x, y, zPuerta), rot), 14f, hMuro, 1.2f, 6f, 6.2f, TipoArco.Lobulado);
                Kit.Relieve(ed, new Marco(V(x + s * 0.72f, y + Kit.Clave(TipoArco.Lobulado, 6f, 6.2f) + 2.4f, zPuerta), Quaternion.LookRotation(V(-s, 0, 0))), "circulo", 0.9f, true);
                Kit.MuroVentanas(ed, new Marco(V(x, y, (zn0 + zn1) * 0.5f), rot), zn1 - zn0, hMuro, 1.2f, 4, 3.2f, 5f, 9f, TipoArco.Lobulado);
                // Columnata interior a x = ±20 con arquitrabe y cubierta inclinada de la nave lateral.
                for (float z = 566f; z <= 626f; z += 6f)
                {
                    if (Mathf.Abs(z - zPuerta) < 3.6f)
                        continue;
                    Kit.Columna(ed, V(s * 20f, y, z), 17f, 0.6f);
                }
                ed.Piedra.Col = Kit.PiedraClara;
                ed.Piedra.CajaMinMax(V(s * 20f - 0.6f, y + 17f, 563f), V(s * 20f + 0.6f, y + 18.2f, 629f));
                Vector3 a = V(s * 20f, y + 18.2f, 596f), b = V(s * 24f, y + hMuro, 596f);
                ed.Piedra.Col = new Color(0.30f, 0.29f, 0.43f);
                ed.Piedra.Caja((a + b) * 0.5f, (b - a) * 0.5f + V(s * 0.4f, 0, 0), Vector3.Cross((b - a).normalized, Vector3.forward) * 0.2f, V(0, 0, 33.5f));
                // Torres de esquina.
                Torre(ed, V(s * 25f, y, 563f), 6f, 44f, 830 + s);
                Torre(ed, V(s * 25f, y, 627f), 6f, 46f, 840 + s);
            }
            // Fachada sur con rosetón y relieves de orden por dentro.
            Kit.MuroVentanas(ed, new Marco(V(0, y, 559.4f), 0f), 50.4f, hMuro, 1.2f, 3, 4f, 9f, 8f, TipoArco.Lobulado);
            ed.Piedra.Col = Kit.PiedraAzul;
            Kit.ExtruirXY(ed.Piedra, new Marco(V(0, y + hMuro, 559.4f), 0f), new List<Vector2> { new Vector2(-25.2f, 0), new Vector2(25.2f, 0), new Vector2(0, 9f) }, -0.6f, 0.6f);
            Kit.Relieve(ed, new Marco(V(0, y + hMuro + 3.2f, 558.68f), Quaternion.LookRotation(Vector3.forward)), "circulo", 1.6f, true);
            string[] memoria = { "puente", "hoja", "pagina" };
            for (int i = 0; i < 3; i++)
                Kit.Relieve(ed, new Marco(V((i - 1) * 9f, y + 4.2f, 560.1f), Quaternion.LookRotation(Vector3.back)), memoria[i], 0.9f, true, (i + 1).ToString());
            // Pilonos que enmarcan la salida al abismo y la escalinata.
            foreach (int s in new[] { -1, 1 })
                Pilono(ed, V(s * 5.2f, y, 629.2f), 11f, V(0, 0, -1));
            ed.Piedra.Suelo = float.NaN;
            o.Cerrar(ed, "Escenario");

            // ---------------------------------------------------------------- parterres del salón (presente y restaurado)
            var dec = new Pieza("Z08_Parterres", V(0, y, 595));
            var plant = new List<Vector2[]> { Rect(-17.5f, 566, -11, 578), Rect(11, 566, 17.5f, 578), Rect(-17.5f, 614, -9, 626), Rect(9, 614, 17.5f, 626) };
            foreach (Vector2[] r in plant)
                Parterre(dec, r, y);
            o.Cerrar(dec, "Escenario");
            var vegP = new Pieza("Z08_Vegetacion", V(0, y, 595)) { Capa = CapaVegetacion, Sombras = false };
            var vegF = new Pieza("Z08_VegetacionFinal", V(0, y, 595)) { Capa = CapaVegetacion, Sombras = false, Activa = false };
            int sem = 850;
            foreach (Vector2[] r in plant)
            {
                Jardin(vegP, Inset(r, 0.5f), y + 0.32f, 1.0f, sem, 0.08f);
                Jardin(vegF, Inset(r, 0.5f), y + 0.32f, 1.4f, sem + 100, 0.6f);
                sem++;
            }
            var rngV = new System.Random(860);
            foreach (int s in new[] { -1, 1 })
                for (float z = 572f; z <= 620f; z += 12f)
                {
                    Kit.Enredadera(vegP.Follaje, V(s * 19.4f, y + 16.5f, z), V(s * 19.4f, y + 6f, z), V(-s, 0, 0), 3f, rngV, null, false);
                    Kit.Enredadera(vegF.Follaje, V(s * 19.4f, y + 16.5f, z + 0.4f), V(s * 19.4f, y + 3f, z + 0.4f), V(-s, 0, 0), 5f, rngV);
                }
            o.Cerrar(vegP, "Vegetacion");
            GameObject gF = o.Cerrar(vegF, "Restaurado/LuzFinal", false);
            Registrar(o, "Restauración", gF.name, gF.transform, "A5: flores y enredaderas en flor del salón (inactivo). No reconstruye la ciudad.");
            var rayosF = new Pieza("Z08_RayosFinal", V(0, y + 20, 600)) { Sombras = false, Activa = false };
            Rayo(rayosF[Mat.Rayo], V(-8, y + 34f, 626f), 46f, 7f);
            Rayo(rayosF[Mat.Rayo], V(6, y + 36f, 640f), 50f, 8f);
            GameObject gR = o.Cerrar(rayosF, "Restaurado/LuzFinal", false);
            Registrar(o, "Restauración", gR.name, gR.transform, "A5: haces de luz blanca más intensos sobre el salón y la escalinata (inactivo).");
            foreach (Vector3 q in new[] { V(0, y + 8f, 600f), V(0, y + 8f, 622f), V(0, 118f, 660f), V(0, 128f, 684f) })
                o.LuzPuntual("Luz_Final", q, Kit.Blanco, 22f, 1.2f, "Restaurado/LuzFinal").gameObject.SetActive(false);
            var rayosP = new Pieza("Z08_Rayos", V(0, y + 20, 600)) { Sombras = false };
            Rayo(rayosP[Mat.Rayo], V(-6, y + 32f, 618f), 40f, 5f);
            Rayo(rayosP[Mat.Rayo], V(9, y + 30f, 600f), 36f, 4f);
            o.Cerrar(rayosP, "Atmosfera");

            // ---------------------------------------------------------------- tres arcos de memoria con su ancla y su eco
            ArcoMemoria(o, "A5_ARCO_PUENTE", Mapa.ArcoPuente, "puente", 1, "Pérdida: el constructor ante su puente roto.",
                new[]
                {
                    new Recordado(Mapa.ArcoPuente + V(-0.8f, 0, 1.6f), Mapa.ArcoPuente + V(0, 0, 8f), Pose.MirandoAtras, 1.74f),
                    new Recordado(Mapa.ArcoPuente + V(1.2f, 0, 2.6f), Mapa.ArcoPuente + V(-0.8f, 0, 1.6f), Pose.Entregando, 1.62f),
                });
            ArcoMemoria(o, "A5_ARCO_HOJA", Mapa.ArcoHoja, "hoja", 2, "Cuidado: la cuidadora riega un jardín que ya no florece.",
                new[]
                {
                    new Recordado(Mapa.ArcoHoja + V(-0.7f, 0, 1.8f), Mapa.ArcoHoja + V(1.4f, 0, 3.2f), Pose.Cargando, 1.68f),
                    new Recordado(Mapa.ArcoHoja + V(1.2f, 0, 2.4f), Mapa.ArcoHoja + V(-0.7f, 0, 1.8f), Pose.Nino, 1.12f),
                });
            ArcoMemoria(o, "A5_ARCO_PAGINA", Mapa.ArcoPagina, "pagina", 3, "Comprensión: el archivero escribe la última página.",
                new[]
                {
                    new Recordado(Mapa.ArcoPagina + V(0.6f, 0, 1.8f), Mapa.ArcoPagina + V(-0.4f, 0, 5f), Pose.Leyendo, 1.66f),
                    new Recordado(Mapa.ArcoPagina + V(-1.2f, 0, 2.6f), Mapa.ArcoPagina + V(0.6f, 0, 1.8f), Pose.Recibiendo, 1.7f, Personajes.Carta),
                });

            // ---------------------------------------------------------------- contemplación: objetos del recuerdo (sin animal)
            Vector3 ct = Mapa.Contemplacion;
            var poyo = new Pieza("Z08_Poyo", ct + V(1.6f, 0, 1.2f));
            poyo.Piedra.Col = Kit.PiedraClara;
            poyo.Piedra.Caja(ct + V(1.6f, 0.22f, 1.2f), new Vector3(1.2f, 0.44f, 0.8f));
            poyo.Colision.Caja(ct + V(1.6f, 0.22f, 1.2f), new Vector3(1.2f, 0.44f, 0.8f));
            o.Cerrar(poyo, "Escenario");
            var recuerdo = new GameObject("A5_RECUERDO_PERRITA").transform;
            recuerdo.SetParent(o.Grupo("Recuerdos"), false);
            recuerdo.position = ct;
            var correa = new Pieza("Correa", ct + V(-0.9f, 0, 0.4f)) { Estatico = false, Sombras = false };
            Personajes.Correa(correa.Liso, ct + V(-0.9f, 0, 0.4f));
            o.Cerrar(correa, "Recuerdos", false).transform.SetParent(recuerdo, true);
            var manta = new Pieza("Manta", ct + V(1.6f, 0.44f, 1.2f)) { Estatico = false, Sombras = false };
            Personajes.Manta(manta.Liso, ct + V(1.6f, 0.44f, 1.2f), Quaternion.Euler(0, 15f, 0));
            o.Cerrar(manta, "Recuerdos", false).transform.SetParent(recuerdo, true);
            var huellas = new Pieza("Huellas", ct) { Estatico = false, Sombras = false };
            Personajes.Huellas(huellas.Luz, ct + V(-0.4f, 0, -2.6f), ct + V(0.2f, 0, 6.6f), 18);
            o.Cerrar(huellas, "Recuerdos", false).transform.SetParent(recuerdo, true);
            var camC = new GameObject("Camara").transform;
            camC.SetParent(recuerdo, false);
            camC.position = ct + V(-3.4f, 2.1f, -4.2f);
            camC.rotation = Quaternion.LookRotation(ct + V(0.4f, 0.4f, 1.2f) - camC.position);
            recuerdo.gameObject.SetActive(false);
            Registrar(o, "Recuerdo narrativo", "A5_RECUERDO_PERRITA", recuerdo, "Correa, manta y huellas de luz (objetos independientes, inactivos). No hay alma animal ni reencuentro.");
            PuntoInteres(o, "A5_Contemplacion", ct + V(0, 0, -1.6f), ct + V(0, 0, 3f), "Espacio seguro de contemplación (anillo blanco en el suelo).");

            // ---------------------------------------------------------------- escalinata final: descansos fijos y tres tramos
            for (int k = 0; k < 2; k++)
            {
                float z0 = Mapa.EscaleraZ1[k], z1 = Mapa.EscaleraZ0[k + 1], yy = Mapa.EscaleraY0[k + 1];
                var d = new Pieza($"Z08_Descanso{k + 1}", V(0, yy, (z0 + z1) * 0.5f));
                Kit.Plataforma(d, Rect(-4.5f, z0, 4.5f, z1), yy, yy - 3f);
                d.Piedra.Col = Kit.PiedraAzul;
                d.Piedra.CajaMinMax(V(-3.2f, -60f, z0 + 0.6f), V(3.2f, yy - 3f, z1 - 0.6f), false);
                foreach (int s in new[] { -1, 1 })
                {
                    Kit.Pretil(d, new[] { V(s * 4.15f, yy, z0 + 0.3f), V(s * 4.15f, yy, z1 - 0.3f) }, true);
                    Pilono(d, V(s * 4.15f, yy, (z0 + z1) * 0.5f), 6f, V(-s, 0, 0));
                }
                o.Cerrar(d, "Escenario");
                Checkpoint(o, $"CP_Z08_Descanso{k + 1}", V(0, yy, (z0 + z1) * 0.5f), V(0, yy, z1 + 6f), $"Descanso {k + 1} de la escalinata final.");
            }
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = V(0, Mapa.EscaleraY0[k], Mapa.EscaleraZ0[k]), b = V(0, Mapa.EscaleraY0[k] + 10f, Mapa.EscaleraZ1[k]);
                int kk = k;
                Variantes(o, $"A5_TRAMO_{k + 1}", (a + b) * 0.5f, Quaternion.identity,
                    p => TramoFinal(p, a, b, true, kk), p => TramoFinal(p, a, b, false, kk),
                    $"Tramo {k + 1} de la escalinata final: {a.y} → {b.y} m, z {a.z}–{b.z}, ancho {Mapa.AnchoEscaleraFinal} m. Lo revela el eco «{memoria[k]}».");
            }

            // ---------------------------------------------------------------- puntos para Codex
            Checkpoint(o, "CP_Z08_Oeste", V(-50, y, 579), V(-24, y, 579), "Llegada desde el Archivo.");
            Checkpoint(o, "CP_Z08_Este", V(50, y, 578), V(24, y, 578), "Llegada desde los Jardines.");
            Checkpoint(o, "CP_Z08_Salon", V(0, y, 594), V(0, y, 610), "Centro del salón, ante los tres arcos.");
            Checkpoint(o, "CP_Z08_Escalinata", V(0, y, 626.4f), V(0, y + 10, 648), "Pie de la escalinata final.");
            Camara(o, "Z08_CAM_Salon", V(0, y + 6f, 566f), V(0, y + 6f, 612f), "El salón con los tres arcos y la salida al abismo.");
            Camara(o, "A5_CAM_Arcos", V(-4.5f, y + 3f, 590f), V(0, y + 3.5f, 606f), "Los tres arcos de memoria.");
            Camara(o, "A5_CAM_Relieves", V(0, y + 3f, 572f), V(0, y + 4.2f, 560f), "Los relieves 1–3 (puente, hoja, página) en el muro sur.");
            Camara(o, "A5_CAM_Escalinata", V(9f, y + 5f, 624f), V(0, 120f, 680f), "La escalinata y la Puerta del Perdón al fondo.");
            Camara(o, "A5_CAM_Contemplacion", ct + V(-3.4f, 2.1f, -4.2f), ct + V(0.4f, 0.4f, 1.2f), "Plano del recuerdo de la perrita (sin animal).");
            Conexiones.Add(("Z08", "Ruta del Archivo", "Salón (puerta oeste)", "A3 + A4", "Arco abierto."));
            Conexiones.Add(("Z08", "Ruta de los Jardines", "Salón (puerta este)", "A3 + A4", "Arco abierto."));
            Conexiones.Add(("Z08", "Salón", "Puerta del Perdón", "A5", "Tres tramos A5_TRAMO_1–3 entre descansos fijos."));
            Recorridos.Add(("Palacio · salón", new[] { V(-58, y, 579), V(-24, y, 579), V(-8, y, 592), V(-15, y, 598), V(0, y, 604), V(15, y, 598), V(0, y, 604), ct, V(0, y, 629) }));
            Recorridos.Add(("Escalinata final", new[] { V(0, y, 629), V(0, 110, 651), V(0, 120, 675), V(0, 130, 698) }));
            HalosYLuces(o, 2, 11f, 1.3f);
        }

        /// <summary>Arco de memoria exento (de cara al sur) con su ancla delante y su escena de recuerdo detrás.</summary>
        static void ArcoMemoria(Obra o, string id, Vector3 pos, string simbolo, int orden, string nota, IList<Recordado> figuras)
        {
            var p = new Pieza(id, pos);
            var m = new Marco(pos, 0f);
            Kit.ArcoMuro(p, m, 7.4f, 9.6f, 1.3f, 4.2f, 4.6f, TipoArco.Lobulado);
            foreach (int s in new[] { -1, 1 })
            {
                Kit.Columna(p, m.P(s * 2.9f, 0, -0.95f), 7.2f, 0.32f, -1f, true);
                Kit.Pinaculo(p, m.P(s * 3.2f, 9.9f, 0), 2.2f, 0.6f);
            }
            Kit.Relieve(p, new Marco(m.P(0, Kit.Clave(TipoArco.Lobulado, 4.2f, 4.6f) + 1.6f, -0.72f), Quaternion.LookRotation(Vector3.forward)), simbolo, 0.75f, true, orden.ToString());
            o.Cerrar(p, "Escenario");
            Ancla(o, id.Replace("ARCO", "ANCLA"), pos + V(pos.x < -1 ? 3.4f : pos.x > 1 ? -3.4f : 3.6f, 0, -3.4f), V(pos.x < -1 ? 0.35f : pos.x > 1 ? -0.35f : 0.35f, 0, -1f), simbolo, 0.8f,
                $"Eco {orden} ({simbolo}): muestra {id}_Recuerdo y revela A5_TRAMO_{orden}.");
            EscenaRecuerdo(o, id + "_Recuerdo", figuras, pos + V(0, 2.2f, -6.4f), pos + V(0, 1.2f, 2.2f), nota);
            Camara(o, id + "_CAM", pos + V(0, 2.4f, -7.6f), pos + V(0, 3.4f, 0), $"El arco «{simbolo}» con su relieve {orden}.");
        }

        /// <summary>Un tramo de la escalinata final sobre el abismo: escalera maciza, pretiles y arco de apoyo; o sus restos.</summary>
        static void TramoFinal(Pieza p, Vector3 a, Vector3 b, bool ruina, int k)
        {
            float ancho = Mapa.AnchoEscaleraFinal;
            Vector3 dir = (b - a);
            dir.y = 0;
            dir.Normalize();
            Vector3 lado = Vector3.Cross(Vector3.up, dir) * (ancho * 0.5f + 0.25f);
            if (ruina)
            {
                // Arranques: los primeros y los últimos peldaños, pegados a su descanso.
                Vector3 q1 = Vector3.Lerp(a, b, 0.12f), q2 = Vector3.Lerp(a, b, 0.9f);
                Kit.Escalera(p, a, q1, ancho, false, a.y - 2.2f);
                Kit.Escalera(p, q2, b, ancho, false, q2.y - 2.2f);
                Kit.Pretil(p, new[] { a - lado, q1 - lado }, true);
                Kit.Pretil(p, new[] { a + lado, q1 + lado }, true);
                Kit.Pretil(p, new[] { q2 - lado, b - lado }, true);
                Kit.Pretil(p, new[] { q2 + lado, b + lado }, true);
                Kit.Escombros(p, Vector3.Lerp(a, b, 0.5f) + Vector3.down * 30f, 4f, 8, 880 + k, 1f);
                return;
            }
            Kit.Escalera(p, a, b, ancho, false, float.NaN);
            Kit.Pretil(p, new[] { a - lado, b - lado }, true);
            Kit.Pretil(p, new[] { a + lado, b + lado }, true);
            // Arco rampante bajo el tramo (de descanso a descanso).
            float largo = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
            var poli = new List<Vector2>();
            int n = 14;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float yInf = Mathf.Lerp(a.y - 6f, b.y - 6f, t) + Mathf.Sin(t * Mathf.PI) * 4.2f;
                poli.Add(new Vector2(t * largo, yInf));
            }
            poli.Add(new Vector2(largo, b.y - 1.3f));
            poli.Add(new Vector2(0, a.y - 1.3f));
            if (Malla.Area(poli) < 0)
                poli.Reverse();
            p.Piedra.Col = Kit.PiedraAzul;
            Kit.ExtruirXY(p.Piedra, new Marco(new Vector3(a.x, 0, a.z), Quaternion.LookRotation(dir) * Quaternion.Euler(0, -90f, 0)), poli, -ancho * 0.4f, ancho * 0.4f);
            p.Luz.Col = Kit.Cian;
            p.Luz.Emision = 0.5f;
            p.Luz.Eco = 1f;
            string[] sim = { "puente", "hoja", "pagina" };
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 c = Vector3.Lerp(a, b, 0.5f) + Vector3.down * 3.2f + Vector3.Cross(Vector3.up, dir) * (s * ancho * 0.41f);
                RuinasSimbolos.Tallar(p.Luz, new Marco(c, Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir) * -s)), sim[k], 0.7f, 0.1f, 0.05f);
            }
            p.Luz.Emision = 0f;
            p.Luz.Eco = 0f;
        }

        // =====================================================================================================
        // Z09 · Puerta del Perdón (salida al mundo 4)
        // =====================================================================================================
        public static void Z09_Puerta(Obra o)
        {
            float y = Mapa.PuertaY;
            Vector3 pp = Mapa.PuertaPerdon;
            var t = new Pieza("Z09_Explanada", V(0, y, 722));
            Vector2[] ter = Rect(-27, Mapa.PuertaTerrazaZ0, 27, Mapa.PuertaTerrazaZ1);
            Terraza(t, ter, y, 901, 14f);
            PretilBorde(t, ter, y, new[] { Hueco(0, Mapa.PuertaTerrazaZ0, 3.9f) }, true);
            Calle(t, new[] { V(0, y, 697), V(0, y, 727.5f) }, 4.6f);
            // Estrado de tres peldaños ante el portal.
            for (int i = 0; i < 3; i++)
            {
                float h = (i + 1) * Kit.Contrahuella;
                t.Piedra.Col = i % 2 == 0 ? Kit.PiedraClara : Kit.PiedraLavanda;
                t.Piedra.CajaMinMax(V(-12f + i * 0.4f, y, 727f + i * 0.4f), V(12f - i * 0.4f, y + h, pp.z - 0.6f));
                t.Colision.CajaMinMax(V(-12f + i * 0.4f, y, 727f + i * 0.4f), V(12f - i * 0.4f, y + h, pp.z - 0.6f));
            }
            foreach (int s in new[] { -1, 1 })
            {
                for (float z = 704f; z <= 722f; z += 6f)
                    Kit.Farol(t, V(s * 5.6f, y, z), Kit.TipoFarol.Poste, V(-s, 0, 0));
                Estatua(t, V(s * 15f, y, 712f), V(-s * 0.3f, 0, -1), 3f, Pose.DePie, 910 + s);
                Estatua(t, V(s * 20f, y, 724f), V(-s * 0.3f, 0, -1), 3f, s < 0 ? Pose.Abrazando : Pose.MirandoAtras, 920 + s);
            }
            o.Cerrar(t, "Escenario");
            var veg = new Pieza("Z09_Vegetacion", V(0, y, 722)) { Capa = CapaVegetacion, Sombras = false };
            Jardin(veg, Rect(-26, 698, -9, 726), y, 0.5f, 931, 0.45f, new[] { new Vector3(-15, 712, 1.6f), new Vector3(-20, 724, 1.6f) });
            Jardin(veg, Rect(9, 698, 26, 726), y, 0.5f, 932, 0.45f, new[] { new Vector3(15, 712, 1.6f), new Vector3(20, 724, 1.6f) });
            o.Cerrar(veg, "Vegetacion");

            // Portal monumental: muro de 54 m (el único paso es el vano) con torres, vano lobulado de 10 × 18 m.
            float yb = y + 3 * Kit.Contrahuella;
            var portal = new Pieza("Z09_Portal", pp);
            Puerta(o, portal, "A5_PUERTA_PERDON", new Marco(V(0, yb, pp.z), 0f), 10f, 18f, 54f, 34f, 3f, "circulo", "A5 (escalinata estabilizada): salida al mundo 4.");
            foreach (int s in new[] { -1, 1 })
            {
                Torre(portal, V(s * 18f, yb, pp.z), 7f, 46f, 950 + s);
                Kit.Columna(portal, V(s * 7.4f, yb, pp.z - 2.2f), 15f, 0.7f);
            }
            Kit.Cupula(portal, V(0, yb + 34.5f, pp.z), 7f, 9f);
            o.Cerrar(portal, "Escenario");
            // Velo de luz en el vano y luz blanca (inactivos).
            var velo = new Pieza("A5_PUERTA_PERDON_Velo", pp) { Estatico = false, Sombras = false, Activa = false };
            List<Vector2> vano = Kit.Vano(TipoArco.Lobulado, 10f, 18f - 5f, 30);
            var mv = new Marco(V(0, yb, pp.z + 0.6f), 0f);
            for (int i = 0; i + 1 < vano.Count; i++)
            {
                Vector2 q0 = vano[i], q1 = vano[i + 1];
                Vector3 a0 = mv.P(q0.x, 0, 0), a1 = mv.P(q1.x, 0, 0), b0 = mv.P(q0.x, q0.y, 0), b1 = mv.P(q1.x, q1.y, 0);
                velo[Mat.Rayo].Quad(a0, a1, b1, b0, Vector3.back, new Vector2(0.5f + q0.x / 10f, 0.02f), new Vector2(0.5f + q1.x / 10f, 0.02f), new Vector2(0.5f + q1.x / 10f, 0.9f), new Vector2(0.5f + q0.x / 10f, 0.9f));
            }
            GameObject gv = o.Cerrar(velo, "Interactivos", false);
            var luz = o.LuzPuntual("A5_PUERTA_PERDON_Luz", V(0, yb + 8f, pp.z + 2f), Kit.Blanco, 40f, 2.2f, "Interactivos");
            luz.gameObject.SetActive(false);
            Registrar(o, "Interactivo", gv.name, gv.transform, "Velo de luz del vano (inactivo). Cruzarlo = salida al mundo 4 (Codex).");
            Registrar(o, "Luz", luz.name, luz.transform, "Luz blanca del portal abierto (inactiva).");
            var salida = new GameObject("A5_SalidaMundo4").transform;
            salida.SetParent(o.Grupo("Puntos"), false);
            salida.position = V(0, yb, pp.z + 3f);
            salida.rotation = Quaternion.LookRotation(Vector3.forward);
            Registrar(o, "Punto", "A5_SalidaMundo4", salida, "Tras el vano: disparador de transición (Codex).");

            Checkpoint(o, "CP_Z09_Llegada", V(0, y, 700f), pp, "Cima de la escalinata.");
            Checkpoint(o, "CP_Z09_Portal", V(0, yb, 732f), pp, "Ante el portal.");
            Camara(o, "Z09_CAM_Portal", V(7f, y + 3.5f, 704f), V(0, yb + 12f, pp.z), "El portal desde la cima de la escalinata.");
            Camara(o, "Z09_CAM_Ciudad", V(0, y + 6f, 730f), V(0, 60f, 450f), "Mirada atrás: la ciudad entera bajo la luz.");
            Conexiones.Add(("Z09", "Escalinata (A5_TRAMO_3)", "Explanada", "A5", "Hueco en el pretil sur."));
            Conexiones.Add(("Z09", "Explanada", "Mundo 4", "A5", "A5_PUERTA_PERDON (hojas) + velo de luz."));
            Recorridos.Add(("Puerta del Perdón", new[] { V(0, y, 698), V(0, y, 726), V(0, yb, 733.5f) }));
            HalosYLuces(o, 2, 12f, 1.3f);
        }
    }
}
