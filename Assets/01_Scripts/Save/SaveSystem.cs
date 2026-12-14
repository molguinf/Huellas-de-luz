using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HuellasDeLuz.Save
{
    /// <summary>Datos persistentes de una partida. Solo identificadores: nunca referencias a objetos de escena.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = SaveSystem.FormatVersion;
        public string scene = "";
        public string checkpointId = "";
        public int worldSeed;
        public List<string> flags = new List<string>();
        public float playSeconds;
        public string savedAt = "";
        // Nombres de la historia (ver NombresDeLaHistoria). Las partidas anteriores no los tienen y cargan con "".
        public string nombreJugador = "";
        public string nombrePerrita = "";
    }

    /// <summary>
    /// Lectura y escritura de la partida en JSON (D-04). Escribe primero un archivo temporal y lo sustituye
    /// al terminar, conservando una copia del anterior, para no perder el último guardado válido.
    /// </summary>
    public static class SaveSystem
    {
        public const int FormatVersion = 1;

        /// <summary>Nombre del archivo; las pruebas automáticas usan otro para no tocar la partida real.</summary>
        public static string FileName = "partida.json";

        public static string LastError { get; private set; }

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        static string TempPath => FilePath + ".tmp";
        static string BackupPath => FilePath + ".bak";

        public static bool Write(SaveData data)
        {
            try
            {
                data.version = FormatVersion;
                data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                File.WriteAllText(TempPath, JsonUtility.ToJson(data, true));

                if (File.Exists(FilePath))
                    File.Replace(TempPath, FilePath, BackupPath);
                else
                    File.Move(TempPath, FilePath);
                LastError = null;
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Debug.LogError($"No se pudo guardar la partida: {e.Message}");
                return false;
            }
        }

        /// <summary>Lee y valida la partida; si está dañada intenta usar la copia anterior.</summary>
        public static bool TryRead(out SaveData data)
        {
            if (TryParse(FilePath, out data))
                return true;
            bool mainExisted = File.Exists(FilePath);
            if (TryParse(BackupPath, out data))
            {
                LastError = "La partida estaba dañada; se recuperó la copia anterior.";
                return true;
            }
            if (mainExisted)
                LastError = "El archivo de partida está dañado y no se puede cargar.";
            return false;
        }

        public static bool HasValidSave() => TryRead(out _);

        public static void Delete()
        {
            foreach (string path in new[] { FilePath, TempPath, BackupPath })
                if (File.Exists(path))
                    File.Delete(path);
        }

        static bool TryParse(string path, out SaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(path))
                    return false;
                var parsed = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (parsed == null || parsed.version < 1 || parsed.version > FormatVersion || string.IsNullOrEmpty(parsed.scene))
                    return false;
                parsed.flags ??= new List<string>();
                data = parsed;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Partida ilegible ({path}): {e.Message}");
                return false;
            }
        }
    }
}
