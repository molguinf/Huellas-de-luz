using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Intro
{
    /// <summary>
    /// Las frases de la introducción. Es el ÚNICO archivo de la introducción que lee los nombres de la historia
    /// (NombresDeLaHistoria): figura en la lista de permitidos de Editor/NombresDeLaHistoriaUso.cs.
    ///
    /// Cada frase con nombre tiene escrita a mano su versión sin él (partidas sin nombres, o con un nombre que ya no
    /// pasa la validación): nunca se ve un hueco ni un «{nombre}». Los nombres se muestran tal como se escribieron, en
    /// oro, sin forzar mayúsculas. Solo pueden llevar letras, espacios, guiones, apóstrofos y puntos, así que no hay
    /// etiquetas que escapar; aun así se vuelven a validar al leerlos.
    /// </summary>
    public static class IntroNarracion
    {
        /// <summary>Color de los nombres dentro de la frase (el oro de la interfaz).</summary>
        public static readonly string ColorNombre = "#" + ColorUtility.ToHtmlStringRGB(UI.EstiloHuellas.Oro);

        public struct Nombres
        {
            public string Jugador, Perrita;
            public bool HayJugador => !string.IsNullOrEmpty(Jugador);
            public bool HayPerrita => !string.IsNullOrEmpty(Perrita);
        }

        /// <summary>Los nombres guardados en la partida, validados otra vez; los que no valen se tratan como ausentes.</summary>
        public static Nombres Leer() => new Nombres { Jugador = Valido(NombresDeLaHistoria.Jugador), Perrita = Valido(NombresDeLaHistoria.Perrita) };

        static string Valido(string n) => NombresDeLaHistoria.Validar(n, out string limpio, out _) ? limpio : "";

        static string Oro(string n) => $"<color={ColorNombre}>{n}</color>";

        // ---------------------------------------------------------------- escena 1: los días felices

        public static string Inseparables(Nombres n)
        {
            if (n.HayJugador && n.HayPerrita) return $"{Oro(n.Jugador)} y {Oro(n.Perrita)} eran inseparables.";
            if (n.HayJugador) return $"{Oro(n.Jugador)} y su perrita eran inseparables.";
            if (n.HayPerrita) return $"Ella y {Oro(n.Perrita)} eran inseparables.";
            return "Ella y su perrita eran inseparables.";
        }

        public const string Aventura = "Cada día juntas era una pequeña aventura.";
        public const string LugarMasHermoso = "Para ella, no existía lugar más hermoso que aquel donde estuvieran las dos.";

        // ---------------------------------------------------------------- escena 3: algo ha cambiado

        public static string DejoDeCorrer(Nombres n) => n.HayPerrita
            ? $"Pero un día, {Oro(n.Perrita)} dejó de correr a su lado."
            : "Pero un día, su perrita dejó de correr a su lado.";

        public const string DiasSilenciosos = "Sus juegos se hicieron más cortos y sus días más silenciosos.";

        // ---------------------------------------------------------------- escena 4: el veterinario

        public const string Buscaron = "Buscaron respuestas. Buscaron esperanza.";
        public const string Inevitable = "Pero llegó un momento en que ya no pudieron seguir luchando contra lo inevitable.";

        // ---------------------------------------------------------------- escena 5: el silencio

        public const string Silencio = "La casa quedó en silencio.";

        public static string SinSentido(Nombres n) => n.HayPerrita
            ? $"Y ella comenzó a creer que, sin {Oro(n.Perrita)}, nada volvería a tener sentido."
            : "Y ella comenzó a creer que, sin su perrita, nada volvería a tener sentido.";

        public const string Dolor = "Ya no sabía cómo seguir viviendo con aquel dolor.";

        /// <summary>El texto sin etiquetas de color, tal como se lee en pantalla (registro y pruebas).</summary>
        public static string Plano(string conColor) => System.Text.RegularExpressions.Regex.Replace(conColor, "<[^>]+>", "");
    }
}
