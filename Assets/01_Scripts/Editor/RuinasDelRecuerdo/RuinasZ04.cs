using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public static partial class Mundo3
    {
        // =====================================================================================================
        // Z04 · Acueducto de los Ecos (A3 · el agua que recuerda)
        //
        // Sección transversal (de oeste a este): anillo oeste x 102,8–108,2 que lleva la pasarela (x 103,5–108, y = 67
        // hasta z 300 y rampa suave hasta +63,4 en z 404); anillo este x 108,2–112,6 que lleva el canal (x 108,8–111,2,
        // fondo F(z), agua a F + 0,3, bordes a F + 0,9). Dos órdenes de arcos sobre pilas cada 16 m desde el valle (+30).
        // En los tramos rotos solo falta el orden superior del anillo este con su canal: la pasarela sigue entera.
        // =====================================================================================================
        static readonly float[] PilasAcueducto = { 168, 184, 200, 240, 248, 264, 296, 312, 328, 344, 360, 376, 392 };
        static readonly Vector2[] TorresDeposito = { new Vector2(215, 229), new Vector2(271, 285) };
        const float AcuX0 = 102.8f, AcuXm = 108.2f, AcuX1 = 112.6f, AcuBase = 28f, Imposta = 52.5f;
        const float AguaSobreFondo = 0.3f, BordeSobreFondo = 0.9f;

        /// <summary>Fondo del canal en z (tramos, desviadores y depósitos), según el Mapa.</summary>
        public static float FondoCanal(float z)
        {
            Vector4 c1 = Mapa.Canal1, c2 = Mapa.Canal2, c3 = Mapa.Canal3;
            if (z <= c1.y + 2.5f)
                return Mathf.Lerp(c1.z, c1.w, Mathf.InverseLerp(c1.x, c1.y, z));
            if (z < c2.x)
                return Mapa.D1.y;
            if (z <= c2.y + 2.5f)
                return Mathf.Lerp(c2.z, c2.w, Mathf.InverseLerp(c2.x, c2.y, z));
            if (z < 278f)
                return Mapa.D2.y;
            if (z < c3.x)
                return Mapa.D3.y;
            return Mathf.Lerp(c3.z, c3.w, Mathf.InverseLerp(c3.x, c3.y, z));
        }

        /// <summary>Cota de la pasarela en z: llana a +67 hasta z 300 y rampa suave (3,5 %) hasta el jardín.</summary>
        public static float CotaPasarela(float z) =>
            z <= 300f ? Mapa.PasarelaY : Mathf.Lerp(Mapa.PasarelaY, Mapa.JardinT1Y, Mathf.InverseLerp(300f, 404f, z));

        public static void Z04_Acueducto(Obra o)
        {
            const float px = 105.75f;
            // ---------------------------------------------------------------- valle (+30) bajo el acueducto
            var valle = new Pieza("Z04_Valle", V(110, Mapa.ValleY, 280));
            Vector2[] polyValle = Poli(66, 150, 154, 150, 162, 300, 156, 402, 64, 402, 58, 300);
            Cabo(valle, polyValle, Mapa.ValleY, 401, -95f, 0.12f, 4f);
            for (int i = 0; i < 9; i++)
            {
                var r = new System.Random(410 + i);
                Kit.Escombros(valle, V(70 + (float)r.NextDouble() * 80, Mapa.ValleY, 160 + (float)r.NextDouble() * 230), 3f, 6, 411 + i, 1.1f);
            }
            Kit.Escombros(valle, V(110, Mapa.ValleY, 192), 6f, 14, 421, 1.3f);
            Kit.Escombros(valle, V(110, Mapa.ValleY, 256), 6f, 14, 422, 1.3f);
            Kit.Arbol(valle, V(84, Mapa.ValleY, 236), 9f, 1, 423, Mat.Liso, new Color(0.18f, 0.2f, 0.3f));
            Kit.Arbol(valle, V(134, Mapa.ValleY, 330), 8f, 2, 424, Mat.Liso, new Color(0.2f, 0.2f, 0.32f));
            Kit.Arbol(valle, V(78, Mapa.ValleY, 362), 7f, 0, 425, Mat.Liso, new Color(0.18f, 0.2f, 0.3f));
            o.Cerrar(valle, "Escenario");
            var vegV = new Pieza("Z04_VegetacionValle", V(110, Mapa.ValleY, 280)) { Capa = CapaVegetacion, Sombras = false };
            Jardin(vegV, polyValle, Mapa.ValleY, 0.05f, 431, 0.3f);
            o.Cerrar(vegV, "Vegetacion");

            // ---------------------------------------------------------------- manantial: roca, gruta y pila de la fuente
            var man = new Pieza("Z04_Manantial", V(110, 67, 160));
            Cabo(man, Poli(92, 136, 128, 136, 130, 167, 90, 167), 66.6f, 441);
            // Peñasco del manantial: tres riscos escalonados e irregulares (no un bloque), coronados de árboles.
            // La cara norte del primero queda plana en z 158 para respaldar la gruta.
            Kit.Mesa(man, Poli(92, 158, 128, 158, 134, 150, 136, 136, 130, 124, 118, 116, 102, 117, 90, 126, 85, 140, 87, 152), 84f, 58f, 0.1f, 6f, 442, false, false, true);
            Kit.Mesa(man, Poli(98, 148, 118, 146, 124, 136, 118, 124, 104, 122, 95, 132), 97f, 78f, 0.12f, 5f, 443, false, false, true);
            Kit.Mesa(man, Poli(104, 138, 114, 138, 116, 130, 108, 125, 101, 130), 106f, 90f, 0.14f, 4f, 444, false, false, true);
            Kit.Arbol(man, V(127, 84f, 141), 8f, 1, 445, Mat.Liso, new Color(0.2f, 0.22f, 0.34f));
            Kit.Arbol(man, V(93, 84f, 136), 7f, 2, 446, Mat.Liso, new Color(0.2f, 0.22f, 0.34f));
            Kit.Arbol(man, V(119, 97f, 140), 6.5f, 0, 447, Mat.Liso, new Color(0.2f, 0.22f, 0.34f));
            Kit.Arbol(man, V(109, 106f, 133), 7.5f, 1, 448, Mat.Liso, new Color(0.2f, 0.22f, 0.34f));
            // La plataforma deja una muesca para el canalillo de la pila (x 108,4–111,6), cercada por pretiles.
            Vector2[] plat = Poli(98, 157, 122, 157, 122, 167, 111.6f, 167, 111.6f, 165.6f, 108.4f, 165.6f, 108.4f, 167, 98, 167);
            Kit.Plataforma(man, plat, Mapa.PasarelaY, 62f);
            PretilBorde(man, plat, Mapa.PasarelaY, new[] { Hueco(px, 167, 2.4f) });
            var mGruta = new Marco(V(110, Mapa.PasarelaY, 158.5f), 0f);
            Kit.ArcoMuro(man, mGruta, 18f, 12f, 2.4f, 5.2f, 3.4f, TipoArco.Lobulado);
            Kit.Relieve(man, new Marco(V(110, Mapa.PasarelaY + Kit.Clave(TipoArco.Lobulado, 5.2f, 3.4f) + 1.8f, 159.82f), Quaternion.LookRotation(Vector3.back)), "gota", 0.9f, true);
            foreach (int s in new[] { -1, 1 })
            {
                Kit.Columna(man, V(110 + s * 4.2f, Mapa.PasarelaY, 160.3f), 8.5f, 0.45f);
                Kit.Farol(man, V(110 + s * 6.6f, Mapa.PasarelaY + 4.2f, 159.75f), Kit.TipoFarol.Pared, V(0, 0, 1));
            }
            // Pila de la fuente (A3_FUENTE_ORIGEN): taza redonda; canalillo hasta el comienzo del canal (z 168).
            Vector3 mn = Mapa.Manantial;
            man.Piedra.Col = Kit.PiedraClara;
            man.Piedra.Torno(V(mn.x, Mapa.PasarelaY, mn.z), new[] { new Vector2(2.3f, 0f), new Vector2(2.3f, 0.6f), new Vector2(2.5f, 0.7f), new Vector2(2.5f, 0.8f), new Vector2(1.95f, 0.8f), new Vector2(1.95f, -0.5f), new Vector2(0.01f, -0.5f) }, 28);
            man.Colision.Caja(V(mn.x, Mapa.PasarelaY + 0.4f, mn.z), new Vector3(4.6f, 0.8f, 4.6f));
            // Gárgola de la gruta: el caño que llena la pila.
            man.Piedra.Col = Kit.PiedraClara;
            man.Piedra.CajaMinMax(V(109.6f, Mapa.PasarelaY + 2.0f, 159.6f), V(110.4f, Mapa.PasarelaY + 2.45f, 161.3f));
            Canal(man, 165.6f, 168.6f, Mapa.Canal1.z, Mapa.Canal1.z);
            o.Cerrar(man, "Escenario");
            var agM = AguaPieza("A3_AGUA_Manantial", V(mn.x, 66.6f, mn.z), true);
            Disco(agM[Mat.Agua], V(mn.x, Mapa.PasarelaY - 0.25f, mn.z), 1.95f);
            CintaAgua(agM[Mat.Agua], V(110, Mapa.Canal1.z + AguaSobreFondo, 165.4f), V(110, Mapa.Canal1.z + AguaSobreFondo, 168.6f), 2.4f);
            Caida(agM[Mat.Cascada], V(110, Mapa.PasarelaY + 2.2f, 161.3f), Vector3.forward, Mapa.PasarelaY - 0.25f, 0.7f);
            CerrarAgua(o, agM, "Manantial: pila llena y caño de la gruta (activo desde el inicio).");
            PuntoInteres(o, "A3_FUENTE_ORIGEN", V(mn.x - 3.2f, Mapa.PasarelaY, mn.z + 2.4f), mn, "Fuente del manantial (marca de gota).");

            // ---------------------------------------------------------------- arquería: pilas, torres y arcos
            var acu = new Pieza("Z04_Arqueria", V(110, 48, 280));
            var soportes = new List<Vector2> { new Vector2(150f, 167f) };
            foreach (float pz in PilasAcueducto)
            {
                soportes.Add(new Vector2(pz - 1.5f, pz + 1.5f));
                Pila(acu, pz);
            }
            foreach (Vector2 t in TorresDeposito)
                soportes.Add(t);
            soportes.Add(new Vector2(402f, 420f));
            soportes.Sort((a, b) => a.x.CompareTo(b.x));
            for (int i = 0; i + 1 < soportes.Count; i++)
            {
                float a = soportes[i].y, b = soportes[i + 1].x;
                if (b - a < 0.5f)
                    continue;
                bool roto1 = a >= Mapa.Canal1Roto.x && b <= Mapa.Canal1Roto.y;
                bool roto2 = a >= Mapa.Canal2Roto.x && b <= Mapa.Canal2Roto.y;
                Bahia(acu, a, b, !(roto1 || roto2));
            }
            // Contrafuerte en el arranque norte (contra la terraza del jardín).
            acu.Piedra.Col = Kit.PiedraAzul;
            acu.Piedra.CajaMinMax(V(AcuX0, AcuBase, 401.5f), V(AcuX1, CotaPasarela(402f) - 0.5f, 404f));
            acu.Colision.Caja(V((AcuX0 + AcuX1) * 0.5f, (AcuBase + CotaPasarela(402f)) * 0.5f, 402.75f), new Vector3(AcuX1 - AcuX0, CotaPasarela(402f) - AcuBase, 2.5f));
            // Canal fijo (lo que sigue en pie).
            Canal(acu, 168.6f, Mapa.Canal1Roto.x, FondoCanal(168.6f), FondoCanal(Mapa.Canal1Roto.x));
            Canal(acu, Mapa.Canal1Roto.y, Mapa.D1.z - 1.4f, FondoCanal(Mapa.Canal1Roto.y), Mapa.D1.y);
            Canal(acu, 229f, Mapa.Canal2Roto.x, Mapa.Canal2.z, FondoCanal(Mapa.Canal2Roto.x));
            Canal(acu, Mapa.Canal2Roto.y, Mapa.D2.z - 1.4f, FondoCanal(Mapa.Canal2Roto.y), Mapa.D2.y);
            Canal(acu, Mapa.D3.z + 1.4f, 402f, Mapa.Canal3.z, FondoCanal(402f));
            BordeRoto(acu, Mapa.Canal1Roto.x, +1f, 451);
            BordeRoto(acu, Mapa.Canal1Roto.y, -1f, 452);
            BordeRoto(acu, Mapa.Canal2Roto.x, +1f, 453);
            BordeRoto(acu, Mapa.Canal2Roto.y, -1f, 454);
            o.Cerrar(acu, "Escenario");

            // ---------------------------------------------------------------- torres de los depósitos
            Deposito(o, "A3_DEPOSITO_A", Mapa.DepositoA, TorresDeposito[0], 66.8f, Mapa.DepositoALleno, "cuenco", Mapa.D1.y + AguaSobreFondo - 0.1f, Mapa.Canal2.z);
            Deposito(o, "A3_DEPOSITO_B", Mapa.DepositoB, TorresDeposito[1], 65.6f, Mapa.DepositoBLleno, "cuenco2", Mapa.D2.y + AguaSobreFondo - 0.1f, Mapa.D3.y);

            // ---------------------------------------------------------------- desviadores
            Desviador(o, "A3_D1", Mapa.D1, "cuenco", "Hacia el depósito A (norte).");
            Desviador(o, "A3_D2", Mapa.D2, "cuenco2", "Hacia el depósito B (norte).");
            Desviador(o, "A3_D3", Mapa.D3, "hoja", "Hacia el jardín (norte).");

            // ---------------------------------------------------------------- tramos de canal con eco (presente / eco / restaurado)
            Vector2[] rotos = { Mapa.Canal1Roto, Mapa.Canal2Roto };
            for (int k = 0; k < 2; k++)
            {
                float z0 = rotos[k].x, z1 = rotos[k].y, zc = (z0 + z1) * 0.5f;
                float b0 = z0 + 1.5f, b1 = z1 - 1.5f;
                Variantes(o, $"A3_CANAL_0{k + 1}", V(110.4f, FondoCanal(zc), zc), Quaternion.identity,
                    p => CanalRuina(p, b0, b1),
                    p => CanalForma(p, z0, z1, b0, b1),
                    $"Tramo roto {k + 1}: z {z0}–{z1}. Orden superior del anillo este + canal; encaja con los bordes del canal fijo (fondo {FondoCanal(z0):0.00} → {FondoCanal(z1):0.00}).");
            }

            // ---------------------------------------------------------------- pasarela segura (no se camina sobre el agua)
            var pas = new Pieza("Z04_Pasarela", V(px, 67, 280));
            Kit.Rampa(pas, V(px, Mapa.PasarelaY, 167f), V(px, Mapa.PasarelaY, 300f), 4.5f);
            Kit.Rampa(pas, V(px, Mapa.PasarelaY, 300f), V(px, Mapa.JardinT1Y, 404f), 4.5f);
            // Pretil este continuo (canal y depósitos al otro lado); el oeste se abre en los miradores.
            PretilPasarela(pas, Mapa.PasarelaX1 + 0.25f, 167.2f, 403.8f);
            float[] cortes = { 177.5f, 182.5f, 241.5f, 246.5f, 292.5f, 302.6f };
            PretilPasarela(pas, Mapa.PasarelaX0 - 0.25f, 167.2f, cortes[0]);
            PretilPasarela(pas, Mapa.PasarelaX0 - 0.25f, cortes[1], cortes[2]);
            PretilPasarela(pas, Mapa.PasarelaX0 - 0.25f, cortes[3], cortes[4]);
            PretilPasarela(pas, Mapa.PasarelaX0 - 0.25f, cortes[5], 403.8f);
            // Miradores al oeste: anclas de los dos tramos y Nerea.
            Mirador(pas, 180f, 100.5f);
            Mirador(pas, 244f, 100.5f);
            Mirador(pas, 295f, 99.8f, 292.5f, 299f);
            for (float z = 176f; z < 400f; z += 22f)
                Kit.Farol(pas, V(Mapa.PasarelaX1 + 0.25f, CotaPasarela(z) + 1.1f, z), Kit.TipoFarol.Pie, V(-1, 0, 0), 0.8f);
            o.Cerrar(pas, "Escenario");
            Ancla(o, "A3_CANAL_01_ANCLA", V(102.0f, Mapa.PasarelaY, 180f), V(1, 0, 0.35f), "gota", 0.7f, "Mirador oeste. Reconstruye A3_CANAL_01 (sin temporizador durante la prueba de flujo).");
            Ancla(o, "A3_CANAL_02_ANCLA", V(102.0f, Mapa.PasarelaY, 244f), V(1, 0, 0.35f), "gota", 0.7f, "Mirador oeste. Reconstruye A3_CANAL_02.");
            Habitante(o, "Nerea", Mapa.Nerea, V(104.5f, Mapa.PasarelaY, 300f), Personajes.Nerea, Personajes.AccNerea,
                "Cuidadora del agua. En el mirador junto a la llegada desde la Plaza.");

            // ---------------------------------------------------------------- agua por segmentos (Codex activa el flujo)
            AguaCanal(o, "A3_AGUA_C1a", 168.6f, Mapa.Canal1Roto.x, true, "Primer tramo: lleno desde el inicio hasta la rotura.");
            var cr1 = AguaPieza("A3_AGUA_Cascada_C1Roto", V(110, 48, Mapa.Canal1Roto.x), true);
            Caida(cr1[Mat.Cascada], V(110, FondoCanal(Mapa.Canal1Roto.x) + AguaSobreFondo, Mapa.Canal1Roto.x + 0.1f), Vector3.forward, Mapa.ValleY, 2.2f);
            CerrarAgua(o, cr1, "Se derrama por la rotura 1 (activo hasta reconstruir A3_CANAL_01).");
            AguaCanal(o, "A3_AGUA_C1b", Mapa.Canal1Roto.x, Mapa.Canal1Roto.y, false, "Agua sobre el eco/restauración de A3_CANAL_01.");
            AguaCanal(o, "A3_AGUA_C1c", Mapa.Canal1Roto.y, Mapa.D1.z - 1.2f, false, "Hasta D1.");
            AguaCanal(o, "A3_AGUA_C2a", 229f, Mapa.Canal2Roto.x, false, "Sale del depósito A lleno.");
            var cr2 = AguaPieza("A3_AGUA_Cascada_C2Roto", V(110, 48, Mapa.Canal2Roto.x), false);
            Caida(cr2[Mat.Cascada], V(110, FondoCanal(Mapa.Canal2Roto.x) + AguaSobreFondo, Mapa.Canal2Roto.x + 0.1f), Vector3.forward, Mapa.ValleY, 2.2f);
            CerrarAgua(o, cr2, "Se derrama por la rotura 2 si el depósito A está lleno y A3_CANAL_02 no existe.");
            AguaCanal(o, "A3_AGUA_C2b", Mapa.Canal2Roto.x, Mapa.Canal2Roto.y, false, "Agua sobre el eco/restauración de A3_CANAL_02.");
            AguaCanal(o, "A3_AGUA_C2c", Mapa.Canal2Roto.y, Mapa.D2.z - 1.2f, false, "Hasta D2.");
            AguaCanal(o, "A3_AGUA_C3", Mapa.D3.z + 1.2f, 402f, false, "De D3 al jardín (continúa en A3_AGUA_Jardin).");

            // ---------------------------------------------------------------- ruta Plaza → Acueducto (viaducto con escaleras)
            var ruta = new Pieza("Z04_RutaPlaza", V(78, 57, 313));
            Kit.Camino(ruta, Mapa.RutaPlazaAcueducto, 5f, true, true, Kit.FondoNiebla, 0.14f, true);
            foreach (int i in new[] { 1, 3 })
                Kit.Farol(ruta, Mapa.RutaPlazaAcueducto[i] + V(0, 0, 2.2f), Kit.TipoFarol.Pie, V(0, 0, -1), 0.9f);
            o.Cerrar(ruta, "Escenario");

            // ---------------------------------------------------------------- puntos para Codex
            Checkpoint(o, "CP_Z04_Llegada", V(104.5f, Mapa.PasarelaY, 300f), V(px, Mapa.PasarelaY, 280f), "Llegada desde la Plaza (unión con la pasarela).");
            Checkpoint(o, "CP_Z04_Manantial", V(px, Mapa.PasarelaY, 163f), V(px, Mapa.PasarelaY, 190f), "Junto a la fuente.");
            Checkpoint(o, "CP_Z04_D1", V(px - 0.8f, Mapa.PasarelaY, 210f), Mapa.D1, "Recuperación de caídas en el primer tramo.");
            Checkpoint(o, "CP_Z04_D2", V(px - 0.8f, Mapa.PasarelaY, 266f), Mapa.D2, "Recuperación de caídas en el segundo tramo.");
            Checkpoint(o, "CP_Z04_Salida", V(px, CotaPasarela(396f), 396f), V(110, 63.4f, 421f), "Bajada al jardín.");
            Camara(o, "A3_CAM_Panorama", V(74, 66f, 300f), V(112, 52f, 240f), "El acueducto entero desde el viaducto de la Plaza.");
            Camara(o, "A3_CAM_Valle", V(70, 40f, 226f), V(110, 58f, 226f), "Los arcos colosales desde el valle.");
            Camara(o, "A3_CAM_DescensoJardines", V(62, 76f, 352f), V(108, 64f, 398f), "De perfil: la pasarela (+67) baja en rampa hasta la terraza T1 de los Jardines (+63,4).");
            Camara(o, "A3_CAM_Canal01", V(100.6f, 70.2f, 174f), V(110, 64.5f, 192f), "Tramo roto 1 desde su mirador.");
            Camara(o, "A3_CAM_Canal02", V(100.6f, 70.2f, 238f), V(110, 63.5f, 256f), "Tramo roto 2 desde su mirador.");
            Camara(o, "A3_CAM_Flujo", V(98f, 76f, 196f), V(112, 63f, 250f), "Recorrido del agua: D1 → A → D2 → B → D3.");
            Conexiones.Add(("Z04", "Plaza (A2_PUERTA_ACUEDUCTO)", "Pasarela (z 300)", "A2", "Viaducto con dos tramos de escalera."));
            Conexiones.Add(("Z04", "Pasarela", "Manantial (z 160)", "—", "Pasarela llana a +67 con pretiles a ambos lados."));
            Conexiones.Add(("Z04", "Pasarela", "Jardines (T1, z 404)", "—", "Rampa del 3,5 % junto al canal 3."));
            Recorridos.Add(("Plaza → Acueducto", Mapa.RutaPlazaAcueducto));
            Recorridos.Add(("Pasarela sur", new[] { V(px, 67, 300), V(px, 67, 244), V(102.5f, 67, 244), V(px, 67, 214), V(px, 67, 180), V(102.5f, 67, 180), V(px, 67, 166), V(107, 67, 161.5f) }));
            Recorridos.Add(("Pasarela norte", new[] { V(px, 67, 300), V(px, CotaPasarela(350), 350), V(px, 63.4f, 404) }));
            HalosYLuces(o, 2, 10f, 1.3f);
        }

        // ----------------------------------------------------------------------------------------------- arquería

        /// <summary>Pila de la arquería: zócalo, dos fustes (oeste hasta la pasarela, este hasta el canal), imposta.</summary>
        static void Pila(Pieza p, float z)
        {
            float topO = CotaPasarela(z) - 0.5f, topE = FondoCanal(z) - 0.4f;
            p.Piedra.Suelo = AcuBase + 2f;
            p.Piedra.Col = Kit.PiedraOscura;
            p.Piedra.CajaMinMax(V(AcuX0 - 1f, AcuBase, z - 2.4f), V(AcuX1 + 1f, AcuBase + 4f, z + 2.4f), false);
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.CajaMinMax(V(AcuX0, AcuBase + 4f, z - 1.5f), V(AcuXm, topO, z + 1.5f), false);
            p.Piedra.CajaMinMax(V(AcuXm, AcuBase + 4f, z - 1.5f), V(AcuX1, topE, z + 1.5f), false);
            // Pilastras en las caras largas.
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.CajaMinMax(V(AcuX0 - 0.4f, AcuBase + 4f, z - 0.8f), V(AcuX0, Imposta, z + 0.8f), false);
            p.Piedra.CajaMinMax(V(AcuX1, AcuBase + 4f, z - 0.8f), V(AcuX1 + 0.4f, Imposta, z + 0.8f), false);
            p.Piedra.CajaMinMax(V(AcuX0 - 0.45f, Imposta, z - 1.8f), V(AcuX1 + 0.45f, Imposta + 0.6f, z + 1.8f));
            p.Piedra.Suelo = float.NaN;
            p.Colision.CajaMinMax(V(AcuX0, AcuBase, z - 1.5f), V(AcuXm, topO, z + 1.5f));
            p.Colision.CajaMinMax(V(AcuXm, AcuBase, z - 1.5f), V(AcuX1, topE, z + 1.5f));
        }

        /// <summary>Un vano entre dos soportes: dos órdenes de arcos en ambos anillos (el superior este, opcional).</summary>
        static void Bahia(Pieza p, float a, float b, bool superiorEste)
        {
            float r = (b - a) * 0.5f;
            // Orden inferior: los dos anillos juntos (clave a +51, imposta a +52,5).
            p.Piedra.Col = Kit.PiedraAzul;
            ExtruirZY(p.Piedra, ArcoBahia(a, b, 51f - r, Imposta, Imposta), AcuX0, AcuX1);
            p.Piedra.Col = Kit.PiedraClara;
            ExtruirZY(p.Piedra, Dovelas(a, b, 51f - r, 0.7f), AcuX0 - 0.12f, AcuX1 + 0.12f);
            p.Piedra.CajaMinMax(V(AcuX0 - 0.3f, Imposta, a), V(AcuX1 + 0.3f, Imposta + 0.6f, b));
            // Orden superior, anillo oeste (pasarela).
            OrdenSuperior(p, a, b, AcuX0, AcuXm, CotaPasarela(a) - 0.5f, CotaPasarela(b) - 0.5f);
            if (superiorEste)
                OrdenSuperior(p, a, b, AcuXm, AcuX1, FondoCanal(a) - 0.4f, FondoCanal(b) - 0.4f);
            p.Colision.CajaMinMax(V(AcuX0, 51f, a), V(AcuX1, Imposta + 0.6f, b));
        }

        static void OrdenSuperior(Pieza p, float a, float b, float x0, float x1, float topA, float topB)
        {
            float r = (b - a) * 0.5f;
            p.Piedra.Col = Kit.PiedraAzul;
            ExtruirZY(p.Piedra, ArcoBahia(a, b, 59.6f - r, topA, topB), x0, x1);
            p.Piedra.Col = Kit.PiedraClara;
            ExtruirZY(p.Piedra, Dovelas(a, b, 59.6f - r, 0.7f), x0 - (x0 <= AcuX0 ? 0.12f : 0f), x1 + (x1 >= AcuX1 ? 0.12f : 0f));
            // Cornisa bajo el borde superior.
            p.Piedra.Col = Kit.PiedraClara;
            Vector3 c = V((x0 + x1) * 0.5f, (topA + topB) * 0.5f - 0.35f, (a + b) * 0.5f);
            p.Piedra.Caja(c, V(0, (topB - topA) * 0.5f, (b - a) * 0.5f), V(0, 0.18f, 0), V((x1 - x0) * 0.5f + 0.25f, 0, 0));
            p.Colision.Caja(V((x0 + x1) * 0.5f, ((topA + topB) * 0.5f + 59.6f) * 0.5f, (a + b) * 0.5f), V(0, (topB - topA) * 0.5f, (b - a) * 0.5f),
                V(0, ((topA + topB) * 0.5f - 59.6f) * 0.5f, 0), V((x1 - x0) * 0.5f, 0, 0));
        }

        /// <summary>Contorno (z, y) de un vano en arco de medio punto con su tímpano hasta los bordes superiores.</summary>
        static List<Vector2> ArcoBahia(float a, float b, float arranque, float topA, float topB)
        {
            float r = (b - a) * 0.5f, zc = (a + b) * 0.5f;
            var poli = new List<Vector2>();
            int n = Mathf.Clamp(Mathf.RoundToInt(r * 2.4f), 8, 20);
            for (int i = 0; i <= n; i++)
            {
                float t = Mathf.PI * (1f - i / (float)n);
                poli.Add(new Vector2(zc + Mathf.Cos(t) * r, arranque + Mathf.Sin(t) * r));
            }
            poli.Add(new Vector2(b, topB));
            poli.Add(new Vector2(a, topA));
            return poli;
        }

        /// <summary>Rosca de dovelas: media corona entre r y r + grosor.</summary>
        static List<Vector2> Dovelas(float a, float b, float arranque, float grosor)
        {
            float r = (b - a) * 0.5f, zc = (a + b) * 0.5f;
            int n = Mathf.Clamp(Mathf.RoundToInt(r * 2.4f), 8, 20);
            var poli = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float t = Mathf.PI * (1f - i / (float)n);
                poli.Add(new Vector2(zc + Mathf.Cos(t) * (r + grosor), arranque + Mathf.Sin(t) * (r + grosor)));
            }
            for (int i = n; i >= 0; i--)
            {
                float t = Mathf.PI * (1f - i / (float)n);
                poli.Add(new Vector2(zc + Mathf.Cos(t) * r, arranque + Mathf.Sin(t) * r));
            }
            return poli;
        }

        /// <summary>Extruye un contorno del plano (z, y) entre x0 y x1.</summary>
        static void ExtruirZY(Malla v, IList<Vector2> poli, float x0, float x1)
        {
            Kit.ExtruirXY(v, new Marco(Vector3.zero, Quaternion.Euler(0f, -90f, 0f)), poli, -x1, -x0);
        }

        /// <summary>Canal en U sobre el anillo este: solera y cajeros (bordes a F + 0,9), con colisión.</summary>
        static void Canal(Pieza p, float z0, float z1, float f0, float f1, Mat mat = Mat.Piedra)
        {
            Malla v = p[mat];
            Color g = v.Col;
            float zc = (z0 + z1) * 0.5f, fc = (f0 + f1) * 0.5f;
            Vector3 ex = V(0, (f1 - f0) * 0.5f, (z1 - z0) * 0.5f);
            v.Col = Kit.PiedraAzul;
            v.Caja(V(110f, fc - 0.2f, zc), ex, V(0, 0.2f, 0), V(1.6f, 0, 0));
            foreach (float x in new[] { 108.6f, 111.4f })
            {
                v.Col = Kit.PiedraAzul;
                v.Caja(V(x, fc + (BordeSobreFondo - 0.4f) * 0.5f, zc), ex, V(0, (BordeSobreFondo + 0.4f) * 0.5f, 0), V(0.2f, 0, 0));
                v.Col = Kit.PiedraClara;
                v.Caja(V(x, fc + BordeSobreFondo + 0.06f, zc), ex, V(0, 0.06f, 0), V(0.28f, 0, 0));
            }
            v.Col = g;
            p.Colision.Caja(V(110f, fc - 0.2f, zc), ex, V(0, 0.2f, 0), V(1.6f, 0, 0));
            foreach (float x in new[] { 108.6f, 111.4f })
                p.Colision.Caja(V(x, fc + (BordeSobreFondo - 0.4f) * 0.5f, zc), ex, V(0, (BordeSobreFondo + 0.4f) * 0.5f, 0), V(0.2f, 0, 0));
        }

        /// <summary>Borde quebrado del canal fijo donde empieza un tramo roto (piedras sueltas sobre la pila).</summary>
        static void BordeRoto(Pieza p, float z, float hacia, int semilla)
        {
            var rng = new System.Random(semilla);
            float f = FondoCanal(z);
            p.Piedra.Col = Kit.PiedraAzul;
            for (int i = 0; i < 5; i++)
            {
                float x = 108.6f + (float)rng.NextDouble() * 2.8f;
                float h = 0.2f + (float)rng.NextDouble() * 0.6f;
                p.Piedra.Caja(V(x, f - 0.4f + h * 0.5f, z + hacia * (0.2f + (float)rng.NextDouble() * 0.8f)), new Vector3(0.4f + (float)rng.NextDouble() * 0.4f, h, 0.5f), (float)rng.NextDouble() * 40f);
            }
        }

        static void CanalRuina(Pieza p, float b0, float b1)
        {
            float r = (b1 - b0) * 0.5f, zc = (b0 + b1) * 0.5f, arr = 59.6f - r;
            int n = Mathf.Clamp(Mathf.RoundToInt(r * 2.4f), 8, 20), k = n / 4;
            foreach (int lado in new[] { -1, 1 })
            {
                var poli = new List<Vector2>();
                float topBorde = FondoCanal(lado < 0 ? b0 : b1) - 0.4f;
                for (int i = 0; i <= k; i++)
                {
                    float t = Mathf.PI * (1f - i / (float)n);
                    poli.Add(new Vector2(zc + Mathf.Cos(t) * r, arr + Mathf.Sin(t) * r));
                }
                // En el sur (lado −1) la curva va de b0 hacia el centro; en el norte se refleja desde b1.
                for (int i = 0; i < poli.Count; i++)
                    poli[i] = new Vector2(lado < 0 ? zc + (poli[i].x - zc) : zc - (poli[i].x - zc), poli[i].y);
                Vector2 pk = poli[poli.Count - 1];
                float s = lado < 0 ? 1f : -1f;
                float borde = lado < 0 ? b0 : b1;
                poli.Add(new Vector2(pk.x + s * 0.4f, pk.y + 1.2f));
                poli.Add(new Vector2(pk.x - s * 0.3f, topBorde - 2.0f));
                poli.Add(new Vector2(borde + s * 0.9f, topBorde - 1.0f));
                poli.Add(new Vector2(borde, topBorde - 1.4f));
                if (Malla.Area(poli) < 0)
                    poli.Reverse();
                p.Piedra.Col = Kit.PiedraAzul;
                ExtruirZY(p.Piedra, poli, AcuXm, AcuX1);
            }
        }

        static void CanalForma(Pieza p, float z0, float z1, float b0, float b1)
        {
            OrdenSuperior(p, b0, b1, AcuXm, AcuX1, FondoCanal(b0) - 0.4f, FondoCanal(b1) - 0.4f);
            // Sobre las medias pilas: relleno hasta el canal.
            p.Piedra.Col = Kit.PiedraAzul;
            Canal(p, z0, z1, FondoCanal(z0), FondoCanal(z1));
            p.Luz.Col = Kit.Cian;
            p.Luz.Emision = 0.5f;
            p.Luz.Eco = 1f;
            float zc = (z0 + z1) * 0.5f;
            RuinasSimbolos.Tallar(p.Luz, new Marco(V(AcuX1 + 0.13f, 59.6f + 2.2f, zc), Quaternion.LookRotation(Vector3.left)), "gota", 0.7f, 0.1f, 0.05f);
            p.Luz.Emision = 0f;
            p.Luz.Eco = 0f;
        }

        /// <summary>Pretil de la pasarela de z0 a z1 siguiendo su cota, con balaustrada.</summary>
        static void PretilPasarela(Pieza p, float x, float z0, float z1)
        {
            var pts = new List<Vector3> { V(x, CotaPasarela(z0), z0) };
            if (z0 < 300f && z1 > 300f)
                pts.Add(V(x, CotaPasarela(300f), 300f));
            pts.Add(V(x, CotaPasarela(z1), z1));
            Kit.Pretil(p, pts, true);
        }

        /// <summary>Mirador semicircular al oeste de la pasarela (a su misma cota) con pretil.</summary>
        static void Mirador(Pieza p, float z, float x0, float zA = float.NaN, float zB = float.NaN)
        {
            float y = CotaPasarela(z);
            float a = float.IsNaN(zA) ? z - 2.5f : zA, b = float.IsNaN(zB) ? z + 2.5f : zB;
            Vector2[] r = Rect(x0, a, Mapa.PasarelaX0 + 0.05f, b);
            Kit.Plataforma(p, r, y, y - 3f);
            p.Piedra.Col = Kit.PiedraAzul;
            // Ménsulas bajo el voladizo.
            for (float q = a + 0.8f; q < b; q += 1.6f)
                p.Piedra.Caja(V(x0 + 1.2f, y - 3.8f, q), V(1.2f, 0.8f, 0), V(0, 0.8f, 0), V(0, 0, 0.3f));
            Kit.Pretil(p, new[] { V(Mapa.PasarelaX0 - 0.25f, y, a + 0.25f), V(x0 + 0.3f, y, a + 0.25f), V(x0 + 0.3f, y, b - 0.25f), V(Mapa.PasarelaX0 - 0.25f, y, b - 0.25f) }, true);
        }

        // ----------------------------------------------------------------------------------------------- depósitos

        /// <summary>
        /// Torre de depósito: cuerpo desde el valle, cuba interior 9 × 12 m con su fondo, bocas sur (entrada) y norte
        /// (salida), estela con el símbolo visible desde la pasarela. Interactivo «{id}» con «Agua» (inactiva, en el nivel
        /// vacío), «Nivel_Vacio» y «Nivel_Lleno».
        /// </summary>
        static void Deposito(Obra o, string id, Vector3 fondo, Vector2 torre, float borde, float lleno, string simbolo, float bocaSur, float bocaNorte)
        {
            float z0 = torre.x, z1 = torre.y, xi0 = 109f, xi1 = 118f, xe1 = 119f;
            var p = new Pieza(id + "_Torre", V(113.5f, fondo.y, (z0 + z1) * 0.5f));
            p.Piedra.Suelo = AcuBase + 2f;
            p.Piedra.Col = Kit.PiedraOscura;
            p.Piedra.CajaMinMax(V(AcuX0 - 1f, AcuBase, z0 - 1f), V(xe1 + 1f, AcuBase + 4f, z1 + 1f), false);
            p.Piedra.Col = Kit.PiedraAzul;
            // Bajo la pasarela, el anillo oeste es macizo en toda la torre.
            p.Piedra.CajaMinMax(V(AcuX0, AcuBase + 4f, z0), V(AcuXm, CotaPasarela(z0) - 0.5f, z1), false);
            p.Piedra.CajaMinMax(V(AcuXm, AcuBase + 4f, z0), V(xe1, fondo.y, z1), false);
            // Muros de la cuba: oeste, este y los dos frentes (con boca de 0,8 m en x 109,6–110,4).
            p.Piedra.CajaMinMax(V(AcuXm, fondo.y, z0), V(xi0, borde, z1));
            p.Piedra.CajaMinMax(V(xi1, fondo.y, z0), V(xe1, borde, z1));
            foreach (var (za, zb, boca) in new[] { (z0, z0 + 1f, bocaSur), (z1 - 1f, z1, bocaNorte) })
            {
                p.Piedra.CajaMinMax(V(xi0, fondo.y, za), V(109.6f, borde, zb));
                p.Piedra.CajaMinMax(V(110.4f, fondo.y, za), V(xi1, borde, zb));
                p.Piedra.CajaMinMax(V(109.6f, fondo.y, za), V(110.4f, boca, zb));
            }
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.CajaMinMax(V(AcuXm - 0.1f, borde, z0 - 0.1f), V(xe1 + 0.15f, borde + 0.18f, z0 + 1.1f));
            p.Piedra.CajaMinMax(V(AcuXm - 0.1f, borde, z1 - 1.1f), V(xe1 + 0.15f, borde + 0.18f, z1 + 0.1f));
            p.Piedra.CajaMinMax(V(xi1 - 0.1f, borde, z0), V(xe1 + 0.15f, borde + 0.18f, z1));
            p.Piedra.CajaMinMax(V(AcuXm - 0.1f, borde, z0), V(xi0 + 0.1f, borde + 0.18f, z1));
            // Fondo de la cuba con losas claras (se ve vacío desde la pasarela).
            p.Piedra.Col = new Color(0.32f, 0.36f, 0.48f);
            p.Piedra.CajaMinMax(V(xi0, fondo.y - 0.02f, z0 + 1f), V(xi1, fondo.y + 0.02f, z1 - 1f));
            // Contrafuertes al este e impostas.
            p.Piedra.Col = Kit.PiedraAzul;
            foreach (float zb in new[] { z0 + 1.6f, (z0 + z1) * 0.5f, z1 - 1.6f })
                p.Piedra.Prisma(new[] { new Vector2(xe1, zb - 1f), new Vector2(xe1 + 2.4f, zb), new Vector2(xe1, zb + 1f) }, AcuBase + 4f, borde - 2f, true, false);
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.CajaMinMax(V(xe1 - 0.1f, Imposta, z0 - 0.3f), V(xe1 + 0.45f, Imposta + 0.6f, z1 + 0.3f));
            Kit.Relieve(p, new Marco(V(xe1 + 0.02f, 48f, (z0 + z1) * 0.5f), Quaternion.LookRotation(Vector3.left)), simbolo, 1.8f, true);
            // Estela con el símbolo sobre el muro oeste, por encima del pretil de la pasarela.
            float yp = CotaPasarela((z0 + z1) * 0.5f);
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.CajaMinMax(V(AcuXm + 0.1f, borde, (z0 + z1) * 0.5f - 0.75f), V(xi0, yp + 2.9f, (z0 + z1) * 0.5f + 0.75f));
            Kit.Pinaculo(p, V(AcuXm + 0.45f, yp + 2.9f, (z0 + z1) * 0.5f), 1.4f, 0.5f);
            Kit.Relieve(p, new Marco(V(AcuXm + 0.08f, yp + 1.95f, (z0 + z1) * 0.5f), Quaternion.LookRotation(Vector3.right)), simbolo, 0.55f, true);
            p.Piedra.Suelo = float.NaN;
            p.Colision.CajaMinMax(V(AcuX0, AcuBase, z0), V(AcuXm, CotaPasarela(z0) - 0.5f, z1));
            p.Colision.CajaMinMax(V(AcuXm, AcuBase, z0), V(xe1, fondo.y, z1));
            p.Colision.CajaMinMax(V(AcuXm, fondo.y, z0), V(xi0, borde, z1));
            p.Colision.CajaMinMax(V(xi1, fondo.y, z0), V(xe1, borde, z1));
            p.Colision.CajaMinMax(V(xi0, fondo.y, z0), V(xi1, borde, z0 + 1f));
            p.Colision.CajaMinMax(V(xi0, fondo.y, z1 - 1f), V(xi1, borde, z1));
            o.Cerrar(p, "Escenario");

            // Interactivo: el agua y sus niveles.
            var raiz = new GameObject(id).transform;
            raiz.SetParent(o.Grupo("Interactivos"), false);
            raiz.position = fondo;
            var agua = new Pieza("Agua", V(113.5f, fondo.y + 0.05f, (z0 + z1) * 0.5f)) { Estatico = false, Sombras = false };
            Vector3 a0 = V(xi0, fondo.y + 0.05f, z0 + 1f), a1 = V(xi0, fondo.y + 0.05f, z1 - 1f), a2 = V(xi1, fondo.y + 0.05f, z1 - 1f), a3 = V(xi1, fondo.y + 0.05f, z0 + 1f);
            agua[Mat.Agua].Quad(a0, a1, a2, a3, Vector3.up, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            GameObject ga = o.Cerrar(agua, "Interactivos", false);
            ga.transform.SetParent(raiz, true);
            ga.SetActive(false);
            var vacio = new GameObject("Nivel_Vacio").transform;
            vacio.SetParent(raiz, false);
            vacio.position = V(113.5f, fondo.y + 0.05f, (z0 + z1) * 0.5f);
            var lleno_ = new GameObject("Nivel_Lleno").transform;
            lleno_.SetParent(raiz, false);
            lleno_.position = V(113.5f, lleno, (z0 + z1) * 0.5f);
            // Caída del agua que entra por la boca sur (se activa con el desviador anterior en posición norte).
            Registrar(o, "Interactivo", id, raiz, $"Depósito «{simbolo}». Hijo «Agua» (inactivo) en «Nivel_Vacio» (y {fondo.y + 0.05f:0.00}); subirlo a «Nivel_Lleno» (y {lleno:0.00}). Boca sur a y {bocaSur:0.00}, boca norte a y {bocaNorte:0.00}.");
            Registrar(o, "Punto", id + "/Nivel_Vacio", vacio, "");
            Registrar(o, "Punto", id + "/Nivel_Lleno", lleno_, "");
            Camara(o, id + "_CAM", V(104.2f, CotaPasarela(z0) + 3.4f, z0 - 4f), V(113.5f, fondo.y + 1f, (z0 + z1) * 0.5f), "La cuba desde la pasarela.");
        }

        // ----------------------------------------------------------------------------------------------- desviadores

        /// <summary>
        /// Desviador: pila redonda con entrada sur y dos salidas (norte = correcta, este = desagüe), corona giratoria
        /// «Corona» con eje y volante a la altura de la pasarela (flecha cian) y atril de lectura en el pretil.
        /// Corona: rotación local Y 0° = norte, 90° = este (desagüe). Empieza en 90°.
        /// </summary>
        static void Desviador(Obra o, string id, Vector3 c, string simboloNorte, string nota)
        {
            float f = c.y, yp = CotaPasarela(c.z);
            var p = new Pieza(id, V(c.x, f, c.z)) { Estatico = false };
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Torno(V(c.x, f, c.z), new[] { new Vector2(0.01f, -0.6f), new Vector2(1.6f, -0.6f), new Vector2(1.6f, 0.8f), new Vector2(1.3f, 0.8f), new Vector2(1.3f, 0f), new Vector2(0.01f, 0f) }, 24);
            p.Piedra.Col = Kit.PiedraAzul;
            // Salida este: canalillo hasta el borde del acueducto y gárgola.
            p.Piedra.CajaMinMax(V(111.4f, f - 0.4f, c.z - 0.6f), V(113.6f, f, c.z + 0.6f));
            p.Piedra.CajaMinMax(V(111.4f, f, c.z - 0.6f), V(113.6f, f + 0.6f, c.z - 0.4f));
            p.Piedra.CajaMinMax(V(111.4f, f, c.z + 0.4f), V(113.6f, f + 0.6f, c.z + 0.6f));
            // Salida norte: canalillo corto.
            p.Piedra.CajaMinMax(V(109.4f, f - 0.4f, c.z + 1.4f), V(110.6f, f, c.z + 2.2f));
            p.Colision.CajaMinMax(V(c.x - 1.6f, f - 0.6f, c.z - 1.6f), V(c.x + 1.6f, f + 0.8f, c.z + 1.6f));
            // Marcas talladas en el borde de cada salida.
            p.Luz.Col = Kit.Cian;
            p.Luz.Emision = 0.5f;
            p.Luz.Eco = 1f;
            RuinasSimbolos.Tallar(p.Luz, new Marco(V(c.x - 0.75f, f + 0.82f, c.z + 1.25f), Quaternion.Euler(90f, 0f, 0f)), simboloNorte, 0.22f, 0.04f, 0.02f);
            RuinasSimbolos.Tallar(p.Luz, new Marco(V(c.x + 1.3f, f + 0.82f, c.z - 0.75f), Quaternion.Euler(90f, 0f, 0f)), "desague", 0.22f, 0.04f, 0.02f);
            p.Luz.Emision = 0f;
            p.Luz.Eco = 0f;
            GameObject go = o.Cerrar(p, "Interactivos", false);

            // Corona giratoria (pivote en el centro de la pila, a ras del borde).
            Vector3 piv = V(c.x, f + 0.8f, c.z);
            var cor = new Pieza("Corona", piv) { Estatico = false };
            cor.Liso.Col = Kit.MetalClaro;
            cor.Liso.Torno(piv, new[] { new Vector2(1.2f, 0f), new Vector2(1.2f, 0.12f), new Vector2(0.95f, 0.16f), new Vector2(0.95f, 0.04f) }, 24);
            // Pico: canalillo giratorio que lleva el agua a la salida elegida (+Z local).
            cor.Liso.Col = Kit.Metal;
            cor.Liso.CajaMinMax(piv + V(-0.3f, -0.05f, 0f), piv + V(0.3f, 0.03f, 1.6f));
            cor.Liso.CajaMinMax(piv + V(-0.3f, 0.03f, 0f), piv + V(-0.22f, 0.22f, 1.6f));
            cor.Liso.CajaMinMax(piv + V(0.22f, 0.03f, 0f), piv + V(0.3f, 0.22f, 1.6f));
            cor.Liso.Tubo(new[] { piv, V(c.x, yp + 0.95f, c.z) }, 0.1f, 8);
            Vector3 vol = V(c.x, yp + 1.05f, c.z);
            cor.Liso.Torno(vol, new[] { new Vector2(0.62f, -0.05f), new Vector2(0.7f, 0f), new Vector2(0.62f, 0.05f), new Vector2(0.55f, 0f) }, 20);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                cor.Liso.Tubo(new[] { vol, vol + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.6f }, 0.035f, 4);
            }
            cor.Luz.Col = Kit.Cian;
            cor.Luz.Emision = 0.9f;
            cor.Luz.Eco = 1f;
            var flecha = new List<Vector2> { new Vector2(-0.12f, 0f), new Vector2(0.12f, 0f), new Vector2(0.12f, 0.42f), new Vector2(0.26f, 0.42f), new Vector2(0f, 0.72f), new Vector2(-0.26f, 0.42f), new Vector2(-0.12f, 0.42f) };
            Kit.ExtruirXY(cor.Luz, new Marco(vol + Vector3.up * 0.06f, Quaternion.Euler(90f, 0f, 0f)), flecha, -0.04f, 0f);
            cor.Luz.Emision = 0f;
            cor.Luz.Eco = 0f;
            GameObject gc = o.Cerrar(cor, "Interactivos", false);
            gc.transform.SetParent(go.transform, true);
            gc.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Atril de lectura en el pretil este: el desviador visto desde arriba, norte a la izquierda.
            var atril = new Pieza(id + "_Atril", V(Mapa.PasarelaX1 + 0.25f, yp, c.z)) { Estatico = true };
            Vector3 n = new Vector3(-0.6f, 0.8f, 0f);
            Quaternion rot = Quaternion.LookRotation(-n, new Vector3(0.8f, 0.6f, 0f));
            var ma = new Marco(V(Mapa.PasarelaX1 + 0.25f, yp + 1.28f, c.z), rot);
            atril.Piedra.Col = Kit.PiedraClara;
            atril.Piedra.Caja(ma, V(0, 0, 0.07f), V(1.7f, 1.1f, 0.14f));
            atril.Piedra.Col = Kit.PiedraAzul;
            atril.Piedra.Caja(V(Mapa.PasarelaX1 + 0.3f, yp + 0.6f, c.z), new Vector3(0.5f, 1.2f, 0.7f));
            atril.Luz.Col = Kit.Cian;
            atril.Luz.Emision = 0.55f;
            atril.Luz.Eco = 1f;
            RuinasSimbolos.Trazo(atril.Luz, ma, Circulo(20), 0.13f, 0.02f, 0.02f);
            RuinasSimbolos.Trazo(atril.Luz, ma, new List<Vector2> { new Vector2(-0.16f, 0f), new Vector2(-0.52f, 0f), new Vector2(-0.44f, 0.07f), new Vector2(-0.52f, 0f), new Vector2(-0.44f, -0.07f) }, 1f, 0.025f, 0.02f);
            RuinasSimbolos.Trazo(atril.Luz, ma, new List<Vector2> { new Vector2(0f, 0.16f), new Vector2(0f, 0.4f), new Vector2(0.07f, 0.32f), new Vector2(0f, 0.4f), new Vector2(-0.07f, 0.32f) }, 1f, 0.025f, 0.02f);
            RuinasSimbolos.Tallar(atril.Luz, ma.Mover(-0.66f, 0.22f, 0f), simboloNorte, 0.15f, 0.025f, 0.02f);
            RuinasSimbolos.Tallar(atril.Luz, ma.Mover(0.32f, 0.36f, 0f), "desague", 0.13f, 0.022f, 0.02f);
            atril.Luz.Emision = 0f;
            atril.Luz.Eco = 0f;
            o.Cerrar(atril, "Escenario");

            var pi = new GameObject("PuntoInteraccion").transform;
            pi.SetParent(go.transform, false);
            pi.position = V(106.6f, yp, c.z);
            pi.rotation = Quaternion.LookRotation(Vector3.right);
            var sN = new GameObject("Salida_Correcta").transform;
            sN.SetParent(go.transform, false);
            sN.position = V(c.x, f + AguaSobreFondo, c.z + 2.2f);
            var sE = new GameObject("Salida_Desague").transform;
            sE.SetParent(go.transform, false);
            sE.position = V(113.6f, f + AguaSobreFondo, c.z);
            var cam = new GameObject("Camara").transform;
            cam.SetParent(go.transform, false);
            cam.position = V(103.8f, yp + 3.2f, c.z - 4.2f);
            cam.rotation = Quaternion.LookRotation(V(c.x + 0.5f, f + 0.5f, c.z + 0.6f) - cam.position);
            Registrar(o, "Interactivo", id, go.transform, $"Desviador. {nota} Hijo «Corona»: rotación local Y 0° = norte («{simboloNorte}», correcta), 90° = este («desague»). Empieza en 90°.");
            Registrar(o, "Punto de interacción", id + "/PuntoInteraccion", pi, "En la pasarela, frente al atril.");
            Registrar(o, "Punto", id + "/Salida_Correcta", sN, "");
            Registrar(o, "Punto", id + "/Salida_Desague", sE, "");
            Registrar(o, "Punto de cámara", id + "/Camara", cam, "");
            Obra.HacerPrefab(go, CarpetaPrefabs + "/Interactivos");

            // Agua del desviador: pila, salida norte y salida al desagüe (inactivas).
            var pila = AguaPieza(id.Replace("A3_", "A3_AGUA_"), V(c.x, f + AguaSobreFondo, c.z), false);
            Disco(pila[Mat.Agua], V(c.x, f + AguaSobreFondo, c.z), 1.3f);
            CerrarAgua(o, pila, $"Agua en la pila de {id}.");
            var norte = AguaPieza(id.Replace("A3_", "A3_AGUA_") + "_Norte", V(c.x, f, c.z + 2f), false);
            CintaAgua(norte[Mat.Agua], V(c.x, f + AguaSobreFondo, c.z + 1.2f), V(c.x, f + AguaSobreFondo, c.z + 2.3f), 0.8f);
            if (id != "A3_D3")
            {
                // Cae dentro de la cuba siguiente; en D3 el agua sigue por A3_AGUA_C3.
                float fondoCuba = id == "A3_D1" ? Mapa.DepositoA.y : Mapa.DepositoB.y;
                Caida(norte[Mat.Cascada], V(c.x, f + AguaSobreFondo, c.z + 2.3f), Vector3.forward, fondoCuba + 0.05f, 0.7f);
            }
            CerrarAgua(o, norte, $"Salida correcta de {id} (posición norte).");
            var des = AguaPieza(id.Replace("A3_", "A3_AGUA_") + "_Desague", V(113.6f, f, c.z), false);
            CintaAgua(des[Mat.Agua], V(111.3f, f + AguaSobreFondo, c.z), V(113.6f, f + AguaSobreFondo, c.z), 0.8f);
            Caida(des[Mat.Cascada], V(113.65f, f + AguaSobreFondo, c.z), Vector3.right, Mapa.ValleY, 0.9f);
            CerrarAgua(o, des, $"Salida al desagüe de {id} (posición este): el agua cae visiblemente al valle.");
        }

        // ----------------------------------------------------------------------------------------------- agua

        static Pieza AguaPieza(string id, Vector3 pivote, bool activa) =>
            new Pieza(id, pivote) { Estatico = false, Sombras = false, Activa = activa };

        static void CerrarAgua(Obra o, Pieza p, string nota)
        {
            GameObject go = o.Cerrar(p, "Interactivos/Agua", false);
            Registrar(o, "Agua", p.Nombre, go.transform, $"{nota} {(p.Activa ? "Activa" : "Inactiva")} al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock).");
        }

        static void AguaCanal(Obra o, string id, float z0, float z1, bool activa, string nota)
        {
            var p = AguaPieza(id, V(110, FondoCanal((z0 + z1) * 0.5f) + AguaSobreFondo, (z0 + z1) * 0.5f), activa);
            var pts = new List<Vector3>();
            int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 2f));
            for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(z0, z1, i / (float)n);
                pts.Add(V(110, FondoCanal(z) + AguaSobreFondo, z));
            }
            for (int i = 0; i < n; i++)
                CintaAgua(p[Mat.Agua], pts[i], pts[i + 1], 2.4f, i / (float)n, (i + 1) / (float)n);
            CerrarAgua(o, p, nota);
        }

        /// <summary>Cinta de agua de a a b (uv.x a lo ancho, uv.y de u0 a u1 a lo largo), subdividida cada 2 m.</summary>
        static void CintaAgua(Malla v, Vector3 a, Vector3 b, float ancho, float u0 = 0f, float u1 = 1f)
        {
            Vector3 h = new Vector3(b.x - a.x, 0, b.z - a.z);
            if (h.sqrMagnitude < 1e-6f)
                return;
            Vector3 lado = Vector3.Cross(Vector3.up, h.normalized) * ancho * 0.5f;
            int n = Mathf.Max(1, Mathf.CeilToInt(h.magnitude / 2f));
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = Vector3.Lerp(a, b, i / (float)n), p1 = Vector3.Lerp(a, b, (i + 1) / (float)n);
                float t0 = Mathf.Lerp(u0, u1, i / (float)n), t1 = Mathf.Lerp(u0, u1, (i + 1) / (float)n);
                v.Quad(p0 - lado, p1 - lado, p1 + lado, p0 + lado, Vector3.up, new Vector2(0, t0), new Vector2(0, t1), new Vector2(1, t1), new Vector2(1, t0));
            }
        }

        /// <summary>Lámina de agua que cae desde una boca, con una curva corta y luego recta hasta <paramref name="abajo"/>.</summary>
        static void Caida(Malla v, Vector3 boca, Vector3 fuera, float abajo, float ancho)
        {
            fuera.y = 0;
            fuera.Normalize();
            Vector3 lado = Vector3.Cross(Vector3.up, fuera) * ancho * 0.5f;
            var pts = new List<Vector3> { boca, boca + fuera * 0.3f - Vector3.up * 0.08f, boca + fuera * 0.55f - Vector3.up * 0.4f, boca + fuera * 0.7f - Vector3.up * 1.1f };
            Vector3 ultimo = pts[pts.Count - 1];
            float alto = ultimo.y - abajo;
            int tramos = Mathf.Max(1, Mathf.CeilToInt(alto / 3f));
            for (int i = 1; i <= tramos; i++)
                pts.Add(new Vector3(ultimo.x, Mathf.Lerp(ultimo.y, abajo, i / (float)tramos), ultimo.z) + fuera * (0.1f * i / tramos));
            float total = 0f;
            for (int i = 0; i + 1 < pts.Count; i++)
                total += Vector3.Distance(pts[i], pts[i + 1]);
            float acc = 0f;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float d = Vector3.Distance(pts[i], pts[i + 1]);
                float t0 = acc / total, t1 = (acc + d) / total;
                acc += d;
                Vector3 p0 = pts[i], p1 = pts[i + 1];
                float w0 = 1f + t0 * 0.6f, w1 = 1f + t1 * 0.6f;
                v.Quad(p0 - lado * w0, p1 - lado * w1, p1 + lado * w1, p0 + lado * w0, fuera, new Vector2(0, t0), new Vector2(0, t1), new Vector2(1, t1), new Vector2(1, t0));
            }
        }

        /// <summary>Disco horizontal de agua (uv.y radial: del centro al borde).</summary>
        static void Disco(Malla v, Vector3 c, float r, int lados = 24)
        {
            for (int i = 0; i < lados; i++)
            {
                float a0 = i / (float)lados * Mathf.PI * 2f, a1 = (i + 1) / (float)lados * Mathf.PI * 2f;
                Vector3 p0 = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r, p1 = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r;
                v.Tri(c, p0, p1, Vector3.up, new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f));
            }
        }
    }
}
