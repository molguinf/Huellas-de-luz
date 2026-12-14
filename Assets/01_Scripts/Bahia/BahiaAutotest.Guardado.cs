using System.Collections;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Salir y volver a entrar a mitad de partida: el guardado automático debe tener lo hecho y, al cargarlo, la escena
    /// debe quedar igual (banderas, marea, checkpoint y objetivo). Después la partida sigue desde ahí.
    /// </summary>
    public partial class BahiaAutotest
    {
        IEnumerator Recargar()
        {
            Etapa("Guardado");
            string objetivo = BahiaGuion.Objective();
            int banderas = GameState.Data.flags.Count;
            bool leido = SaveSystem.TryRead(out SaveData guardado);
            Comprobar(leido && guardado.flags.Contains(BahiaIds.RelojMarcha) && guardado.flags.Contains(BahiaIds.TadeoMet),
                $"el guardado automático tiene el progreso ({(leido ? guardado.flags.Count : 0)} de {banderas} banderas)");
            Comprobar(leido && !string.IsNullOrEmpty(guardado.checkpointId), $"el guardado tiene checkpoint: «{(leido ? guardado.checkpointId : "")}»");
            if (!leido)
                yield break;

            // Como el menú al pulsar «Continuar»: se lee el disco y se carga la escena de nuevo.
            Comprobar(GameState.LoadFromDisk(), "se carga la partida guardada");
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            yield return null;
            yield return new WaitForSeconds(2.5f);
            player = FindAnyObjectByType<PlayerController>();
            interactor = player.GetComponent<PlayerInteractor>();
            regreso = player.GetComponent<RegresoDeMarea>();
            hud = FindAnyObjectByType<GameHUD>();
            player.AutomationActive = true;
            UI.PauseMenu pausa = FindAnyObjectByType<UI.PauseMenu>();
            if (pausa != null)
                pausa.enabled = false;
            previo = player.transform.position;
            yield return Escenas();

            Comprobar(Has(BahiaIds.RelojMarcha) && Has(BahiaIds.TadeoMet) && GameState.Data.flags.Count >= guardado.flags.Count,
                $"tras cargar siguen las banderas ({GameState.Data.flags.Count})");
            Comprobar(Marea != null && Marea.EnMarcha, "tras cargar la marea sigue en marcha");
            Checkpoint c = Checkpoint.Find(guardado.checkpointId);
            Comprobar(c != null && Plano(player.transform.position - c.SpawnPosition) < 3f,
                $"tras cargar aparece en su checkpoint «{guardado.checkpointId}» (está en {player.transform.position})");
            Comprobar(BahiaGuion.Objective() == objetivo, $"tras cargar el objetivo es el mismo: «{BahiaGuion.Objective()}»");
            Comprobar(guardado.checkpointId == "villa", "tras dar cuerda al reloj se retoma en la Piedra de la Villa");

            // De vuelta a la Puerta del Viento por donde la indica la Llamada, como quien acaba de retomar la partida.
            var ruta = FindAnyObjectByType<Llamada>().Camino(player.transform.position, BahiaMapa.Bajada_Puerto[0]);
            Comprobar(ruta.Count > 1, $"la Llamada indica el camino a la Puerta del Viento ({ruta.Count} puntos)");
            if (ruta.Count > 1)
                yield return Andar(ruta.GetRange(0, ruta.Count - 1), "Siguiendo la Llamada a la Puerta");
        }
    }
}
