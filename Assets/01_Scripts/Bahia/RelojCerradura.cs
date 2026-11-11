using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>La llave del reloj. Solo avanza: este reloj nunca ha sabido ir hacia atrás.</summary>
    public class RelojCerradura : Interactable
    {
        public override string Prompt => "Dar cuerda al reloj";

        public override void Interact(PlayerInteractor interactor)
        {
            AudioDirector.Sfx("muros", 0.9f);
            interactor.Hud.ShowDialogue("El reloj", new[]
            {
                "La llave gira hacia un solo lado. Algo muy grande, muy abajo, se pone en marcha.",
                "La aguja se mueve. Ya no es la hora en que se fue.",
            }, () => GameState.Set(BahiaIds.RelojMarcha));
        }
    }
}
