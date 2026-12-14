#if UNITY_EDITOR
using System;
using System.Collections;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Bahia
{
    public sealed class PruebaDesdeFaro : MonoBehaviour
    {
        public const string Solicitud = "HuellasDeLuz.PruebaDesdeFaro";
        public const string Archivo = "bahia_faro_prueba.json";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            if (!SessionState.GetBool(Solicitud, false))
                return;

            SessionState.EraseBool(Solicitud);
            SaveSystem.FileName = Archivo;
            GameState.NewGame(GameState.DefaultSeed);
            foreach (string bandera in new[]
            {
                BahiaIds.Intro, BahiaIds.GuardianInicio, BahiaIds.Llamada, BahiaIds.TadeoMet, BahiaIds.PasoCruzado,
                BahiaIds.EloyMet, BahiaIds.AlbaMet, BahiaIds.AguaLlega, BahiaIds.AlbaFlor, BahiaIds.NoaMet,
                BahiaIds.Cancion, BahiaIds.NoaCinta, BahiaIds.EloyCede, BahiaIds.RelojMarcha, BahiaIds.PuertoLlegada,
                BahiaIds.MuralMarea, BahiaIds.EcoEstibadores, BahiaIds.BarcaAmarrada, BahiaIds.RejaAbierta,
                BahiaIds.AscuaTomada, BahiaIds.GrietaEncendida, BahiaIds.CaboLlegada
            })
                GameState.Set(bandera);
            GameState.SetCheckpoint("cabo");
            SceneManager.sceneLoaded -= AlCargar;
            SceneManager.sceneLoaded += AlCargar;
        }

        static void AlCargar(Scene escena, LoadSceneMode modo)
        {
            SceneManager.sceneLoaded -= AlCargar;
            if (escena.name == BahiaGuion.Escena)
                new GameObject("Inicio de prueba en el faro").AddComponent<PruebaDesdeFaro>();
        }

        IEnumerator Start()
        {
            // El controlador de respawn aplica el checkpoint en Start; la prueba recoloca después.
            yield return null;
            var protagonista = FindAnyObjectByType<PlayerController>();
            Vector3 exterior = new Vector3(Mathf.Cos(5.6f), 0f, Mathf.Sin(5.6f));
            protagonista.Teleport(BahiaMapa.Terraza + exterior * 22f + Vector3.up * 0.25f, Quaternion.LookRotation(-exterior));
            Debug.Log($"Bahía desde el faro: {protagonista.transform.position}, espejos pendientes: {!GameState.Has(Ids.RitoTres)}");
            Destroy(gameObject);
        }
    }
}
#endif
