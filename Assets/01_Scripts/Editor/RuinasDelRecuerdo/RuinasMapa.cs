using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>
    /// Plano maestro de Las Ruinas del Recuerdo. Única fuente de las cotas y rutas: la usan el constructor, la
    /// verificación y el inventario para Codex (Docs/Mundo3/INVENTARIO_TECNICO.md).
    /// Norte = +Z, este = +X, alturas Y en metros. 1 unidad = 1 m.
    ///
    /// Ajuste documentado respecto al documento maestro: el Acueducto se recorre por su pasarela a +67 m (no a +35):
    /// el agua del acertijo A3 tiene que bajar por gravedad desde la fuente hasta el jardín (+63,4), así que el canal
    /// corre sobre arcos colosales cuyas bases están en el valle a +30–33 m (la cota del documento).
    /// </summary>
    public static class Mapa
    {
        // ---------------------------------------------------------------- centros de zona (documento §03)
        public static readonly Vector3 Atrio = new Vector3(0f, 0f, 0f);
        public static readonly Vector3 Puente = new Vector3(0f, 12f, 100f);
        public static readonly Vector3 Barrio = new Vector3(-110f, 25f, 220f);
        public static readonly Vector3 Acueducto = new Vector3(110f, 67f, 230f);
        public static readonly Vector3 Plaza = new Vector3(0f, 48f, 340f);
        public static readonly Vector3 Archivo = new Vector3(-110f, 65f, 465f);
        public static readonly Vector3 Jardines = new Vector3(110f, 72f, 460f);
        public static readonly Vector3 Palacio = new Vector3(0f, 100f, 590f);
        public static readonly Vector3 Puerta = new Vector3(0f, 130f, 720f);

        // ---------------------------------------------------------------- Z01 Atrio del Silencio (y = 0)
        public static readonly Vector3 Llegada = new Vector3(0f, 4f, -36f);
        public const float AtrioVestibuloY = 4f;
        public const float AtrioArcoZ = -28f;
        public const float AtrioPatioSurZ = -19f;
        public const float GrietaSurZ = 20f, GrietaNorteZ = 26f, GrietaFondoY = -3.5f;
        public const float ArcadaAncho = 4.4f;
        public static readonly Vector3 Iriel = new Vector3(-5.5f, 0f, 15.5f);
        public static readonly Vector3 A0Ancla = new Vector3(4.6f, 0f, 17.2f);
        public static readonly Vector3 A0Inicio = new Vector3(0f, 0f, 18f);
        public static readonly Vector3 A0Final = new Vector3(0f, 0f, 28.5f);
        public const float TerrazaNorteZ1 = 32f;
        public static readonly Vector3 EscalinataA = new Vector3(0f, 0f, 32f);
        public static readonly Vector3 EscalinataRellano = new Vector3(0f, 6f, 42.5f);
        public static readonly Vector3 EscalinataRellano2 = new Vector3(0f, 6f, 46.5f);
        public static readonly Vector3 EscalinataB = new Vector3(0f, 12f, 57f);

        // ---------------------------------------------------------------- Z02 Puente Quebrado (y = 12)
        public const float PuenteY = 12f;
        public const float EstriboSurZ0 = 57f, EstriboSurZ1 = 66f;
        public static readonly float[] TramoZ0 = { 66f, 84f, 102f };
        public static readonly float[] TramoZ1 = { 78f, 96f, 114f };
        public static readonly float[] DescansoZ0 = { 78f, 96f };
        public const float AnchoTablero = 6f;
        public const float CabezaNorteZ0 = 114f, CabezaNorteZ1 = 122f;
        public static readonly Vector3 Elian = new Vector3(-4.4f, 12f, 62.6f);
        public const float ArcoPuenteZ = 59.5f;
        public static readonly Vector3 A1Sello = new Vector3(0f, 12f, 127.5f);
        public static readonly Vector3 PuertaBarrio = new Vector3(-24f, 12f, 136.5f);

        // ---------------------------------------------------------------- ruta Puente → Barrio
        public static readonly Vector3[] RutaPuenteBarrio =
        {
            new Vector3(-24f, 12f, 136.5f), new Vector3(-31f, 12f, 141.5f), new Vector3(-41f, 18.5f, 154f),
            new Vector3(-51f, 18.5f, 162f), new Vector3(-59f, 25f, 175f), new Vector3(-67f, 25f, 183f),
        };

        // ---------------------------------------------------------------- Z03 Barrio Perdido (y = 25)
        public const float BarrioY = 25f;
        public static readonly Vector3 PlacitaMara = new Vector3(-108f, 25f, 216f);
        public static readonly Vector3 Mara = new Vector3(-100.5f, 25f, 210.5f);
        public static readonly Vector3 CasaTaza = new Vector3(-140f, 25f, 210f);    // centro; puerta al este
        public static readonly Vector3 CasaCarta = new Vector3(-108f, 25f, 243f);   // centro; puerta al sur
        public static readonly Vector3 CasaFarol = new Vector3(-131f, 25f, 186f);   // centro; puerta al este
        public static readonly Vector3 A2Taza = new Vector3(-142f, 25f, 211f);
        public static readonly Vector3 A2Carta = new Vector3(-109.5f, 25f, 246f);
        public static readonly Vector3 A2Farol = new Vector3(-133f, 25f, 188.5f);

        // ---------------------------------------------------------------- ruta Barrio → Plaza (Escalinata de los Relojes)
        public static readonly Vector3[] RutaBarrioPlaza =
        {
            new Vector3(-66f, 25f, 257f), new Vector3(-60f, 25f, 265f), new Vector3(-56f, 33f, 284.5f),
            new Vector3(-50f, 33f, 292f), new Vector3(-48f, 41f, 312.5f), new Vector3(-48f, 41f, 318f),
            new Vector3(-47.5f, 48f, 335.5f), new Vector3(-43f, 48f, 335.5f),
        };

        // ---------------------------------------------------------------- Z05 Plaza de los Relojes (y = 48)
        public const float PlazaY = 48f;
        public static readonly Vector3 TorreReloj = new Vector3(0f, 48f, 344f);
        public static readonly Vector3 A2Confirmar = new Vector3(0f, 48f, 335.2f);
        public static readonly Vector3 RelojTaza = new Vector3(-15.5f, 48f, 330f);
        public static readonly Vector3 RelojCarta = new Vector3(0f, 48f, 323f);
        public static readonly Vector3 RelojFarol = new Vector3(15.5f, 48f, 330f);
        public static readonly Vector3 PuertaPlazaOeste = new Vector3(-45f, 48f, 335.5f);
        public static readonly Vector3 PuertaPlazaEste = new Vector3(45f, 48f, 325f);
        public static readonly Vector3 PuertaPlazaArchivo = new Vector3(-30f, 48f, 385f);
        public static readonly Vector3 PuertaPlazaAtajo = new Vector3(30f, 48f, 385f);

        // ---------------------------------------------------------------- ruta Plaza → Acueducto
        public static readonly Vector3[] RutaPlazaAcueducto =
        {
            new Vector3(46f, 48f, 325f), new Vector3(54f, 48f, 325f), new Vector3(74f, 57.5f, 316f),
            new Vector3(82f, 57.5f, 312f), new Vector3(100f, 67f, 301f), new Vector3(104.5f, 67f, 300f),
        };

        // ---------------------------------------------------------------- Z04 Acueducto de los Ecos (pasarela y = 67)
        public const float AcueductoX = 110f;
        public const float PasarelaY = 67f;
        public const float PasarelaX0 = 103.5f, PasarelaX1 = 108f;     // pasarela al oeste del canal
        public const float CanalX0 = 108.8f, CanalX1 = 111.2f;
        public const float ValleY = 30f;
        public const float ManantialZ = 166f;
        public static readonly Vector3 Manantial = new Vector3(110f, 66.8f, 163.5f);
        // Tramos del agua: (z inicio, z fin, fondo del canal al inicio, al final)
        public static readonly Vector4 Canal1 = new Vector4(168f, 212f, 66.0f, 65.6f);
        public static readonly Vector2 Canal1Roto = new Vector2(184f, 200f);
        public static readonly Vector3 D1 = new Vector3(110f, 65.6f, 214f);
        public static readonly Vector3 DepositoA = new Vector3(113.5f, 63f, 222f);   // centro del fondo (interior x 109–118, z 216–228)
        public static readonly Vector4 Canal2 = new Vector4(228f, 268f, 64.8f, 64.4f);
        public static readonly Vector2 Canal2Roto = new Vector2(248f, 264f);
        public static readonly Vector3 D2 = new Vector3(110f, 64.4f, 270f);
        public static readonly Vector3 DepositoB = new Vector3(113.5f, 61.6f, 278f); // interior x 109–118, z 272–284
        public static readonly Vector3 D3 = new Vector3(110f, 63.6f, 286f);
        public static readonly Vector4 Canal3 = new Vector4(288f, 404f, 63.6f, 62.4f);
        public const float DepositoAncho = 9f, DepositoLargo = 12f;
        public const float DepositoALleno = 65.1f, DepositoBLleno = 63.9f;  // nivel del agua llena (vacío = fondo + 0,05)
        public static readonly Vector3 Nerea = new Vector3(101.8f, 67f, 295.2f);   // mirador oeste junto a la llegada desde la Plaza

        // ---------------------------------------------------------------- Z07 Jardines Petrificados
        public const float JardinT1Y = 63.4f, JardinT2Y = 72f, JardinT3Y = 81f;
        public static readonly Vector3 A3Fuente = new Vector3(110f, 63.4f, 421f);
        public static readonly Vector3 ArbolAntiguo = new Vector3(110f, 63.4f, 433f);  // parterre r 4,5: paso de 3,5 m con el estanque
        public static readonly Vector3[] RutaAcueductoJardin =
        {
            new Vector3(105.75f, 67f, 290f), new Vector3(105.75f, 63.4f, 404f),
        };
        public static readonly Vector3[] RutaAtajoPlaza =
        {
            new Vector3(73f, 63.4f, 411f), new Vector3(64f, 63.4f, 404f), new Vector3(48f, 55.7f, 394f),
            new Vector3(40f, 55.7f, 399f), new Vector3(30f, 48f, 386.5f),
        };
        public static readonly Vector3[] RutaJardinPalacio =
        {
            new Vector3(86f, 81f, 516f), new Vector3(78f, 81f, 522f), new Vector3(68f, 90.5f, 543f),
            new Vector3(66f, 90.5f, 551f), new Vector3(64f, 100f, 572f), new Vector3(58f, 100f, 578f),
        };

        // ---------------------------------------------------------------- ruta Plaza → Archivo
        public static readonly Vector3[] RutaPlazaArchivo =
        {
            new Vector3(-30f, 48f, 386.5f), new Vector3(-36f, 48f, 394f), new Vector3(-52f, 56.5f, 408f),
            new Vector3(-58f, 56.5f, 414f), new Vector3(-72f, 65f, 428f), new Vector3(-78f, 65f, 431f),
        };

        // ---------------------------------------------------------------- Z06 Archivo de los Recuerdos (y = 65)
        public const float ArchivoY = 65f, GaleriaY = 73f;
        public const float SalaX0 = -134f, SalaX1 = -86f, SalaZ0 = 441f, SalaZ1 = 499f;
        public static readonly Vector3 PuertaArchivo = new Vector3(-110f, 65f, 440f);
        public static readonly Vector3 A4Atril = new Vector3(-110f, 65f, 470f);
        public static readonly Vector3 Silas = new Vector3(-115.5f, 65f, 466.5f);
        public static readonly Vector3 Nicho1 = new Vector3(-131f, 65f, 478f);   // aviso (nube), planta baja oeste
        public static readonly Vector3 Nicho2 = new Vector3(-89f, 73f, 482f);    // evacuación (puerta), galería este
        public static readonly Vector3 Nicho3 = new Vector3(-110f, 65f, 493.5f); // abandono (casa vacía), ábside norte
        public static readonly Vector3 A4PuertaPalacio = new Vector3(-110f, 73f, 499f);
        public static readonly Vector3[] RutaArchivoPalacio =
        {
            new Vector3(-110f, 73f, 507f), new Vector3(-100f, 73f, 514f), new Vector3(-86f, 82f, 528f),
            new Vector3(-80f, 82f, 534f), new Vector3(-72f, 91f, 552f), new Vector3(-70f, 91f, 558f),
            new Vector3(-64f, 100f, 576f), new Vector3(-58f, 100f, 579f),
        };

        // ---------------------------------------------------------------- Z08 Palacio de los Ecos (y = 100)
        public const float PalacioY = 100f;
        public const float SalonX0 = -24f, SalonX1 = 24f, SalonZ0 = 560f, SalonZ1 = 630f;
        public static readonly Vector3 ArcoPuente = new Vector3(-15f, 100f, 603f);
        public static readonly Vector3 ArcoHoja = new Vector3(0f, 100f, 610f);
        public static readonly Vector3 ArcoPagina = new Vector3(15f, 100f, 603f);
        public static readonly Vector3 Contemplacion = new Vector3(0f, 100f, 622f);
        public static readonly float[] EscaleraZ0 = { 630f, 654f, 678f };
        public static readonly float[] EscaleraZ1 = { 648f, 672f, 696f };
        public static readonly float[] EscaleraY0 = { 100f, 110f, 120f };
        public const float AnchoEscaleraFinal = 7f;

        // ---------------------------------------------------------------- Z09 Puerta del Perdón (y = 130)
        public const float PuertaY = 130f;
        public const float PuertaTerrazaZ0 = 696f, PuertaTerrazaZ1 = 748f;
        public static readonly Vector3 PuertaPerdon = new Vector3(0f, 130f, 736f);

        // ---------------------------------------------------------------- luz
        /// <summary>Dirección hacia la luz blanca: alta, desde el noroeste, detrás del Palacio.</summary>
        public static readonly Vector3 HaciaLaLuz = new Vector3(-0.32f, 0.62f, 0.72f).normalized;
    }
}
