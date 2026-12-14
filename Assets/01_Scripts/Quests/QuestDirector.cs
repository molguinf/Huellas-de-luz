using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Quests
{
    /// <summary>
    /// Director de misiones: aplica las reglas del guion, mantiene el objetivo visible, avisa de lo anotado
    /// en el Cuaderno y guarda la partida al completar hitos.
    /// </summary>
    public class QuestDirector : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;

        string shownObjective;

        void OnEnable() => GameState.FlagSet += OnFlag;
        void OnDisable() => GameState.FlagSet -= OnFlag;

        void Start()
        {
            ApplyRules();
            RefreshObjective();
        }

        void Update()
        {
            GameState.AddPlayTime(Time.unscaledDeltaTime);
            if (HuellasDeLuz.Bahia.AccesoGalerias.Instancia != null)
                RefreshObjective();
        }

        void OnFlag(string flag)
        {
            ApplyRules();
            RefreshObjective();

            foreach (JournalEntry entry in Guion.Journal)
            {
                if (entry.Flag != flag)
                    continue;
                if (hud != null)
                    hud.ShowToast($"Anotado en el Cuaderno: {entry.Title}   [Tab]");
                AudioDirector.Sfx("pista");
                break;
            }

            // Los checkpoints guardan por su cuenta; aquí se guardan los hitos narrativos.
            if (!flag.StartsWith("checkpoint."))
                GameState.Save();
        }

        static void ApplyRules()
        {
            foreach (Rule rule in Guion.Rules)
            {
                if (GameState.Has(rule.Then))
                    continue;
                bool all = true;
                foreach (string id in rule.AllOf)
                    all &= GameState.Has(id);
                if (all)
                    GameState.Set(rule.Then);
            }
        }

        void RefreshObjective()
        {
            string objective = Guion.Objective();
            if (objective == shownObjective || hud == null)
                return;
            shownObjective = objective;
            hud.SetObjective(objective);
        }
    }
}
