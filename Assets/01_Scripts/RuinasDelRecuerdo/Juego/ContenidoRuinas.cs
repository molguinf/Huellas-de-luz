using System;
using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    public sealed class NotaRuinas
    {
        public readonly string Id, Categoria, Titulo, Texto;
        public NotaRuinas(string id, string categoria, string titulo, string texto)
        { Id = id; Categoria = categoria; Titulo = titulo; Texto = texto; }
    }

    public sealed class ZonaRuinas
    {
        public readonly string Id, Nombre, Bandera;
        public readonly Vector3 Centro;
        public readonly Rect Area;   // x, z (planta)
        public ZonaRuinas(string id, string nombre, Vector3 centro, float x0, float z0, float x1, float z1)
        {
            Id = id; Nombre = nombre; Centro = centro; Bandera = "ruinas.zona." + id.ToLowerInvariant();
            Area = Rect.MinMaxRect(x0, z0, x1, z1);
        }
        public bool Contiene(Vector3 p) => Area.Contains(new Vector2(p.x, p.z));
    }

    public sealed class ConexionRuinas
    {
        public readonly string Desde, Hasta, Requisito, Etiqueta;
        public readonly string[] Banderas;
        public ConexionRuinas(string desde, string hasta, string requisito, params string[] banderas)
        { Desde = desde; Hasta = hasta; Requisito = requisito; Banderas = banderas; Etiqueta = requisito; }
        public bool Abierta(ProgresoRuinas p)
        {
            foreach (string b in Banderas) if (!p.Tiene(b)) return false;
            return true;
        }
    }

    /// <summary>
    /// Contenido de Las Ruinas del Recuerdo: identificadores persistentes, Cuaderno, zonas y conexiones del mapa.
    /// Implementa los seis acertijos: A0–A2 (primera etapa) y A3–A5 (segunda etapa). Ver Docs/Mundo3/CONTINUIDAD_ACERTIJOS.md.
    /// Todos los identificadores empiezan por «ruinas.» (los valida ProgresoRuinas).
    /// </summary>
    public static class ContenidoRuinas
    {
        // ------------------------------------------------------------ llegada
        public const string Llegada = "ruinas.llegada";

        // ------------------------------------------------------------ A0 · El primer eco (Atrio, Iriel)
        public const string A0Iriel = "ruinas.a0.iriel";
        public const string A0Pista = "ruinas.a0.pista";
        public const string A0EcoVisto = "ruinas.a0.eco_visto";
        public const string A0 = "ruinas.a0.completado";

        // ------------------------------------------------------------ A1 · El puente ausente (Puente, Elian)
        public const string A1Elian = "ruinas.a1.elian";
        public const string A1Pista = "ruinas.a1.pista";
        public const string A1Descanso1 = "ruinas.a1.descanso1";
        public const string A1Descanso2 = "ruinas.a1.descanso2";
        public const string A1Orilla = "ruinas.a1.orilla";
        public const string A1 = "ruinas.a1.completado";

        // ------------------------------------------------------------ A2 · La hora detenida (Barrio y Plaza, Mara)
        public const string A2Mara = "ruinas.a2.mara";
        public const string A2Pista = "ruinas.a2.pista";
        public const string A2Taza = "ruinas.a2.recuerdo_taza";
        public const string A2Carta = "ruinas.a2.recuerdo_carta";
        public const string A2Farol = "ruinas.a2.recuerdo_farol";
        public const string A2Plaza = "ruinas.a2.plaza";
        public const string A2 = "ruinas.a2.completado";
        /// <summary>Hora de cada reloj (valor entero 0–23). Se guarda en «valores».</summary>
        public static string HoraReloj(string simbolo) => "ruinas.a2.reloj_" + simbolo;

        // ------------------------------------------------------------ A3 · El agua que recuerda (Acueducto y Jardines, Nerea)
        public const string A3Nerea = "ruinas.a3.nerea";
        public const string A3Pista = "ruinas.a3.pista";
        public const string A3Canal1 = "ruinas.a3.canal1_visto";
        public const string A3Canal2 = "ruinas.a3.canal2_visto";
        public const string A3DepositoA = "ruinas.a3.deposito_a";
        public const string A3DepositoB = "ruinas.a3.deposito_b";
        public const string A3 = "ruinas.a3.completado";
        /// <summary>Posición de cada desviador (valor 0 = norte, hacia su cuenco u hoja; 1 = este, hacia el desagüe).</summary>
        public static string Desviador(int n) => "ruinas.a3.d" + n;

        // ------------------------------------------------------------ A4 · Las páginas perdidas (Archivo, Silas)
        public const string A4Silas = "ruinas.a4.silas";
        public const string A4Pista = "ruinas.a4.pista";
        public static readonly string[] A4Paginas = { "aviso", "evacuacion", "abandono" };
        /// <summary>Eco del nicho visto (la página aparece en su atril).</summary>
        public static string A4Eco(string pagina) => "ruinas.a4.eco_" + pagina;
        /// <summary>Página recogida (la lleva la protagonista o está en el atril).</summary>
        public static string A4Pagina(string pagina) => "ruinas.a4.pagina_" + pagina;
        /// <summary>Página en cada ranura del atril (valor 0 = vacía, 1 aviso, 2 evacuación, 3 abandono).</summary>
        public static string A4Ranura(int n) => "ruinas.a4.ranura_" + n;
        public const string A4 = "ruinas.a4.completado";

        // ------------------------------------------------------------ A5 · El Palacio de los Ecos (Palacio y Puerta del Perdón)
        public const string A5Palacio = "ruinas.a5.palacio";
        public const string A5Relieves = "ruinas.a5.relieves";
        public const string A5Recuerdo = "ruinas.a5.recuerdo_perrita";
        public const string A5 = "ruinas.a5.completado";
        public const string Salida = "ruinas.salida";

        /// <summary>Punto seguro a partir del nombre de un checkpoint de la escena (CP_Z02_Descanso1 → ruinas.cp.z02_descanso1).</summary>
        public static string PuntoSeguro(string checkpoint) => "ruinas.cp." + checkpoint.Replace("CP_", "").ToLowerInvariant();

        // ------------------------------------------------------------ Cuaderno
        public static readonly string[] Categorias = { "Pistas", "Recuerdos", "Personas", "Páginas", "Mapa" };

        public static readonly NotaRuinas[] Notas =
        {
            new NotaRuinas(Llegada, "Pistas", "Una ciudad detenida",
                "Al otro lado de la Puerta del Alba hay una ciudad suspendida sobre un mar de niebla. Al fondo, por encima de todo, una luz blanca.\n\n" +
                "[E] aparece cuando puedes interactuar. [Q] deja una estela hacia el destino actual y, si insistes, una pista. [M] abre el mapa y [Tab] el Cuaderno."),
            new NotaRuinas(A0Iriel, "Personas", "Iriel, guardián de los recuerdos",
                "Espera en el Atrio del Silencio, junto a la arcada derrumbada. Dice que aquí nadie puede cambiar lo que pasó, pero que las piedras no olvidan."),
            new NotaRuinas(A0Pista, "Pistas", "La piedra recuerda",
                "«La piedra recuerda lo que alguna vez sostuvo.»\n\nJunto a la arcada derrumbada hay una estela con el símbolo del círculo. Tocarla despierta el recuerdo de lo que hubo allí: un eco.\n\n" +
                "Un eco no dura: cuando empieza a parpadear le quedan pocos segundos. Puedes volver a tocar la estela sin perder nada."),
            new NotaRuinas(A0, "Recuerdos", "El primer eco",
                "La arcada volvió a sostenerme el tiempo justo para cruzar. Ahora está en pie de verdad.\n\nRecordar no es regresar: la ciudad sigue rota, pero lo que se recuerda con cuidado vuelve a sostener.\n\nLa gran escalinata sube hacia el Puente Quebrado."),
            new NotaRuinas(A1Elian, "Personas", "Elian, el constructor",
                "Levantó el gran puente piedra a piedra. Cuando la ciudad cayó, quiso sostenerlo entero a la vez y se le vino abajo. Se queda en el estribo sur, mirando la otra orilla."),
            new NotaRuinas(A1Pista, "Pistas", "La siguiente piedra",
                "«No intentes recordar todo de una vez; alcanza primero la siguiente piedra.»\n\nTres tramos rotos, tres estelas con el símbolo del puente. Cada estela recuerda un solo tramo, y solo un rato: cruza hasta el descanso firme antes de despertar el siguiente.\n\n" +
                "Si caes, la niebla te devuelve al último descanso. En la otra orilla espera el sello de Elian."),
            new NotaRuinas(A1, "Recuerdos", "El puente que no pudo salvar",
                "Tramo a tramo, el puente volvió a existir, y el sello de Elian lo ha fijado en piedra. Elian no pudo salvarlo aquella noche; hoy lo ha visto entero.\n\nLa puerta del Barrio Perdido está abierta."),
            new NotaRuinas(A2Mara, "Personas", "Mara, del Barrio Perdido",
                "Vivía junto a la placita del pozo. Conserva los objetos de su familia, pero los recuerdos se le mezclan: no sabe ya qué pasó primero."),
            new NotaRuinas(A2Pista, "Pistas", "La hora detenida",
                "Mara recuerda tres momentos del último día, pero no su orden. Tres casas del barrio llevan un símbolo encendido sobre la puerta: una taza, una carta y un farol. Dentro, cada objeto guarda un eco.\n\n" +
                "En la Plaza de los Relojes hay tres relojes con esos mismos símbolos. El reloj central confirma la hora de los tres."),
            new NotaRuinas(A2Taza, "Recuerdos", "La taza · El desayuno",
                "Una mesa puesta con pan y una jarra. Tres tazas humeantes; una niña sopla la suya y su madre se ríe. Por la ventana entra la primera luz.\n\n" +
                "En la torre sonaban las ocho de la mañana."),
            new NotaRuinas(A2Carta, "Recuerdos", "La carta · La despedida",
                "Ante la puerta, dos personas se abrazan. Una aprieta una carta sellada contra el pecho: «Volveré antes de que anochezca».\n\n" +
                "El sol estaba en lo más alto: era mediodía, las doce."),
            new NotaRuinas(A2Farol, "Recuerdos", "El farol · La evacuación",
                "La calle se llena de faroles. Los vecinos salen con lo que pueden cargar hacia la escalinata. Nadie mira atrás.\n\n" +
                "Caía la tarde: la torre marcaba las dieciocho. Sus agujas siguen detenidas ahí."),
            new NotaRuinas(A2Plaza, "Pistas", "Los relojes de la plaza",
                "Tres relojes de pedestal con un símbolo en la corona: taza, carta y farol. Sus esferas de veinticuatro horas solo tienen seis marcas: 00, 04, 08, 12, 16 y 18.\n\n" +
                "[E] junto a un reloj mueve su aguja a la marca siguiente. Cuando estén listos, confírmalos en el reloj central."),
            new NotaRuinas(A2, "Recuerdos", "La hora detenida",
                "El desayuno, la despedida, la evacuación. Mara ha vuelto a poner en orden su último día, y la campana de la plaza ha sonado otra vez.\n\n" +
                "Se han abierto la puerta del Acueducto de los Ecos, al este, y la del exterior del Archivo, al noroeste."),

            // A3
            new NotaRuinas(A3Nerea, "Personas", "Nerea, la cuidadora del agua",
                "Cuidaba el acueducto que llevaba el agua del manantial al jardín. Desde la caída, el canal está roto en dos sitios y el jardín se ha vuelto de piedra."),
            new NotaRuinas(A3Pista, "Pistas", "El camino del agua",
                "«El agua no iba derecha al árbol. Primero llenaba un cuenco, luego el otro, y solo entonces bajaba al jardín.»\n\n" +
                "El agua nace en la fuente de la gota. Dos estelas con el símbolo de la gota recuerdan los tramos rotos del canal: mientras dure la prueba, el recuerdo no se apaga.\n\n" +
                "Tres desviadores reparten el agua. Cada uno tiene dos salidas, marcadas en su borde y en su atril: una hacia el siguiente cuenco (o hacia la hoja del jardín) y otra hacia el desagüe. [E] gira la corona.\n\n" +
                "Cuando los dos depósitos estén llenos y el agua llegue al jardín, confírmalo en la fuente de la hoja."),
            new NotaRuinas(A3Canal1, "Pistas", "El primer canal",
                "El tramo roto más cercano al manantial ha vuelto a recordar su forma. El agua ya pasa por encima y llega al primer desviador."),
            new NotaRuinas(A3DepositoA, "Pistas", "El primer cuenco",
                "El depósito del cuenco se ha llenado. Por su boca norte, el agua sigue canal abajo… hasta el segundo tramo roto."),
            new NotaRuinas(A3DepositoB, "Pistas", "El segundo cuenco",
                "El segundo depósito también está lleno. El tercer desviador decide si el agua baja al jardín o se pierde en el valle."),
            new NotaRuinas(A3, "Recuerdos", "El agua que recuerda",
                "El agua ha vuelto a bajar por su camino: la gota, el cuenco, el otro cuenco y la hoja. Los canales quedan en piedra, la fuente del jardín mana y el árbol antiguo ha florecido.\n\n" +
                "Nerea no puede devolverle la vida al jardín de entonces. Pero ha visto que lo que se cuida sigue dando flor.\n\n" +
                "Se ha abierto el interior del Archivo y la escalera del atajo hacia la Plaza de los Relojes."),

            // A4
            new NotaRuinas(A4Silas, "Personas", "Silas, el archivero",
                "Guarda el relato de la caída de la ciudad. Tenía tres páginas, y las tres se le han perdido en los nichos del Archivo. Sin su orden, dice, un relato es solo ruido."),
            new NotaRuinas(A4Pista, "Pistas", "Las páginas perdidas",
                "Tres nichos del Archivo guardan un eco con su símbolo: la nube, la puerta y la casa vacía. Al despertarlos aparece su página.\n\n" +
                "Lleva las tres páginas al atril central y colócalas en el orden en que ocurrieron las cosas. Puedes retirarlas y cambiarlas de sitio cuantas veces quieras.\n\n" +
                "«El aviso precedió a la partida», dice Silas."),
            new NotaRuinas(A4Eco("aviso"), "Páginas", "La nube · El aviso de la crecida",
                "Nubes negras se amontonan sobre las montañas. En la escalinata del Archivo, un mensajero clava un aviso empapado: «El agua viene. Subid antes de que anochezca».\n\nAlguien lo lee en voz alta. Nadie se mueve todavía."),
            new NotaRuinas(A4Eco("evacuacion"), "Páginas", "La puerta · La evacuación",
                "Las puertas de las casas se abren una tras otra. Familias enteras suben hacia el palacio con faroles y lo poco que pueden cargar.\n\nUn niño se vuelve a mirar su casa; su madre le coge de la mano y sigue subiendo."),
            new NotaRuinas(A4Eco("abandono"), "Páginas", "La casa vacía · La ciudad abandonada",
                "A la mañana siguiente, la niebla cubre la ciudad. Las mesas siguen puestas y las puertas abiertas, por si acaso.\n\nNadie volvió a encender un farol."),
            new NotaRuinas(A4, "Recuerdos", "Las páginas perdidas",
                "El aviso, la evacuación, la ciudad abandonada. Silas ha vuelto a leer el relato entero, en su orden, y por primera vez no ha buscado otro final.\n\n" +
                "Comprender lo que pasó no lo cambia. Pero deja de doler como un ruido.\n\nLa puerta del Palacio de los Ecos está abierta."),

            // A5
            new NotaRuinas(A5Palacio, "Pistas", "El Palacio de los Ecos",
                "Un salón abierto al abismo, tres arcos de memoria y una escalinata rota que sube hacia una luz blanca. Cada arco tiene una estela: el puente, la hoja y la página."),
            new NotaRuinas(A5Relieves, "Pistas", "Los tres relieves",
                "En el muro sur del salón, tres relieves numerados: primero el puente, después la hoja, por último la página.\n\n" +
                "La pérdida, el cuidado y la comprensión. En ese orden aprendí a mirar esta ciudad.\n\n" +
                "Cada estela, despertada en su orden, recuerda un tramo de la escalinata."),
            new NotaRuinas(A5Recuerdo, "Recuerdos", "Conservar el recuerdo",
                "Una correa gastada, una manta doblada al sol y unas huellas pequeñas que brillaban en el suelo del palacio.\n\n" +
                "Creía que para seguir tenía que dejar de recordarla. No es así: puedo llevarla conmigo y seguir subiendo."),
            new NotaRuinas(A5, "Recuerdos", "La Puerta del Perdón",
                "La escalinata quedó en piedra, la luz entró en el palacio y las almas de la ciudad levantaron la vista.\n\n" +
                "La ciudad sigue en ruinas. Lo que pasó, pasó. Pero ya nadie aquí está obligado a repetirlo.\n\nLa Puerta del Perdón está abierta."),
        };

        public static NotaRuinas Nota(string id) => Array.Find(Notas, n => n.Id == id);

        // ------------------------------------------------------------ zonas (cotas y áreas reales de la escena)
        public static readonly ZonaRuinas[] Zonas =
        {
            new ZonaRuinas("Z01", "ATRIO DEL SILENCIO", new Vector3(0, 0, 0), -40, -50, 40, 56),
            new ZonaRuinas("Z02", "PUENTE QUEBRADO", new Vector3(0, 12, 100), -36, 56, 26, 160),
            new ZonaRuinas("Z03", "BARRIO PERDIDO", new Vector3(-110, 25, 220), -165, 160, -50, 300),
            new ZonaRuinas("Z05", "PLAZA DE LOS RELOJES", new Vector3(0, 48, 340), -50, 300, 56, 400),
            new ZonaRuinas("Z04", "ACUEDUCTO DE LOS ECOS", new Vector3(110, 67, 230), 56, 140, 135, 404),
            new ZonaRuinas("Z07", "JARDINES PETRIFICADOS", new Vector3(110, 72, 460), 56, 404, 175, 540),
            new ZonaRuinas("Z06", "ARCHIVO DE LOS RECUERDOS", new Vector3(-110, 65, 460), -175, 400, -50, 540),
            new ZonaRuinas("Z08", "PALACIO DE LOS ECOS", new Vector3(0, 100, 590), -75, 540, 75, 700),
            new ZonaRuinas("Z09", "PUERTA DEL PERDÓN", new Vector3(0, 130, 720), -45, 700, 45, 770),
        };

        public static ZonaRuinas Zona(Vector3 p)
        {
            foreach (ZonaRuinas z in Zonas) if (z.Contiene(p)) return z;
            ZonaRuinas mejor = Zonas[0];
            float d = float.MaxValue;
            foreach (ZonaRuinas z in Zonas)
            {
                float dz = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(z.Centro.x, z.Centro.z));
                if (dz < d) { d = dz; mejor = z; }
            }
            return mejor;
        }

        public static ZonaRuinas ZonaPorId(string id) => Array.Find(Zonas, z => z.Id == id);

        /// <summary>Recorrido principal del documento maestro, con el acertijo que abre cada paso.</summary>
        public static readonly ConexionRuinas[] Conexiones =
        {
            new ConexionRuinas("Z01", "Z02", "A0", A0),
            new ConexionRuinas("Z02", "Z03", "A1", A1),
            new ConexionRuinas("Z03", "Z05", ""),
            new ConexionRuinas("Z05", "Z04", "A2", A2),
            new ConexionRuinas("Z05", "Z06", "A2 · A3", A2, A3),
            new ConexionRuinas("Z04", "Z07", "A2", A2),
            new ConexionRuinas("Z07", "Z05", "A3", A3),
            new ConexionRuinas("Z06", "Z08", "A3 · A4", A3, A4),
            new ConexionRuinas("Z07", "Z08", "A3 · A4", A3, A4),
            new ConexionRuinas("Z08", "Z09", "A5", A5),
        };
    }
}
