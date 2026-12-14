using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    public class PuntoSeguroCeniza : MonoBehaviour
    {
        [SerializeField] string id = "rescoldo.cp.ojo";
        [SerializeField] float radio = 3f;
        [SerializeField] RescoldoSesion sesion;
        public string Id => id;
        public Vector3 Posicion => transform.position;
        void Update()
        {
            if (sesion == null || !sesion.Lista || sesion.Progreso.Estado.puntoSeguro == id) return;
            if (sesion.Protagonista.IsGrounded && Vector3.Distance(sesion.Protagonista.transform.position, transform.position) < radio)
                sesion.Progreso.FijarPuntoSeguro(id);
        }
        public static PuntoSeguroCeniza Buscar(string identificador)
        {
            foreach (PuntoSeguroCeniza p in Object.FindObjectsByType<PuntoSeguroCeniza>()) if (p.Id == identificador) return p;
            return null;
        }
    }
}
