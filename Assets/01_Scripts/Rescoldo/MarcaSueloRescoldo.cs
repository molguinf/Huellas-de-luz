using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>Metadato de superficie para RegresoDeCeniza: las costras de A0 lo usan para no guardar huellas encima.</summary>
    public class MarcaSueloRescoldo : MonoBehaviour
    {
        [SerializeField] bool permiteHuella = true;
        public bool PermiteHuella { get => permiteHuella; set => permiteHuella = value; }
    }
}
