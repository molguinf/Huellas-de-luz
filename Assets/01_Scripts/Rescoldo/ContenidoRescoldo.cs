using System;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class NotaRescoldo
    {
        public readonly string Id, Categoria, Titulo, Texto;
        public NotaRescoldo(string id, string categoria, string titulo, string texto)
        { Id = id; Categoria = categoria; Titulo = titulo; Texto = texto; }
    }

    /// <summary>
    /// Contenido de esta etapa: llegada, observación y A0 (la senda de Amparo). Los acertijos A1–A6 no están aquí.
    /// Estados de A0 (banderas persistentes, en orden): no iniciado → Amparo descubierta → conversación completada →
    /// senda recorrida (llegó al Umbral del Llano) → A0 completado (tras la vista del camino hacia las Celdas).
    /// Ninguno exige romper una costra: CostraRota solo cambia lo que dice Amparo.
    /// </summary>
    public static class ContenidoRescoldo
    {
        public const string Guardian = "rescoldo.encuentro.guardian";
        public const string Ojo = "rescoldo.descubrimiento.ojo";
        public const string Panorama = "rescoldo.descubrimiento.panorama";
        /// <summary>A0: la protagonista vio a Amparo barriendo o se acercó a ella.</summary>
        public const string AmparoDescubierta = "rescoldo.a0.amparo_descubierta";
        /// <summary>A0: se pisó una costra y cedió (al menos una vez). Opcional.</summary>
        public const string CostraRota = "rescoldo.a0.costra_rota";
        /// <summary>A0: Amparo terminó de explicar el terreno.</summary>
        public const string Conversacion = "rescoldo.a0.conversacion";
        /// <summary>A0: después de hablar, llegó por la senda al Umbral del Llano.</summary>
        public const string SendaRecorrida = "rescoldo.a0.senda_recorrida";
        /// <summary>A0 completado: se mostró el camino hacia las Celdas y se guardó el punto de control del Llano.</summary>
        public const string A0 = "rescoldo.a0.completado";
        /// <summary>Preparación de A1: llegó al pie de las Celdas por la senda. No inicia A1.</summary>
        public const string PieCeldas = "rescoldo.descubrimiento.pie_celdas";
        public const string ReglasCeldas = "rescoldo.a1.eco";
        public const string A1 = "rescoldo.a1.completado";
        public const string MiradorCeldas = "rescoldo.a1.mirador";

        public const string CpLlano = "rescoldo.cp.llano";
        public const string CpPieCeldas = "rescoldo.cp.pie_celdas";

        public static readonly string[] Categorias = { "Pistas", "Recuerdos", "Páginas", "Mapa" };
        public static readonly NotaRescoldo[] Notas =
        {
            new NotaRescoldo(Ojo, "Pistas", "Orientarse en El Ojo", "Estás al sur de la caldera. La Fragua está en el centro; la Gran Escala sube por la pared norte.\n\n[Q] deja una estela hacia el destino actual. [E] aparece al poder interactuar. [M] abre el mapa y [Tab] el Cuaderno.\n\nLa senda de losas sale del Ojo hacia el noroeste, por el Llano de los Sentados."),
            new NotaRescoldo(Panorama, "Pistas", "Leer la caldera", "Desde el punto de observación se reconoce la Fragua en el centro y la Gran Escala en la pared norte. Las Celdas quedan al oeste; la Obsidiana, al este; los Fuelles, al noroeste.\n\nEl recorrido irá por las Celdas y se dividirá hacia Obsidiana y Fuelles antes de reunirse al pie de la Escala."),
            new NotaRescoldo(Guardian, "Recuerdos", "El Guardián me esperaba", "«Te dije que te esperaría arriba. Esto es arriba, aunque no lo parezca.»"),
            new NotaRescoldo(AmparoDescubierta, "Recuerdos", "La mujer que barre", "Junto a la senda de losas, una anciana barre la ceniza con una escoba de ramas. No lleva cadena.\n\nEl roce de la escoba se oye antes de verla."),
            new NotaRescoldo(CostraRota, "Pistas", "La ceniza que cede", "Fuera de la senda, la ceniza tapa una costra fina sobre las brasas. Antes de ceder cruje, tiembla y se le encienden las grietas: si sales a tiempo, aguanta.\n\nSe reconoce de lejos: placa abombada, ceniza que sube sola en remolinos y un halo de grietas rojas.\n\nSi caes, salta para salir del hueco o espera: la ceniza te devuelve a lo barrido."),
            new NotaRescoldo(Conversacion, "Pistas", "La senda de Amparo", "Amparo barre un camino para quien llega. Lo barrido es firme; la ceniza intacta puede esconder brasa.\n\n«Alguien tiene que hacerlo. Aunque mañana vuelva a estar cubierto.»\n\n«Hubo uno que llegó antes que todos. No subió. Dijo que alguien tenía que alumbrar.»\n\nLa senda sigue hacia el oeste, hasta las Celdas."),
            new NotaRescoldo(A0, "Recuerdos", "Lo que no hace falta cargar", "«Sigue el camino que he limpiado. No tienes por qué cargar con más peso del que ya traes.»\n\nLa senda barrida cruza el Llano de los Sentados hasta el pie de las Celdas, al oeste, bajo la pared."),
            new NotaRescoldo(PieCeldas, "Pistas", "El pie de las Celdas", "La senda llega a una aldea tallada en la pared oeste. Arriba, alguien no quiere que nadie suba. Sigue el acceso de piedra hasta la pala."),
            new NotaRescoldo(ReglasCeldas, "Pistas", "Lo que baja sube a los que suben", "Una palada en el contrapeso habilita un tramo de ascensor. Dos paladas llenan una cesta. El ascensor grande depende de las dos cestas pequeñas llenas. Puedes retirar una palada y llevarla a otra cesta. Hay reservas de ceniza en la galería inferior y junto al ascensor III."),
            new NotaRescoldo(A1, "Recuerdos", "La puerta de Lía", "Lía llevaba la cadena de su madre cuando cedió el escalón. Ha abierto su puerta y quiere mirar la Escala desde abajo. Los faroles de las galerías y las poleas vuelven a funcionar."),
            new NotaRescoldo(MiradorCeldas, "Mapa", "El paso oriental", "La Cantera de Obsidiana está al este, más allá de la Fragua."),
            new NotaRescoldo(PasoRescoldo.Cantera, "Mapa", "La Cantera de Obsidiana", "El puente oriental llega a una terraza de vidrio negro."),
            new NotaRescoldo(ObsidianaA2.VeraVista, "Pistas", "Desde la silla", "Aparta la ceniza de las tres esquirlas de cada recuerdo. Acércate al asiento y gira la mirada hasta que encajen."),
            new NotaRescoldo(PasoRescoldo.A2, "Recuerdos", "Lo que veía su padre", "Vera desenterró la veta de brasas y entregó su cadena. La Cornisa del Viento sale de Las Celdas hacia los Fuelles."),
            new NotaRescoldo(PasoRescoldo.Fuelles, "Mapa", "La Cornisa del Viento", "La cornisa enlaza Las Celdas con los Fuelles al noroeste."),
            new NotaRescoldo(FuellesA3.DamianVisto, "Pistas", "El aliento de la caldera", "Pulsa una vez por aliento, cuando la fumarola esté llena de luz. Cada fuelle necesita cuatro marcas. Una tos resta una."),
            new NotaRescoldo(PasoRescoldo.A3, "Recuerdos", "Volvió el aire", "Damián recuerda haber gritado a Lía antes de oír el escalón. El viento vuelve a los ductos. El tobogán baja al Pie de la Escala."),
            new NotaRescoldo(PasoRescoldo.Pie, "Mapa", "Pie de la Escala", "Aquí se encuentran los testigos de la caída."),
            new NotaRescoldo(FinalRescoldo.A4, "Recuerdos", "La noche de la caída", "El peso de lo que no se suelta hizo ceder el escalón. Bastián ha encendido la Fragua."),
            new NotaRescoldo(FinalRescoldo.A5, "Mapa", "El Vado en la corriente", "Las columnas y las piedras de pómez enlazan el Pie con el Rellano."),
            new NotaRescoldo(FinalRescoldo.A6, "Recuerdos", "Lo que deja la correa", "El último tramo de la Gran Escala lleva a la Puerta del Alba."),
            new NotaRescoldo(FinalRescoldo.Alba, "Recuerdos", "Puerta del Alba", "El Guardián alumbró el último paso. La protagonista puede continuar hacia el Umbral Celestial."),
            new NotaRescoldo(ExtrasRescoldo.Brecha, "Mapa", "La Brecha", "Desde la muesca se distingue entre nubes la luz de la Bahía."),
            new NotaRescoldo(ExtrasRescoldo.Trozo, "Recuerdos", "Trozo del escalón", "Lo recogiste en las repisas del Pie. Ciro conoce el vidrio de la cantera."),
            new NotaRescoldo(ExtrasRescoldo.Flor, "Recuerdos", "Flor de vidrio", "Ciro convirtió el trozo en una flor. Lía puede recibirla al Pie de la Escala."),
            new NotaRescoldo(ExtrasRescoldo.FlorEntregada, "Recuerdos", "Una despedida para Lía", "Lía aceptó la flor y dejó su cadena."),
            new NotaRescoldo(ExtrasRescoldo.Fermin, "Recuerdos", "El escalón de Fermín", "Fermín se levantó cuando cambió el aire. Lo que soltó ya sostiene el paso de alguien más."),
            Hoja(0), Hoja(1), Hoja(2), Hoja(3), Hoja(4), Hoja(5)
        };

        static NotaRescoldo Hoja(int i) => new NotaRescoldo("rescoldo.registro.hoja_" + (i + 1), "Páginas",
            FinalRescoldo.TitulosRegistro[i], FinalRescoldo.HojasRegistro[i]);

        /// <summary>Objetivo según el progreso guardado. A0Amparo lo afina con lo que pasa en el momento (cercanía, umbral).</summary>
        public static string Objetivo(ProgresoRescoldo progreso)
        {
            if (progreso.Tiene(A1)) return "Sigue la galería alta hasta el mirador de la Cantera de Obsidiana.";
            if (progreso.Tiene(PieCeldas)) return "Sube por el acceso de piedra hasta la galería inferior.";
            if (progreso.Tiene(A0)) return "Dirígete hacia las Celdas por la senda barrida.";
            if (progreso.Tiene(Conversacion)) return "Sigue la senda que Amparo ha barrido.";
            if (progreso.Tiene(AmparoDescubierta) || progreso.Tiene(Guardian)) return "Acércate a la mujer que barre la ceniza.";
            return "Explora los alrededores.";
        }

        public static string Zona(float distanciaAlOjo) => distanciaAlOjo < 34f ? "EL OJO" : "LLANO DE LOS SENTADOS";

        /// <summary>Ayuda progresiva (tres niveles, del más sutil al más claro) para cada momento de A0.</summary>
        public static string[] Pistas(ProgresoRescoldo progreso)
        {
            if (progreso.Tiene(PieCeldas)) return null;
            if (progreso.Tiene(A0)) return new[]
            {
                "Las Celdas están al oeste, al pie de la pared.",
                "La senda barrida sigue recta entre los Sentados.",
                "[Q] deja una estela por la senda hasta las Celdas."
            };
            if (progreso.Tiene(Conversacion)) return new[]
            {
                "Observa el terreno.",
                "Busca las superficies despejadas de ceniza: las losas.",
                "Sigue el camino que Amparo ha limpiado. [Q] te guía."
            };
            return new[]
            {
                "Escucha: algo roza la piedra más allá del arco.",
                "Los faroles bajos marcan la senda de losas.",
                "[Q] deja una estela hasta la mujer que barre."
            };
        }

        public static NotaRescoldo Nota(string id) => Array.Find(Notas, n => n.Id == id);
    }
}
