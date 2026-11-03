using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.CameraSystem
{
    /// <summary>
    /// Oculta y bloquea el cursor durante el juego. Esc lo libera y un clic izquierdo lo vuelve a bloquear.
    /// Con «managed» activo, el bloqueo lo decide el menú de pausa mediante SetLocked.
    /// </summary>
    public class CursorLock : MonoBehaviour
    {
        [SerializeField] bool lockOnStart = true;
        [Tooltip("Activado cuando un menú de pausa gestiona el cursor.")]
        [SerializeField] bool managed = false;

        void Start()
        {
            if (lockOnStart)
                SetLocked(true);
        }

        void Update()
        {
            if (managed)
                return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetLocked(false);
            else if (Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetLocked(true);
        }

        void OnDisable() => SetLocked(false);

        public static void SetLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
