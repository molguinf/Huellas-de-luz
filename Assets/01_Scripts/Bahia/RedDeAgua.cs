using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// El agua de Alba. Nace en el manantial, llena el estanque y sale por su compuerta; cuatro partidores deciden
    /// por dónde corre después, y el agua sigue los canales tallados en el suelo hasta su destino: la poza del árbol,
    /// el acueducto o los desagües del acantilado.
    /// El instinto falla dos veces a propósito: directo al árbol solo lo moja, y directo al acueducto olvida el árbol.
    /// La solución es el camino largo, por las terrazas que cuidaba Rocío.
    /// </summary>
    public class RedDeAgua : MonoBehaviour
    {
        [Serializable]
        public class Canal
        {
            public string nombre;
            public Renderer agua;
            [Tooltip("Nivel que tiene antes de que corra el agua (el estanque nunca se vacía del todo).")]
            public float minimo;
            [Tooltip("Si es mayor que cero, el agua sube esa altura al llenarse en vez de avanzar a lo largo (estanque y poza).")]
            public float subida;
            [Tooltip("Segundos en llenarse; 0 usa el tiempo común.")]
            public float tiempo;
            [HideInInspector] public float nivel;
            [HideInInspector] public float objetivo;
            [HideInInspector] public Vector3 reposo;
        }

        static readonly int Llenado = Shader.PropertyToID("_Llenado");
        public const string Poza = "Poza_Arbol";

        [SerializeField] Canal[] canales = null;
        [SerializeField] Partidor[] partidores = null;
        [SerializeField] float tiempoCanal = 2.2f;
        [SerializeField] GameHUD hud = null;

        MaterialPropertyBlock bloque;
        Coroutine corriendo;

        public bool Resuelto => GameState.Has(BahiaIds.AguaLlega);
        public IReadOnlyList<Partidor> Partidores => partidores;
        /// <summary>El recorrido elegido moja el árbol, las terrazas y el acueducto: la poza desborda hacia algo.</summary>
        public bool RutaCompleta { get; private set; }

        static readonly string[] Solucion =
            { "Estanque", "Estanque_P1", "P1_T1", "P2_T2", "P3_Arbol", Poza, "Arbol_P4", "P4_Acueducto", "Cano_Acueducto", "Acueducto", "Cascada_Acueducto" };

        void Awake()
        {
            bloque = new MaterialPropertyBlock();
            foreach (Canal c in canales)
            {
                if (c.agua != null)
                    c.reposo = c.agua.transform.localPosition;
                c.objetivo = c.nivel = c.minimo;
            }
        }

        void Start()
        {
            if (Resuelto)
            {
                foreach (Partidor p in partidores)
                    p.FijarSolucion();
                foreach (Canal c in canales)
                    c.objetivo = c.nivel = Array.IndexOf(Solucion, c.nombre) >= 0 ? 1f : c.minimo;
                RutaCompleta = true;
            }
            foreach (Canal c in canales)
                Pintar(c);
            if (!Resuelto && GameState.Has(BahiaIds.AlbaRuta))
                Recalcular();
        }

        void Pintar(Canal c)
        {
            if (c.agua == null)
                return;
            c.agua.enabled = c.nivel > 0.001f;
            c.agua.GetPropertyBlock(bloque);
            if (c.subida > 0f)
            {
                bloque.SetFloat(Llenado, 1f);
                c.agua.transform.localPosition = c.reposo + Vector3.up * (c.nivel - 1f) * c.subida;
            }
            else
                bloque.SetFloat(Llenado, c.nivel);
            c.agua.SetPropertyBlock(bloque);
        }

        Canal Buscar(string nombre) => Array.Find(canales, c => c.nombre == nombre);

        /// <summary>Superficie de agua de un tramo, para revisarla.</summary>
        public Renderer Agua(string nombre) => Buscar(nombre)?.agua;

        /// <summary>Nivel actual de un tramo (0 seco, 1 lleno).</summary>
        public float Nivel(string nombre)
        {
            Canal c = Buscar(nombre);
            return c != null ? c.nivel : 0f;
        }

        /// <summary>Sigue el agua desde el manantial. Devuelve los tramos por orden con el nivel que alcanzan, y si moja cada destino.</summary>
        public List<(string tramo, float nivel)> Trazar(out bool arbol, out bool terrazas, out bool acueducto)
        {
            var ruta = new List<(string, float)> { ("Estanque", 1f), ("Estanque_P1", 1f) };
            arbol = terrazas = acueducto = false;
            if (partidores[0].Salida == 0)
            {
                // Alba regaba así: un hilo de agua, que moja el árbol y no da para llenar la poza ni desbordarla.
                ruta.Add(("P1_Arbol", 1f));
                ruta.Add((Poza, 0.35f));
                arbol = true;
                return ruta;
            }
            ruta.Add(("P1_T1", 1f));
            if (partidores[1].Salida == 0)
            {
                ruta.Add(("P2_Desague", 1f));
                ruta.Add(("Cascada_P2", 1f));
                return ruta;
            }
            terrazas = true;
            ruta.Add(("P2_T2", 1f));
            if (partidores[2].Salida == 0)
            {
                ruta.Add(("P3_Acueducto", 1f));
                AlAcueducto(ruta);
                acueducto = true;
                return ruta;
            }
            ruta.Add(("P3_Arbol", 1f));
            ruta.Add((Poza, 1f));
            arbol = true;
            ruta.Add(("Arbol_P4", 1f));
            if (partidores[3].Salida == 0)
            {
                ruta.Add(("P4_Desague", 1f));
                ruta.Add(("Cascada_P4", 1f));
                return ruta;
            }
            ruta.Add(("P4_Acueducto", 1f));
            AlAcueducto(ruta);
            acueducto = true;
            return ruta;
        }

        static void AlAcueducto(List<(string, float)> ruta)
        {
            ruta.Add(("Cano_Acueducto", 1f));
            ruta.Add(("Acueducto", 1f));
            ruta.Add(("Cascada_Acueducto", 1f));
        }

        public void Recalcular()
        {
            if (Resuelto)
                return;
            if (corriendo != null)
                StopCoroutine(corriendo);
            corriendo = StartCoroutine(Correr());
        }

        IEnumerator Correr()
        {
            List<(string tramo, float nivel)> ruta = Trazar(out bool arbol, out bool terrazas, out bool acueducto);
            RutaCompleta = arbol && terrazas && acueducto;
            foreach (Canal c in canales)
                if (!ruta.Exists(r => r.tramo == c.nombre))
                    c.objetivo = c.minimo;
            AudioDirector.Sfx("muros", 0.3f);
            AudioDirector.Sfx("agua", 0.7f);
            foreach ((string tramo, float nivel) in ruta)
            {
                Canal c = Buscar(tramo);
                if (c == null)
                    continue;
                c.objetivo = nivel;
                while (c.nivel < nivel - 0.02f)
                    yield return null;
            }
            yield return new WaitForSeconds(0.8f);
            if (RutaCompleta)
            {
                GameState.Set(BahiaIds.AguaLlega);
                AudioDirector.Sfx("restauracion");
                hud.ShowBanner("El agua ha vuelto a los Jardines", 4f);
            }
            else if (arbol && !terrazas)
            {
                GameState.Set("agua.solo.arbol");
                hud.ShowToast("Un hilo de agua llega a la poza del árbol, y no da para llenarla. Las terrazas siguen secas.", 4.5f);
            }
            else if (acueducto && !arbol)
            {
                GameState.Set("agua.solo.reloj");
                hud.ShowToast("El agua se marcha por el acueducto. La poza del árbol sigue seca.", 4.5f);
            }
            else if (!acueducto)
            {
                hud.ShowToast("El agua se pierde por el desagüe y cae por el acantilado.", 3.5f);
            }
        }

        void Update()
        {
            foreach (Canal c in canales)
            {
                if (Mathf.Approximately(c.nivel, c.objetivo))
                    continue;
                float t = c.tiempo > 0f ? c.tiempo : tiempoCanal;
                c.nivel = Mathf.MoveTowards(c.nivel, c.objetivo, Time.deltaTime / t);
                Pintar(c);
            }
        }
    }
}
