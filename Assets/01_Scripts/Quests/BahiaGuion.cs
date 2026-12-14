using System.Collections.Generic;
using HuellasDeLuz.Save;
using HuellasDeLuz.Bahia;

namespace HuellasDeLuz.Quests
{
    /// <summary>Identificadores estables de la Bahía. Están en las partidas guardadas: no se renombran.</summary>
    public static class BahiaIds
    {
        public const string Intro = "b.intro", GuardianInicio = "b.guardian", Llamada = "b.llamada";
        public const string TadeoMet = "tadeo.met", PasoCruzado = "paso.cruzado", ArcoVisto = "arco.visto";
        public const string EloyMet = "eloy.met", SerenoMet = "sereno.met", Carillon = "carillon.oido", MuralMarea = "mural.marea";
        public const string AlbaMet = "alba.met", AlbaRuta = "alba.ruta", EcoCompuertas = "eco.compuertas", AguaLlega = "agua.llega", AlbaFlor = "alba.flor";
        public const string NoaMet = "noa.met", Campana1 = "campana.1", Campana2 = "campana.2", Campana3 = "campana.3", Campana4 = "campana.4";
        public const string CampanasLibres = "campanas.libres", Cancion = "noa.cancion", NoaCinta = "noa.cinta", NoaParte = "noa.parte";
        public const string EloyCede = "eloy.cede", RelojMarcha = "reloj.marcha", EcoEstibadores = "eco.estibadores", BarcaAmarrada = "barca.amarrada", RejaAbierta = "reja.abierta";
        public const string AscuaTomada = "ascua.tomada", GrietaEncendida = "grieta.encendida", Verdad = "ilen.verdad";
        public const string CaboLlegada = "cabo.llegada", GuardianFinal = "guardian.final", EscaleraAbierta = "escalera.abierta";
        public const string CartaIlen = "carta.ilen", CartaEntregada = "carta.entregada", BrumaHallada = "bruma.hallada", BrumaLuz = "bruma.luz", MusgoSentada = "musgo.sentada";
        public const string Pagina1 = "pagina.1", Pagina2 = "pagina.2", Pagina3 = "pagina.3", Pagina4 = "pagina.4", Pagina5 = "pagina.5", Pagina6 = "pagina.6", Paginas = "paginas.todas";
        public const string Barcas = "vestigio.barcas", Mesa = "vestigio.mesa", Azotea = "vestigio.capilla";
        /// <summary>Pulido 2026-11-27: llegar al puerto tras poner en marcha el reloj (por la Puerta del Viento o andando).</summary>
        public const string PuertoLlegada = "puerto.llegada";
    }

    /// <summary>
    /// Guion del Mundo 1, la Bahía del Faro: diálogos, pistas, Cuaderno, reglas y objetivos.
    /// El conflicto de todos es el mismo: aprender a aceptar una partida sin dejar de amar.
    /// </summary>
    public static partial class BahiaGuion
    {
        public const string Escena = "Mundo1_Bahia";

        public static int AlmasAyudadas => GameState.Count(BahiaIds.AguaLlega, BahiaIds.Cancion);

        public static readonly Rule[] Rules =
        {
            new Rule { AllOf = new[] { BahiaIds.Campana1, BahiaIds.Campana2, BahiaIds.Campana3, BahiaIds.Campana4 }, Then = BahiaIds.CampanasLibres },
            new Rule { AllOf = new[] { BahiaIds.Pagina1, BahiaIds.Pagina2, BahiaIds.Pagina3, BahiaIds.Pagina4, BahiaIds.Pagina5, BahiaIds.Pagina6 }, Then = BahiaIds.Paginas },
        };

        /// <summary>El objetivo habla de personas y lugares; nunca dice cómo resolver nada.</summary>
        public static string Objective()
        {
            if (GameState.Has(Ids.Completo)) return "";
            if (GameState.Has(BahiaIds.GuardianFinal)) return "Sube por la Escalera de luz";
            if (GameState.Has(Ids.FaroEncendido)) return "Habla con quienes han venido a despedirse";
            if (GameState.Has(Ids.RitoTres))
                return IndicacionesFaro.Instancia != null && IndicacionesFaro.Instancia.Alineada
                    ? "Enciende la lente en el pedestal iluminado de la terraza"
                    : "Apunta el espejo de la Huella a la constelación del este";
            if (GameState.Has(BahiaIds.CaboLlegada)) return "Sube al faro y enciende lo que Ilen encendía cada noche";
            if (GameState.Has(BahiaIds.GrietaEncendida)) return "Entra en la columna dorada para subir al Cabo del Faro";
            if (GameState.Has(BahiaIds.AscuaTomada))
                return Ascua.Instancia != null && Ascua.Instancia.Encendida
                    ? "Lleva el ascua a la grieta. Cruza cuando el polvo se calme"
                    : "Recoge el ascua en el último nicho. Q te guía de vuelta";
            if (GameState.Has(BahiaIds.RejaAbierta)) return AccesoGalerias.Objetivo;
            if (GameState.Has(BahiaIds.BarcaAmarrada)) return "La barca está amarrada. Espera la bajamar junto al camino del puerto";
            if (GameState.Has(BahiaIds.RelojMarcha))
            {
                if (!GameState.Has(BahiaIds.PuertoLlegada)) return "Baja al puerto por la Puerta del Viento, al sur de la plaza";
                if (!GameState.Has(BahiaIds.MuralMarea)) return "Puerto: lee el mural de las tres mareas";
                if (!GameState.Has(BahiaIds.EcoEstibadores)) return "Puerto: escucha el eco de los estibadores junto al muelle";
                return "Puerto: amarra la barca a la argolla cuando la marea suba";
            }
            if (GameState.Has(BahiaIds.EloyCede)) return "Usa la llave en la cerradura del reloj junto a Eloy y dale cuerda con E";
            if (GameState.Has(BahiaIds.AguaLlega) && GameState.Has(BahiaIds.Cancion))
            {
                if (!GameState.Has(BahiaIds.AlbaFlor)) return "Jardines: habla con Alba junto al árbol";
                if (!GameState.Has(BahiaIds.NoaCinta)) return "Campanario: habla con Noa";
                return "Vuelve con Eloy, a los pies del reloj";
            }
            if (GameState.Has(BahiaIds.EloyMet))
            {
                // Cada alma pendiente dice el paso en que está; nunca cómo resolverlo.
                var partes = new System.Collections.Generic.List<string>();
                if (!GameState.Has(BahiaIds.AguaLlega))
                    partes.Add(PasoAlba());
                else if (!GameState.Has(BahiaIds.AlbaFlor))
                    partes.Add("Jardines: habla con Alba");
                if (!GameState.Has(BahiaIds.Cancion))
                    partes.Add(PasoNoa());
                else if (!GameState.Has(BahiaIds.NoaCinta))
                    partes.Add("Campanario: habla con Noa");
                return $"{string.Join(" · ", partes)} ({AlmasAyudadas}/2)";
            }
            if (GameState.Has(BahiaIds.ArcoVisto)) return "Sube a la plaza del reloj";
            if (GameState.Has(BahiaIds.PasoCruzado)) return "Sigue hasta la Villa de las Velas";
            if (GameState.Has(BahiaIds.TadeoMet)) return "Cruza la marisma";
            if (GameState.Has(BahiaIds.GuardianInicio)) return "Sigue el camino gastado hacia el norte";
            if (GameState.Has(BahiaIds.Intro)) return "Habla con la figura del farol";
            return "";
        }

        static string PasoAlba()
        {
            if (!GameState.Has(BahiaIds.AlbaMet)) return "Busca a Alba en los Jardines";
            if (!GameState.Has(BahiaIds.AlbaRuta)) return "Acompaña a Alba hasta su árbol";
            if (!GameState.Has("alba.cuenta")) return "Habla con Alba junto al árbol";
            return "Jardines: gira los partidores de piedra con E. Sigue el agua desde el estanque";
        }

        static string PasoNoa()
        {
            if (!GameState.Has(BahiaIds.NoaMet)) return "Busca a Noa en el Campanario";
            if (!GameState.Has(BahiaIds.CampanasLibres))
            {
                int sueltas = GameState.Count(BahiaIds.Campana1, BahiaIds.Campana2, BahiaIds.Campana3, BahiaIds.Campana4);
                return $"Campanario: sube a los peñascos y suelta las campanas ({sueltas}/4)";
            }
            if (!GameState.Has(BahiaIds.Carillon)) return "Villa: escucha el final de la canción en el carillón de la plaza";
            return "Campanario: toca la canción entera con las cuerdas de Noa";
        }

        public static readonly JournalEntry[] Journal =
        {
            new JournalEntry { Flag = BahiaIds.GuardianInicio, Category = "Pistas", Title = "El Guardián", Text = "«No es el infierno. Es solo el primer escalón.» Si dudo del camino, puedo apretar el medallón [Q]." },
            new JournalEntry { Flag = BahiaIds.TadeoMet, Category = "Pistas", Title = "Lo que dijo Tadeo", Text = "«Quien pasó antes ya te lo está enseñando.» Los ecos repiten un instante. Cruzó mucha gente por aquí." },
            new JournalEntry { Flag = BahiaIds.EloyMet, Category = "Recuerdos", Title = "Eloy, quien espera", Text = "Hermano de Ilen. Detuvo el reloj en la hora en que ella se fue, y la marea se quedó quieta con él." },
            new JournalEntry { Flag = BahiaIds.Carillon, Category = "Pistas", Title = "El carillón de la plaza", Text = "Cuatro campanillas con los tamaños de las campanas de Noa. Guarda el final de su canción: la diminuta, la grande, la mediana." },
            new JournalEntry { Flag = BahiaIds.AlbaMet, Category = "Recuerdos", Title = "Alba, quien vuelve", Text = "Lleva agua a mano a un árbol muerto, cada día, por el camino por donde iba con su hermana Rocío." },
            new JournalEntry { Flag = BahiaIds.EcoCompuertas, Category = "Pistas", Title = "Lo que hacía Rocío", Text = "«Primero las terrazas, Alba. El agua que llega cansada es la que más riega.» Los canales están tallados en el suelo: se pueden leer." },
            new JournalEntry { Flag = BahiaIds.NoaMet, Category = "Recuerdos", Title = "Noa, quien parte", Text = "Aprendiz de Ilen. Quiere subir, pero siente que irse sería traicionarla. Recuerda el principio de la canción: la grande, la mediana, la pequeña. La grande suena grave; la diminuta, aguda. El final lo guarda el carillón de la plaza, junto al reloj." },
            new JournalEntry { Flag = BahiaIds.MuralMarea, Category = "Pistas", Title = "El mural del puerto", Text = "Tres paneles: la barca alta junto a la argolla, la cadena que se tensa cuando el agua baja, y una reja abierta muy lejos. Hay marcas de humedad a tres alturas." },
            new JournalEntry { Flag = BahiaIds.EcoEstibadores, Category = "Pistas", Title = "Los estibadores", Text = "«Amarra con el lucero y deja que la noche haga el trabajo.» La argolla está alta: solo la barca llega, y solo cuando sube la marea." },
            new JournalEntry { Flag = BahiaIds.AlbaFlor, Category = "Recuerdos", Title = "La luna alta", Text = "Alba recuerda que Ilen encendía su luz a la luna alta, «para las que riegan de noche», mirando al árbol." },
            new JournalEntry { Flag = BahiaIds.NoaCinta, Category = "Recuerdos", Title = "El lucero", Text = "Noa recuerda que la última luz era suya: con el lucero, la hora de quien se levanta antes de irse, mirando al campanario." },
            new JournalEntry { Flag = BahiaIds.EloyCede, Category = "Recuerdos", Title = "La primera estrella", Text = "Eloy recuerda que la primera luz de cada noche era para él, en la torre. Él la esperaba en la puerta." },
            new JournalEntry { Flag = BahiaIds.Verdad, Category = "Recuerdos", Title = "La verdad sobre Ilen", Text = "Ilen no murió. Aquí nadie muere. Ilen subió. La luz no se apagó porque ella se fuera, sino porque los que la querían dejaron de vivir esperándola." },
            new JournalEntry { Flag = BahiaIds.CartaIlen, Category = "Recuerdos", Title = "La carta del muelle", Text = "Ilen dejó una carta para Eloy, y él nunca bajó a buscarla. Debería llevársela." },
            new JournalEntry { Flag = BahiaIds.Pagina1, Category = "Páginas", Title = "Página de Ilen: la orilla", Text = "«Llegan todos con las manos cerradas, agarrando algo que ya no está. No les digo que suelten. Les enseño dónde está la siguiente luz.»" },
            new JournalEntry { Flag = BahiaIds.Pagina2, Category = "Páginas", Title = "Página de Ilen: el paso", Text = "«Un guía me preguntó por qué esta gente sigue caminando si no los espera nadie. Le dije: los espera todo. Solo que no lo saben aún.»" },
            new JournalEntry { Flag = BahiaIds.Pagina3, Category = "Páginas", Title = "Página de Ilen: la villa", Text = "«Eloy pone la mesa para dos aunque yo cene en el faro. Le he dicho que no lo haga. No le he dicho que me gusta.»" },
            new JournalEntry { Flag = BahiaIds.Pagina4, Category = "Páginas", Title = "Página de Ilen: los jardines", Text = "«Rocío subió esta mañana, sin ruido, como abría ella las compuertas. Alba no ha dicho nada. Ha cogido el cántaro.»" },
            new JournalEntry { Flag = BahiaIds.Pagina5, Category = "Páginas", Title = "Página de Ilen: el campanario", Text = "«Noa toca mejor que yo. Aún no lo sabe. Cuando lo sepa se irá, y hará bien, y yo me quedaré mirando el camino con el pecho lleno.»" },
            new JournalEntry { Flag = BahiaIds.Pagina6, Category = "Páginas", Title = "Página de Ilen: la última", Text = "«Ya sé subir. Da más miedo saberlo que no saberlo. Si alguien lee esto: querer a alguien no es quedarse con él. Es encender la luz por donde se va.»" },
        };

        public static readonly Dictionary<string, Readable> Readables = new Dictionary<string, Readable>
        {
            ["barca"] = new Readable { Title = "Una barca varada", Prompt = "Mirar la barca", Flag = BahiaIds.Barcas, Lines = new[]
            {
                "Hay un nombre grabado a cuchillo en la borda. Debajo, otro. Y otro más, de otra mano.",
                "Decenas de barcas, ninguna con remos. Quien llegó en ellas no pensaba volver.",
            } },
            ["pagina1"] = Pagina("Una página bajo una piedra", BahiaIds.Pagina1, "Llegan todos con las manos cerradas, agarrando algo que ya no está.", "No les digo que suelten. Les enseño dónde está la siguiente luz."),
            ["pagina2"] = Pagina("Una página en la grieta del arco", BahiaIds.Pagina2, "Un guía me preguntó por qué esta gente sigue caminando si no los espera nadie.", "Le dije: los espera todo. Solo que no lo saben aún."),
            ["pagina3"] = Pagina("Una página en la mesa", BahiaIds.Pagina3, "Eloy pone la mesa para dos aunque yo cene en el faro.", "Le he dicho que no lo haga. No le he dicho que me gusta."),
            ["pagina4"] = Pagina("Una página en el hueco del acueducto", BahiaIds.Pagina4, "Rocío subió esta mañana, sin ruido, como abría ella las compuertas.", "Alba no ha dicho nada. Ha cogido el cántaro."),
            ["pagina5"] = Pagina("Una página atada a una cuerda", BahiaIds.Pagina5, "Noa toca mejor que yo. Aún no lo sabe.", "Cuando lo sepa se irá, y hará bien, y yo me quedaré mirando el camino con el pecho lleno."),
            ["pagina6"] = Pagina("Una página en la capilla ahogada", BahiaIds.Pagina6, "Ya sé subir. Da más miedo saberlo que no saberlo.", "Si alguien lee esto: querer a alguien no es quedarse con él. Es encender la luz por donde se va."),
            ["mesa"] = new Readable { Title = "Una mesa puesta", Prompt = "Mirar la mesa", Flag = BahiaIds.Mesa, Lines = new[]
            {
                "Dos platos, dos vasos. Hay polvo en todo menos en la silla de enfrente.",
                "Alguien sigue limpiándola.",
            } },
            ["mural"] = new Readable { Title = "El mural del puerto", Prompt = "Mirar el mural", Flag = BahiaIds.MuralMarea, Lines = new[]
            {
                "Primer panel: una barca muy alta en el muro, tocando una argolla, bajo un lucero.",
                "Segundo panel: el agua del cielo ha bajado. La barca cuelga de una cadena tensa como una cuerda de campana.",
                "Tercer panel: lejos, una reja levantada, y una fila de gente entrando en la roca.",
                "En la piedra hay tres líneas de humedad, a tres alturas distintas. La más alta llega hasta la argolla.",
            } },
            ["carta"] = new Readable { Title = "Una carta en una caja de hojalata", Prompt = "Abrir la caja", Flag = BahiaIds.CartaIlen, Lines = new[]
            {
                "«Eloy: sé que no vas a bajar a buscar esto. Sé que vas a parar el reloj. Te conozco desde antes de saber andar.",
                "No te escribo para que me perdones. Te escribo para que sepas que subí mirando atrás, y que la última luz que vi fue la de tu ventana.",
                "No me esperes en la puerta. Espérame haciendo lo tuyo. Que el reloj ande, hermano. Yo lo oiré.»",
            } },
            ["relieve1"] = new Readable { Title = "Relieve", Prompt = "Mirar el relieve", Flag = "relieve.1", Lines = new[]
            {
                "Una mujer deja un ascua en un nicho. A su espalda, una escalera que no termina.",
                "No está llorando. Está mirando hacia arriba.",
            } },
            ["relieve2"] = new Readable { Title = "Relieve", Prompt = "Mirar el relieve", Flag = "relieve.2", Lines = new[]
            {
                "Tres figuras pequeñas: una en una puerta, una con un cántaro, una con una cuerda. Las tres miran hacia abajo.",
                "Debajo, tallado con prisa: «Yo me fui. Son ellos quienes dejaron de encenderla.»",
            } },
            ["relieve3"] = new Readable { Title = "Relieve", Prompt = "Mirar el relieve", Flag = BahiaIds.Verdad, Lines = new[]
            {
                "La misma mujer, ya muy arriba, envuelta en luz. No hay tumba en ninguna parte de esta pared.",
                "«Aquí nadie muere. Yo terminé mi camino. Quien lleve este fuego, que lo lleve por los tres. Y por el suyo.»",
            } },
            ["eco_rocio"] = new Readable { Title = "Un eco en el canal", Prompt = "Escuchar el eco", Flag = BahiaIds.EcoCompuertas, Lines = new[]
            {
                "(Dos voces, una delante de la otra. Una se ríe.)",
                "«Primero las terrazas, Alba. El agua que llega cansada es la que más riega.»",
                "«¿Y el árbol?» «El árbol, el último. Si le das primero, no queda para nadie. Y él desborda, ya verás. Siempre se encarga de los demás.»",
            } },
            ["eco_estibadores"] = new Readable { Title = "Un eco en el muelle", Prompt = "Escuchar el eco", Flag = BahiaIds.EcoEstibadores, Lines = new[]
            {
                "(Un hombre tira de una cuerda que ya no existe. Habla sin mirar a nadie.)",
                "«Amarra con el lucero y deja que la noche haga el trabajo. El agua sube la barca; cuando se va, la barca cuelga, y la cadena tira.»",
                "«A la reja no se llega con fuerza, chico. Se llega con paciencia.»",
            } },
            ["capilla"] = new Readable { Title = "La capilla ahogada", Prompt = "Mirar el altar", Flag = BahiaIds.Azotea, Lines = new[]
            {
                "Solo se llega aquí cuando las nubes suben. Cientos de nombres en las paredes, y al lado de cada uno, una fecha tachada.",
                "No son fechas de muerte. Son el día en que cada uno decidió subir.",
            } },
        };

        static Readable Pagina(string prompt, string flag, params string[] lines) => new Readable { Title = "Una página de Ilen", Prompt = prompt, Flag = flag, Lines = lines };

        public static readonly Dictionary<string, Speaker> Speakers = new Dictionary<string, Speaker>
        {
            ["guardian_inicio"] = new Speaker { Name = "El Guardián", Prompt = "Hablar con la figura del farol", Branches = new[]
            {
                new Branch { Forbid = BahiaIds.GuardianInicio, SetFlags = new[] { BahiaIds.GuardianInicio }, Lines = new[]
                {
                    "Despiertas. Bien. Algunos tardan siglos.",
                    "Sé lo que piensas. Frío, nadie a quien llamar. Crees que esto es el infierno.",
                    "No lo es. Es solo el primer escalón, y hay muchos más arriba.",
                    "(Una correa vacía. Una puerta que ya nadie araña. Se te cierra la garganta y no sabes cómo preguntarlo.)",
                    "No preguntes todavía. Lo que buscas no está en esta orilla.",
                    "Mira al otro lado. Mientras esa luz ardió, nadie se perdía aquí. Ahora solo guarda la memoria de haber ardido.",
                    "Yo no puedo encenderla. Eso no me toca a mí, y ya me ha costado aprenderlo.",
                    "Toma este cuaderno. Quien no escribe lo que oye termina perdiéndose. Y si dudas del camino, aprieta lo que llevas al cuello.",
                    "Sube. Te espero arriba.",
                } },
                new Branch { Lines = new[] { "El camino gastado va hacia el norte. Lo gastaron muchos pies. Ninguno volvió por él." } },
            } },
            ["tadeo"] = new Speaker { Name = "Tadeo", Prompt = "Hablar con el caminante", Branches = new[]
            {
                new Branch { Forbid = BahiaIds.TadeoMet, SetFlags = new[] { BahiaIds.TadeoMet }, Lines = new[]
                {
                    "Siéntate, si quieres. Yo voy de paso. Llevo aquí un rato, o unos cien años, no sé.",
                    "Esta marisma era el camino real. Los guías conocían las piedras firmes. Desde que el faro no alumbra, la niebla se lo ha tragado.",
                    "Lo curioso es que no se ha perdido del todo. Aquí nada se pierde del todo.",
                    "No corras. Quien pasó antes ya te lo está enseñando.",
                } },
                new Branch { Require = BahiaIds.PasoCruzado, Forbid = "tadeo.adios", SetFlags = new[] { "tadeo.adios" }, Lines = new[]
                {
                    "Has dejado tus huellas en la piedra. Mira: ya no se borran. A partir de ahora, quien llegue tendrá dos ejemplos.",
                    "Yo seguiré un poco más. No llevo prisa, y no llevo nada. Eso es lo bueno de haber soltado la maleta antes de llegar.",
                } },
                new Branch { Lines = new[] { "Mira las piedras con calma. Las firmes son las que siguen vivas por encima. Y mira a los que pasan." } },
            } },
            ["sereno"] = new Speaker { Name = "Sereno", Prompt = "Hablar con el vigía", Branches = new[]
            {
                new Branch { Forbid = BahiaIds.SerenoMet, SetFlags = new[] { BahiaIds.SerenoMet }, Lines = new[]
                {
                    "¡Alto quién va! Ah. Una nueva. Perdona, es la costumbre.",
                    "Hago la ronda. Cada noche, las mismas calles, el mismo farol. Se apagó hace mucho. Yo sigo.",
                    "Antes esto estaba lleno: peregrinos, velas en cada ventana. Ahora quedamos Eloy, yo y el ruido de mis pasos.",
                    "Si buscas a alguien, Eloy no se mueve del pie del reloj. Es lo único que hace, no moverse.",
                } },
                new Branch { Require = BahiaIds.RelojMarcha, Forbid = BahiaIds.RejaAbierta, Lines = new[]
                {
                    "¿Lo oyes? ¡El reloj! Pensé que no viviría para... bueno. Ya me entiendes.",
                    "Con la luna alta el agua del cielo baja hasta el muelle. Con la primera estrella se retira del todo: se ve el fondo. Con el lucero llega hasta las argollas.",
                    "Los estibadores decían que la marea trabaja gratis, si sabes en qué momento pedírselo.",
                } },
                new Branch { Require = BahiaIds.RejaAbierta, Lines = new[]
                {
                    "He vuelto a oír cadenas en el puerto. Me he quedado ahí plantado como un tonto, sonriendo.",
                    "A lo mejor mañana cambio de ronda. Fíjate lo que digo. Mañana.",
                } },
                new Branch { Lines = new[] { "Sin novedad en la Villa. Sin novedad desde hace siglos. Mira el mural del puerto, si te aburres: allí sí pasaban cosas." } },
            } },
            ["eloy"] = new Speaker { Name = "Eloy", Prompt = "Hablar con el relojero", Branches = new[]
            {
                new Branch { Forbid = BahiaIds.EloyMet, SetFlags = new[] { BahiaIds.EloyMet }, Lines = new[]
                {
                    "No toques nada.",
                    "Este reloj movía la marea de toda la bahía. Lo paré yo, con estas manos. A la hora en que se fue mi hermana.",
                    "Ilen era la farera. Se fue, y la luz se fue con ella, y ya está. No hay más que contar.",
                    "Si el reloj no anda, sigue siendo esa hora. Si sigue siendo esa hora, no ha pasado del todo. ¿Lo entiendes?",
                    "Y aunque quisiera. Lleva sin agua desde que Alba dejó sus jardines y sin campanas desde que Noa dejó de tocar. Tampoco ellas han podido.",
                    "Vete a molestar a los Jardines, o al Campanario. A mí déjame esperar.",
                } },
                new Branch { Require = BahiaIds.AguaLlega + "+" + BahiaIds.Cancion, Forbid = BahiaIds.EloyCede, SetFlags = new[] { BahiaIds.EloyCede }, Lines = new[]
                {
                    "He oído el agua. Y las campanas. No hacía falta que vinieras a decírmelo.",
                    "(Le enseñas la flor del árbol de Rocío y la cinta de la cuerda de Noa. No dice nada durante mucho rato.)",
                    "Alba abrió el jardín. Noa se ha ido. Las dos la querían y lo han hecho igualmente.",
                    "Sabes qué era la primera luz de cada noche, ¿verdad? La encendía para mí, con la primera estrella. Yo la esperaba en la puerta de la torre, como un niño.",
                    "Si muevo la aguja ya no será esa hora. Habrá pasado.",
                    "...Toma la llave. Yo no puedo. Hazlo tú. Solo avanza, ¿entiendes? Este reloj nunca ha sabido ir hacia atrás.",
                } },
                new Branch { Require = BahiaIds.CartaIlen, Forbid = BahiaIds.CartaEntregada, SetFlags = new[] { BahiaIds.CartaEntregada }, Lines = new[]
                {
                    "¿Qué es eso? Esa letra... ¿Dónde estaba?",
                    "(La lee de pie. La lee otra vez. Se sienta en el escalón, por primera vez en siglos.)",
                    "«Espérame haciendo lo tuyo.» Siempre tuvo que decir la última palabra.",
                    "Voy a engrasar los piñones. Están hechos una pena. Tengo mucho que hacer.",
                } },
                new Branch { Require = BahiaIds.RelojMarcha, Lines = new[]
                {
                    "Hace ruido. Se me había olvidado. Hace mucho ruido.",
                    "Lo que Ilen dejó está donde la marea no lo deja ver. Ella decía que hay caminos que solo se abren si dejas pasar el tiempo. Yo nunca la escuché.",
                } },
                new Branch { Require = BahiaIds.EloyCede, Lines = new[] { "La llave está puesta. Hazlo tú. Yo miro hacia otro lado." } },
                new Branch { Lines = new[] { "Sigo aquí. Es lo que hago." } },
            } },
            ["alba"] = new Speaker { Name = "Alba", Prompt = "Hablar con la jardinera", Branches = new[]
            {
                new Branch { Forbid = BahiaIds.AlbaMet, SetFlags = new[] { BahiaIds.AlbaMet }, Lines = new[]
                {
                    "Ahora no puedo hablar. Tengo que llevar el agua. Si quieres, camina conmigo. Si no, apártate del camino.",
                    "Lo hago cada día. No me preguntes por qué.",
                } },
                new Branch { Require = BahiaIds.AlbaRuta, Forbid = "alba.cuenta", SetFlags = new[] { "alba.cuenta" }, Lines = new[]
                {
                    "Has venido hasta aquí, sin preguntar. Casi nadie lo hace.",
                    "Este árbol era de Rocío, mi hermana. Plantaron uno por cada persona que subía, y ella plantó este antes de irse. Lo eligió seco a propósito, decía. Para que tuviera dónde ir.",
                    "Cerré las compuertas el día que subió. No iba a abrir un jardín que ella no fuera a ver.",
                    "Los partidores siguen ahí arriba. Tócalos, si quieres. Yo ya no sé. A lo mejor no quiero saber.",
                } },
                new Branch { Require = "agua.solo.arbol", Forbid = BahiaIds.AguaLlega, Lines = new[] { "Eso mismo hago yo con el cántaro. Lo moja. Y todo lo demás sigue muerto. Y él también, ¿ves?" } },
                new Branch { Require = "agua.solo.reloj", Forbid = BahiaIds.AguaLlega, Lines = new[] { "Llega a todas partes menos a ella. Dicen que el agua siempre encuentra su camino. Pues este no era." } },
                new Branch { Require = BahiaIds.AguaLlega, Forbid = BahiaIds.AlbaFlor, SetFlags = new[] { BahiaIds.AlbaFlor }, Lines = new[]
                {
                    "Ha florecido. Por el camino largo, como decía ella. Primero las terrazas.",
                    "Yo creía que volver cada día era la manera de no dejarla. Volver no la trae. Pero tampoco la borra. Eso no lo sabía.",
                    "Ilen encendía una luz para mí, ¿sabes? A la luna alta, para las que riegan de noche. Miraba hacia este árbol.",
                    "Llévale esta flor a Eloy. No le digas nada. Él sabrá.",
                } },
                new Branch { Require = BahiaIds.AguaLlega, Lines = new[] { "Sigo viniendo. Ya no por el mismo motivo. Es que hay mucho que hacer aquí." } },
                new Branch { Lines = new[] { "Tengo que llevar el agua." } },
            } },
            ["noa"] = new Speaker { Name = "Noa", Prompt = "Hablar con la campanera", Branches = new[]
            {
                new Branch { Forbid = BahiaIds.NoaMet, SetFlags = new[] { BahiaIds.NoaMet }, Lines = new[]
                {
                    "Cuidado con el borde. Este barrio se soltó de la roca la noche que Ilen se fue. Yo sigo pensando que fue culpa mía.",
                    "Ella me enseñó a tocar. Cada hora sonaba una canción para que quien llegaba a la orilla supiera hacia dónde caminar.",
                    "Las campanas se fueron con los peñascos. Son cuatro: la grande, la mediana, la pequeña y la diminuta. Sube por ellos y suelta sus cuerdas: volverán solas aquí, a mi puesto.",
                    "Y yo ya podría subir, ¿sabes? Hace mucho que podría. Pero si me voy, ¿quién se queda con ella? Sería como irme dos veces.",
                    "La canción empezaba así... (Tararea despacio, de la más grave a la más aguda: la grande, la mediana, la pequeña.)",
                    "El final no lo recuerdo. Pero el carillón de la plaza, junto al reloj, la tocaba entera cada hora. Si a alguien le queda el final, es a él.",
                } },
                new Branch { Require = BahiaIds.Cancion, Forbid = BahiaIds.NoaCinta, SetFlags = new[] { BahiaIds.NoaCinta, BahiaIds.NoaParte }, Lines = new[]
                {
                    "Era esa. Era esa. ¿Lo oyes? Ha vuelto el viento.",
                    "Pensaba que quedarme era quererla. Pero ella me enseñó a tocar para que la gente siguiera andando, no para que yo me parase.",
                    "La última luz de cada noche era la mía. Con el lucero, la hora de quien se levanta antes de irse. Siempre lo supo.",
                    "Dale esta cinta de la cuerda a Eloy. Yo... creo que ya voy.",
                    "No te entristezcas. Mira: se ve muy bien desde aquí.",
                } },
                new Branch { Require = BahiaIds.CampanasLibres, Forbid = "noa.toca", SetFlags = new[] { "noa.toca" }, Lines = new[]
                {
                    "Las cuatro cuerdas han vuelto: están ahí, junto a mi puesto, cada una con su campanita. No sé si me atrevo. Tócala tú: tira de ellas en el orden de la canción.",
                    "Son seis notas. Las tres primeras son mías: la grande, la mediana, la pequeña. Las tres últimas las guarda el carillón de la plaza, junto al reloj.",
                    "Mira la piedra sobre las cuerdas: se ilumina con lo que ya sabemos.",
                } },
                new Branch { Require = BahiaIds.CampanasLibres + "+" + BahiaIds.Carillon, Forbid = BahiaIds.Cancion, Lines = new[] { "Mi principio y el final del carillón: seis notas. La grande, la mediana, la pequeña... y lo que oíste en la plaza." } },
                new Branch { Require = BahiaIds.CampanasLibres, Forbid = BahiaIds.Cancion, Lines = new[] { "Mi principio ya lo sabes: la grande, la mediana, la pequeña. El final lo guarda el carillón de la plaza, junto al reloj. Ve a escucharlo." } },
                new Branch { Lines = new[] { "Aún quedan campanas allá arriba, en los peñascos: brillan un poco y se las oye con el viento. Suelta sus cuerdas y volverán solas aquí. Yo te espero." } },
            } },
            ["bruma"] = new Speaker { Name = "Bruma", Prompt = "Hablar con la niña encogida", Branches = new[]
            {
                new Branch { Forbid = BahiaIds.BrumaHallada, SetFlags = new[] { BahiaIds.BrumaHallada }, Lines = new[]
                {
                    "No muevas la luz. Por favor.",
                    "Si no me muevo no duele. Lo descubrí yo sola. Llevo aquí mucho y no me ha dolido nada.",
                    "...Tampoco me ha pasado nada más.",
                } },
                new Branch { Require = BahiaIds.AscuaTomada, Forbid = BahiaIds.BrumaLuz, SetFlags = new[] { BahiaIds.BrumaLuz }, Lines = new[]
                {
                    "Esa luz es la de ella. Olía así.",
                    "¿Duele, ahí fuera?",
                    "(Le dices la verdad: a veces. Se lo piensa mucho.)",
                    "Voy detrás de ti. Pero no muy cerca.",
                } },
                new Branch { Lines = new[] { "No te vayas muy lejos con la luz." } },
            } },
            ["musgo"] = new Speaker { Name = "Musgo", Prompt = "Sentarte con la anciana", Branches = new[]
            {
                new Branch { Forbid = BahiaIds.MusgoSentada, SetFlags = new[] { BahiaIds.MusgoSentada }, Lines = new[]
                {
                    "Siéntate. No hace falta hablar. Esta roca da la vuelta a la bahía sola, y yo con ella, recogiendo lo que otros dejan.",
                    "Conocí a Ilen de pequeña, antes del faro. Le daban miedo las alturas, fíjate. Le daba miedo todo.",
                    "Encendió la lámpara la primera vez temblando. Me dijo: no es que sea valiente, es que hay gente abajo.",
                    "No sé por qué te cuento esto. A veces la gente necesita oír que los valientes temblaban.",
                } },
                new Branch { Lines = new[] { "Ahí está bien. Se ve todo, y nada exige nada." } },
            } },
            ["guardian_umbral"] = new Speaker { Name = "El Guardián", Prompt = "Hablar con el Guardián", Branches = new[]
            {
                new Branch { Require = Ids.FaroEncendido, Forbid = BahiaIds.GuardianFinal, SetFlags = new[] { BahiaIds.GuardianFinal, BahiaIds.EscaleraAbierta }, Lines = new[]
                {
                    "Lo has hecho. Hacía mucho que no veía la bahía entera.",
                    "Te debo una explicación. Te dije que esto no era el infierno. Es verdad: es un nivel. Nadie te castiga aquí. Se quedan por lo que no saben soltar.",
                    "Yo llevo siglos viendo marcharse a todos. Yo también tengo lo mío.",
                    "Subir no es olvidar. Mira a Alba: sigue yendo al árbol. Mira a Eloy: sigue dando cuerda al reloj. Han dejado de esperar, no de amar.",
                    "Te preguntarás por qué no has visto animales aquí abajo.",
                    "Los que amaron sin condiciones no pasan por esta orilla. No tienen nada que aprender aquí. Empiezan arriba.",
                    "(El medallón te late contra el pecho. Es la primera vez que te atreves a mirar hacia arriba por tu cuenta.)",
                    "No te prometo nada. Solo te digo que hay alguien que no tuvo que subir ningún escalón, y que lleva mucho rato esperando en lo alto de todos.",
                    "Sube. Yo enciendo la luz por donde te vas.",
                } },
                new Branch { Lines = new[] { "La escalera no va a esperar siempre. Pero sí un rato. Despídete, si quieres." } },
            } },
            ["eloy_final"] = new Speaker { Name = "Eloy", Prompt = "Despedirte de Eloy", Branches = new[]
            {
                new Branch { Require = BahiaIds.CartaEntregada, Lines = new[]
                {
                    "He dejado el reloj en hora y he subido. ¿Te lo puedes creer? Yo, fuera de la plaza.",
                    "«Espérame haciendo lo tuyo.» Pues eso hago. Anda, sube. Dale recuerdos si la ves. Y dile que el reloj atrasa, por su culpa.",
                } },
                new Branch { Lines = new[]
                {
                    "He dejado el reloj en hora y he subido. Yo, fuera de la plaza.",
                    "Sigo sin saber si la perdoné. Pero la luz se ve desde la puerta de mi torre, y eso ya es algo. Anda, sube.",
                } },
            } },
            ["alba_final"] = new Speaker { Name = "Alba", Prompt = "Despedirte de Alba", Branches = new[]
            {
                new Branch { Lines = new[]
                {
                    "He traído agua, por costumbre. Mira qué tonta. Aquí arriba no hay nada que regar.",
                    "Rocío habría dicho algo gracioso. Lo sigue diciendo, creo. Solo que ahora lo digo yo.",
                } },
            } },
            ["bruma_final"] = new Speaker { Name = "Bruma", Prompt = "Despedirte de Bruma", Branches = new[]
            {
                new Branch { Require = BahiaIds.BrumaLuz, Lines = new[] { "Duele un poco. Tenías razón.", "Pero me gusta más que antes." } },
            } },
        };
    }
}
