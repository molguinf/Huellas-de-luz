using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Quests
{
    /// <summary>Guion activo según la escena: la Bahía usa el suyo y el mundo anterior sigue funcionando sin cambios.</summary>
    public static class Guion
    {
        static bool EnBahia => SceneManager.GetActiveScene().name == BahiaGuion.Escena;

        public static Dictionary<string, Speaker> Speakers => EnBahia ? BahiaGuion.Speakers : Mundo1Guion.Speakers;
        public static Dictionary<string, Readable> Readables => EnBahia ? BahiaGuion.Readables : Mundo1Guion.Readables;
        public static JournalEntry[] Journal => EnBahia ? BahiaGuion.Journal : Mundo1Guion.Journal;
        public static Rule[] Rules => EnBahia ? BahiaGuion.Rules : Mundo1Guion.Rules;
        public static string Objective() => EnBahia ? BahiaGuion.Objective() : Mundo1Guion.Objective();
    }
}
