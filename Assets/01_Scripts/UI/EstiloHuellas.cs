using UnityEngine;

namespace HuellasDeLuz.UI
{
    /// <summary>
    /// La estética de la Bahía, compartida por todos los mundos y los menús: Cormorant Garamond (OFL), perla y oro apagado
    /// sobre velos azul noche. Las fuentes viven en Resources/Huellas/Fuentes para cargarse en cualquier escena.
    /// </summary>
    public static class EstiloHuellas
    {
        public static readonly Color Perla = new Color(0.90f, 0.92f, 0.97f);
        public static readonly Color Oro = new Color(0.93f, 0.80f, 0.56f);
        public static readonly Color Niebla = new Color(0.70f, 0.75f, 0.86f);
        public static readonly Color Velo = new Color(0.02f, 0.03f, 0.07f, 0.86f);

        static Font texto, cursiva, nombres;

        public static Font Texto => texto != null ? texto : texto = Cargar("CormorantGaramond-latin-600-normal");
        public static Font Cursiva => cursiva != null ? cursiva : cursiva = Cargar("CormorantGaramond-latin-500-italic");
        public static Font Nombres => nombres != null ? nombres : nombres = Cargar("CormorantGaramond-latin-700-normal");

        static Font Cargar(string nombre)
        {
            Font f = Resources.Load<Font>("Huellas/Fuentes/" + nombre);
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>Línea de teclas al pie de la pantalla, la misma en todos los mundos.</summary>
        public const string Teclas = "Q  Si te pierdes      ·      E  Interactuar      ·      M  Mapa      ·      Tab  Cuaderno      ·      Esc  Pausa";
    }
}
