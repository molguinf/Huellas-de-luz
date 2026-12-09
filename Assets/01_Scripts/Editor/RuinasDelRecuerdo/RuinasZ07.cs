using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public static partial class Mundo3
    {
        static readonly Color HierbaSeca = new Color(0.30f, 0.32f, 0.38f), PuntaSeca = new Color(0.56f, 0.56f, 0.60f);
        const float EstanqueR = 3.6f;

        // =====================================================================================================
        // Z07 · Jardines Petrificados (A3 · la fuente)
        // T1 (+63,4): llegada de la pasarela, acequia y estanque de A3_FUENTE, árbol antiguo, salida del atajo.
        // T2 (+72): huerto de árboles pálidos. T3 (+81): columnata y puerta hacia el Palacio (A3 + A4).
        // =====================================================================================================
        public static void Z07_Jardines(Obra o)
        {
            float y1 = Mapa.JardinT1Y, y2 = Mapa.JardinT2Y, y3 = Mapa.JardinT3Y;
            Vector3 fu = Mapa.A3Fuente;

            // ---------------------------------------------------------------- T1 con la acequia y el estanque recortados
            var t1poli = new List<Vector2> { new Vector2(68, 402), new Vector2(108.4f, 402) };
            float zc = fu.z - Mathf.Sqrt(EstanqueR * EstanqueR - 1.6f * 1.6f);
            t1poli.Add(new Vector2(108.4f, zc));
            float a0 = Mathf.Atan2(zc - fu.z, -1.6f) * Mathf.Rad2Deg;
            if (a0 < 0)
                a0 += 360f;
            float a1 = Mathf.Atan2(zc - fu.z, 1.6f) * Mathf.Rad2Deg;
            for (int i = 1; i < 20; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / 20f) * Mathf.Deg2Rad;
                t1poli.Add(new Vector2(fu.x + Mathf.Cos(a) * EstanqueR, fu.z + Mathf.Sin(a) * EstanqueR));
            }
            t1poli.Add(new Vector2(111.6f, zc));
            t1poli.AddRange(new[] { new Vector2(111.6f, 402), new Vector2(152, 402), new Vector2(152, 456), new Vector2(68, 456) });
            var t1 = new Pieza("Z07_TerrazaT1", V(110, y1, 430));
            Terraza(t1, t1poli, y1, 701, 12f);
            PretilBorde(t1, t1poli, y1, new[] { Hueco(105.75f, 402f, 2.4f), Hueco(68f, 407.1f, 3.2f) }, true);
            o.Cerrar(t1, "Escenario");

            var t2 = new Pieza("Z07_TerrazaT2", V(110, y2, 474));
            Terraza(t2, Rect(72, 452, 148, 496), y2, 702, 12f);
            PretilBorde(t2, Rect(72, 452, 148, 496), y2, new[] { Hueco(92, 452, 3f), Hueco(128, 452, 3f) }, true);
            o.Cerrar(t2, "Escenario");

            Vector2[] t3poli = Poli(76, 492, 144, 492, 144, 524, 92, 524, 81.2f, 509.6f, 76, 504);
            Vector3 puertaJP = V(86.6f, y3, 516.8f);
            var t3 = new Pieza("Z07_TerrazaT3", V(110, y3, 508));
            Terraza(t3, t3poli, y3, 703, 12f);
            PretilBorde(t3, t3poli, y3, new[] { Hueco(110, 492, 3f), Hueco(puertaJP.x, puertaJP.z, 6.2f) }, true);
            o.Cerrar(t3, "Escenario");

            // ---------------------------------------------------------------- escaleras entre terrazas
            var esc = new Pieza("Z07_Escaleras", V(110, y2, 470));
            foreach (float x in new[] { 92f, 128f })
            {
                Kit.Escalera(esc, V(x, y1, 436), V(x, y2, 452), 5f, true, y1 - 0.5f);
                Pilono(esc, V(x - 3.4f, y1, 435.2f), 5.5f, V(0, 0, -1));
                Pilono(esc, V(x + 3.4f, y1, 435.2f), 5.5f, V(0, 0, -1));
            }
            Kit.Escalera(esc, V(110, y2, 475), V(110, y3, 492), 6f, true, y2 - 0.5f);
            Pilono(esc, V(106.2f, y2, 474.2f), 5.5f, V(0, 0, -1));
            Pilono(esc, V(113.8f, y2, 474.2f), 5.5f, V(0, 0, -1));
            o.Cerrar(esc, "Escenario");

            // ---------------------------------------------------------------- calles claras para orientar
            var calles = new Pieza("Z07_Calles", V(110, y1, 440));
            Vector3[][] rutasT1 =
            {
                new[] { V(105.75f, y1, 404.5f), V(104.5f, y1, 427f), V(96, y1, 433f), V(92, y1, 435.6f) },
                new[] { V(104.5f, y1, 427f), V(116, y1, 427f), V(124, y1, 433f), V(128, y1, 435.6f) },
                new[] { V(104.6f, y1, 412f), V(80, y1, 411f), V(70.5f, y1, 409f) },
            };
            Vector3[][] rutasT2 =
            {
                new[] { V(92, y2, 452.5f), V(92, y2, 460), V(104, y2, 470), V(110, y2, 474.6f) },
                new[] { V(128, y2, 452.5f), V(128, y2, 460), V(116, y2, 470), V(110, y2, 474.6f) },
            };
            Vector3[] rutaT3 = { V(110, y3, 492.5f), V(110, y3, 500), V(96, y3, 508), V(89.2f, y3, 514.6f) };
            foreach (Vector3[] r in rutasT1)
                Calle(calles, r, 3f);
            foreach (Vector3[] r in rutasT2)
                Calle(calles, r, 3f);
            Calle(calles, rutaT3, 3.4f);
            o.Cerrar(calles, "Escenario");

            // ---------------------------------------------------------------- acequia, estanque y la fuente A3
            var est = new Pieza("Z07_Estanque", fu);
            Canal(est, 402f, zc + 0.4f, FondoCanal(402f), 62.3f);
            est.Piedra.Col = Kit.PiedraAzul;
            est.Piedra.Torno(fu, new[] { new Vector2(EstanqueR, y1), new Vector2(EstanqueR, 62.2f), new Vector2(0.01f, 62.2f) }.Desplazar(-fu.y), 40);
            est.Colision.Caja(V(fu.x, 61.95f, fu.z), new Vector3(EstanqueR * 2f, 0.5f, EstanqueR * 2f));
            o.Cerrar(est, "Escenario");

            var fuente = new Pieza("A3_FUENTE", fu) { Estatico = false };
            Vector3 b = V(fu.x, 62.2f, fu.z);
            fuente.Piedra.Col = Kit.PiedraClara;
            fuente.Piedra.Torno(b, new[]
            {
                new Vector2(1.0f, 0f), new Vector2(1.0f, 0.3f), new Vector2(0.55f, 0.5f), new Vector2(0.45f, 2.2f),
                new Vector2(1.8f, 2.35f), new Vector2(1.9f, 2.6f), new Vector2(1.6f, 2.7f), new Vector2(1.6f, 2.55f), new Vector2(0.4f, 2.5f),
                new Vector2(0.32f, 3.7f), new Vector2(0.95f, 3.8f), new Vector2(1.0f, 4.0f), new Vector2(0.8f, 4.05f), new Vector2(0.25f, 4.0f),
                new Vector2(0.2f, 4.6f), new Vector2(0.35f, 4.8f), new Vector2(0.01f, 5.3f),
            }, 24);
            fuente.Colision.Caja(b + Vector3.up * 1.3f, new Vector3(1.4f, 2.6f, 1.4f));
            fuente.Luz.Col = Kit.Cian;
            fuente.Luz.Emision = 0.6f;
            fuente.Luz.Eco = 1f;
            for (int k = 0; k < 4; k++)
            {
                Quaternion g = Quaternion.Euler(0f, k * 90f, 0f);
                Vector3 hacia = g * Vector3.back;
                RuinasSimbolos.Tallar(fuente.Luz, new Marco(b + Vector3.up * 2.48f + hacia * 1.91f, Quaternion.LookRotation(-hacia)), "hoja", 0.17f, 0.03f, 0.03f);
            }
            fuente.Luz.Emision = 0f;
            fuente.Luz.Eco = 0f;
            GameObject gf = o.Cerrar(fuente, "Interactivos", false);
            var surt = new Pieza("Surtidor", fu) { Estatico = false, Sombras = false, Activa = false };
            Disco(surt[Mat.Agua], b + Vector3.up * 2.62f, 1.6f);
            Disco(surt[Mat.Agua], b + Vector3.up * 3.97f, 0.8f);
            for (int k = 0; k < 6; k++)
            {
                float a = k / 6f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Caida(surt[Mat.Cascada], b + Vector3.up * 2.68f + d * 1.85f, d, 62.75f, 0.5f);
                Caida(surt[Mat.Cascada], b + Vector3.up * 4.02f + d * 0.98f, d, b.y + 2.62f, 0.3f);
            }
            GameObject gs = o.Cerrar(surt, "Interactivos", false);
            gs.transform.SetParent(gf.transform, true);
            var pi = new GameObject("PuntoInteraccion").transform;
            pi.SetParent(gf.transform, false);
            pi.position = V(fu.x - EstanqueR - 1.4f, y1, fu.z);
            pi.rotation = Quaternion.LookRotation(Vector3.right);
            var cam = new GameObject("Camara").transform;
            cam.SetParent(gf.transform, false);
            cam.position = V(fu.x - 9f, y1 + 3.4f, fu.z - 7f);
            cam.rotation = Quaternion.LookRotation(V(fu.x, y1 + 2.2f, fu.z + 3f) - cam.position);
            o.Halo("Halo", b + Vector3.up * 4.2f, 1.6f, Kit.Cian, "Interactivos", gf.transform);
            Registrar(o, "Interactivo", "A3_FUENTE", gf.transform, "Fuente del jardín (marca «hoja»). Confirmar cuando ambos depósitos estén llenos. Hijo «Surtidor» inactivo (agua de las tazas y caños).");
            Registrar(o, "Punto de interacción", "A3_FUENTE/PuntoInteraccion", pi, "Al oeste del estanque, fuera de la balaustrada.");
            Registrar(o, "Punto de cámara", "A3_FUENTE/Camara", cam, "Fuente con el árbol antiguo detrás.");
            Obra.HacerPrefab(gf, CarpetaPrefabs + "/Interactivos");
            var agJ = AguaPieza("A3_AGUA_Jardin", fu, false);
            var pts = new List<Vector3>();
            for (int i = 0; i <= 8; i++)
            {
                float z = Mathf.Lerp(402f, zc + 0.4f, i / 8f);
                pts.Add(V(110, Mathf.Lerp(FondoCanal(402f), 62.3f, i / 8f) + AguaSobreFondo, z));
            }
            for (int i = 0; i < 8; i++)
                CintaAgua(agJ[Mat.Agua], pts[i], pts[i + 1], 2.4f, i / 8f * 0.6f, (i + 1) / 8f * 0.6f);
            Disco(agJ[Mat.Agua], V(fu.x, 62.75f, fu.z), EstanqueR - 0.02f, 40);
            CerrarAgua(o, agJ, "Acequia y estanque de A3_FUENTE (llega desde A3_AGUA_C3).");

            // ---------------------------------------------------------------- árbol antiguo (seco / con flor)
            Vector3 ar = Mapa.ArbolAntiguo;
            var arbol = new Pieza("Z07_ArbolAntiguo", ar);
            Vector2[] octo = new Vector2[16];
            for (int i = 0; i < 16; i++)
                octo[i] = new Vector2(ar.x + Mathf.Cos(i / 16f * Mathf.PI * 2f) * 4.5f, ar.z + Mathf.Sin(i / 16f * Mathf.PI * 2f) * 4.5f);
            arbol.Piedra.Col = Kit.PiedraClara;
            arbol.Piedra.Prisma(octo, y1, y1 + 0.5f, false, false);
            arbol.Roca.Col = new Color(0.11f, 0.13f, 0.2f);
            var octoIn = new Vector2[16];
            for (int i = 0; i < 16; i++)
                octoIn[i] = Vector2.Lerp(new Vector2(ar.x, ar.z), octo[i], 0.93f);
            arbol.Roca.Prisma(octoIn, y1 + 0.45f, y1 + 0.5f, true, false);
            arbol.Colision.Prisma(octo, y1 - 0.5f, y1 + 0.5f, true, false);
            Kit.Arbol(arbol, ar + Vector3.up * 0.5f, 17f, 0, 7071, Mat.Liso, Kit.Petrificado, 1.7f);
            // Raíces que salen del parterre y se pierden en el pavimento (bajas, sin colisión).
            var rr = new System.Random(7072);
            arbol.Liso.Col = Kit.Petrificado * 0.92f;
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f + (float)rr.NextDouble() * 0.4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                if (Vector3.Dot(d, Vector3.back) > 0.7f)
                    continue;
                arbol.Liso.Tubo(new[] { ar + d * 3.8f + Vector3.up * 0.6f, ar + d * 5.2f + Vector3.up * 0.18f, ar + d * 6.6f + Vector3.up * 0.04f }, new[] { 0.32f, 0.16f, 0.04f }, 6, false);
            }
            o.Cerrar(arbol, "Escenario");
            var flor = new Pieza("Z07_ArbolAntiguo_Flor", ar) { Sombras = false, Activa = false };
            var tmp = new Pieza("tmp", ar);
            Kit.Arbol(tmp, ar + Vector3.up * 0.5f, 17f, 2, 7071, Mat.Liso, Kit.Petrificado, 1.7f, false);
            flor.Follaje.Anadir(tmp.Follaje);
            GameObject gFlor = o.Cerrar(flor, "Restaurado/JardinRestaurado", false);
            Registrar(o, "Restauración", gFlor.name, gFlor.transform, "Copa en flor del árbol antiguo (inactiva). Encaja con el tronco petrificado.");

            // ---------------------------------------------------------------- parterres, fuentes secas, árboles pálidos
            var dec = new Pieza("Z07_Jardin", V(110, y2, 460));
            var parterres = new List<(Vector2[] r, float y)>
            {
                (Rect(72, 416, 96, 424), y1), (Rect(118, 410, 148, 422), y1), (Rect(72, 440, 86, 451), y1), (Rect(134, 440, 148, 451), y1),
                (Rect(96, 439, 104, 451), y1), (Rect(116, 439, 124, 451), y1),
                (Rect(76, 456, 86, 470), y2), (Rect(134, 456, 144, 470), y2), (Rect(102, 454, 118, 463), y2), (Rect(76, 476, 100, 490), y2), (Rect(120, 476, 144, 490), y2),
                (Rect(132, 496, 142, 520), y3), (Rect(78, 494, 96, 502), y3),
            };
            foreach (var (r, y) in parterres)
                Parterre(dec, r, y);
            (Vector3 p, float h, int s)[] arboles =
            {
                (V(79, y1 + 0.32f, 445.5f), 7.5f, 711), (V(141, y1 + 0.32f, 445.5f), 8f, 712), (V(84, y1 + 0.32f, 420), 6.5f, 713), (V(140, y1 + 0.32f, 416), 7f, 714),
                (V(81, y2 + 0.32f, 463), 8.5f, 715), (V(139, y2 + 0.32f, 463), 8f, 716), (V(88, y2 + 0.32f, 483), 9f, 717), (V(132, y2 + 0.32f, 483), 8.5f, 718),
                (V(110, y2 + 0.32f, 458.5f), 7f, 719), (V(137, y3 + 0.32f, 508), 9f, 720),
            };
            foreach (var (p, h, s) in arboles)
                Kit.Arbol(dec, p, h, 0, s, Mat.Liso, Kit.Petrificado);
            FuenteSeca(dec, V(84, y1, 430));
            FuenteSeca(dec, V(136, y1, 430));
            FuenteSeca(dec, V(126, y3, 506));
            Estatua(dec, V(100, y1, 446), V(0, 0, -1), 2.4f, Pose.Leyendo, 731);
            Estatua(dec, V(120, y1, 446), V(0, 0, -1), 2.4f, Pose.Cargando, 732);
            // Pérgolas en T2 con enredaderas (seco: tallos; restaurado: flor).
            var rngP = new System.Random(733);
            foreach (float x in new[] { 84f, 136f })
            {
                for (int k = 0; k < 4; k++)
                    foreach (int sz in new[] { -1, 1 })
                        Kit.Columna(dec, V(x + (k - 1.5f) * 3.2f, y2, 473 + sz * 1.6f), 3.6f, 0.2f, -1f, false);
                dec.Liso.Col = Kit.Madera;
                for (int k = 0; k < 9; k++)
                    dec.Liso.Caja(V(x - 5.2f + k * 1.3f, y2 + 3.75f, 473), new Vector3(0.14f, 0.16f, 4.2f));
                dec.Liso.Caja(V(x, y2 + 3.62f, 471.4f), new Vector3(11f, 0.16f, 0.16f));
                dec.Liso.Caja(V(x, y2 + 3.62f, 474.6f), new Vector3(11f, 0.16f, 0.16f));
                Kit.Enredadera(dec.Follaje, V(x - 4.8f, y2 + 3.6f, 471.4f), V(x - 4.8f, y2 + 0.8f, 471.2f), V(0, 0, -1), 3f, rngP, HierbaSeca, false);
                Kit.Enredadera(dec.Follaje, V(x + 4.8f, y2 + 3.6f, 474.6f), V(x + 4.8f, y2 + 0.8f, 474.8f), V(0, 0, 1), 3f, rngP, HierbaSeca, false);
            }
            // Columnata del borde norte de T3, de cara al Palacio.
            for (float x = 96f; x <= 142f; x += 5.75f)
                Kit.Columna(dec, V(x, y3, 522.6f), 8f, 0.45f, ((int)x % 3 == 0) ? 0.55f : -1f);
            dec.Piedra.Col = Kit.PiedraClara;
            dec.Piedra.Caja(V(108, y3 + 8.45f, 522.6f), new Vector3(12.5f, 0.9f, 1.5f));
            dec.Piedra.Caja(V(130.75f, y3 + 8.45f, 522.6f), new Vector3(11.5f, 0.9f, 1.5f));
            Estatua(dec, V(100, y3, 518), V(-0.5f, 0, -1), 2.6f, Pose.MirandoAtras, 734);
            foreach (Vector3[] r in rutasT1)
                FarolesCalle(dec, r, 2.4f, 10f);
            foreach (Vector3[] r in rutasT2)
                FarolesCalle(dec, r, 2.4f, 10f);
            FarolesCalle(dec, rutaT3, 2.6f, 9f);
            o.Cerrar(dec, "Escenario");

            // Jardín seco (presente) y jardín restaurado (inactivo): mismos parterres.
            var seco = new Pieza("Z07_JardinSeco", V(110, y2, 460)) { Capa = CapaVegetacion, Sombras = false };
            var vivo = new Pieza("Z07_JardinVivo", V(110, y2, 460)) { Capa = CapaVegetacion, Sombras = false, Activa = false };
            int semilla = 740;
            foreach (var (r, y) in parterres)
            {
                Vector2[] dentro = Inset(r, 0.5f);
                Jardin(seco, dentro, y + 0.32f, 0.9f, semilla, 0f, null, HierbaSeca, PuntaSeca, 0.4f);
                Jardin(vivo, dentro, y + 0.32f, 1.5f, semilla + 500, 0.55f);
                semilla++;
            }
            // Hierba seca en las juntas del pavimento.
            var rngS = new System.Random(760);
            for (int i = 0; i < 90; i++)
            {
                float yy = i < 40 ? y1 : i < 70 ? y2 : y3;
                Vector3 c = yy == y1 ? V(70 + (float)rngS.NextDouble() * 80, yy, 404 + (float)rngS.NextDouble() * 48)
                    : yy == y2 ? V(74 + (float)rngS.NextDouble() * 72, yy, 454 + (float)rngS.NextDouble() * 36)
                    : V(80 + (float)rngS.NextDouble() * 62, yy, 494 + (float)rngS.NextDouble() * 26);
                Kit.Hierba(seco.Follaje, c, 0.3f, 5, 0.28f, rngS, HierbaSeca, PuntaSeca);
            }
            // Enredaderas en flor sobre las pérgolas (restaurado).
            foreach (float x in new[] { 84f, 136f })
                for (int k = 0; k < 3; k++)
                    Kit.Enredadera(vivo.Follaje, V(x - 4f + k * 4f, y2 + 3.8f, 473f), V(x - 4f + k * 4f, y2 + 2.2f, 473f), Vector3.up, 4f, rngP);
            GameObject gSeco = o.Cerrar(seco, "Presente/JardinSeco", false);
            GameObject gVivo = o.Cerrar(vivo, "Restaurado/JardinRestaurado", false);
            Registrar(o, "Presente", gSeco.name, gSeco.transform, "Hierba seca y tallos grises. Ocultar al resolver A3.");
            Registrar(o, "Restauración", gVivo.name, gVivo.transform, "Hierba azul y flores malva en los mismos parterres (inactivo).");
            foreach (Vector3 q in new[] { V(110, y1 + 6f, 433f), V(92, y2 + 4f, 470f), V(128, y2 + 4f, 470f), V(110, y3 + 4f, 506f) })
                o.LuzPuntual("Luz_JardinRestaurado", q, new Color(0.86f, 0.72f, 0.95f), 16f, 0.9f, "Restaurado/JardinRestaurado").gameObject.SetActive(false);

            // ---------------------------------------------------------------- atajo seguro a la Plaza (A3)
            Vector3[] at = Mapa.RutaAtajoPlaza;
            var atajo = new Pieza("Z07_Atajo", V(56, 58, 400));
            Kit.Camino(atajo, new[] { at[0], at[1] }, 5f, true, true, Kit.FondoNiebla, 0.14f, true);
            Kit.Camino(atajo, new[] { at[2], at[3], at[4] }, 5f, true, true, Kit.FondoNiebla, 0.14f, true);
            PretilRellano(atajo, at[1], at[1] - at[0], 5f, new[] { at[0], at[2] });
            PretilRellano(atajo, at[2], at[3] - at[2], 5f, new[] { at[1], at[3] });
            o.Cerrar(atajo, "Escenario");
            Variantes(o, "A3_ATAJO", (at[1] + at[2]) * 0.5f, Quaternion.identity,
                p => AtajoTramo(p, at[1], at[2], false),
                p => AtajoTramo(p, at[1], at[2], true),
                "Escalera del atajo Jardines → Plaza. Presente: derrumbada y cerrada con pretiles; restaurado al resolver A3 (el eco no se usa).");

            // ---------------------------------------------------------------- puerta y ruta al Palacio (A3 + A4)
            var muros = new Pieza("Z07_Puertas", puertaJP);
            Puerta(o, muros, "Puerta_JardinPalacio", Marco.Mirando(puertaJP, Mapa.RutaJardinPalacio[1]), 5f, 7.5f, 12.4f, 11f, 1.6f, "hoja", "A3 + A4: acceso al Palacio desde los Jardines");
            o.Cerrar(muros, "Escenario");
            var rp = new Pieza("Z07_RutaPalacio", V(72, 90, 548));
            Kit.Camino(rp, Mapa.RutaJardinPalacio, 5f, true, true, Kit.FondoNiebla, 0.14f, true);
            foreach (int i in new[] { 1, 3 })
                Kit.Farol(rp, Mapa.RutaJardinPalacio[i] + V(2.2f, 0, 0), Kit.TipoFarol.Pie, V(-1, 0, 0), 0.9f);
            o.Cerrar(rp, "Escenario");

            // ---------------------------------------------------------------- puntos para Codex
            Checkpoint(o, "CP_Z07_Llegada", V(105.75f, y1, 406f), fu, "Llegada desde la pasarela del acueducto.");
            Checkpoint(o, "CP_Z07_Fuente", V(103.6f, y1, 424f), fu, "Junto a la fuente.");
            Checkpoint(o, "CP_Z07_T2", V(110, y2, 470f), V(110, y3, 492), "Huerto (T2).");
            Checkpoint(o, "CP_Z07_T3", V(104, y3, 504f), puertaJP, "Ante la puerta del Palacio.");
            Checkpoint(o, "CP_Z07_Atajo", V(74.5f, y1, 410f), at[1], "Inicio del atajo.");
            Camara(o, "Z07_CAM_Llegada", V(104.4f, y1 + 3.2f, 405f), V(110, y1 + 4f, 432f), "La fuente y el árbol antiguo al llegar.");
            Camara(o, "A3_CAM_Jardin", V(128, y1 + 7f, 412f), V(108, y1 + 3f, 430f), "Jardín seco / restaurado desde el sureste.");
            Camara(o, "Z07_CAM_Terrazas", V(110, y1 + 2f, 440f), V(110, y3 + 4f, 495f), "Las tres terrazas en escalera.");
            Camara(o, "Z07_CAM_Palacio", V(110, y3 + 2f, 515f), Mapa.Palacio + V(0, 20, 0), "El Palacio desde la columnata.");
            Conexiones.Add(("Z07", "Pasarela del acueducto", "T1", "—", "Rampa del 3,5 %."));
            Conexiones.Add(("Z07", "T1", "T2 / T3", "—", "Dos escaleras a T2, una a T3."));
            Conexiones.Add(("Z07", "T1", "Plaza (atajo)", "A3", "A3_ATAJO restaurado + A3_PUERTA_ATAJO en la Plaza."));
            Conexiones.Add(("Z07", "T3", "Palacio", "A3 + A4", "Puerta_JardinPalacio; ruta con dos tramos de escalera."));
            Recorridos.Add(("Jardín T1 · fuente", new[] { V(105.75f, y1, 404.5f), V(104.5f, y1, 421f), V(104.5f, y1, 427f), V(116, y1, 427f) }));
            Recorridos.Add(("Jardín T1 → T3", new[] { V(104.5f, y1, 427f), V(92, y1, 435.6f), V(92, y2, 452.5f), V(104, y2, 470), V(110, y2, 474.6f), V(110, y3, 492.5f), V(96, y3, 508), V(89.2f, y3, 514.6f) }));
            Recorridos.Add(("Atajo (restaurado)", at));
            Recorridos.Add(("Jardines → Palacio", Mapa.RutaJardinPalacio));
            HalosYLuces(o, 2, 10f, 1.2f);
        }

        /// <summary>Fuente seca de jardín: taza de piedra con musgo y pedestal (colisión de cilindro aproximado).</summary>
        static void FuenteSeca(Pieza p, Vector3 b)
        {
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Torno(b, new[]
            {
                new Vector2(1.8f, 0f), new Vector2(1.8f, 0.55f), new Vector2(1.95f, 0.65f), new Vector2(1.95f, 0.72f), new Vector2(1.6f, 0.72f),
                new Vector2(1.6f, 0.25f), new Vector2(0.4f, 0.25f), new Vector2(0.3f, 1.6f), new Vector2(0.75f, 1.75f), new Vector2(0.75f, 1.85f),
                new Vector2(0.2f, 1.85f), new Vector2(0.15f, 2.3f), new Vector2(0.01f, 2.45f),
            }, 20);
            p.Roca.Col = new Color(0.14f, 0.17f, 0.24f);
            p.Roca.Torno(b + Vector3.up * 0.26f, new[] { new Vector2(1.58f, 0f), new Vector2(0.42f, 0f) }, 20);
            p.Colision.Caja(b + Vector3.up * 0.36f, new Vector3(3.6f, 0.72f, 3.6f));
        }

        /// <summary>Pretiles en los lados de un rellano de camino por los que no se entra ni se sale.</summary>
        static void PretilRellano(Pieza p, Vector3 c, Vector3 orientacion, float ancho, IList<Vector3> vecinos, bool balaustrada = true)
        {
            orientacion.y = 0f;
            var m = new Marco(c, Quaternion.LookRotation(orientacion.normalized));
            Vector3[] lados = { m.Z, -m.Z, -m.X, m.X };
            var usado = new bool[4];
            foreach (Vector3 vz in vecinos)
            {
                Vector3 d = vz - c;
                d.y = 0;
                d.Normalize();
                int mejor = 0;
                for (int k = 1; k < 4; k++)
                    if (Vector3.Dot(lados[k], d) > Vector3.Dot(lados[mejor], d))
                        mejor = k;
                usado[mejor] = true;
            }
            float h = ancho * 0.5f + 0.25f;
            for (int k = 0; k < 4; k++)
            {
                if (usado[k])
                    continue;
                Vector3 t = Vector3.Cross(Vector3.up, lados[k]);
                Kit.Pretil(p, new[] { c + lados[k] * h - t * h, c + lados[k] * h + t * h }, balaustrada, Kit.FondoNiebla);
            }
        }

        /// <summary>Tramo de escalera del atajo (como lo haría Kit.Camino) o su derrumbe con pretiles de cierre.</summary>
        static void AtajoTramo(Pieza p, Vector3 a, Vector3 b, bool entero)
        {
            Vector3 h = new Vector3(b.x - a.x, 0f, b.z - a.z);
            float largo = h.magnitude;
            Vector3 dir = h / largo;
            float r = Mathf.Min(2.5f, largo * 0.3f);
            Vector3 a2 = a + dir * r, b2 = b - dir * r;
            Vector3 lado = Vector3.Cross(Vector3.up, dir) * 2.75f;
            if (entero)
            {
                Kit.Escalera(p, a2, b2, 5f, false, Kit.FondoNiebla);
                Kit.Pretil(p, new[] { a2 - lado, b2 - lado }, true, Kit.FondoNiebla);
                Kit.Pretil(p, new[] { a2 + lado, b2 + lado }, true, Kit.FondoNiebla);
                return;
            }
            // Derrumbe: dos arranques cortos y pretiles que cierran ambos rellanos.
            Vector3 q1 = Vector3.Lerp(a2, b2, 0.16f), q2 = Vector3.Lerp(a2, b2, 0.86f);
            Kit.Escalera(p, a2, q1, 5f, false, Kit.FondoNiebla, Mat.Piedra, false);
            Kit.Escalera(p, q2, b2, 5f, false, Kit.FondoNiebla, Mat.Piedra, false);
            Vector3 l2 = Vector3.Cross(Vector3.up, dir) * 2.6f;
            Kit.Pretil(p, new[] { a2 - l2 - dir * 0.3f, a2 + l2 - dir * 0.3f }, true);
            Kit.Pretil(p, new[] { b2 - l2 + dir * 0.3f, b2 + l2 + dir * 0.3f }, true);
            Kit.Escombros(p, Vector3.Lerp(a2, b2, 0.5f) + Vector3.down * 12f, 3f, 10, 771, 0.8f);
        }
    }

    static class ExtensionesPerfil
    {
        /// <summary>Desplaza en Y un perfil de torno (para escribirlo en cotas absolutas).</summary>
        public static Vector2[] Desplazar(this Vector2[] perfil, float dy)
        {
            var r = new Vector2[perfil.Length];
            for (int i = 0; i < perfil.Length; i++)
                r[i] = new Vector2(perfil[i].x, perfil[i].y + dy);
            return r;
        }
    }
}
