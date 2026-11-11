using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Activa una bandera cuando la protagonista llega a un sitio. Sirve para descubrir lugares y cerrar recorridos.</summary>
    public class ZonaBandera : MonoBehaviour
    {
        [SerializeField] string bandera = "";
        [SerializeField] string requiere = "";
        [SerializeField] float radio = 6f;
        [SerializeField] string aviso = "";

        Transform jugador;

        void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                jugador = p.transform;
        }

        void Update()
        {
            if (jugador == null || GameState.Has(bandera) || (!string.IsNullOrEmpty(requiere) && !GameState.Has(requiere)))
                return;
            if ((jugador.position - transform.position).sqrMagnitude > radio * radio)
                return;
            GameState.Set(bandera);
            if (!string.IsNullOrEmpty(aviso))
                FindAnyObjectByType<Interaction.GameHUD>()?.ShowBanner(aviso, 3.2f);
            enabled = false;
        }
    }
}
