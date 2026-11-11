using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Sereno hace su ronda, aunque ya no queda nadie: mismas calles, mismo paso. Se para a mirar si te acercas.</summary>
    public class RondaAlma : MonoBehaviour
    {
        [SerializeField] Vector3[] puntos = null;
        [SerializeField] float velocidad = 1.1f;
        [SerializeField] float paraA = 3.2f;

        int i;
        Transform jugador;

        void Start()
        {
            jugador = GameObject.FindWithTag("Player").transform;
            transform.position = puntos[0];
        }

        void Update()
        {
            if ((jugador.position - transform.position).sqrMagnitude < paraA * paraA)
                return;
            Vector3 meta = puntos[i];
            Vector3 d = meta - transform.position;
            d.y = 0f;
            if (d.magnitude < 0.3f)
            {
                i = (i + 1) % puntos.Length;
                return;
            }
            transform.position = Vector3.MoveTowards(transform.position, meta, velocidad * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 3f);
        }
    }
}
