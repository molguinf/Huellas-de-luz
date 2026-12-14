using System.Globalization;
using System.Text;

namespace HuellasDeLuz.Save
{
    /// <summary>
    /// El nombre de quien juega y el de su perrita, escritos al empezar una partida nueva y guardados en partida.json.
    ///
    /// USO RESERVADO: solo dos momentos de la historia pueden leerlos.
    ///   1. El inicio: el Despertar de la Bahía (BahiaSecuencias.Despertar), una sola vez.
    ///   2. El reencuentro final con la perrita (cinemática aún por construir; ver Docs/NOMBRES_DE_LA_HISTORIA.md).
    /// Nunca en diálogos, objetivos, mapa, Cuaderno, nombres de mundos ni avisos. La protagonista sigue siendo
    /// «la protagonista» dentro del proyecto: esto no cambia su identidad interna. La herramienta
    /// «Huellas de Luz/Comprobar uso de los nombres» falla si otro archivo empieza a usarlos.
    /// </summary>
    public static class NombresDeLaHistoria
    {
        /// <summary>Longitud máxima, en caracteres, de cada nombre.</summary>
        public const int Maximo = 20;

        public static string Jugador => GameState.Data.nombreJugador ?? "";
        public static string Perrita => GameState.Data.nombrePerrita ?? "";
        public static bool HayJugador => Jugador.Length > 0;
        public static bool HayPerrita => Perrita.Length > 0;

        /// <summary>
        /// Para el reencuentro final. Devuelve false si la partida no tiene nombres (por ejemplo, una guardada antes
        /// de que existiera esta pantalla): la escena debe tener entonces su versión sin nombres, escrita aparte.
        /// </summary>
        public static bool ParaElReencuentro(out string jugador, out string perrita)
        {
            jugador = Jugador;
            perrita = Perrita;
            return jugador.Length > 0 && perrita.Length > 0;
        }

        /// <summary>Guarda los nombres en la partida en memoria (ya validados). Se escriben a disco con GameState.Save.</summary>
        public static void Establecer(string jugador, string perrita)
        {
            GameState.Data.nombreJugador = Limpiar(jugador);
            GameState.Data.nombrePerrita = Limpiar(perrita);
        }

        /// <summary>Letras latinas (con tildes, ñ, ü, ç…), espacios, guiones, apóstrofos y puntos.</summary>
        public static bool CaracterPermitido(char c)
        {
            if (c == ' ' || c == '-' || c == '\'' || c == '’' || c == '.')
                return true;
            // Hasta el latín extendido B: lo que la Cormorant Garamond de la interfaz sabe dibujar.
            if (c > 'ɏ')
                return false;
            return char.IsLetter(c) || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark;
        }

        /// <summary>Quita espacios sobrantes y une letras y tildes en un solo carácter.</summary>
        public static string Limpiar(string entrada)
        {
            if (string.IsNullOrEmpty(entrada))
                return "";
            string normal = entrada.Normalize(NormalizationForm.FormC).Trim();
            var sb = new StringBuilder(normal.Length);
            bool espacio = false;
            foreach (char c in normal)
            {
                if (char.IsWhiteSpace(c))
                {
                    espacio = true;
                    continue;
                }
                if (espacio && sb.Length > 0)
                    sb.Append(' ');
                espacio = false;
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Comprueba un nombre escrito; si no vale, <paramref name="motivo"/> lo explica con calma.</summary>
        public static bool Validar(string entrada, out string limpio, out string motivo)
        {
            limpio = Limpiar(entrada);
            motivo = null;
            if (limpio.Length == 0)
                motivo = "Escribe un nombre para continuar.";
            else if (limpio.Length > Maximo)
                motivo = $"Un nombre de hasta {Maximo} letras.";
            else
            {
                bool letra = false;
                foreach (char c in limpio)
                {
                    if (!CaracterPermitido(c))
                    {
                        motivo = "Solo letras, espacios, guiones y apóstrofos.";
                        break;
                    }
                    letra |= char.IsLetter(c);
                }
                if (motivo == null && !letra)
                    motivo = "Escribe un nombre para continuar.";
            }
            return motivo == null;
        }
    }
}
