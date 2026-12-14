using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Puerta de dos hojas de la escena (&lt;ID&gt;_HojaIzq / &lt;ID&gt;_HojaDer en Interactivos). Según el inventario, se abre
    /// girando la izquierda +100° y la derecha −100° en Y local; cada hoja lleva su colisión, que gira con ella.
    /// </summary>
    public class PuertaRuinas : MonoBehaviour
    {
        const float Tiempo = 2.6f;
        Transform izq, der;
        Quaternion baseIzq, baseDer;
        float abierta, meta;
        public string Id { get; private set; }
        public bool Abierta => meta >= 1f;
        public bool Completamente => abierta >= 1f;

        public static PuertaRuinas Crear(Transform padre, Transform interactivos, string id)
        {
            Transform i = interactivos.Find(id + "_HojaIzq"), d = interactivos.Find(id + "_HojaDer");
            if (i == null || d == null)
            {
                Debug.LogError("Ruinas: no se encuentran las hojas de " + id + " en " + interactivos.name);
                return null;
            }
            var go = new GameObject("Puerta_" + id);
            go.transform.SetParent(padre, false);
            var p = go.AddComponent<PuertaRuinas>();
            p.Id = id; p.izq = i; p.der = d;
            p.baseIzq = i.localRotation; p.baseDer = d.localRotation;
            return p;
        }

        public void Abrir(bool inmediato)
        {
            if (meta >= 1f) { if (inmediato) Poner(1f); return; }
            meta = 1f;
            if (inmediato) Poner(1f);
            else SonidosRuinas.Tocar("sello", 0.5f);
        }

        void Update()
        {
            if (abierta < meta) Poner(Mathf.MoveTowards(abierta, meta, Time.deltaTime / Tiempo));
        }

        void Poner(float k)
        {
            abierta = k;
            float a = 100f * Mathf.SmoothStep(0f, 1f, k);
            izq.localRotation = baseIzq * Quaternion.Euler(0f, a, 0f);
            der.localRotation = baseDer * Quaternion.Euler(0f, -a, 0f);
        }
    }
}
