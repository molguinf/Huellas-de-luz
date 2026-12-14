using System;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    public sealed class NotaJardines
    {
        public readonly string Id, Categoria, Titulo, Texto;
        public NotaJardines(string id, string categoria, string titulo, string texto)
        { Id = id; Categoria = categoria; Titulo = titulo; Texto = texto; }
    }

    public sealed class ZonaJardines
    {
        public readonly string Id, Nombre, Bandera;
        public readonly Vector3 Centro;
        public readonly Rect Area;   // x, z (planta)
        public ZonaJardines(string id, string nombre, Vector3 centro, float x0, float z0, float x1, float z1)
        {
            Id = id; Nombre = nombre; Centro = centro; Bandera = "jardines.zona." + id.ToLowerInvariant();
            Area = Rect.MinMaxRect(x0, z0, x1, z1);
        }
        public bool Contiene(Vector3 p) => Area.Contains(new Vector2(p.x, p.z));
    }

    public sealed class ConexionJardines
    {
        public readonly string Desde, Hasta, Requisito;
        public readonly string[] Banderas;
        public ConexionJardines(string desde, string hasta, string requisito, params string[] banderas)
        { Desde = desde; Hasta = hasta; Requisito = requisito; Banderas = banderas; }
        public bool Abierta(ProgresoJardines p)
        {
            foreach (string b in Banderas) if (!p.Tiene(b)) return false;
            return true;
        }
    }

    /// <summary>
    /// Contenido de Los Jardines de las Almas: identificadores persistentes, Cuaderno, zonas y conexiones del mapa.
    /// Tres acertijos: A0 (El Sendero de la Luz), A1 (El agua que vuelve a fluir) y A2 (El Corazón del Jardín).
    /// Todos los identificadores empiezan por «jardines.» (los valida ProgresoJardines). Ver Docs/Mundo4.
    /// </summary>
    public static class ContenidoJardines
    {
        public const string Llegada = "jardines.llegada";

        // ------------------------------------------------------------ A0 · El Sendero de la Luz (Olmo)
        public const string A0Olmo = "jardines.a0.olmo";
        public const string A0Muro = "jardines.a0.muro_visto";
        public static string A0Brote(int n) => "jardines.a0.brote" + n;
        public const string A0 = "jardines.a0.completado";
        public const string Bruno = "jardines.bruno";

        // ------------------------------------------------------------ A1 · El agua que vuelve a fluir (Abril)
        public const string A1Abril = "jardines.a1.abril";
        public const string A1Lirio1 = "jardines.a1.lirio1";
        public const string A1 = "jardines.a1.completado";
        public const string A1Abrazo = "jardines.a1.abril_despues";

        // ------------------------------------------------------------ A2 · El Corazón del Jardín (Celia)
        public const string A2Celia = "jardines.a2.celia";
        public static string A2Semilla(int n) => "jardines.a2.semilla" + n;
        public const string A2 = "jardines.a2.completado";
        public const string Final = "jardines.final";

        /// <summary>Punto seguro a partir del nombre de un checkpoint de la escena (CP_Poza → jardines.cp.poza).</summary>
        public static string PuntoSeguro(string checkpoint) => "jardines.cp." + checkpoint.Replace("CP_", "").ToLowerInvariant();

        // ------------------------------------------------------------ Cuaderno
        public static readonly string[] Categorias = { "Pistas", "Recuerdos", "Personas", "Mapa" };

        public static readonly NotaJardines[] Notas =
        {
            new NotaJardines(Llegada, "Pistas", "Un bosque que respira",
                "Después de la Puerta del Perdón, el camino baja a un bosque de árboles enormes. Hay luz entre las copas, " +
                "agua en alguna parte y un silencio que no pesa.\n\n" +
                "[E] aparece cuando puedes interactuar. [Q] deja una estela hacia el destino actual y, si insistes, una pista. " +
                "[M] abre el mapa y [Tab] el Cuaderno."),

            new NotaJardines(A0Olmo, "Personas", "Olmo, el jardinero",
                "Un hombre mayor con las manos llenas de tierra. Cuida estos jardines desde antes de que se durmieran. " +
                "No tiene prisa: dice que las cosas que crecen no la tienen."),
            new NotaJardines(A0Muro, "Pistas", "El muro de raíces",
                "Donde el sendero entra en el desfiladero, una maraña de raíces cierra el paso. Tiene tres nudos apagados.\n\n" +
                "Olmo habló de tres brotes de luz dormidos en el bosque: uno junto al camino, otro hacia el mirador del este y otro " +
                "en la orilla del arroyo, al oeste. Cada brote despierto enciende un nudo."),
            new NotaJardines(A0Brote(1), "Pistas", "Primer brote",
                "El brote junto al camino ha despertado. Un hilo de luz corre por el suelo hasta el muro de raíces."),
            new NotaJardines(A0Brote(2), "Pistas", "Brote del mirador",
                "El brote del mirador ha despertado. Desde allí se ve el valle entero, y otro hilo de luz baja hacia el desfiladero."),
            new NotaJardines(A0Brote(3), "Pistas", "Brote de la orilla",
                "El brote de la orilla ha despertado, al otro lado del puente de tronco. Su hilo se une a los demás."),
            new NotaJardines(A0, "Recuerdos", "El Sendero de la Luz",
                "Con los tres brotes despiertos, las raíces se recogieron solas, como quien suelta algo que sostuvo demasiado tiempo. " +
                "El sendero se llenó de flores.\n\nOlmo dice que nada se ha forzado: solo se ha recordado cómo crecer."),
            new NotaJardines(Bruno, "Personas", "Bruno, el pintor del mirador",
                "Pinta el valle desde el mirador del este. Durante mucho tiempo solo le salían grises. Hoy ha vuelto a mezclar un verde, " +
                "aunque dice que todavía le tiembla la mano."),

            new NotaJardines(A1Abril, "Personas", "Abril, junto a la poza seca",
                "Espera sentada en una piedra al pie de la gran cascada, que ya no cae. Venía aquí de niña con su hermano. " +
                "Dice que el agua bajaba del manantial de arriba, pasaba por el arco de piedra, llenaba la balsa alta y caía hasta la poza."),
            new NotaJardines(A1Lirio1, "Pistas", "El lirio del manantial",
                "En lo alto de la cornisa este, el lirio de piedra del manantial se abrió y el agua volvió a correr: cruzó el arco, " +
                "cayó a la balsa alta y empezó a bajar por la pared oeste.\n\nPero la balsa no se vacía hacia la poza: en su labio " +
                "hay otro lirio cerrado. Se llega cruzando el arco de piedra."),
            new NotaJardines(A1, "Recuerdos", "El agua que vuelve a fluir",
                "El segundo lirio se abrió y la gran cascada volvió a caer. La poza se llenó, el cauce corrió de nuevo hacia el remanso " +
                "y los nenúfares subieron a la superficie: un camino de hojas hacia la grieta del norte.\n\n" +
                "Abril no dijo nada durante un rato. Luego se quitó los zapatos y metió los pies en el agua."),

            new NotaJardines(A2Celia, "Personas", "Celia, la de las macetas",
                "Llegó al Corazón del Jardín con una maceta vacía en las manos y no ha querido soltarla. Conoce la historia del Árbol " +
                "antiguo: tres semillas, en tres rincones del claro, le dan de beber la luz cuando despiertan."),
            new NotaJardines(A2Semilla(1), "Pistas", "Semilla del oeste",
                "La semilla del oeste, junto al estanque, ha despertado. Su raíz de luz llega hasta el tronco."),
            new NotaJardines(A2Semilla(2), "Pistas", "Semilla de la loma",
                "La semilla de la loma del este ha despertado. El Árbol tiembla un poco, como si soñara."),
            new NotaJardines(A2Semilla(3), "Pistas", "Semilla del norte",
                "La semilla del norte, camino del promontorio, ha despertado."),
            new NotaJardines(A2, "Recuerdos", "El Corazón del Jardín",
                "El Árbol antiguo despertó. La luz subió por sus venas, la copa se llenó de flores y el jardín dormido volvió a crecer " +
                "a su alrededor, en una ola lenta.\n\nCelia plantó por fin algo en su maceta."),
            new NotaJardines(Final, "Recuerdos", "Lo que no se borra",
                "Desde el promontorio se ve todo el camino: el bosque, el sendero, el cañón y el Árbol. Olmo dice que la belleza " +
                "que vuelve no borra lo que pasó; crece encima, con raíces que lo abrazan.\n\nMás allá del valle, la luz sigue " +
                "llamando. Pero eso será otro camino."),
        };

        public static NotaJardines Nota(string id) => Array.Find(Notas, n => n.Id == id);

        // ------------------------------------------------------------ zonas (áreas reales de la escena)
        public static readonly ZonaJardines[] Zonas =
        {
            new ZonaJardines("Z1", "EL BOSQUE DE LOS GIGANTES", new Vector3(0, 4, 40), -70, -60, 70, 120),
            new ZonaJardines("Z2", "EL SENDERO DE LA LUZ", new Vector3(5, 10, 172), -70, 120, 70, 228),
            new ZonaJardines("Z3", "EL CAÑÓN DE LAS AGUAS", new Vector3(0, 10, 334), -50, 228, 50, 440),
            new ZonaJardines("Z4", "EL CORAZÓN DEL JARDÍN", new Vector3(0, 14, 505), -70, 440, 70, 575),
        };

        public static ZonaJardines Zona(Vector3 p)
        {
            foreach (ZonaJardines z in Zonas) if (z.Contiene(p)) return z;
            ZonaJardines mejor = Zonas[0];
            float d = float.MaxValue;
            foreach (ZonaJardines z in Zonas)
            {
                float dz = Mathf.Abs(p.z - Mathf.Clamp(p.z, z.Area.yMin, z.Area.yMax)) + Mathf.Abs(p.x - Mathf.Clamp(p.x, z.Area.xMin, z.Area.xMax));
                if (dz < d) { d = dz; mejor = z; }
            }
            return mejor;
        }

        public static ZonaJardines ZonaPorId(string id) => Array.Find(Zonas, z => z.Id == id);

        /// <summary>Recorrido principal, con el acertijo que abre cada paso.</summary>
        public static readonly ConexionJardines[] Conexiones =
        {
            new ConexionJardines("Z1", "Z2", ""),
            new ConexionJardines("Z2", "Z3", "El Sendero de la Luz", A0),
            new ConexionJardines("Z3", "Z4", "El agua que vuelve", A1),
        };
    }
}
