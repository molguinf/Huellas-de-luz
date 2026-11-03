using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.CameraSystem
{
    /// <summary>
    /// Oculta y bloquea el cursor durante el juego. Esc lo libera y un clic izquierdo lo vuelve a bloquear.
    /// Provisional hasta que exista el menú de pausa (T-15.2).
    /// </summary>
    public class CursorLock : MonoBehaviour
    {
        [SerializeField] bool lockOnStart = true;

        void Start()
        {
            if (lockOnStart)
                SetLocked(true);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetLocked(false);
            else if (Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetLocked(true);
        }

        void OnDisable() => SetLocked(false);

        static void SetLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
