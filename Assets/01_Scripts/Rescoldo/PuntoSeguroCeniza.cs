using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    public class PuntoSeguroCeniza : MonoBehaviour
    {
        [SerializeField] string id = "rescoldo.cp.ojo";
        [SerializeField] float radio = 3f;
        [SerializeField] RescoldoSesion sesion;
        public string Id => id;
        public void AsignarId(string identificador) => id = identificador;
        public Vector3 Posicion => transform.position;
        void Update()
        {
            if (sesion == null || !sesion.Lista || sesion.Progreso.Estado.puntoSeguro == id) return;
            if (id == "rescoldo.cp.ojo" && sesion.Progreso.Tiene(ContenidoRescoldo.A0)) return;
            if (sesion.Protagonista.IsGrounded && Vector3.Distance(sesion.Protagonista.transform.position, transform.position) < radio)
            {
                sesion.Progreso.FijarPuntoSeguro(id);
                HuellasDeLuz.Audio.AudioDirector.Sfx("checkpoint", 0.6f);
            }
        }
        public static PuntoSeguroCeniza Buscar(string identificador)
        {
            foreach (PuntoSeguroCeniza p in Object.FindObjectsByType<PuntoSeguroCeniza>()) if (p.Id == identificador) return p;
            return null;
        }
    }
}
