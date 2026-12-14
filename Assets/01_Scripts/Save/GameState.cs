using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Save
{
    /// <summary>
    /// Estado del mundo en memoria. Todo el progreso son banderas con identificador estable:
    /// misiones, mecanismos, transformaciones y objetos recogidos se reconstruyen a partir de ellas al cargar.
    /// </summary>
    public static class GameState
    {
        public const string DefaultScene = "Mundo1_Bahia";

        static SaveData data;
        static readonly HashSet<string> flags = new HashSet<string>();

        /// <summary>Se lanza una vez por bandera nueva.</summary>
        public static event Action<string> FlagSet;
        /// <summary>Se lanza después de escribir la partida con éxito.</summary>
        public static event Action Saved;

        public static SaveData Data
        {
            get
            {
                if (data == null)
                    NewGame(DefaultSeed);
                return data;
            }
        }

        public const int DefaultSeed = 7;
        public static int WorldSeed => Data.worldSeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            data = null;
            flags.Clear();
            FlagSet = null;
            Saved = null;
        }

        public static void NewGame(int seed)
        {
            data = new SaveData { worldSeed = seed, scene = DefaultScene };
            flags.Clear();
        }

        /// <summary>
        /// Vuelve a empezar el progreso (Reiniciar mundo) sin olvidar los nombres de la historia: no son progreso,
        /// se escribieron al crear la partida y solo una partida nueva desde el menú vuelve a preguntarlos.
        /// </summary>
        public static void RestartProgress(int seed)
        {
            string jugador = Data.nombreJugador, perrita = Data.nombrePerrita;
            NewGame(seed);
            data.nombreJugador = jugador;
            data.nombrePerrita = perrita;
        }

        public static bool LoadFromDisk()
        {
            if (!SaveSystem.TryRead(out SaveData loaded))
                return false;
            data = loaded;
            flags.Clear();
            foreach (string flag in loaded.flags)
                flags.Add(flag);
            return true;
        }

        public static bool Has(string flag)
        {
            _ = Data;
            return !string.IsNullOrEmpty(flag) && flags.Contains(flag);
        }

        public static int Count(params string[] ids)
        {
            int n = 0;
            foreach (string id in ids)
                if (Has(id))
                    n++;
            return n;
        }

        /// <summary>Activa una bandera. Es idempotente: repetirla no duplica efectos.</summary>
        public static void Set(string flag)
        {
            _ = Data;
            if (string.IsNullOrEmpty(flag) || !flags.Add(flag))
                return;
            data.flags.Add(flag);
            FlagSet?.Invoke(flag);
        }

        public static void SetCheckpoint(string id)
        {
            Data.checkpointId = id;
        }

        public static void AddPlayTime(float seconds)
        {
            Data.playSeconds += seconds;
        }

        public static bool Save()
        {
            bool ok = SaveSystem.Write(Data);
            if (ok)
                Saved?.Invoke();
            return ok;
        }
    }
}
