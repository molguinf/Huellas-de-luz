using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Solo para la prueba visual de la Orilla: pasear y mirar el paisaje. WASD camina a ras de suelo y el ratón con el
    /// botón derecho mira alrededor. Shift va más deprisa. No sustituye al control de la protagonista.
    /// </summary>
    public class CamaraContemplar : MonoBehaviour
    {
        [SerializeField] float velocidad = 5f;
        [SerializeField] float sensibilidad = 0.12f;
        [SerializeField] float alturaOjos = 2.2f;

        float giro, cabeceo;

        void Start()
        {
            Vector3 e = transform.eulerAngles;
            giro = e.y;
            cabeceo = e.x > 180f ? e.x - 360f : e.x;
        }

        void Update()
        {
            Keyboard teclado = Keyboard.current;
            Mouse raton = Mouse.current;
            if (teclado == null || raton == null)
                return;
            if (raton.rightButton.isPressed)
            {
                Vector2 d = raton.delta.ReadValue() * sensibilidad * UI.GameSettings.MouseSensitivity;
                giro += d.x;
                cabeceo = Mathf.Clamp(cabeceo - d.y, -60f, 70f);
            }
            transform.rotation = Quaternion.Euler(cabeceo, giro, 0f);

            Vector3 avance = Quaternion.Euler(0f, giro, 0f) * Vector3.forward, lado = Quaternion.Euler(0f, giro, 0f) * Vector3.right;
            Vector3 paso = Vector3.zero;
            if (teclado.wKey.isPressed) paso += avance;
            if (teclado.sKey.isPressed) paso -= avance;
            if (teclado.dKey.isPressed) paso += lado;
            if (teclado.aKey.isPressed) paso -= lado;
            float rapidez = velocidad * (teclado.leftShiftKey.isPressed ? 4f : 1f);
            Vector3 p = transform.position + paso.normalized * rapidez * Time.deltaTime;
            if (Physics.Raycast(p + Vector3.up * 60f, Vector3.down, out RaycastHit suelo, 200f))
                p.y = Mathf.Lerp(p.y, suelo.point.y + alturaOjos, 8f * Time.deltaTime);
            transform.position = p;
        }
    }
}
