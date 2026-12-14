using System;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class NotaRescoldo
    {
        public readonly string Id, Categoria, Titulo, Texto;
        public NotaRescoldo(string id, string categoria, string titulo, string texto)
        { Id = id; Categoria = categoria; Titulo = titulo; Texto = texto; }
    }
    /// <summary>Contenido de esta etapa: llegada, observación y A0 (la senda de Amparo). Los acertijos A1–A6 no están aquí.</summary>
    public static class ContenidoRescoldo
    {
        public const string Guardian = "rescoldo.encuentro.guardian";
        public const string Ojo = "rescoldo.descubrimiento.ojo";
        public const string Panorama = "rescoldo.descubrimiento.panorama";
        /// <summary>A0: se pisó una costra y cedió (al menos una vez).</summary>
        public const string CostraRota = "rescoldo.a0.costra_rota";
        /// <summary>A0 completado: Amparo enseñó la senda.</summary>
        public const string A0 = "rescoldo.a0.completado";
        public static readonly string[] Categorias = { "Pistas", "Recuerdos", "Páginas", "Mapa" };
        public static readonly NotaRescoldo[] Notas =
        {
            new NotaRescoldo(Ojo, "Pistas", "Orientarse en El Ojo", "Estás al sur de la caldera. La Fragua está en el centro; la Gran Escala sube por la pared norte.\n\n[Q] deja una estela hacia el destino actual. [E] aparece al poder interactuar. [M] abre el mapa y [Tab] el Cuaderno.\n\nPor ahora puedes recorrer El Ojo. Las zonas lejanas todavía no son accesibles."),
            new NotaRescoldo(Panorama, "Pistas", "Leer la caldera", "Desde el punto de observación se reconoce la Fragua en el centro y la Gran Escala en la pared norte. Las Celdas quedan al oeste; la Obsidiana, al este; los Fuelles, al noroeste.\n\nEl recorrido completo irá por las Celdas y se dividirá hacia Obsidiana y Fuelles antes de reunirse al pie de la Escala. Esos tramos aún no se pueden recorrer."),
            new NotaRescoldo(Guardian, "Recuerdos", "El Guardián me esperaba", "«Te dije que te esperaría arriba. Esto es arriba, aunque no lo parezca.»"),
            new NotaRescoldo(CostraRota, "Pistas", "La ceniza que cede", "Fuera de la senda, la ceniza tapa una costra fina sobre las brasas. Cruje, suelta chispas y se hunde.\n\nDonde la ceniza sube en remolinos y asoman grietas rojas, hay costra."),
            new NotaRescoldo(A0, "Pistas", "La senda de Amparo", "Amparo barre un camino para quien llega. Lo barrido es firme; la ceniza intacta puede esconder brasa.\n\n«Hubo uno que llegó antes que todos. No subió. Dijo que alguien tenía que alumbrar.»\n\nLa senda sigue hacia las Celdas, al oeste.")
        };
        public static string Objetivo(ProgresoRescoldo progreso) => !progreso.Tiene(Guardian)
            ? "Habla con el Guardián. [Q] te guía."
            : !progreso.Tiene(Panorama)
                ? "Ve al punto de observación. [Q] te guía."
                : !progreso.Tiene(A0)
                    ? "Sigue la senda barrida hasta Amparo. [Q] te guía."
                    : "La senda barrida sigue hacia las Celdas. Ese tramo aún no se puede recorrer.";
        public static NotaRescoldo Nota(string id) => Array.Find(Notas, n => n.Id == id);
    }
}
