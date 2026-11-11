using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Eco: una figura translúcida repite un instante del pasado. Es la forma principal en que el mundo enseña sin palabras.
    /// Recorre su camino, se desvanece y vuelve a empezar. Varios ecos en fila forman a los peregrinos.
    /// </summary>
    public class EcoRecuerdo : MonoBehaviour
    {
        static readonly int Alfa = Shader.PropertyToID("_Alfa");

        [SerializeField] Vector3[] camino = null;
        [SerializeField] float velocidad = 2.2f;
        [SerializeField] float saltito = 0.5f;
        [SerializeField] float pausa = 2.5f;
        [SerializeField] float retraso = 0f;
        [SerializeField] float distanciaVisible = 90f;

        Renderer[] piezas;
        MaterialPropertyBlock bloque;
        Transform jugador;
        float avance, largo, espera;
        readonly List<float> tramos = new List<float>();

        void Start()
        {
            piezas = GetComponentsInChildren<Renderer>();
            bloque = new MaterialPropertyBlock();
            jugador = GameObject.FindWithTag("Player").transform;
            for (int i = 0; i + 1 < camino.Length; i++)
            {
                float d = Vector3.Distance(camino[i], camino[i + 1]);
                tramos.Add(d);
                largo += d;
            }
            espera = retraso;
        }

        void Update()
        {
            bool cerca = (jugador.position - transform.position).sqrMagnitude < distanciaVisible * distanciaVisible;
            foreach (Renderer r in piezas)
                r.enabled = cerca;
            if (!cerca)
                return;
            if (espera > 0f)
            {
                espera -= Time.deltaTime;
                Pintar(0f);
                return;
            }
            avance += velocidad * Time.deltaTime;
            if (avance >= largo)
            {
                avance = 0f;
                espera = pausa;
                return;
            }
            float resto = avance;
            for (int i = 0; i < tramos.Count; i++)
            {
                if (resto > tramos[i])
                {
                    resto -= tramos[i];
                    continue;
                }
                float k = resto / Mathf.Max(tramos[i], 0.01f);
                Vector3 p = Vector3.Lerp(camino[i], camino[i + 1], k);
                p.y += Mathf.Sin(k * Mathf.PI) * saltito;
                Vector3 d = camino[i + 1] - camino[i];
                d.y = 0f;
                transform.position = p;
                if (d.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6f);
                break;
            }
            float borde = Mathf.Min(avance, largo - avance) / 2.5f;
            Pintar(Mathf.Clamp01(borde) * 0.75f);
        }

        void Pintar(float alfa)
        {
            foreach (Renderer r in piezas)
            {
                r.GetPropertyBlock(bloque);
                bloque.SetFloat(Alfa, alfa);
                r.SetPropertyBlock(bloque);
            }
        }
    }
}
