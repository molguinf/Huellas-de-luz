using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>Base optativa: una bandera estable restaura geometría sin repetir el evento narrativo al cargar.</summary>
    public class TransformacionRescoldo : MonoBehaviour
    {
        [SerializeField] ProgresoRescoldo progreso;
        [SerializeField] string bandera;
        [SerializeField] GameObject[] antes = new GameObject[0], despues = new GameObject[0];
        [SerializeField] Transform pieza;
        [SerializeField] Vector3 posicionInicial, posicionFinal;
        [SerializeField] float segundos = 1.5f;
        [SerializeField] UnityEvent alTerminar = new UnityEvent();
        Coroutine animacion;
        public UnityEvent AlTerminar => alTerminar;
        public void Configurar(ProgresoRescoldo estado, string id, Transform objeto, Vector3 desde, Vector3 hasta)
        {
            Desuscribir();
            progreso = estado; bandera = id; pieza = objeto; posicionInicial = desde; posicionFinal = hasta;
            Suscribir(); Aplicar();
        }
        void OnEnable() { Suscribir(); Aplicar(); }
        void OnDisable() { Desuscribir(); if (animacion != null) StopCoroutine(animacion); }
        void Suscribir() { if (progreso != null) { progreso.Cambio -= Cambio; progreso.Restaurado -= Aplicar; progreso.Cambio += Cambio; progreso.Restaurado += Aplicar; } }
        void Desuscribir() { if (progreso != null) { progreso.Cambio -= Cambio; progreso.Restaurado -= Aplicar; } }
        void Visual(bool final)
        {
            foreach (GameObject g in antes) if (g != null) g.SetActive(!final);
            foreach (GameObject g in despues) if (g != null) g.SetActive(final);
        }
        public void Aplicar()
        {
            if (animacion != null) StopCoroutine(animacion);
            animacion = null;
            bool final = progreso != null && progreso.Tiene(bandera);
            Visual(final);
            if (pieza != null) pieza.localPosition = final ? posicionFinal : posicionInicial;
        }
        void Cambio(string id)
        {
            if (id != bandera || !progreso.Tiene(bandera)) return;
            if (animacion != null) StopCoroutine(animacion);
            animacion = StartCoroutine(Animar());
        }
        IEnumerator Animar()
        {
            Vector3 desde = pieza != null ? pieza.localPosition : Vector3.zero;
            for (float t = 0; t < segundos; t += Time.deltaTime)
            {
                if (pieza != null) pieza.localPosition = Vector3.Lerp(desde, posicionFinal, Mathf.SmoothStep(0, 1, t / segundos));
                yield return null;
            }
            if (pieza != null) pieza.localPosition = posicionFinal;
            Visual(true);
            animacion = null;
            alTerminar.Invoke();
        }
    }
}
