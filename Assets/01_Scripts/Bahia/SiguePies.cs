using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Bruma te sigue, pero no muy cerca. Se queda quieta si te detienes.</summary>
    public class SiguePies : MonoBehaviour
    {
        [SerializeField] string bandera = "";
        [SerializeField] string parar = "";
        [SerializeField] float distancia = 6f;
        [SerializeField] float velocidad = 6.5f;
        [SerializeField] float alturaSuelo = 0f;

        Transform jugador;

        void Start() => jugador = GameObject.FindWithTag("Player").transform;

        void Update()
        {
            if (!GameState.Has(bandera) || GameState.Has(parar))
                return;
            Vector3 d = jugador.position - transform.position;
            float plano = new Vector2(d.x, d.z).magnitude;
            if (plano > 60f)
            {
                transform.position = jugador.position - jugador.forward * distancia;
                return;
            }
            if (plano < distancia)
                return;
            Vector3 p = Vector3.MoveTowards(transform.position, jugador.position, velocidad * Time.deltaTime);
            p.y = Mathf.Lerp(transform.position.y, jugador.position.y + alturaSuelo, Time.deltaTime * 4f);
            transform.position = p;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z)), Time.deltaTime * 4f);
        }
    }
}
