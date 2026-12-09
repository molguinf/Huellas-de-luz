using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public static partial class Mundo3
    {
        // =====================================================================================================
        // Z03 · Barrio Perdido (A2 · los tres objetos)
        // =====================================================================================================
        public static void Z03_Barrio(Obra o)
        {
            float y = Mapa.BarrioY;
            Vector2[] barrio = Poli(-70, 168, -58, 178, -56, 262, -70, 270, -150, 266, -164, 232, -160, 176, -142, 164);
            var t = new Pieza("Z03_Terraza", Mapa.Barrio);
            Terraza(t, barrio, y, 301, 10f);
            PretilBorde(t, barrio, y, new[] { Hueco(-63.5f, 178.5f, 5.5f), Hueco(-62.5f, 261.5f, 5.5f) });
            o.Cerrar(t, "Escenario");

            // ---------------------------------------------------------------- calles: pavimento claro continuo para orientar
            var calles = new Pieza("Z03_Calles", Mapa.Barrio);
            Vector3[] entrada = { V(-67, y, 183), V(-90, y, 205), V(-101, y, 212) };
            Vector3[] aTaza = { V(-116.5f, y, 214), V(-133.6f, y, 210) };
            Vector3[] aCarta = { V(-108, y, 225), V(-108, y, 237.6f) };
            Vector3[] aFarol = { V(-114, y, 208), V(-124.6f, y, 186f) };   // alineada con la puerta (z 186)
            Vector3[] salida = { V(-101, y, 222), V(-95, y, 232), V(-80, y, 250), V(-66, y, 257) };
            foreach (Vector3[] c in new[] { entrada, aTaza, aCarta, aFarol, salida })
                Calle(calles, c, 3.2f);
            // Placita de Mara: anillo de losas claras y pozo seco en el centro.
            Anillo(calles.Piedra, Mapa.PlacitaMara, 9f, 7.6f, y + 0.012f, Kit.PiedraClara);
            Anillo(calles.Piedra, Mapa.PlacitaMara, 3.2f, 2.6f, y + 0.012f, Kit.PiedraClara);
            calles.Piedra.Col = Kit.PiedraAzul;
            calles.Piedra.Torno(Mapa.PlacitaMara, new[] { new Vector2(1.5f, 0f), new Vector2(1.5f, 0.85f), new Vector2(1.7f, 0.95f), new Vector2(1.7f, 1.05f), new Vector2(1.2f, 1.05f), new Vector2(1.2f, 0.3f), new Vector2(0.01f, 0.3f) }, 24);
            foreach (int s in new[] { -1, 1 })
                calles.Liso.Caja(Mapa.PlacitaMara + V(s * 1.35f, 1.9f, 0), new Vector3(0.16f, 1.8f, 0.16f));
            calles.Liso.Col = Kit.Madera;
            calles.Liso.Caja(Mapa.PlacitaMara + V(0, 2.85f, 0), new Vector3(3.1f, 0.16f, 0.16f));
            calles.Colision.Caja(Mapa.PlacitaMara + V(0, 0.55f, 0), new Vector3(3.4f, 1.1f, 3.4f));
            Kit.Relieve(calles, new Marco(Mapa.PlacitaMara + V(0, 0.55f, -1.62f), Quaternion.LookRotation(Vector3.forward)), "circulo", 0.28f);
            // Bancos de la placita.
            Banco(calles, Mapa.PlacitaMara + V(4.6f, 0, -6.2f), 35f);
            Banco(calles, Mapa.PlacitaMara + V(-6.8f, 0, -3.6f), -60f);
            o.Cerrar(calles, "Escenario");
            Habitante(o, "Mara", Mapa.Mara, Mapa.Mara + V(10f, 0, -5.5f), Personajes.Mara, Personajes.AccMara,
                "Habitante del barrio. En la placita, junto al pozo; mira hacia la calle de llegada.");

            // ---------------------------------------------------------------- las tres viviendas del acertijo
            Casa(o, "Z03_CasaTaza", Mapa.CasaTaza, 11f, 9f, 6.2f, Vector3.right, "taza", 311, 1, Kit.HojaMalva);
            Casa(o, "Z03_CasaCarta", Mapa.CasaCarta, 11f, 9f, 7.6f, Vector3.back, "carta", 312, 2, Kit.HojaAzul);
            Casa(o, "Z03_CasaFarol", Mapa.CasaFarol, 11f, 9f, 5.6f, Vector3.right, "farol", 313, 0, Kit.Violeta);

            ObjetoRecuerdo(o, "A2_TAZA", Mapa.A2Taza, Vector3.right, "taza", ModeloTaza, "Desayuno a las 08:00.");
            ObjetoRecuerdo(o, "A2_CARTA", Mapa.A2Carta, Vector3.back, "carta", ModeloCarta, "Despedida a las 12:00.");
            ObjetoRecuerdo(o, "A2_FAROL", Mapa.A2Farol, Vector3.right, "farol", ModeloFarol, "Evacuación a las 18:00.");

            // Mesa del desayuno (escena de la taza).
            var mobT = new Pieza("Z03_CasaTaza_Mesa", V(-139.5f, y, 207.8f));
            Mesa(mobT, V(-139.5f, y, 207.8f), 1.9f, 1.0f, 0f);
            Banco(mobT, V(-141.3f, y, 207.8f), 90f, 1.2f);
            o.Cerrar(mobT, "Escenario");

            EscenaRecuerdo(o, "A2_TAZA_Recuerdo", new[]
            {
                new Recordado(V(-141.2f, y, 207.8f), V(-139.5f, y, 207.8f), Pose.Sentado, 1.72f),
                new Recordado(V(-138.3f, y, 208.9f), V(-139.5f, y, 207.8f), Pose.Nino, 1.15f),
                new Recordado(V(-139.4f, y, 206.3f), V(-139.6f, y, 208.6f), Pose.Entregando, 1.68f, Personajes.Taza),
            }, V(-135.9f, y + 2.1f, 211.8f), V(-139.6f, y + 0.9f, 207.8f), "Desayuno a las 08:00: la familia alrededor de la mesa.");
            EscenaRecuerdo(o, "A2_CARTA_Recuerdo", new[]
            {
                new Recordado(V(-108.9f, y, 236.4f), V(-107f, y, 236.4f), Pose.Entregando, 1.7f, Personajes.Carta),
                new Recordado(V(-107.0f, y, 236.4f), V(-108.9f, y, 236.4f), Pose.Recibiendo, 1.66f),
                new Recordado(V(-109.9f, y, 237.6f), V(-107.5f, y, 236f), Pose.Nino, 1.1f),
            }, V(-103.6f, y + 2f, 232.2f), V(-108f, y + 1.2f, 236.6f), "Despedida a las 12:00, ante la puerta de la casa.");
            EscenaRecuerdo(o, "A2_FAROL_Recuerdo", new[]
            {
                new Recordado(V(-96.6f, y, 226.2f), V(-88f, y, 240f), Pose.Caminando, 1.74f, Personajes.FarolMano),
                new Recordado(V(-98.6f, y, 223.6f), V(-88f, y, 240f), Pose.Cargando, 1.7f, Personajes.Hatillo),
                new Recordado(V(-95.3f, y, 224.6f), V(-88f, y, 240f), Pose.Nino, 1.12f),
                new Recordado(V(-100.6f, y, 221.3f), V(-88f, y, 240f), Pose.MirandoAtras, 1.66f, Personajes.Hatillo),
                new Recordado(V(-94.2f, y, 229.2f), V(-88f, y, 240f), Pose.Caminando, 1.62f, Personajes.FarolMano),
            }, V(-105f, y + 2.6f, 213.6f), V(-96.5f, y + 1f, 226.5f), "Evacuación a las 18:00: los habitantes salen hacia la escalinata.");

            // ---------------------------------------------------------------- ruinas de relleno: manzanas fuera de las calles
            var rel = new Pieza("Z03_Ruinas", Mapa.Barrio);
            Ruina(rel, V(-84, y, 180), 10f, 7f, 4.6f, 331);
            Ruina(rel, V(-78, y, 218), 9f, 12f, 6.4f, 332, true);
            Ruina(rel, V(-128, y, 236), 10f, 10f, 5.8f, 333, true);
            Ruina(rel, V(-151, y, 232), 10f, 12f, 4.2f, 334);
            Ruina(rel, V(-120, y, 256), 12f, 8f, 6.8f, 335, true);
            Ruina(rel, V(-99, y, 255), 10f, 8f, 4.8f, 336);
            Ruina(rel, V(-98, y, 191), 8f, 10f, 5.2f, 337, true);
            Kit.Escombros(rel, V(-88, y, 228), 2.2f, 7, 341, 0.5f);
            Kit.Escombros(rel, V(-146, y, 196), 2.6f, 8, 342, 0.6f);
            Kit.Escombros(rel, V(-117, y, 247), 2f, 6, 343, 0.5f);
            Kit.Arbol(rel, V(-153, y, 212), 8.5f, 1, 344, Mat.Liso, new Color(0.18f, 0.2f, 0.3f));
            Kit.Arbol(rel, V(-66, y, 224), 7f, 2, 345, Mat.Liso, new Color(0.2f, 0.2f, 0.32f));
            Kit.Arbol(rel, V(-117, y, 222.5f), 7.5f, 0, 346, Mat.Liso, new Color(0.18f, 0.2f, 0.3f));
            Kit.Arbol(rel, V(-139, y, 256), 6f, 2, 347, Mat.Liso, new Color(0.2f, 0.2f, 0.32f));
            foreach (Vector3[] c in new[] { entrada, aTaza, aCarta, aFarol, salida })
                FarolesCalle(rel, c, 2.6f, 9f);
            o.Cerrar(rel, "Escenario");

            var veg = new Pieza("Z03_Vegetacion", Mapa.Barrio) { Capa = CapaVegetacion, Sombras = false };
            Jardin(veg, Rect(-160, 195, -147, 224), y, 0.6f, 351, 0.35f);
            Jardin(veg, Rect(-122, 170, -104, 180), y, 0.6f, 352, 0.4f);
            Jardin(veg, Rect(-72, 196, -61, 240), y, 0.6f, 353, 0.4f, new[] { new Vector3(-66, 224, 1.2f) });
            Jardin(veg, Rect(-145, 248, -128, 262), y, 0.55f, 354, 0.35f);
            Jardin(veg, Rect(-92, 168, -74, 176), y, 0.5f, 355, 0.3f);
            o.Cerrar(veg, "Vegetacion");

            // ---------------------------------------------------------------- puntos para Codex
            Checkpoint(o, "CP_Z03_Entrada", V(-69, y, 185), Mapa.PlacitaMara, "Entrada al barrio desde la senda del puente.");
            Checkpoint(o, "CP_Z03_Placita", Mapa.PlacitaMara + V(4, 0, -4), Mapa.PlacitaMara, "Placita de Mara.");
            Checkpoint(o, "CP_Z03_Salida", V(-68, y, 254), V(-60, y, 265), "Pie de la Escalinata de los Relojes.");
            Camara(o, "Z03_CAM_Llegada", V(-66, y + 5.5f, 180), V(-112, y + 2f, 222), "Primera vista del barrio con la torre del reloj al fondo.");
            Camara(o, "Z03_CAM_Placita", V(-96, y + 4.2f, 205), Mapa.PlacitaMara + V(0, 1.2f, 0), "Placita, Mara y las tres calles.");
            Camara(o, "Z03_CAM_TorreReloj", Mapa.PlacitaMara + V(0, 3f, 0), Mapa.TorreReloj + V(0, 30, 0), "La torre del reloj vista desde el barrio.");
            Conexiones.Add(("Z03", "Senda del puente", "Placita", "A1", "Calle de entrada con pavimento claro."));
            Conexiones.Add(("Z03", "Placita", "Casas taza / carta / farol", "—", "Tres calles directas, sin callejones; puertas siempre abiertas."));
            Conexiones.Add(("Z03", "Placita", "Escalinata de los Relojes", "—", "Calle de salida al noreste."));
            Recorridos.Add(("Barrio · entrada", entrada));
            Recorridos.Add(("Barrio · casa taza", new[] { Mapa.PlacitaMara + V(-8.5f, 0, -2), aTaza[1], Mapa.A2Taza + V(1.3f, 0, 0) }));
            Recorridos.Add(("Barrio · casa carta", new[] { Mapa.PlacitaMara + V(0, 0, 9), aCarta[1], Mapa.A2Carta + V(0, 0, -1.3f) }));
            Recorridos.Add(("Barrio · casa farol", new[] { Mapa.PlacitaMara + V(-6.5f, 0, -8), aFarol[1], V(-128f, y, 186f), Mapa.A2Farol + V(1.3f, 0, 0) }));
            Recorridos.Add(("Barrio · salida", salida));
            HalosYLuces(o, 2, 9f, 1.2f);
        }

        /// <summary>Banda de losas claras sobre el pavimento (sin colisión, 1,5 cm sobre el suelo) con bordillos rasos.</summary>
        static void Calle(Pieza p, IList<Vector3> pts, float ancho)
        {
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 d = b - a;
                d.y = 0;
                float largo = d.magnitude;
                var m = new Marco((a + b) * 0.5f + Vector3.up * 0.015f, Quaternion.LookRotation(d));
                p.Piedra.Col = Kit.PiedraLavanda;
                p.Piedra.Caja(m, new Vector3(0, -0.01f, 0), new Vector3(ancho, 0.02f, largo + ancho * 0.6f));
                p.Piedra.Col = Kit.PiedraClara;
                foreach (int s in new[] { -1, 1 })
                    p.Piedra.Caja(m, new Vector3(s * (ancho * 0.5f + 0.12f), -0.005f, 0), new Vector3(0.24f, 0.03f, largo + ancho * 0.6f));
            }
        }

        /// <summary>Corona plana de losas (anillo) a la altura y.</summary>
        static void Anillo(Malla v, Vector3 c, float rFuera, float rDentro, float y, Color col)
        {
            v.Col = col;
            int n = 40;
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                Vector3 o0 = new Vector3(c.x + Mathf.Cos(a0) * rFuera, y, c.z + Mathf.Sin(a0) * rFuera);
                Vector3 o1 = new Vector3(c.x + Mathf.Cos(a1) * rFuera, y, c.z + Mathf.Sin(a1) * rFuera);
                Vector3 i0 = new Vector3(c.x + Mathf.Cos(a0) * rDentro, y, c.z + Mathf.Sin(a0) * rDentro);
                Vector3 i1 = new Vector3(c.x + Mathf.Cos(a1) * rDentro, y, c.z + Mathf.Sin(a1) * rDentro);
                v.Quad(i0, o0, o1, i1, Vector3.up);
            }
        }

        /// <summary>Faroles de poste a un lado de una calle, cada <paramref name="cada"/> m, sin tocar sus extremos.</summary>
        static void FarolesCalle(Pieza p, IList<Vector3> pts, float lado, float cada)
        {
            float acumulado = cada * 0.5f;
            int k = 0;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 d = b - a;
                d.y = 0;
                float largo = d.magnitude;
                Vector3 der = Vector3.Cross(Vector3.up, d.normalized);
                for (float s = acumulado; s < largo - 3f; s += cada)
                {
                    if (s < 3f)
                        continue;
                    float sg = (k++ % 2 == 0) ? 1f : -1f;
                    Kit.Farol(p, a + d.normalized * s + der * lado * sg, Kit.TipoFarol.Poste, -der * sg);
                }
                acumulado = Mathf.Repeat(acumulado - largo, cada);
            }
        }

        static void Banco(Pieza p, Vector3 b, float giroY, float largo = 2.2f)
        {
            var m = new Marco(b, giroY);
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(m, new Vector3(0, 0.42f, 0), new Vector3(largo, 0.12f, 0.6f));
            p.Piedra.Col = Kit.PiedraAzul;
            foreach (int s in new[] { -1, 1 })
                p.Piedra.Caja(m, new Vector3(s * (largo * 0.5f - 0.25f), 0.18f, 0), new Vector3(0.3f, 0.36f, 0.5f));
            p.Colision.Caja(m, new Vector3(0, 0.24f, 0), new Vector3(largo, 0.48f, 0.6f));
        }

        static void Mesa(Pieza p, Vector3 c, float largo, float ancho, float giroY)
        {
            var m = new Marco(c, giroY);
            p.Liso.Col = Kit.Madera;
            p.Liso.Caja(m, new Vector3(0, 0.76f, 0), new Vector3(largo, 0.08f, ancho));
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    p.Liso.Caja(m, new Vector3(sx * (largo * 0.5f - 0.12f), 0.36f, sz * (ancho * 0.5f - 0.12f)), new Vector3(0.09f, 0.72f, 0.09f));
            p.Liso.Col = Kit.Ceramica;
            p.Liso.Torno(m.P(-0.4f, 0.8f, 0.1f), new[] { new Vector2(0.01f, 0f), new Vector2(0.16f, 0.01f), new Vector2(0.2f, 0.05f) }, 10);
            p.Liso.Torno(m.P(0.45f, 0.8f, -0.15f), new[] { new Vector2(0.01f, 0f), new Vector2(0.05f, 0.005f), new Vector2(0.055f, 0.09f) }, 8);
            p.Colision.Caja(m, new Vector3(0, 0.4f, 0), new Vector3(largo, 0.8f, ancho));
        }

        /// <summary>
        /// Vivienda del acertijo: cuatro muros con ventanas, puerta en arco abierta (2,6 m) en la cara <paramref name="puerta"/>,
        /// símbolo encendido sobre el dintel, toldo de color, mobiliario. techo: 0 sin techo, 1 a medias, 2 entero con balcón.
        /// </summary>
        static void Casa(Obra o, string id, Vector3 c, float ancho, float fondo, float alto, Vector3 puerta, string simbolo, int semilla, int techo, Color toldo)
        {
            var p = new Pieza(id, c);
            float t = 0.6f;
            var rng = new System.Random(semilla);
            p.Piedra.Suelo = c.y;
            // Suelo interior de baldosas (2 cm sobre el pavimento, sin colisión propia).
            p.Piedra.Col = new Color(0.30f, 0.32f, 0.44f);
            p.Piedra.Caja(c + Vector3.up * 0.01f, new Vector3(ancho - t * 2f, 0.02f, fondo - t * 2f));
            Vector3[] caras = { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            foreach (Vector3 f in caras)
            {
                bool esX = Mathf.Abs(f.x) > 0.5f;
                float largo = esX ? fondo + t : ancho + t;
                float medio = esX ? ancho * 0.5f - t * 0.5f : fondo * 0.5f - t * 0.5f;
                // El marco mira hacia dentro: −Z queda fuera (relieves y faroles hacia la calle).
                var m = new Marco(c + f * medio, Quaternion.LookRotation(-f));
                if (f == puerta)
                {
                    Kit.ArcoMuro(p, m, largo, alto, t, 2.6f, 2.5f, TipoArco.Lobulado);
                    Kit.Relieve(p, new Marco(m.P(0, 4.6f, -t * 0.5f - 0.1f), m.Rot), simbolo, 0.55f, true);
                    // Toldo de tela sobre la puerta, apoyado en dos ménsulas.
                    p.Follaje.Col = toldo;
                    Vector3 a0 = m.P(-1.9f, 3.75f, -t * 0.5f), a1 = m.P(1.9f, 3.75f, -t * 0.5f);
                    Vector3 b0 = m.P(-1.9f, 3.25f, -t * 0.5f - 1.4f), b1 = m.P(1.9f, 3.25f, -t * 0.5f - 1.4f);
                    p.Follaje.QuadDoble(a0, a1, b1, b0);
                    p.Liso.Col = Kit.Metal;
                    p.Liso.Tubo(new[] { m.P(-1.9f, 3.0f, -t * 0.5f), b0 }, 0.04f, 4);
                    p.Liso.Tubo(new[] { m.P(1.9f, 3.0f, -t * 0.5f), b1 }, 0.04f, 4);
                    Kit.Farol(p, m.P(-2.3f, 2.6f, -t * 0.5f - 0.05f), Kit.TipoFarol.Pared, -f);
                    // Maceteros con flores a los lados de la puerta.
                    foreach (int s in new[] { -1, 1 })
                    {
                        p.Piedra.Col = Kit.PiedraClara;
                        p.Piedra.Caja(m, new Vector3(s * 2.9f, 0.3f, -t * 0.5f - 0.4f), new Vector3(0.9f, 0.6f, 0.6f));
                        Kit.Flores(p.Follaje, m.P(s * 2.9f, 0.62f, -t * 0.5f - 0.4f), 0.35f, 6, 0.3f, rng, Kit.Malva);
                    }
                }
                else if (techo == 0 && f == -puerta)
                    Kit.MuroRoto(p, m, largo, alto, 2.4f, t, semilla + 7);
                else
                    Kit.MuroVentanas(p, m, largo, alto, t, esX ? 2 : 3, 1.1f, 1.2f, 1.2f, TipoArco.Apuntado);
            }
            // Esquinales y zócalo.
            p.Piedra.Col = Kit.PiedraClara;
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    p.Piedra.Caja(c + new Vector3(sx * (ancho * 0.5f - 0.2f), alto * 0.5f, sz * (fondo * 0.5f - 0.2f)), new Vector3(0.9f, alto + 0.3f, 0.9f));
            p.Piedra.Suelo = float.NaN;
            // Cubierta.
            float yTecho = c.y + alto + 0.25f;
            if (techo >= 1)
            {
                p.Liso.Col = Kit.Madera;
                int vigas = Mathf.RoundToInt(ancho / 1.6f);
                for (int i = 0; i <= vigas; i++)
                {
                    float x = -ancho * 0.5f + 0.6f + (ancho - 1.2f) * i / vigas;
                    if (techo == 1 && i % 3 == 2)
                        continue;
                    p.Liso.Caja(c + new Vector3(x, alto - 0.2f, 0), new Vector3(0.22f, 0.26f, fondo - 0.4f));
                }
                Color teja = new Color(0.33f, 0.30f, 0.45f);
                p.Piedra.Col = teja;
                float cumbre = 2.2f;
                foreach (int s in new[] { -1, 1 })
                {
                    if (techo == 1 && s > 0)
                    {
                        // Faldón hundido: solo un trozo colgando.
                        var m1 = new Marco(c + new Vector3(0, alto + 0.6f, s * fondo * 0.2f), Quaternion.Euler(s * -38f, 0, 8f));
                        p.Piedra.Caja(m1, Vector3.zero, new Vector3(ancho * 0.45f, 0.18f, fondo * 0.4f));
                        continue;
                    }
                    var m2 = new Marco(c + new Vector3(0, alto + 0.25f + cumbre * 0.5f, s * fondo * 0.25f), Quaternion.Euler(s * Mathf.Atan2(cumbre, fondo * 0.5f) * Mathf.Rad2Deg, 0, 0));
                    p.Piedra.Caja(m2, Vector3.zero, new Vector3(ancho + 0.8f, 0.22f, fondo * 0.5f / Mathf.Cos(Mathf.Atan2(cumbre, fondo * 0.5f)) + 0.6f));
                }
                p.Piedra.Col = Kit.PiedraClara;
                foreach (int sx in new[] { -1, 1 })
                {
                    // Hastiales triangulares.
                    var tri = new List<Vector2> { new Vector2(-fondo * 0.5f, 0), new Vector2(fondo * 0.5f, 0), new Vector2(0, cumbre) };
                    Kit.ExtruirXY(p.Piedra, new Marco(c + new Vector3(sx * (ancho * 0.5f - 0.3f), alto + 0.25f, 0), Quaternion.Euler(0, -90, 0)), tri, -0.3f, 0.3f);
                }
            }
            if (techo == 2)
            {
                // Balcón sobre la puerta.
                Vector3 f = puerta;
                var m = new Marco(c + f * (Mathf.Abs(f.x) > 0.5f ? ancho * 0.5f : fondo * 0.5f), Quaternion.LookRotation(-f));
                p.Piedra.Col = Kit.PiedraClara;
                p.Piedra.Caja(m, new Vector3(0, 5.6f, -0.8f), new Vector3(3.6f, 0.25f, 1.6f));
                for (int k = -4; k <= 4; k++)
                    p.Piedra.Torno(m.P(k * 0.4f, 5.72f, -1.5f), new[] { new Vector2(0.07f, 0), new Vector2(0.11f, 0.3f), new Vector2(0.06f, 0.75f), new Vector2(0.1f, 0.8f) }, 8);
                p.Piedra.Caja(m, new Vector3(0, 6.57f, -1.5f), new Vector3(3.6f, 0.12f, 0.24f));
                Kit.Enredadera(p.Follaje, m.P(1.6f, 6.5f, -1.55f), m.P(1.6f, 3.4f, -1.6f), -f, 3f, rng);
                // El balcón queda por encima del relieve (cara inferior a 5,5 m) y no tapa la entrada.
            }
            // Mobiliario: estantería y cama/arcón contra el muro del fondo.
            Vector3 fondoDir = -puerta;
            Vector3 lado = Vector3.Cross(Vector3.up, fondoDir);
            float prof = Mathf.Abs(fondoDir.x) > 0.5f ? ancho * 0.5f : fondo * 0.5f;
            float anchoLado = Mathf.Abs(fondoDir.x) > 0.5f ? fondo * 0.5f : ancho * 0.5f;
            var mf = new Marco(c + fondoDir * (prof - t - 0.35f), Quaternion.LookRotation(-fondoDir));
            p.Liso.Col = Kit.Madera;
            p.Liso.Caja(mf, new Vector3(anchoLado - 1.6f, 1.1f, 0), new Vector3(1.8f, 2.2f, 0.5f));
            p.Liso.Col = Kit.Ceramica;
            for (int k = 0; k < 4; k++)
                p.Liso.Torno(mf.P(anchoLado - 2.2f + k * 0.4f, 1.62f, 0), new[] { new Vector2(0.01f, 0), new Vector2(0.11f, 0.02f), new Vector2(0.12f, 0.16f), new Vector2(0.06f, 0.26f), new Vector2(0.07f, 0.32f) }, 8);
            p.Colision.Caja(mf, new Vector3(anchoLado - 1.6f, 1.1f, 0), new Vector3(1.8f, 2.2f, 0.5f));
            p.Liso.Col = Kit.Tela;
            p.Liso.Caja(mf, new Vector3(-anchoLado + 2.2f, 0.3f, -0.35f), new Vector3(2.2f, 0.6f, 1.2f));
            p.Colision.Caja(mf, new Vector3(-anchoLado + 2.2f, 0.3f, -0.35f), new Vector3(2.2f, 0.6f, 1.2f));
            Kit.Escombros(p, c + lado * (anchoLado - 1.5f) + puerta * 1.5f, 0.8f, 4, semilla + 3, 0.35f);
            // Enredaderas por fuera.
            Kit.Enredadera(p.Follaje, c + lado * (anchoLado + 0.35f) + Vector3.up * (alto - 0.2f), c + lado * (anchoLado + 0.35f) + Vector3.up * 1.2f + puerta, lado, 4f, rng);
            GameObject goCasa = o.Cerrar(p, "Escenario");
            Registrar(o, "Vivienda", id, goCasa.transform, $"Puerta abierta al {(puerta == Vector3.right ? "este" : puerta == Vector3.back ? "sur" : "norte")}, símbolo «{simbolo}» encendido sobre el dintel.");
        }

        /// <summary>Manzana en ruina, no visitable: muros rotos y escombros (colisión simple de caja).</summary>
        static void Ruina(Pieza p, Vector3 c, float ancho, float fondo, float alto, int semilla, bool ventanas = false)
        {
            float t = 0.6f;
            p.Piedra.Suelo = c.y;
            int i = 0;
            foreach (Vector3 f in new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back })
            {
                bool esX = Mathf.Abs(f.x) > 0.5f;
                float largo = esX ? fondo + t : ancho + t;
                float medio = esX ? ancho * 0.5f - t * 0.5f : fondo * 0.5f - t * 0.5f;
                var m = new Marco(c + f * medio, Quaternion.LookRotation(-f));
                if (ventanas && i % 2 == 0)
                    Kit.MuroVentanas(p, m, largo, alto, t, esX ? 2 : 3, 1.1f, 1.3f, 1.3f, TipoArco.Lobulado);
                else
                    Kit.MuroRoto(p, m, largo, alto, alto * 0.35f, t, semilla + i);
                i++;
            }
            p.Piedra.Suelo = float.NaN;
            Kit.Escombros(p, c, Mathf.Min(ancho, fondo) * 0.3f, 6, semilla + 11, 0.6f);
            p.Colision.Caja(c + Vector3.up * alto * 0.5f, new Vector3(ancho, alto, fondo));
        }

        /// <summary>
        /// Objeto de recuerdo del acertijo A2 sobre su pedestal con el símbolo. El pedestal es escenario; el objeto es
        /// independiente (Interactivos) con PuntoInteraccion, Camara y halo; su escena de recuerdo se nombra {id}_Recuerdo.
        /// </summary>
        static void ObjetoRecuerdo(Obra o, string id, Vector3 pos, Vector3 hacia, string simbolo, System.Action<Malla, Vector3, Vector3> modelo, string nota)
        {
            var ped = new Pieza(id + "_Pedestal", pos, Quaternion.LookRotation(-hacia));
            var m = new Marco(pos, Quaternion.LookRotation(-hacia));
            ped.Piedra.Col = Kit.PiedraAzul;
            ped.Piedra.Torno(pos, new[] { new Vector2(0.55f, 0f), new Vector2(0.55f, 0.18f), new Vector2(0.4f, 0.26f), new Vector2(0.32f, 0.9f), new Vector2(0.48f, 1.0f), new Vector2(0.48f, 1.08f), new Vector2(0.01f, 1.08f) }, 16);
            ped.Luz.Col = Kit.Cian;
            ped.Luz.Emision = 0.6f;
            ped.Luz.Eco = 1f;
            RuinasSimbolos.Tallar(ped.Luz, new Marco(m.P(0, 0.6f, -0.36f), m.Rot), simbolo, 0.17f, 0.03f, 0.03f);
            ped.Colision.Caja(pos + Vector3.up * 0.54f, new Vector3(0.9f, 1.08f, 0.9f));
            o.Cerrar(ped, "Escenario");

            var obj = new Pieza(id, pos + Vector3.up * 1.08f, Quaternion.LookRotation(-hacia)) { Estatico = false };
            modelo(obj.Liso, pos + Vector3.up * 1.08f, -hacia);
            GameObject go = o.Cerrar(obj, "Interactivos", false);
            o.Halo("Halo", pos + Vector3.up * 1.25f, 0.9f, Kit.Cian, "Interactivos", go.transform);
            var pi = new GameObject("PuntoInteraccion").transform;
            pi.SetParent(go.transform, false);
            pi.position = pos + hacia * 1.3f;
            pi.rotation = Quaternion.LookRotation(-hacia);
            var cam = new GameObject("Camara").transform;
            cam.SetParent(go.transform, false);
            Vector3 lado = Vector3.Cross(Vector3.up, hacia);
            cam.position = pos + hacia * 2.6f + lado * 1.1f + Vector3.up * 1.9f;
            cam.rotation = Quaternion.LookRotation(pos + Vector3.up * 1.15f - cam.position);
            Registrar(o, "Interactivo", id, go.transform, $"Objeto de recuerdo «{simbolo}». {nota} Escena: {id}_Recuerdo.");
            Registrar(o, "Punto de interacción", id + "/PuntoInteraccion", pi, "");
            Registrar(o, "Punto de cámara", id + "/Camara", cam, "Encuadre del objeto sobre su pedestal.");
            Obra.HacerPrefab(go, CarpetaPrefabs + "/Interactivos");
        }

        static void ModeloTaza(Malla v, Vector3 b, Vector3 frente)
        {
            var m = new Marco(b, Quaternion.LookRotation(-frente));
            v.Col = Kit.Ceramica;
            v.Torno(b, new[] { new Vector2(0.01f, 0f), new Vector2(0.18f, 0.005f), new Vector2(0.21f, 0.03f), new Vector2(0.02f, 0.03f) }, 16);
            v.Torno(b + Vector3.up * 0.03f, new[] { new Vector2(0.01f, 0f), new Vector2(0.07f, 0.005f), new Vector2(0.09f, 0.06f), new Vector2(0.1f, 0.15f), new Vector2(0.085f, 0.15f), new Vector2(0.075f, 0.03f), new Vector2(0.01f, 0.03f) }, 16);
            var asa = new List<Vector3>();
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.Lerp(-1.4f, 1.4f, i / 8f);
                asa.Add(m.P(0.1f + Mathf.Cos(a) * 0.045f, 0.03f + 0.08f + Mathf.Sin(a) * 0.045f, 0));
            }
            v.Tubo(asa, 0.012f, 5);
            v.Col = Kit.Cian;
            v.Emision = 0.4f;
            v.Caja(m, new Vector3(0, 0.125f, 0), new Vector3(0.14f, 0.005f, 0.14f));
            v.Emision = 0f;
        }

        static void ModeloCarta(Malla v, Vector3 b, Vector3 frente)
        {
            var m = new Marco(b, Quaternion.LookRotation(-frente) * Quaternion.Euler(-70f, 0f, 0f));
            v.Col = Kit.Papel;
            v.Caja(new Marco(b + Vector3.up * 0.02f, Quaternion.LookRotation(-frente) * Quaternion.Euler(0f, 12f, 0f)), Vector3.zero, new Vector3(0.36f, 0.025f, 0.26f));
            v.Caja(m, new Vector3(0, 0.12f, 0.04f), new Vector3(0.3f, 0.2f, 0.012f));
            v.Col = Kit.HojaMalva;
            v.Caja(m, new Vector3(0, 0.12f, 0.03f), new Vector3(0.06f, 0.06f, 0.02f));
            v.Col = Kit.Cian;
            v.Emision = 0.3f;
            v.Caja(m, new Vector3(0, 0.12f, 0.018f), new Vector3(0.03f, 0.03f, 0.012f));
            v.Emision = 0f;
        }

        static void ModeloFarol(Malla v, Vector3 b, Vector3 frente)
        {
            v.Col = Kit.Metal;
            v.Torno(b, new[] { new Vector2(0.14f, 0f), new Vector2(0.14f, 0.04f), new Vector2(0.1f, 0.06f), new Vector2(0.01f, 0.06f) }, 8);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    v.Caja(b + new Vector3(sx * 0.085f, 0.2f, sz * 0.085f), new Vector3(0.025f, 0.28f, 0.025f));
            v.Torno(b + Vector3.up * 0.34f, new[] { new Vector2(0.14f, 0f), new Vector2(0.1f, 0.08f), new Vector2(0.03f, 0.14f), new Vector2(0.01f, 0.14f) }, 8);
            v.Tubo(new[] { b + V(0, 0.47f, -0.05f), b + V(0, 0.55f, 0), b + V(0, 0.47f, 0.05f) }, 0.01f, 4);
            v.Col = Kit.LuzFarol;
            v.Emision = 1.2f;
            v.Eco = 1f;
            v.Torno(b + Vector3.up * 0.07f, new[] { new Vector2(0.01f, 0f), new Vector2(0.075f, 0.02f), new Vector2(0.08f, 0.2f), new Vector2(0.05f, 0.26f), new Vector2(0.01f, 0.27f) }, 8);
            v.Emision = 0f;
            v.Eco = 0f;
        }

        // =====================================================================================================
        // Z05 · Plaza de los Relojes (A2 · la hora detenida)
        // =====================================================================================================
        public static void Z05_Plaza(Obra o)
        {
            float y = Mapa.PlazaY;
            Vector2[] plaza = Poli(-30, 295, 30, 295, 45, 310, 45, 370, 35, 385, -35, 385, -45, 370, -45, 310);
            var t = new Pieza("Z05_Terraza", Mapa.Plaza);
            Terraza(t, plaza, y, 501, 14f);
            PretilBorde(t, plaza, y, new[]
            {
                Hueco(Mapa.PuertaPlazaOeste.x, Mapa.PuertaPlazaOeste.z, 6.2f), Hueco(Mapa.PuertaPlazaEste.x, Mapa.PuertaPlazaEste.z, 6.2f),
                Hueco(Mapa.PuertaPlazaArchivo.x, Mapa.PuertaPlazaArchivo.z, 6.2f), Hueco(Mapa.PuertaPlazaAtajo.x, Mapa.PuertaPlazaAtajo.z, 6.2f),
            }, true);
            // Rosa horaria incrustada en el pavimento alrededor del reloj central: 24 radios y anillos.
            Anillo(t.Piedra, V(0, y, 336), 13.5f, 12.9f, y + 0.012f, Kit.PiedraClara);
            Anillo(t.Piedra, V(0, y, 336), 6.2f, 5.6f, y + 0.012f, Kit.PiedraClara);
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                var m = new Marco(V(0, y + 0.012f, 336) + d * 9.55f, Quaternion.LookRotation(d));
                t.Piedra.Col = i % 4 == 0 ? Kit.PiedraLavanda : Kit.PiedraClara;
                t.Piedra.Caja(m, new Vector3(0, -0.005f, 0), new Vector3(i % 4 == 0 ? 0.5f : 0.22f, 0.02f, 6.7f));
            }
            // Calles claras desde las cuatro puertas hasta la rosa.
            Calle(t, new[] { V(-43, y, 335.5f), V(-13.5f, y, 335.5f) }, 3.6f);
            Calle(t, new[] { V(43, y, 325), V(14f, y, 331f) }, 3.6f);
            Calle(t, new[] { V(-30, y, 383), V(-9.5f, y, 345.5f) }, 3.6f);
            Calle(t, new[] { V(30, y, 383), V(9.5f, y, 345.5f) }, 3.6f);
            o.Cerrar(t, "Escenario");

            // ---------------------------------------------------------------- torre del reloj monumental
            TorreDelReloj(o, Mapa.TorreReloj);

            // ---------------------------------------------------------------- tres relojes de pedestal y el reloj central
            RelojPedestal(o, "A2_RELOJ_TAZA", Mapa.RelojTaza, "taza", "08");
            RelojPedestal(o, "A2_RELOJ_CARTA", Mapa.RelojCarta, "carta", "12");
            RelojPedestal(o, "A2_RELOJ_FAROL", Mapa.RelojFarol, "farol", "18");
            RelojCentral(o, Mapa.A2Confirmar);

            // ---------------------------------------------------------------- columnatas y arquerías del perímetro
            var arq = new Pieza("Z05_Arquerias", Mapa.Plaza);
            // Pórtico oeste (al norte y al sur de la puerta) y este, columnas con arquitrabe; algunas caídas.
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 40.5f;
                for (float z = 312; z <= 368; z += 6.5f)
                {
                    if ((s < 0 && Mathf.Abs(z - Mapa.PuertaPlazaOeste.z) < 7f) || (s > 0 && Mathf.Abs(z - Mapa.PuertaPlazaEste.z) < 7f))
                        continue;
                    bool rota = (int)(z * 7 + s * 13) % 5 == 0;
                    Kit.Columna(arq, V(x, y, z), 9f, 0.48f, rota ? 0.5f : -1f);
                    if (!rota)
                        Kit.Enredadera(arq.Follaje, V(x - s * 0.5f, y + 8.6f, z), V(x - s * 0.5f, y + 3f, z), V(-s, 0, 0), 3f, new System.Random((int)z));
                }
            }
            // Muro del fondo norte entre las dos puertas, con hornacinas y estatuas.
            Kit.MuroVentanas(arq, new Marco(V(0, y, 384), 0f), 46f, 10f, 1.2f, 5, 3f, 1.8f, 4.6f, TipoArco.Lobulado);
            for (int i = -2; i <= 2; i++)
                if (i != 0)
                    Estatua(arq, V(i * 9.2f, y, 381.6f), V(0, 0, -1), 2.6f, i % 2 == 0 ? Pose.Senalando : Pose.DePie, 520 + i);
            // Parterres con árboles en las esquinas sur.
            foreach (int s in new[] { -1, 1 })
            {
                Vector2[] cuadro = s < 0 ? Rect(-34, 303, -22, 315) : Rect(22, 303, 34, 315);
                Parterre(arq, cuadro, y);
                Kit.Arbol(arq, V(s * 28, y + 0.32f, 309), 8f, 1, 530 + s, Mat.Liso, new Color(0.18f, 0.2f, 0.3f));
                Kit.Farol(arq, V(s * 20, y, 318), Kit.TipoFarol.Poste, V(-s, 0, 0));
                Kit.Farol(arq, V(s * 22, y, 357), Kit.TipoFarol.Poste, V(-s, 0, 0));
                Kit.Farol(arq, V(s * 28, y, 372), Kit.TipoFarol.Poste, V(-s, 0, -1));
            }
            Kit.Escombros(arq, V(-38, y, 358), 2.5f, 7, 541);
            Kit.Escombros(arq, V(38, y, 352), 2.5f, 7, 542);
            o.Cerrar(arq, "Escenario");
            var veg = new Pieza("Z05_Vegetacion", Mapa.Plaza) { Capa = CapaVegetacion, Sombras = false };
            Jardin(veg, Inset(Rect(-34, 303, -22, 315), 0.5f), y + 0.32f, 1.4f, 551, 0.45f, new[] { new Vector3(-28, 309, 1.2f) });
            Jardin(veg, Inset(Rect(22, 303, 34, 315), 0.5f), y + 0.32f, 1.4f, 552, 0.45f, new[] { new Vector3(28, 309, 1.2f) });
            var rng = new System.Random(553);
            for (int i = 0; i < 60; i++)
            {
                Vector3 c = V(-40 + (float)rng.NextDouble() * 80, y, 300 + (float)rng.NextDouble() * 82);
                if (Mathf.Abs(c.x) < 16f && c.z > 318f && c.z < 352f)
                    continue;
                Kit.Hierba(veg.Follaje, c, 0.3f, 6, 0.32f, rng);
            }
            o.Cerrar(veg, "Vegetacion");

            // ---------------------------------------------------------------- puertas
            var muros = new Pieza("Z05_Puertas", Mapa.Plaza);
            Puerta(o, muros, "Z05_ArcoOeste", Marco.Mirando(Mapa.PuertaPlazaOeste, Mapa.PuertaPlazaOeste + Vector3.right), 5f, 7.5f, 12.4f, 11f, 1.6f, "circulo", "—", TipoArco.Lobulado, false);
            Puerta(o, muros, "A2_PUERTA_ACUEDUCTO", Marco.Mirando(Mapa.PuertaPlazaEste, Mapa.RutaPlazaAcueducto[1]), 5f, 7.5f, 12.4f, 11f, 1.6f, "gota", "A2 (reloj central)");
            Puerta(o, muros, "A2_PUERTA_ARCHIVO", Marco.Mirando(Mapa.PuertaPlazaArchivo, Mapa.RutaPlazaArchivo[1]), 5f, 7.5f, 12.4f, 11f, 1.6f, "pagina", "A2 (reloj central): Archivo exterior");
            Puerta(o, muros, "A3_PUERTA_ATAJO", Marco.Mirando(Mapa.PuertaPlazaAtajo, Mapa.RutaAtajoPlaza[3]), 5f, 7.5f, 12.4f, 11f, 1.6f, "hoja", "A3 (fuente del jardín): atajo seguro de retorno");
            o.Cerrar(muros, "Escenario");

            // ---------------------------------------------------------------- Escalinata de los Relojes (Barrio → Plaza)
            var esc = new Pieza("Z05_EscalinataRelojes", V(-54, 36, 296));
            Kit.Camino(esc, Mapa.RutaBarrioPlaza, 5f, true, true, -70f, 0.14f, true);
            foreach (int i in new[] { 1, 3, 5 })
                Kit.Farol(esc, Mapa.RutaBarrioPlaza[i] + V(-2.2f, 0, 0), Kit.TipoFarol.Pie, V(1, 0, 0), 0.9f);
            o.Cerrar(esc, "Escenario");

            // ---------------------------------------------------------------- puntos para Codex
            PuntoInteres(o, "Mara_Plaza", V(-7, y, 331.5f), Mapa.A2Confirmar, "Posición opcional de Mara en la plaza, junto al reloj central.");
            Checkpoint(o, "CP_Z05_Entrada", V(-40, y, 335.5f), V(0, y, 336), "Entrada a la plaza por el arco oeste.");
            Checkpoint(o, "CP_Z05_Centro", V(-6, y, 326f), Mapa.A2Confirmar, "Junto a los relojes.");
            Checkpoint(o, "CP_Z05_SalidaAcueducto", V(41, y, 325), V(54, y, 325), "Ante la puerta del Acueducto.");
            Checkpoint(o, "CP_Z05_SalidaArchivo", V(-28, y, 380.5f), V(-36, y, 394), "Ante la puerta del Archivo.");
            Checkpoint(o, "CP_Z05_Atajo", V(28, y, 380.5f), V(40, y, 399), "Llegada del atajo desde los Jardines.");
            Camara(o, "A2_CAM_Plaza", V(-22, y + 9f, 306), V(0, y + 4f, 336), "Los tres relojes, el central y la torre.");
            Camara(o, "A2_CAM_Relojes", V(0, y + 3.5f, 311), V(0, y + 1.8f, 330), "Los tres relojes de pedestal con sus símbolos.");
            Camara(o, "Z05_CAM_Torre", V(-30, y + 2f, 330), Mapa.TorreReloj + V(0, 28, 0), "Torre del reloj desde la entrada.");
            Conexiones.Add(("Z05", "Escalinata de los Relojes", "Plaza (arco oeste)", "—", "Arco siempre abierto."));
            Conexiones.Add(("Z05", "Plaza", "Ruta al Acueducto", "A2", "A2_PUERTA_ACUEDUCTO (este)."));
            Conexiones.Add(("Z05", "Plaza", "Ruta al Archivo (exterior)", "A2", "A2_PUERTA_ARCHIVO (noroeste). El interior del Archivo requiere A3."));
            Conexiones.Add(("Z05", "Jardines (atajo)", "Plaza", "A3", "A3_PUERTA_ATAJO (noreste)."));
            Recorridos.Add(("Escalinata de los Relojes", Mapa.RutaBarrioPlaza));
            Recorridos.Add(("Plaza · relojes", new[] { V(-43, y, 335.5f), V(-18, y, 326), Mapa.RelojTaza + V(-1.6f, 0, -1.6f), V(0, y, 320.5f), Mapa.RelojFarol + V(1.6f, 0, -1.6f), V(0, y, 331.6f) }));
            Recorridos.Add(("Plaza · puertas", new[] { V(0, y, 320), V(43, y, 325) }));
            Recorridos.Add(("Plaza · puerta archivo", new[] { V(-12, y, 340), V(-30, y, 383) }));
            HalosYLuces(o, 2, 10f, 1.3f);
        }

        /// <summary>Torre monumental (visible desde el barrio): fuste, esferas en las cuatro caras con agujas independientes, campanario y cúpula.</summary>
        static void TorreDelReloj(Obra o, Vector3 b)
        {
            var p = new Pieza("Z05_TorreReloj", b);
            float lado = 8f, h1 = 26f;
            p.Piedra.Suelo = b.y;
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Caja(b + Vector3.up * 0.6f, new Vector3(lado + 1.6f, 1.2f, lado + 1.6f));
            for (int k = 0; k < 4; k++)
            {
                var m = new Marco(b, k * 90f).Mover(0, 0, -lado * 0.5f);
                Kit.MuroVentanas(p, m, lado, h1, 0.8f, 1, 1.4f, 9f, 3.2f, TipoArco.Lobulado);
                Kit.Columna(p, b + Quaternion.Euler(0, k * 90f, 0) * new Vector3(lado * 0.5f, 1.2f, -lado * 0.5f), h1 - 1.2f, 0.5f, -1f, true);
            }
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Caja(b + Vector3.up * h1 * 0.5f, new Vector3(lado - 0.5f, h1, lado - 0.5f));
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(b + Vector3.up * (h1 + 0.25f), new Vector3(lado + 1.4f, 0.5f, lado + 1.4f));
            // Cuerpo del reloj (h1 .. h1+8) con esfera en cada cara.
            float h2 = 8f;
            p.Piedra.Col = Kit.PiedraLavanda;
            p.Piedra.Caja(b + Vector3.up * (h1 + 0.5f + h2 * 0.5f), new Vector3(lado + 0.4f, h2, lado + 0.4f));
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(b + Vector3.up * (h1 + 0.5f + h2 + 0.25f), new Vector3(lado + 1.6f, 0.5f, lado + 1.6f));
            Vector3 centroEsfera = b + Vector3.up * (h1 + 0.5f + h2 * 0.5f);
            for (int k = 0; k < 4; k++)
            {
                Quaternion giro = Quaternion.Euler(0, k * 90f + 180f, 0);
                Vector3 hacia = giro * Vector3.back;
                // marco de esfera: Z hacia dentro de la torre (los relieves miran a −Z, hacia fuera).
                var m = new Marco(centroEsfera + hacia * (lado * 0.5f + 0.2f), Quaternion.LookRotation(-hacia));
                Esfera(p, m, 3.2f, true);
            }
            // Campanario con arcos lobulados y cúpula.
            float yc = h1 + 0.5f + h2 + 0.5f;
            for (int k = 0; k < 4; k++)
                Kit.ArcoMuro(p, new Marco(b + Vector3.up * yc, k * 90f).Mover(0, 0, -lado * 0.36f), lado * 0.72f, 7f, 0.6f, 3f, 3.4f, TipoArco.Lobulado, true, Mat.Piedra, false);
            p.Liso.Col = Kit.MetalClaro;
            p.Liso.Torno(b + Vector3.up * (yc + 2.4f), new[] { new Vector2(1.3f, -0.05f), new Vector2(1.4f, 0.0f), new Vector2(1.1f, 1.0f), new Vector2(0.5f, 2.0f), new Vector2(0.05f, 2.2f) }, 16);
            Kit.Cupula(p, b + Vector3.up * (yc + 7.2f), lado * 0.42f, lado * 0.7f);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Kit.Pinaculo(p, b + new Vector3(sx * lado * 0.48f, yc - 0.2f, sz * lado * 0.48f), 4f, 0.8f);
            p.Piedra.Suelo = float.NaN;
            p.Colision.Caja(b + Vector3.up * 0.6f, new Vector3(lado + 1.6f, 1.2f, lado + 1.6f));
            p.Colision.Caja(b + Vector3.up * h1 * 0.5f, new Vector3(lado + 0.4f, h1, lado + 0.4f));
            GameObject go = o.Cerrar(p, "Escenario");
            // Agujas independientes en las cuatro esferas (sin lógica): a las 18:00, la hora en que se detuvo la ciudad.
            for (int k = 0; k < 4; k++)
            {
                Quaternion giro = Quaternion.Euler(0, k * 90f + 180f, 0);
                Vector3 hacia = giro * Vector3.back;
                Vector3 c = centroEsfera + hacia * (lado * 0.5f + 0.32f);
                var ag = new Pieza($"Z05_TorreReloj_Aguja{k + 1}", c, Quaternion.LookRotation(-hacia)) { Estatico = false };
                Aguja(ag.Liso, new Marco(c, Quaternion.LookRotation(-hacia)), 2.6f, 0.22f);
                GameObject a = o.Cerrar(ag, "Interactivos", false);
                a.transform.localRotation = Quaternion.LookRotation(-hacia) * Quaternion.Euler(0, 0, -15f * 18f);
                Registrar(o, "Aguja", a.name, a.transform, "Aguja de la torre (decorativa). Rotación local Z = −15° × hora (00 arriba). Detenida a las 18.");
            }
            Registrar(o, "Hito", "Z05_TorreReloj", go.transform, "Torre de 44 m: visible desde el barrio y el puente.");
        }

        /// <summary>Esfera de 24 h en el marco (relieve hacia −Z): anillo, 24 marcas, seis numerales (00 04 08 12 16 18).</summary>
        static void Esfera(Pieza p, Marco m, float r, bool grande)
        {
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Torno(Vector3.zero, new[] { new Vector2(0.01f, -0.08f), new Vector2(r * 0.95f, -0.08f), new Vector2(r + 0.35f, 0f), new Vector2(r + 0.35f, 0.25f) }, 40, 0f, null, true,
                new Marco(m.O, m.Rot * Quaternion.Euler(90f, 0f, 0f)));
            p.Luz.Col = Kit.Cian;
            p.Luz.Emision = 0.35f;
            p.Luz.Eco = 1f;
            var circ = Circulo(48);
            RuinasSimbolos.Trazo(p.Luz, m.Mover(0, 0, -0.1f), circ, r * 0.93f, r * 0.018f, 0.03f);
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                bool mayor = i % 4 == 0 || i == 18;
                Vector2 d = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                float r0 = r * (mayor ? 0.72f : 0.82f), r1 = r * 0.9f;
                RuinasSimbolos.Trazo(p.Luz, m.Mover(0, 0, -0.1f), new List<Vector2> { d * r0 / r, d * r1 / r }, r, r * (mayor ? 0.03f : 0.014f), 0.03f);
            }
            p.Luz.Emision = 0.5f;
            foreach (int h in new[] { 0, 4, 8, 12, 16, 18 })
            {
                float a = h / 24f * Mathf.PI * 2f;
                Vector2 d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r * 0.55f;
                RuinasSimbolos.Numero(p.Luz, m.Mover(d.x, d.y - r * 0.07f, -0.1f), h.ToString("00"), r * 0.15f, r * 0.022f, 0.03f);
            }
            p.Luz.Emision = 0f;
            p.Luz.Eco = 0f;
            p.Liso.Col = Kit.Metal;
            p.Liso.Torno(m.P(0, 0, -0.08f), new[] { new Vector2(r * 0.07f, 0), new Vector2(r * 0.07f, 0.06f), new Vector2(0.01f, 0.06f) }, 12, 0f, null, true, new Marco(m.P(0, 0, -0.08f), m.Rot * Quaternion.Euler(-90f, 0f, 0f)));
        }

        /// <summary>Aguja apuntando a +Y del marco (las 00), en el plano del marco, ligeramente delante (−Z).</summary>
        static void Aguja(Malla v, Marco m, float largo, float ancho)
        {
            v.Col = Kit.MetalClaro;
            var poli = new List<Vector2>
            {
                new Vector2(0, -largo * 0.22f), new Vector2(ancho * 0.5f, -largo * 0.12f), new Vector2(ancho * 0.35f, largo * 0.55f),
                new Vector2(ancho * 0.9f, largo * 0.68f), new Vector2(0, largo), new Vector2(-ancho * 0.9f, largo * 0.68f),
                new Vector2(-ancho * 0.35f, largo * 0.55f), new Vector2(-ancho * 0.5f, -largo * 0.12f),
            };
            Kit.ExtruirXY(v, m, poli, -0.06f - ancho * 0.25f, -0.06f);
            v.Col = Kit.Cian;
            v.Emision = 0.5f;
            v.Eco = 1f;
            var punta = new List<Vector2> { new Vector2(0, largo * 0.72f), new Vector2(ancho * 0.45f, largo * 0.76f), new Vector2(0, largo * 0.93f), new Vector2(-ancho * 0.45f, largo * 0.76f) };
            Kit.ExtruirXY(v, m, punta, -0.08f - ancho * 0.25f, -0.07f - ancho * 0.25f);
            v.Emision = 0f;
            v.Eco = 0f;
        }

        /// <summary>
        /// Reloj de pedestal del acertijo A2: columna, esfera de 24 h vertical (1,1 m) con seis marcas legibles, símbolo
        /// del objeto en la corona y aguja independiente «Aguja» con pivote en el centro de la esfera.
        /// </summary>
        static void RelojPedestal(Obra o, string id, Vector3 pos, string simbolo, string horaSolucion)
        {
            Vector3 fuera = pos - V(0, pos.y, 338);
            fuera.y = 0;
            fuera.Normalize();
            Quaternion rot = Quaternion.LookRotation(-fuera);
            var p = new Pieza(id, pos, rot) { Estatico = false };
            var m = new Marco(pos, rot);
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Torno(pos, new[] { new Vector2(1.7f, 0f), new Vector2(1.7f, 0.25f), new Vector2(1.45f, 0.35f), new Vector2(0.01f, 0.35f) }, 24);
            p.Piedra.Caja(m, new Vector3(0, 1.25f, 0.15f), new Vector3(1.3f, 1.8f, 0.9f));
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(m, new Vector3(0, 2.2f, 0.15f), new Vector3(1.6f, 0.2f, 1.1f));
            // Disco de la esfera, vertical, centro a 3,0 m; corona con el símbolo encima.
            float r = 1.1f;
            Vector3 centro = m.P(0, 3.4f, 0);
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Caja(m, new Vector3(0, 2.75f, 0.2f), new Vector3(0.7f, 0.9f, 0.5f));
            var me = new Marco(centro, rot);
            p.Piedra.Torno(Vector3.zero, new[] { new Vector2(0.01f, -0.25f), new Vector2(r + 0.25f, -0.25f), new Vector2(r + 0.25f, 0.18f) }, 32, 0f, null, true,
                new Marco(centro + m.Z * 0.12f, rot * Quaternion.Euler(-90f, 0f, 0f)));
            Esfera(p, me.Mover(0, 0, -0.05f), r, false);
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(m, new Vector3(0, 3.4f + r + 0.55f, 0.1f), new Vector3(1.2f, 0.9f, 0.3f));
            Kit.Pinaculo(p, m.P(0, 3.4f + r + 1.0f, 0.1f), 1.2f, 0.4f);
            p.Luz.Col = Kit.Cian;
            p.Luz.Emision = 0.7f;
            p.Luz.Eco = 1f;
            RuinasSimbolos.Tallar(p.Luz, me.Mover(0, r + 0.55f, -0.08f), simbolo, 0.36f, 0.05f, 0.03f);
            p.Luz.Emision = 0f;
            p.Luz.Eco = 0f;
            p.Colision.Caja(m, new Vector3(0, 1.4f, 0.15f), new Vector3(1.6f, 2.8f, 1.1f));
            GameObject go = o.Cerrar(p, "Interactivos", false);
            var ag = new Pieza("Aguja", centro, rot) { Estatico = false };
            Aguja(ag.Liso, new Marco(centro + m.Z * -0.06f, rot), r * 0.82f, 0.14f);
            GameObject a = o.Cerrar(ag, "Interactivos", false);
            a.transform.SetParent(go.transform, true);
            var revision = new Pieza("LuzRevision", pos, rot) { Estatico = false };
            revision.Luz.Col = Kit.Cian;
            revision.Luz.Emision = 0.6f;
            revision.Luz.Eco = 1f;
            Anillo(revision.Luz, pos, 1.62f, 1.48f, pos.y + 0.36f, Kit.Cian);
            GameObject rv = o.Cerrar(revision, "Interactivos", false);
            rv.transform.SetParent(go.transform, true);
            rv.SetActive(false);
            var pi = new GameObject("PuntoInteraccion").transform;
            pi.SetParent(go.transform, false);
            pi.position = pos + fuera * 2.4f;
            pi.rotation = Quaternion.LookRotation(-fuera);
            var cam = new GameObject("Camara").transform;
            cam.SetParent(go.transform, false);
            cam.position = pos + fuera * 5.2f + Vector3.up * 3.1f;
            cam.rotation = Quaternion.LookRotation(centro - cam.position);
            Registrar(o, "Interactivo", id, go.transform, $"Reloj «{simbolo}». Solución {horaSolucion}. Posiciones 00, 04, 08, 12, 16, 18. Hijo «Aguja»: rotación local Z = −15° × hora (00 arriba; 18 = −270°). «LuzRevision» inactivo: anillo para señalar un reloj incorrecto.");
            Registrar(o, "Punto de interacción", id + "/PuntoInteraccion", pi, "");
            Registrar(o, "Punto de cámara", id + "/Camara", cam, "Esfera legible a pantalla completa.");
            Obra.HacerPrefab(go, CarpetaPrefabs + "/Interactivos");
        }

        /// <summary>Reloj central A2_CONFIRMAR: atril con campana colgante independiente y tres ventanas de símbolo.</summary>
        static void RelojCentral(Obra o, Vector3 pos)
        {
            Quaternion rot = Quaternion.identity; // mira al sur (frente hacia −Z)
            var p = new Pieza("A2_CONFIRMAR", pos, rot) { Estatico = false };
            var m = new Marco(pos, rot);
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Torno(pos, new[] { new Vector2(2.6f, 0f), new Vector2(2.6f, 0.2f), new Vector2(2.2f, 0.3f), new Vector2(2.2f, 0.5f), new Vector2(0.01f, 0.5f) }, 32);
            p.Piedra.Col = Kit.PiedraAzul;
            foreach (int s in new[] { -1, 1 })
            {
                p.Piedra.Caja(m, new Vector3(s * 1.5f, 2.9f, 0), new Vector3(0.6f, 4.8f, 0.6f));
                Kit.Pinaculo(p, m.P(s * 1.5f, 5.3f, 0), 1.6f, 0.6f);
            }
            p.Piedra.Col = Kit.PiedraLavanda;
            p.Piedra.Caja(m, new Vector3(0, 5.15f, 0), new Vector3(3.8f, 0.5f, 0.8f));
            // Atril con tres ventanas (taza, carta, farol) en orden de horas.
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Caja(m, new Vector3(0, 0.95f, -0.2f), new Vector3(2.2f, 0.9f, 0.7f));
            var atril = new Marco(m.P(0, 1.48f, -0.35f), rot * Quaternion.Euler(-35f, 0, 0));
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(atril, Vector3.zero, new Vector3(2.4f, 0.12f, 0.9f));
            string[] sim = { "taza", "carta", "farol" };
            for (int i = 0; i < 3; i++)
            {
                var mv = new Marco(atril.P((i - 1) * 0.72f, 0.07f, 0), atril.Rot * Quaternion.Euler(90f, 0, 0));
                p.Luz.Col = Kit.Cian;
                p.Luz.Emision = 0.45f;
                p.Luz.Eco = 1f;
                RuinasSimbolos.Tallar(p.Luz, mv, sim[i], 0.22f, 0.035f, 0.02f);
                RuinasSimbolos.Trazo(p.Luz, mv, Circulo(24), 0.3f, 0.02f, 0.02f);
            }
            p.Luz.Emision = 0f;
            p.Luz.Eco = 0f;
            p.Colision.Caja(m, new Vector3(0, 0.25f, 0), new Vector3(4.4f, 0.5f, 4.4f));
            p.Colision.Caja(m, new Vector3(0, 1.2f, -0.2f), new Vector3(2.4f, 1.4f, 0.9f));
            foreach (int s in new[] { -1, 1 })
                p.Colision.Caja(m, new Vector3(s * 1.5f, 2.9f, 0), new Vector3(0.6f, 4.8f, 0.6f));
            GameObject go = o.Cerrar(p, "Interactivos", false);
            // Campana independiente, pivote en el yugo (Codex la balancea).
            Vector3 yugo = m.P(0, 4.9f, 0);
            var cam = new Pieza("Campana", yugo, rot) { Estatico = false };
            cam.Liso.Col = Kit.MetalClaro;
            cam.Liso.Torno(yugo - Vector3.up * 1.5f, new[] { new Vector2(0.85f, 0f), new Vector2(0.8f, 0.12f), new Vector2(0.62f, 0.4f), new Vector2(0.52f, 1.0f), new Vector2(0.4f, 1.35f), new Vector2(0.12f, 1.45f), new Vector2(0.01f, 1.46f) }, 24);
            cam.Liso.Caja(yugo - Vector3.up * 0.02f, new Vector3(0.25f, 0.12f, 0.25f));
            cam.Liso.Col = Kit.Metal;
            cam.Liso.Tubo(new[] { yugo - Vector3.up * 0.4f, yugo - Vector3.up * 1.45f }, 0.04f, 6);
            cam.Liso.Torno(yugo - Vector3.up * 1.55f, new[] { new Vector2(0.01f, -0.12f), new Vector2(0.12f, 0f), new Vector2(0.01f, 0.12f) }, 10);
            GameObject gc = o.Cerrar(cam, "Interactivos", false);
            gc.transform.SetParent(go.transform, true);
            var pi = new GameObject("PuntoInteraccion").transform;
            pi.SetParent(go.transform, false);
            pi.position = pos + V(0, 0, -3.6f);
            pi.rotation = Quaternion.LookRotation(Vector3.forward);
            var c = new GameObject("Camara").transform;
            c.SetParent(go.transform, false);
            c.position = pos + V(3.2f, 3.2f, -7.4f);
            c.rotation = Quaternion.LookRotation(pos + V(0, 3f, 0) - c.position);
            o.Halo("Halo", m.P(0, 3.4f, 0), 2.2f, Kit.Cian, "Interactivos", go.transform);
            Registrar(o, "Interactivo", "A2_CONFIRMAR", go.transform, "Reloj central. Hijo «Campana» (pivote en el yugo, balanceo en X local). Ventanas taza/carta/farol en el atril.");
            Registrar(o, "Punto de interacción", "A2_CONFIRMAR/PuntoInteraccion", pi, "");
            Registrar(o, "Punto de cámara", "A2_CONFIRMAR/Camara", c, "");
            Obra.HacerPrefab(go, CarpetaPrefabs + "/Interactivos");
        }
    }
}
