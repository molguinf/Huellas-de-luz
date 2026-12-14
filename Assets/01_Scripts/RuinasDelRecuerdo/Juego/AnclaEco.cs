using System;
using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Estela de eco (A0_ANCLA, A1_TRAMO_0n_ANCLA…): con E despierta su eco o le renueva el tiempo. Se activa siempre
    /// desde suelo firme (su PuntoInteraccion). Mientras su eco está despierto, el núcleo y el halo brillan más; cuando el
    /// eco queda restaurado, la estela se apaga del todo y deja de ofrecer interacción.
    /// </summary>
    public class AnclaEco : InteractuableRuinas
    {
        static readonly int Intensidad = Shader.PropertyToID("_Intensidad");
        static readonly int Fuerza = Shader.PropertyToID("_Fuerza");

        public EcoDelPasado Eco { get; private set; }
        public string Texto = "Recordar";
        /// <summary>Si devuelve un texto, la estela no responde y se muestra ese aviso (requisito narrativo).</summary>
        public Func<string> Bloqueo;
        public float Duracion = EcoDelPasado.DuracionReferencia;
        public bool SinLimite;
        public event Action<AnclaEco> Activada;

        Renderer[] luces = Array.Empty<Renderer>();
        Renderer halo;
        Light luz;
        float[] intensidadBase = Array.Empty<float>();
        float fuerzaHalo = 1f, luzBase = 1f, brillo;
        MaterialPropertyBlock bloque;

        public static AnclaEco Instalar(Transform ancla, EcoDelPasado eco, string texto)
        {
            var a = ancla.gameObject.AddComponent<AnclaEco>();
            a.Eco = eco;
            a.Texto = texto;
            a.PuntoInteraccion = ancla.Find("PuntoInteraccion");
            a.Objeto = ancla;
            a.Radio = 2.3f;
            a.Preparar();
            return a;
        }

        void Preparar()
        {
            bloque = new MaterialPropertyBlock();
            var lista = new System.Collections.Generic.List<Renderer>();
            foreach (string n in new[] { "Nucleo", "Simbolo" })
            {
                Transform t = transform.Find(n);
                if (t != null && t.TryGetComponent(out Renderer r)) lista.Add(r);
            }
            luces = lista.ToArray();
            intensidadBase = new float[luces.Length];
            for (int i = 0; i < luces.Length; i++)
                intensidadBase[i] = luces[i].sharedMaterial != null && luces[i].sharedMaterial.HasProperty(Intensidad) ? luces[i].sharedMaterial.GetFloat(Intensidad) : 3f;
            Transform h = transform.Find("Halo");
            if (h != null) halo = h.GetComponent<Renderer>();
            if (halo != null && halo.sharedMaterial != null && halo.sharedMaterial.HasProperty(Fuerza)) fuerzaHalo = halo.sharedMaterial.GetFloat(Fuerza);
            luz = GetComponentInChildren<Light>(true);
            if (luz != null) luzBase = luz.intensity;
        }

        public override string Indicacion => Eco.Recordado ? Texto + " otra vez" : Texto;
        public override bool Disponible(SesionRuinas sesion) => isActiveAndEnabled && Eco.Estado != EcoDelPasado.Fase.Restaurado;

        public override void Interactuar(SesionRuinas sesion)
        {
            string bloqueo = Bloqueo?.Invoke();
            if (!string.IsNullOrEmpty(bloqueo)) { sesion.Hud.Avisar(bloqueo); return; }
            Eco.Recordar(Duracion, SinLimite);
            brillo = 1f;
            Activada?.Invoke(this);
        }

        void Update()
        {
            // Encendida mientras su eco vive; apagada (pero visible) cuando ya está restaurado.
            float meta = Eco == null ? 0f : Eco.Estado == EcoDelPasado.Fase.Restaurado ? -0.6f : Eco.Recordado ? 0.8f : 0f;
            brillo = Mathf.MoveTowards(brillo, meta, Time.deltaTime * 1.5f);
            float k = 1f + brillo + (meta == 0f ? 0.12f * Mathf.Sin(Time.time * 2f) : 0f);
            for (int i = 0; i < luces.Length; i++)
            {
                if (luces[i] == null) continue;
                luces[i].GetPropertyBlock(bloque);
                bloque.SetFloat(Intensidad, intensidadBase[i] * Mathf.Max(0.25f, k));
                luces[i].SetPropertyBlock(bloque);
            }
            if (halo != null)
            {
                halo.GetPropertyBlock(bloque);
                bloque.SetFloat(Fuerza, fuerzaHalo * Mathf.Max(0.15f, k));
                halo.SetPropertyBlock(bloque);
            }
            if (luz != null) luz.intensity = luzBase * Mathf.Max(0.2f, k);
        }
    }
}
