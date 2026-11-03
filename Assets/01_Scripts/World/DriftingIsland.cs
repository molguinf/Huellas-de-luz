using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Isla Errante: su lugar depende de cuántas almas se han ayudado. Las posiciones están diseñadas y validadas
    /// a mano (siempre junto a un saliente alcanzable), y solo se mueve cuando el protagonista está lejos.
    /// </summary>
    public class DriftingIsland : MonoBehaviour
    {
        [SerializeField] Vector3[] positions = null;
        [SerializeField] string[] stageFlags = null;
        [SerializeField] float safeDistance = 30f;

        Transform player;
        int current = -1;

        void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                player = p.transform;
            Refresh(true);
        }

        void Update()
        {
            Refresh(false);
        }

        void Refresh(bool force)
        {
            int index = Mathf.Clamp(GameState.Count(stageFlags), 0, positions.Length - 1);
            if (index == current)
                return;
            bool playerAway = player == null || Vector3.Distance(player.position, transform.position) > safeDistance;
            if (!force && !playerAway)
                return;
            current = index;
            transform.position = positions[index];
        }
    }
}
