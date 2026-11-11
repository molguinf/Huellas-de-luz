using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Giro lento y continuo sobre un eje local, para los anillos que orbitan los hitos.</summary>
    public class SlowSpin : MonoBehaviour
    {
        [SerializeField] Vector3 axis = Vector3.up;
        [SerializeField] float degreesPerSecond = 6f;

        void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
