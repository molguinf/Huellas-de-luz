using System;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    public sealed class NotaReino
    {
        public readonly string Id, Categoria, Titulo, Texto;
        public NotaReino(string id, string categoria, string titulo, string texto)
        { Id = id; Categoria = categoria; Titulo = titulo; Texto = texto; }
    }

    public sealed class ZonaReino
    {
        public readonly string Id, Nombre, Bandera;
        public readonly Vector3 Centro;
        public readonly Rect Area;   // x, z (planta)
        public ZonaReino(string id, string nombre, Vector3 centro, float x0, float z0, float x1, float z1)
        {
            Id = id; Nombre = nombre; Centro = centro; Bandera = "reino.zona." + id.ToLowerInvariant();
            Area = Rect.MinMaxRect(x0, z0, x1, z1);
        }
        public bool Contiene(Vector3 p) => Area.Contains(new Vector2(p.x, p.z));
    }

    public sealed class ConexionReino
    {
        public readonly string Desde, Hasta, Requisito;
        public readonly string[] Banderas;
        public ConexionReino(string desde, string hasta, string requisito, params string[] banderas)
        { Desde = desde; Hasta = hasta; Requisito = requisito; Banderas = banderas; }
        public bool Abierta(ProgresoReino p)
        {
            foreach (string b in Banderas) if (!p.Tiene(b)) return false;
            return true;
        }
    }

    /// <summary>
    /// Contenido de El Reino de los Perritos (Mundo 6): identificadores persistentes, Cuaderno, zonas y conexiones del
    /// mapa. Tres acertijos: A0 (Las Luces del Camino), A1 (El Puente de las Estrellas) y A2 (El Jardín del Amor), y
    /// el reencuentro final. Todos los identificadores empiezan por «reino.» (los valida ProgresoReino). Ver Docs/Mundo6.
    /// Los nombres de la protagonista y de su perrita no aparecen aquí: solo los lee el reencuentro.
    /// </summary>
    public static class ContenidoReino
    {
        public const string Llegada = "reino.llegada";

        // ------------------------------------------------------------ A0 · Las Luces del Camino
        public static string A0Luz(int n) => "reino.a0.luz" + n;
        public const string A0 = "reino.a0.completado";

        // ------------------------------------------------------------ A1 · El Puente de las Estrellas
        /// <summary>Fragmento n recogido (la protagonista lo lleva consigo hasta colocarlo).</summary>
        public static string A1Fragmento(int n) => "reino.a1.fragmento" + n;
        /// <summary>Soporte n con su fragmento colocado.</summary>
        public static string A1Soporte(int n) => "reino.a1.soporte" + n;
        public const string A1Visto = "reino.a1.puente_visto";
        public const string A1 = "reino.a1.completado";

        // ------------------------------------------------------------ A2 · El Jardín del Amor
        public static string A2Flor(int n) => "reino.a2.flor" + n;
        public const string A2 = "reino.a2.completado";

        // ------------------------------------------------------------ el final
        public const string Prado = "reino.prado";
        public const string Reencuentro = "reino.reencuentro";
        public const string Final = "reino.final";

        // ------------------------------------------------------------ perritos (notas opcionales: nunca bloquean nada)
        public const string PerritosPraderas = "reino.perritos.praderas";
        public const string PerritosColina = "reino.perritos.colina";
        public const string PerritosValle = "reino.perritos.valle";

        /// <summary>Punto seguro a partir del nombre de un checkpoint de la escena (CP_Portal → reino.cp.portal).</summary>
        public static string PuntoSeguro(string checkpoint) => "reino.cp." + checkpoint.Replace("CP_", "").ToLowerInvariant();

        // ------------------------------------------------------------ Cuaderno
        public static readonly string[] Categorias = { "Pistas", "Recuerdos", "Perritos", "Mapa" };

        public static readonly NotaReino[] Notas =
        {
            new NotaReino(Llegada, "Pistas", "Un puente sobre las nubes",
                "Desperté en un balcón de piedra blanca. Delante, un puente que no termina nunca, y muy al fondo, " +
                "un santuario con el amanecer detrás.\n\nEn el puente hay tres luces pequeñas, apagadas sobre sus soportes. " +
                "Las farolas también duermen."),
            new NotaReino(A0, "Recuerdos", "Las luces del camino",
                "Las tres luces se encendieron y las farolas despertaron con ellas. Ahora hay estrellas pequeñas " +
                "flotando sobre el puente.\n\nEl portal del final se abrió. Al otro lado se oye algo que no oía desde hace mucho: " +
                "ladridos lejanos, contentos."),
            new NotaReino(PerritosPraderas, "Perritos", "Los de la pradera",
                "Corren en grupo, se esconden detrás de las flores y vuelven a salir. Uno se paró a mirarme y movió la cola " +
                "como si me conociera.\n\nAquí arriba están los que amaron sin condiciones. No pasaron por los mundos de abajo: " +
                "empezaron aquí."),
            new NotaReino(PerritosColina, "Perritos", "La colina de la siesta",
                "En lo alto de la colina hay perritos durmiendo al sol, uno contra otro. Ninguno tiene prisa.\n\n" +
                "Me quedé un rato mirándolos. Me buscaba en cada uno, y en ninguno estaba ella."),
            new NotaReino(PerritosValle, "Perritos", "Los del valle",
                "En el valle juegan junto al río y olfatean cada piedra. Uno grande se tumba en el agua poco profunda y " +
                "los pequeños le saltan encima.\n\nNadie les ha enseñado a esperar. Simplemente saben."),
            new NotaReino(A1Visto, "Pistas", "El puente incompleto",
                "Al final del valle, un puente pequeño cruza el abismo hacia una isla con un árbol enorme. Le faltan las piedras " +
                "del centro.\n\nJunto al puente hay tres soportes vacíos. En el valle brillan tres fragmentos de luz: uno en el " +
                "templete blanco, otro en el mirador del oeste y otro en la orilla, al otro lado del río."),
            new NotaReino(A1, "Recuerdos", "El puente de las estrellas",
                "Los fragmentos se volvieron estrellas y el puente se rehízo piedra a piedra. La cascada de la isla empezó a caer " +
                "en cuanto el puente estuvo entero."),
            new NotaReino(A2, "Recuerdos", "El jardín del amor",
                "Las tres flores antiguas se abrieron y el árbol se llenó de luz. El jardín recuperó todos sus colores de golpe, " +
                "como cuando abres una ventana.\n\nDetrás del arco de glicinas hay un prado. Siento que el viaje termina ahí."),
            new NotaReino(Reencuentro, "Recuerdos", "En casa",
                "Vino corriendo desde el horizonte.\n\nNo hay nada más que escribir."),
        };

        public static NotaReino Nota(string id) => Array.Find(Notas, n => n.Id == id);

        // ------------------------------------------------------------ zonas (áreas reales de la escena)
        public static readonly ZonaReino[] Zonas =
        {
            new ZonaReino("Z1", "EL GRAN PUENTE DE LA LUZ", new Vector3(0, 42, 120), -40, -60, 40, 258),
            new ZonaReino("Z2", "LAS PRADERAS ETERNAS", new Vector3(0, 46, 360), -130, 258, 130, 470),
            new ZonaReino("Z3", "EL VALLE DE LOS ENCUENTROS", new Vector3(0, 36, 565), -90, 470, 90, 660),
            new ZonaReino("Z4", "EL JARDÍN DEL RECUERDO", new Vector3(0, 37, 738), -90, 660, 90, 808),
            new ZonaReino("Z5", "EL PRADO DEL REENCUENTRO", new Vector3(0, 39, 940), -150, 808, 150, 1090),
        };

        public static ZonaReino Zona(Vector3 p)
        {
            foreach (ZonaReino z in Zonas) if (z.Contiene(p)) return z;
            ZonaReino mejor = Zonas[0];
            float d = float.MaxValue;
            foreach (ZonaReino z in Zonas)
            {
                float dz = Mathf.Abs(p.z - Mathf.Clamp(p.z, z.Area.yMin, z.Area.yMax)) + Mathf.Abs(p.x - Mathf.Clamp(p.x, z.Area.xMin, z.Area.xMax));
                if (dz < d) { d = dz; mejor = z; }
            }
            return mejor;
        }

        public static ZonaReino ZonaPorId(string id) => Array.Find(Zonas, z => z.Id == id);

        /// <summary>Recorrido principal, con el acertijo que abre cada paso.</summary>
        public static readonly ConexionReino[] Conexiones =
        {
            new ConexionReino("Z1", "Z2", "Las Luces del Camino", A0),
            new ConexionReino("Z2", "Z3", ""),
            new ConexionReino("Z3", "Z4", "El Puente de las Estrellas", A1),
            new ConexionReino("Z4", "Z5", "El Jardín del Amor", A2),
        };
    }
}
