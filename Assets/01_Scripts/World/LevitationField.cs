using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Hace flotar un grupo de piezas decorativas sin colisión. Un solo componente para toda la isla.</summary>
    public class LevitationField : MonoBehaviour
    {
        [SerializeField] Transform[] items = null;
        [SerializeField] float amplitude = 0.7f;
        [SerializeField] float speed = 0.35f;
        [SerializeField] float spin = 5f;

        Vector3[] origins;

        void Awake()
        {
            origins = new Vector3[items.Length];
            for (int i = 0; i < items.Length; i++)
                origins[i] = items[i].position;
        }

        void Update()
        {
            float t = Time.time * speed;
            float turn = spin * Time.deltaTime;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].position = origins[i] + Vector3.up * (Mathf.Sin(t + i * 1.7f) * amplitude);
                items[i].Rotate(0f, i % 2 == 0 ? turn : -turn, 0f, Space.World);
            }
        }
    }
}
