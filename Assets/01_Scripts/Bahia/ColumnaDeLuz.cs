using System.Collections;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>La luz sube por la grieta, y lleva consigo a quien entre en ella.</summary>
    public class ColumnaDeLuz : MonoBehaviour
    {
        [SerializeField] string requiere = "";
        [SerializeField] Vector3 destino = Vector3.zero;
        [SerializeField] float radio = 5f;
        [SerializeField] float duracion = 7f;
        [SerializeField] GameHUD hud = null;

        PlayerController jugador;
        PlayerInteractor interactor;
        bool subiendo;

        public bool Subiendo => subiendo;

        void Start()
        {
            jugador = FindAnyObjectByType<PlayerController>();
            interactor = jugador.GetComponent<PlayerInteractor>();
        }

        void Update()
        {
            if (subiendo || !GameState.Has(requiere))
                return;
            Vector3 d = jugador.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude < radio && jugador.transform.position.y < destino.y - 6f && jugador.transform.position.y > transform.position.y - 4f)
                StartCoroutine(Subir());
        }

        IEnumerator Subir()
        {
            subiendo = true;
            interactor.Suspended = true;
            Vector3 a = jugador.transform.position;
            Color oro = new Color(1f, 0.82f, 0.5f);
            StartCoroutine(hud.FadeTo(1f, duracion * 0.3f, oro));
            for (float t = 0f; t < duracion; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duracion);
                jugador.Teleport(Vector3.Lerp(a, destino, k), jugador.transform.rotation);
                yield return null;
            }
            jugador.Teleport(destino, jugador.transform.rotation);
            yield return new WaitForSeconds(0.4f);
            yield return hud.FadeTo(0f, 1.8f);
            interactor.Suspended = false;
            subiendo = false;
        }
    }
}
