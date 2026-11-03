using HuellasDeLuz.Audio;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Interaction
{
    /// <summary>Personaje con el que se habla: elige la rama del guion según el estado y activa sus banderas al terminar.</summary>
    public class TalkingSoul : Interactable
    {
        [SerializeField] string speakerKey = "";

        Speaker speaker;

        Speaker Data => speaker ??= Mundo1Guion.Speakers[speakerKey];

        public override string Prompt => Data.Prompt;

        public override void Interact(PlayerInteractor interactor)
        {
            Branch branch = Data.Pick();
            if (branch == null || interactor.Hud == null)
                return;
            AudioDirector.Sfx("voz");
            interactor.Hud.ShowDialogue(Data.Name, branch.Lines, () =>
            {
                if (branch.SetFlags == null)
                    return;
                foreach (string flag in branch.SetFlags)
                    GameState.Set(flag);
            });
        }
    }
}
