using System.Collections;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Reacción del mundo a una bandera. Si la bandera ya estaba activa al cargar se aplica el estado final
    /// sin animación; si se activa durante la partida se reproduce la transformación una sola vez.
    /// </summary>
    public abstract class FlagReaction : MonoBehaviour
    {
        [SerializeField] protected string flag = "";

        protected bool Triggered { get; private set; }

        protected virtual void Awake()
        {
            ApplyInitial();
        }

        protected virtual void Start()
        {
            if (GameState.Has(flag))
            {
                Triggered = true;
                ApplyFinal();
            }
            else
            {
                GameState.FlagSet += OnFlagSet;
            }
        }

        protected virtual void OnDestroy() => GameState.FlagSet -= OnFlagSet;

        void OnFlagSet(string id)
        {
            if (id != flag || Triggered)
                return;
            Triggered = true;
            GameState.FlagSet -= OnFlagSet;
            Play();
        }

        protected virtual void ApplyInitial() { }
        protected abstract void ApplyFinal();
        protected virtual void Play() => ApplyFinal();
    }
}
