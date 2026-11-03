using System.Collections.Generic;
using HuellasDeLuz.Save;

namespace HuellasDeLuz.Quests
{
    /// <summary>Rama de diálogo: se usa la primera cuyas condiciones se cumplen.</summary>
    public sealed class Branch
    {
        public string Require, Forbid;
        public string[] Lines;
        public string[] SetFlags;
    }

    public sealed class Speaker
    {
        public string Name, Prompt;
        public Branch[] Branches;

        public Branch Pick()
        {
            foreach (Branch b in Branches)
                if ((string.IsNullOrEmpty(b.Require) || AllSet(b.Require)) && (string.IsNullOrEmpty(b.Forbid) || !GameState.Has(b.Forbid)))
                    return b;
            return null;
        }

        static bool AllSet(string list)
        {
            foreach (string id in list.Split('+'))
                if (!GameState.Has(id))
                    return false;
            return true;
        }
    }

    public sealed class Readable
    {
        public string Title, Prompt, Flag;
        public string[] Lines;
    }

    public sealed class JournalEntry
    {
        public string Flag, Category, Title, Text;
    }

    public sealed class Rule
    {
        public string[] AllOf;
        public string Then;
    }

    /// <summary>Identificadores estables de progreso del Mundo 1. No se deben renombrar: están en las partidas guardadas.</summary>
    public static class Ids
    {
        public const string GuardianIntro = "guardian.intro";
        public const string TizonMet = "tizon.met", TizonSigue = "tizon.sigue", TizonCascabel = "tizon.cascabel", TizonDone = "tizon.done";
        public const string AlbaMet = "alba.met", AlbaH1 = "alba.h1", AlbaH2 = "alba.h2", AlbaH3 = "alba.h3", AlbaDone = "alba.done";
        public const string NoaMet = "noa.met", NoaC1 = "noa.c1", NoaC2 = "noa.c2", NoaC3 = "noa.c3", NoaCampanas = "noa.campanas", NoaDone = "noa.done";
        public const string BrumaMet = "bruma.met", BrumaC1 = "bruma.c1", BrumaC2 = "bruma.c2", BrumaC3 = "bruma.c3", BrumaLuz = "bruma.luz", BrumaDone = "bruma.done";
        public const string MusgoDone = "musgo.done";
        public const string PistaHuellaCielo = "pista.cielo", PistaInscripcion = "pista.inscripcion", PistaMural = "pista.mural", PistaReloj = "pista.reloj";
        public const string TresAlmas = "almas.tres";
        public const string RitoTres = "rito.tres", FaroEncendido = "faro.encendido", Despedidas = "final.despedidas", Completo = "mundo1.completo";
        public const string Paginas = "paginas.todas";
    }

    /// <summary>
    /// Guion del Mundo 1: diálogos, pistas, Cuaderno, reglas y objetivos. Todo el texto está aquí para poder
    /// revisarlo en un solo lugar. El diseño se explica en Docs/MUNDO_1_DISENO.md.
    /// </summary>
    public static class Mundo1Guion
    {
        public const string GuardianName = "El Guardián";

        public static readonly Dictionary<string, Speaker> Speakers = new Dictionary<string, Speaker>
        {
            ["guardian_inicio"] = new Speaker
            {
                Name = GuardianName, Prompt = "Hablar con la figura del farol",
                Branches = new[]
                {
                    new Branch
                    {
                        Forbid = Ids.GuardianIntro,
                        Lines = new[]
                        {
                            "Despiertas. Bien. Algunos tardan siglos.",
                            "Sé lo que piensas. Oscuridad, frío, nadie a quien llamar. Crees que este es el infierno.",
                            "No lo es. Es solo uno de los niveles del camino. Hay otros más arriba, y alguien te espera en ellos.",
                            "(Una correa vacía. Una puerta que ya nadie araña. Se te cierra la garganta y no sabes cómo preguntarlo.)",
                            "No preguntes todavía. Mira allí: el faro. Su luz guiaba a las almas hacia los reinos altos.",
                            "Se apagó cuando murió su farera. Desde entonces las rutas se deshacen y nadie sube.",
                            "Yo solo guardo el umbral; no sé cómo encenderlo. Pero tres de los que vivían con ella siguen aquí. No han querido marcharse.",
                            "Busca a quienes no se han ido. Escucha lo que hacían cada noche. Lo que recuerden es lo único que queda de ese fuego.",
                            "Toma este cuaderno. Quien no escribe lo que oye termina perdiéndose aquí. El puente te llevará a las ruinas.",
                        },
                        SetFlags = new[] { Ids.GuardianIntro },
                    },
                    new Branch
                    {
                        Lines = new[]
                        {
                            "El mundo cambia cuando alguien lo ayuda, y no siempre avisa. Confía en lo que no se mueve: la torre, el campanario, el gran árbol, el faro.",
                            "Y abre tu cuaderno cuando dudes. Las respuestas casi nunca están en una sola voz.",
                        },
                    },
                },
            },
            ["guardian_terraza"] = new Speaker
            {
                Name = GuardianName, Prompt = "Hablar con el Guardián",
                Branches = new[]
                {
                    new Branch
                    {
                        Require = Ids.RitoTres, Forbid = Ids.FaroEncendido,
                        Lines = new[]
                        {
                            "Tres luces para los tres. Falta una, y esa no es de ellos.",
                            "Esta es tuya. ¿Hacia dónde mira alguien que busca? Piensa en lo primero que viste al despertar, antes de saber dónde estabas.",
                        },
                    },
                    new Branch
                    {
                        Forbid = Ids.RitoTres,
                        Lines = new[]
                        {
                            "Tres espejos y tres braseros. Cada espejo debe mirar al hogar de su alma. Cada llama debe nacer a su hora.",
                            "Tus notas ya lo contienen todo: qué significa cada glifo, quién es quién, dónde vivió y cuándo volvía a ella la luz.",
                        },
                    },
                    new Branch { Lines = new[] { "Ya está hecho. Sube. Hay un umbral que quiero enseñarte." } },
                },
            },
            ["guardian_final"] = new Speaker
            {
                Name = GuardianName, Prompt = "Hablar con el Guardián",
                Branches = new[]
                {
                    new Branch
                    {
                        Lines = new[]
                        {
                            "Hace mucho que nadie llegaba hasta esta puerta.",
                            "Ahora ya puedes preguntarlo.",
                            "(Dices su nombre en voz alta. Hacía mucho que no lo decías.)",
                            "Sí. Lo he visto pasar. Corría hacia arriba, hacia un lugar sin frío, y se detenía a mirar atrás.",
                            "Está lejos, y el camino será más duro que este. Pero ya sabes algo que no sabías al despertar.",
                            "Se puede esperar, se puede volver, se puede partir. Y nada de eso es dejar de querer.",
                            "Cruza cuando estés listo. La luz seguirá encendida a tu espalda.",
                        },
                    },
                },
            },
            ["tizon"] = new Speaker
            {
                Name = "Tizón", Prompt = "Acercarte al gato de luz",
                Branches = new[]
                {
                    new Branch
                    {
                        Require = Ids.TizonCascabel, Forbid = Ids.TizonDone,
                        Lines = new[]
                        {
                            "Ese sonido. Lo llevaba puesto la noche que ella no subió.",
                            "Me lo puso para saber siempre dónde estaba. No hacía falta: yo nunca me movía de la ventana de la Torre del Archivo.",
                            "Soy el que espera. Cada noche, hasta que la luna estaba en lo alto y oía sus pasos en la escalera.",
                            "Después de que ella muriera seguí esperando. Es lo único que sabía hacer con todo esto que siento.",
                            "(Piensas en cuántas veces has dejado la luz del pasillo encendida.)",
                            "No voy a dejar de esperar. Pero esta noche, al menos, ya no lo hago en silencio. Gracias.",
                        },
                        SetFlags = new[] { Ids.TizonDone },
                    },
                    new Branch
                    {
                        Forbid = Ids.TizonMet,
                        Lines = new[]
                        {
                            "Mira quién tiene pasos todavía. Hacía tiempo que no oía unos.",
                            "No, no subas la voz. Si te oigo bien es que aún no te has rendido.",
                            "He perdido mi cascabel. Cayó cuando el mundo se apagó y rodó por algún sitio, allá arriba.",
                            "Sin él ni yo sé dónde estoy. Sígueme por las azoteas, si tus piernas aguantan. Yo te espero. Es lo mío.",
                        },
                        SetFlags = new[] { Ids.TizonMet, Ids.TizonSigue },
                    },
                    new Branch
                    {
                        Forbid = Ids.TizonDone,
                        Lines = new[] { "Sigo por aquí arriba. Busca dónde cayó el cascabel." },
                    },
                    new Branch { Lines = new[] { "Sigo en mi ventana. Hay cosas que no cambian, aunque cambien las paredes." } },
                },
            },
            ["alba"] = new Speaker
            {
                Name = "Alba", Prompt = "Acercarte a la cierva de luz",
                Branches = new[]
                {
                    new Branch
                    {
                        Require = Ids.AlbaH3, Forbid = Ids.AlbaDone,
                        Lines = new[]
                        {
                            "Has llegado hasta su última huella, y sé lo que encontraste: nada.",
                            "Rocío no se perdió. Lo sé desde hace mucho. Ella se quedó dormida aquí, junto al Árbol Madre, y yo no quise saberlo.",
                            "Soy la que vuelve. Cada día salía al bosque y regresaba a la farera con la primera estrella, siempre por el mismo camino.",
                            "Después seguí volviendo a todos los sitios donde estuvo Rocío, como si el camino pudiera devolvérmela.",
                            "(Reconoces ese paseo. Lo has hecho solo, a la misma hora, por las mismas calles.)",
                            "Volver no la trae de vuelta. Pero mira el árbol: tampoco la borra. Gracias por caminar conmigo.",
                        },
                        SetFlags = new[] { Ids.AlbaDone },
                    },
                    new Branch
                    {
                        Forbid = Ids.AlbaMet,
                        Lines = new[]
                        {
                            "¿La has visto? Es pequeña. Se llama Rocío. Dejó de seguirme cuando la niebla entró en el bosque.",
                            "Aún quedan sus huellas de memoria entre la ceniza. Yo ya no me atrevo a seguirlas.",
                            "Cada una brilla cuando te acercas y apunta a la siguiente. Por favor. Tú tienes piernas nuevas.",
                        },
                        SetFlags = new[] { Ids.AlbaMet },
                    },
                    new Branch
                    {
                        Forbid = Ids.AlbaDone,
                        Lines = new[] { "Las huellas empiezan cerca del gran tocón del sur, y cada una señala la siguiente. Vuelve conmigo cuando llegues a la última." },
                    },
                    new Branch { Lines = new[] { "Oigo el árbol. Creo que a ella le habría gustado este color." } },
                },
            },
            ["noa"] = new Speaker
            {
                Name = "Noa", Prompt = "Acercarte a la garza de luz",
                Branches = new[]
                {
                    new Branch
                    {
                        Require = Ids.NoaCampanas, Forbid = Ids.NoaDone,
                        Lines = new[]
                        {
                            "¿Lo oyes? Tres notas. El viento ha vuelto al Campanario.",
                            "Soy la que parte. Vivía aquí arriba, y antes de que amaneciera, cuando el lucero anunciaba el día, volaba sobre el faro para que ella supiera que el mundo seguía.",
                            "Cuando murió dejé de volar. Pensé que marcharme sería traicionarla.",
                            "Pero ella nunca me pidió que me quedara. Solo que volviera a mirar el cielo.",
                            "(Hay una foto que no has sido capaz de guardar en un cajón. Tampoco de mirar.)",
                            "Me voy. No se va del todo quien se lleva a alguien consigo. Cuidado con las islas: cuando un ala se mueve, el viento lo cambia todo.",
                        },
                        SetFlags = new[] { Ids.NoaDone },
                    },
                    new Branch
                    {
                        Forbid = Ids.NoaMet,
                        Lines = new[]
                        {
                            "Has cruzado las islas. Pocos se atreven: nunca están donde las dejaste.",
                            "Sin viento no puedo levantar el vuelo. Las tres campanas del Viento enmudecieron cuando se apagó el faro.",
                            "Siguen ahí, sobre las islas que acabas de cruzar. Hazlas sonar. Quiero saber si todavía sé marcharme.",
                        },
                        SetFlags = new[] { Ids.NoaMet },
                    },
                    new Branch
                    {
                        Forbid = Ids.NoaDone,
                        Lines = new[] { "Faltan campanas. Búscalas sobre las islas; escucharás mi viento cuando suenen las tres." },
                    },
                },
            },
            ["bruma"] = new Speaker
            {
                Name = "Bruma", Prompt = "Acercarte a la liebre de luz",
                Branches = new[]
                {
                    new Branch
                    {
                        Require = Ids.BrumaLuz, Forbid = Ids.BrumaDone,
                        Lines = new[]
                        {
                            "Ya no está oscuro. No estaba tan lejos, ¿verdad? La salida.",
                            "Me escondí cuando todo se apagó. Pensé que si no me movía, no me dolería.",
                            "Toma esto. Es una página que la farera dejó aquí abajo. Yo ya no necesito esconder nada.",
                        },
                        SetFlags = new[] { Ids.BrumaDone, "pagina.5" },
                    },
                    new Branch
                    {
                        Forbid = Ids.BrumaMet,
                        Lines = new[]
                        {
                            "¡Quieto! No, perdona. Es que hace mucho que no veo nada que se mueva.",
                            "No me atrevo a salir. Está demasiado oscuro y no sé dónde acaba la cueva.",
                            "Hay tres cristales dormidos en estas paredes. Si los despiertas, quizá vea el camino.",
                        },
                        SetFlags = new[] { Ids.BrumaMet },
                    },
                    new Branch { Forbid = Ids.BrumaDone, Lines = new[] { "Los cristales. Por favor. Son tres." } },
                    new Branch { Lines = new[] { "Saldré cuando esté lista. Pero ya sé por dónde." } },
                },
            },
            ["musgo"] = new Speaker
            {
                Name = "Musgo", Prompt = "Sentarte junto a la tortuga",
                Branches = new[]
                {
                    new Branch
                    {
                        Forbid = Ids.MusgoDone,
                        Lines = new[]
                        {
                            "Ah. Alguien que se sienta. Eso es raro.",
                            "Soy muy vieja. Esta isla va a la deriva y yo con ella. Llevo sobre la espalda lo que otros dejaron atrás.",
                            "Conocí a la farera antes de que tuviera faro. Perdió a alguien, ¿sabes? Por eso encendía la luz: para que nadie más se quedara a oscuras esperando.",
                            "No me pidas consejo. Solo quédate un momento. Hay penas que no se resuelven, solo se acompañan.",
                            "(Te sientas. Por primera vez desde que despertaste, nadie te pide nada.)",
                            "Gracias. Toma: una de sus páginas estaba debajo de mí. Ni me acordaba.",
                        },
                        SetFlags = new[] { Ids.MusgoDone, "pagina.6" },
                    },
                    new Branch { Lines = new[] { "Sigo aquí. La isla se mueve; yo no tengo prisa." } },
                },
            },
            ["despedida_tizon"] = new Speaker
            {
                Name = "Tizón", Prompt = "Despedirte de Tizón",
                Branches = new[] { new Branch { Lines = new[] { "La veo. En la luz. No sé si es ella o el recuerdo, y ya no me importa. Ve. Yo te espero aquí: se me da bien." } } },
            },
            ["despedida_alba"] = new Speaker
            {
                Name = "Alba", Prompt = "Despedirte de Alba",
                Branches = new[] { new Branch { Lines = new[] { "Hoy no he vuelto a ningún sitio. Hoy he llegado. Sigue tú, y no olvides el camino." } } },
            },
            ["despedida_noa"] = new Speaker
            {
                Name = "Noa", Prompt = "Despedirte de Noa",
                Branches = new[] { new Branch { Lines = new[] { "He dado la vuelta solo para verlo. Es precioso. Ahora sí: nos vemos arriba." } } },
            },
        };

        public static readonly Dictionary<string, Readable> Readables = new Dictionary<string, Readable>
        {
            ["inscripcion"] = new Readable
            {
                Title = "Inscripción del faro", Prompt = "Leer la inscripción", Flag = Ids.PistaInscripcion,
                Lines = new[]
                {
                    "«Tres luces encendía la farera cada noche: una para quien espera, una para quien vuelve, una para quien parte.»",
                    "«Cada espejo mira hacia el hogar de su alma. Cada llama nace a su hora.»",
                },
            },
            ["mural"] = new Readable
            {
                Title = "Mural de los Tres Glifos", Prompt = "Examinar el mural", Flag = Ids.PistaMural,
                Lines = new[]
                {
                    "Tres glifos dorados, sin nombres.",
                    "Bajo el ojo cerrado: «Quien espera no duerme».",
                    "Bajo la huella: «Quien vuelve conoce el camino».",
                    "Bajo el ala: «Quien parte no se va del todo».",
                },
            },
            ["reloj"] = new Readable
            {
                Title = "Reloj de la noche", Prompt = "Examinar el reloj", Flag = Ids.PistaReloj,
                Lines = new[]
                {
                    "Un reloj sin sol. Tres marcas en el disco señalan el paso de la noche, una tras otra.",
                    "Primero, la primera estrella. Después, la luna en lo alto. Al final, el lucero que anuncia el día.",
                    "Grabado en el borde: «La llama sigue a la noche».",
                },
            },
            ["cascabel"] = new Readable
            {
                Title = "El cascabel", Prompt = "Recoger el cascabel", Flag = Ids.TizonCascabel,
                Lines = new[] { "Un cascabel pequeño, gastado por los años. Todavía suena. Tizón querrá oírlo." },
            },
            ["huella1"] = new Readable
            {
                Title = "Huella de memoria", Prompt = "Tocar la huella", Flag = Ids.AlbaH1,
                Lines = new[] { "Una huella diminuta. Por un instante ves a la cervatilla corriendo hacia el norte, hacia las rocas altas." },
            },
            ["huella2"] = new Readable
            {
                Title = "Huella de memoria", Prompt = "Tocar la huella", Flag = Ids.AlbaH2,
                Lines = new[] { "Más lenta ahora. La cervatilla se detiene a beber y mira hacia el gran árbol." },
            },
            ["huella3"] = new Readable
            {
                Title = "Huella de memoria", Prompt = "Tocar la huella", Flag = Ids.AlbaH3,
                Lines = new[] { "Las huellas terminan aquí, entre las raíces, en un hueco cálido. No hay nada más. Solo un sitio donde alguien se tumbó a dormir." },
            },
            ["pagina1"] = new Readable
            {
                Title = "Página de la farera", Prompt = "Recoger la página", Flag = "pagina.1",
                Lines = new[] { "«Tizón apareció la primera noche que subí al faro. Se sentó en la ventana y no volvió a marcharse. Nunca le pedí que se quedara. Creo que por eso se quedó.»" },
            },
            ["pagina2"] = new Readable
            {
                Title = "Página de la farera", Prompt = "Recoger la página", Flag = "pagina.2",
                Lines = new[] { "«Alba regresa todos los días con la primera estrella. Le he dejado de poner comida; solo quiero saber que vuelve. Rocío duerme ya junto al gran árbol. Ella aún no lo sabe. O no quiere.»" },
            },
            ["pagina3"] = new Readable
            {
                Title = "Página de la farera", Prompt = "Recoger la página", Flag = "pagina.3",
                Lines = new[] { "«Noa pasa antes del amanecer. Un solo círculo sobre el faro y se va. Es su manera de decir buenos días. No todos los amores se quedan en la misma habitación.»" },
            },
            ["pagina4"] = new Readable
            {
                Title = "Página de la farera", Prompt = "Recoger la página", Flag = "pagina.4",
                Lines = new[] { "«Ayer alguien llegó hasta aquí buscando a su caballo. Lo que quería saber era si el dolor se acaba. Le dije la verdad: no se acaba, cambia de sitio. Y le encendí la luz.»" },
            },
            ["pagina5"] = new Readable
            {
                Title = "Página de la farera", Prompt = "Leer la página", Flag = "pagina.5.leida",
                Lines = new[] { "«Tengo miedo de lo que pasará cuando yo no esté. No del fuego: de ellos. Si no me dejan ir, el faro se apagará. Quisiera escribirles algo, pero no saben leer. Lo dejo aquí, por si alguien sí.»" },
            },
            ["pagina6"] = new Readable
            {
                Title = "Página de la farera", Prompt = "Leer la página", Flag = "pagina.6.leida",
                Lines = new[] { "«Enciendo la luz porque una vez nadie la encendió para mí. Eso es todo. No hay más secreto. Quien lea esto: ya sabes lo que tienes que hacer.»" },
            },
            ["cristal1"] = new Readable { Title = "Cristal dormido", Prompt = "Despertar el cristal", Flag = Ids.BrumaC1, Lines = new[] { "El cristal despierta con un zumbido suave." } },
            ["cristal2"] = new Readable { Title = "Cristal dormido", Prompt = "Despertar el cristal", Flag = Ids.BrumaC2, Lines = new[] { "La luz crece. La cueva parece menos profunda." } },
            ["cristal3"] = new Readable { Title = "Cristal dormido", Prompt = "Despertar el cristal", Flag = Ids.BrumaC3, Lines = new[] { "El último cristal se enciende y dibuja el camino hacia la salida." } },
            ["campana1"] = new Readable { Title = "Campana del Viento", Prompt = "Hacer sonar la campana", Flag = Ids.NoaC1, Lines = new string[0] },
            ["campana2"] = new Readable { Title = "Campana del Viento", Prompt = "Hacer sonar la campana", Flag = Ids.NoaC2, Lines = new string[0] },
            ["campana3"] = new Readable { Title = "Campana del Viento", Prompt = "Hacer sonar la campana", Flag = Ids.NoaC3, Lines = new string[0] },
            ["puerta"] = new Readable { Title = "La Puerta del Umbral", Prompt = "Cruzar el Umbral", Flag = Ids.Completo, Lines = new string[0] },
        };

        public static readonly JournalEntry[] Journal =
        {
            new JournalEntry { Flag = Ids.PistaHuellaCielo, Category = "Pistas", Title = "Una huella en el cielo",
                Text = "Lo primero que vi al despertar, al sur, sobre la isla: unas estrellas con forma de huella." },
            new JournalEntry { Flag = Ids.GuardianIntro, Category = "Pistas", Title = "Lo que dijo el Guardián",
                Text = "El faro se apagó al morir su farera. Busca a los tres que vivían con ella y escucha lo que hacían cada noche." },
            new JournalEntry { Flag = Ids.PistaInscripcion, Category = "Pistas", Title = "Inscripción del faro",
                Text = "Tres luces: para quien espera, para quien vuelve y para quien parte. Cada espejo mira hacia el hogar de su alma. Cada llama nace a su hora." },
            new JournalEntry { Flag = Ids.PistaMural, Category = "Pistas", Title = "Mural de los Tres Glifos",
                Text = "Ojo cerrado: quien espera no duerme. Huella: quien vuelve conoce el camino. Ala: quien parte no se va del todo." },
            new JournalEntry { Flag = Ids.PistaReloj, Category = "Pistas", Title = "Reloj de la noche",
                Text = "La noche avanza así: primera estrella, luna en lo alto, lucero que anuncia el día. «La llama sigue a la noche.»" },
            new JournalEntry { Flag = Ids.TizonDone, Category = "Recuerdos", Title = "Tizón, el que espera",
                Text = "Esperaba en la ventana de la Torre del Archivo hasta que la luna estaba en lo alto." },
            new JournalEntry { Flag = Ids.AlbaDone, Category = "Recuerdos", Title = "Alba, la que vuelve",
                Text = "Vivía junto al Árbol Madre. Regresaba a la farera con la primera estrella." },
            new JournalEntry { Flag = Ids.NoaDone, Category = "Recuerdos", Title = "Noa, la que parte",
                Text = "Vivía en el Campanario del Viento. Volaba sobre el faro cuando el lucero anunciaba el día." },
            new JournalEntry { Flag = Ids.BrumaDone, Category = "Recuerdos", Title = "Bruma, la que se escondió",
                Text = "Pensó que si no se movía no le dolería. Encontró la salida." },
            new JournalEntry { Flag = Ids.MusgoDone, Category = "Recuerdos", Title = "Musgo, la que acompaña",
                Text = "La farera encendía la luz porque también perdió a alguien." },
            new JournalEntry { Flag = "pagina.1", Category = "Páginas", Title = "Página: Tizón", Text = "Se sentó en la ventana y no volvió a marcharse. Nunca le pedí que se quedara." },
            new JournalEntry { Flag = "pagina.2", Category = "Páginas", Title = "Página: Alba", Text = "Regresa todos los días con la primera estrella. Rocío duerme ya junto al gran árbol." },
            new JournalEntry { Flag = "pagina.3", Category = "Páginas", Title = "Página: Noa", Text = "Un solo círculo sobre el faro y se va. No todos los amores se quedan en la misma habitación." },
            new JournalEntry { Flag = "pagina.4", Category = "Páginas", Title = "Página: el visitante", Text = "El dolor no se acaba, cambia de sitio. Y le encendí la luz." },
            new JournalEntry { Flag = "pagina.5", Category = "Páginas", Title = "Página: el miedo", Text = "Si no me dejan ir, el faro se apagará." },
            new JournalEntry { Flag = "pagina.6", Category = "Páginas", Title = "Página: el secreto", Text = "Enciendo la luz porque una vez nadie la encendió para mí." },
        };

        /// <summary>Banderas que se activan solas cuando se cumplen otras.</summary>
        public static readonly Rule[] Rules =
        {
            new Rule { AllOf = new[] { Ids.NoaC1, Ids.NoaC2, Ids.NoaC3 }, Then = Ids.NoaCampanas },
            new Rule { AllOf = new[] { Ids.BrumaC1, Ids.BrumaC2, Ids.BrumaC3 }, Then = Ids.BrumaLuz },
            new Rule { AllOf = new[] { Ids.TizonDone, Ids.AlbaDone, Ids.NoaDone }, Then = Ids.TresAlmas },
            new Rule { AllOf = new[] { "pagina.1", "pagina.2", "pagina.3", "pagina.4", "pagina.5", "pagina.6" }, Then = Ids.Paginas },
        };

        public static int SoulsHelped => GameState.Count(Ids.TizonDone, Ids.AlbaDone, Ids.NoaDone);

        /// <summary>Objetivo actual, a partir del estado.</summary>
        public static string Objective()
        {
            if (GameState.Has(Ids.Completo)) return "";
            if (GameState.Has(Ids.FaroEncendido)) return "Sube por la Escalera de Luz hasta el Umbral";
            if (GameState.Has(Ids.RitoTres)) return "Falta una luz: la tuya";
            if (GameState.Has(Ids.TresAlmas)) return "Cruza al faro y devuélvele sus tres luces";
            if (!GameState.Has(Ids.GuardianIntro)) return "Sigue las luces";

            if (GameState.Has(Ids.TizonCascabel) && !GameState.Has(Ids.TizonDone)) return "Devuélvele el cascabel a Tizón";
            if (GameState.Has(Ids.TizonMet) && !GameState.Has(Ids.TizonCascabel)) return "Sigue a Tizón por las azoteas";
            if (GameState.Has(Ids.NoaCampanas) && !GameState.Has(Ids.NoaDone)) return "Vuelve con Noa al Campanario";
            if (GameState.Has(Ids.NoaMet) && !GameState.Has(Ids.NoaDone))
                return $"Haz sonar las campanas del Viento ({GameState.Count(Ids.NoaC1, Ids.NoaC2, Ids.NoaC3)}/3)";
            if (GameState.Has(Ids.AlbaH3) && !GameState.Has(Ids.AlbaDone)) return "Vuelve con Alba";
            if (GameState.Has(Ids.AlbaMet) && !GameState.Has(Ids.AlbaDone))
                return $"Sigue las huellas de Rocío ({GameState.Count(Ids.AlbaH1, Ids.AlbaH2, Ids.AlbaH3)}/3)";
            return $"Busca a quienes no se han ido ({SoulsHelped}/3)";
        }
    }
}
