using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Acertijo final en tres etapas (Docs/MUNDO_1_DISENO.md, §3): orientar tres espejos al hogar de cada alma,
    /// encender los braseros en el orden de la noche y apuntar el cuarto espejo a la Constelación de la Huella.
    /// El fallo apaga los braseros y explica el motivo sin dar la solución. Nada se bloquea.
    /// </summary>
    public class LighthouseRitual : MonoBehaviour
    {
        [Serializable]
        public class Landmark
        {
            public string name;
            public int step;
        }

        [Tooltip("Braseros en el orden correcto de la noche.")]
        [SerializeField] RitualBrazier[] correctOrder = null;
        [SerializeField] RitualMirror fourthMirror = null;
        [SerializeField] Landmark[] landmarks = null;
        [SerializeField] GameHUD hud = null;
        [SerializeField] Material particleMaterial = null;
        [SerializeField] Transform lensCenter = null;
        [SerializeField] float wrongHintAfter = 3;
        [SerializeField] string solvedBanner = "Las tres luces arden sobre el archipiélago";

        readonly List<RitualBrazier> lit = new List<RitualBrazier>();
        int failures;
        bool busy;

        internal bool EnBahia => gameObject.scene.name == BahiaGuion.Escena;
        internal bool EsHuella(RitualMirror mirror) => mirror == fourthMirror;
        public int Failures => failures;
        public bool BraziersUnlocked => !busy && !GameState.Has(Ids.RitoTres);

        void Start()
        {
            if (GameState.Has(Ids.RitoTres))
                ShowSolvedLights();
            if (EnBahia && FindAnyObjectByType<RitualLens>() is RitualLens accion)
                gameObject.AddComponent<IndicacionesFaro>().Preparar(correctOrder, fourthMirror, accion.transform.position);
        }

        public bool MirrorsUnlocked(RitualMirror mirror)
        {
            if (busy)
                return false;
            bool isFourth = mirror == fourthMirror;
            return isFourth ? GameState.Has(Ids.RitoTres) && !GameState.Has(Ids.FaroEncendido) : !GameState.Has(Ids.RitoTres) && lit.Count == 0;
        }

        public string DescribeStep(int step)
        {
            foreach (Landmark l in landmarks)
                if (l.step == step)
                    return l.name;
            return "la niebla";
        }

        public string DescribeSky(int step)
        {
            string[] names = { "norte", "noreste", "este", "sureste", "sur", "suroeste", "oeste", "noroeste" };
            return "el cielo del " + names[step];
        }

        public void OnMirrorTurned(RitualMirror mirror)
        {
            if (!EnBahia || !mirror.Aligned)
                return;
            AudioDirector.SfxTono("campana", 1.55f, 0.22f);
            LightBurst.Spawn(mirror.transform.position + Vector3.up * 1.5f, new Color(1f, 0.81f, 0.46f), particleMaterial,
                burstCount: 12, speed: 1.35f, size: 0.12f, lifetime: 0.46f);
            if (EsHuella(mirror))
                hud.ShowToast("La Huella está alineada. Acércate al pedestal iluminado para encender la lente.", 5f);
        }

        public void OnBrazierLit(RitualBrazier brazier)
        {
            if (busy || lit.Contains(brazier))
                return;
            lit.Add(brazier);
            brazier.SetLit(true);
            brazier.Mirror.SetStrength(1f);
            AudioDirector.Sfx("brasero");
            LightBurst.Spawn(brazier.transform.position + Vector3.up * 1.5f, new Color(1f, 0.7f, 0.35f), particleMaterial, burstCount: 26, speed: 1.6f, size: 0.2f, lifetime: 1f);

            if (lit.Count == correctOrder.Length)
                StartCoroutine(Evaluate());
        }

        IEnumerator Evaluate()
        {
            busy = true;
            yield return new WaitForSeconds(1.2f);

            string problem = FindProblem();
            if (problem == null)
            {
                AudioDirector.Sfx("restauracion");
                hud.ShowBanner(solvedBanner, 3f);
                GameState.Set(Ids.RitoTres);
                busy = false;
                yield break;
            }

            failures++;
            AudioDirector.Sfx("error");
            if (failures >= wrongHintAfter)
                problem += "\nRepasa tu Cuaderno: cada voz guarda una parte.";
            hud.ShowToast(problem, 4.5f);
            yield return new WaitForSeconds(1.4f);
            foreach (RitualBrazier b in correctOrder)
            {
                b.SetLit(false);
                b.Mirror.SetStrength(0.12f);
            }
            lit.Clear();
            busy = false;
        }

        /// <summary>Devuelve el motivo del fallo, o null si el rito es correcto. Primero la dirección y después el orden.</summary>
        string FindProblem()
        {
            foreach (RitualBrazier b in correctOrder)
                if (!b.Mirror.Aligned)
                    return $"La luz del {b.Mirror.DisplayName} se pierde. Ese espejo no mira al hogar de su alma.";
            for (int i = 0; i < correctOrder.Length; i++)
                if (lit[i] != correctOrder[i])
                    return EnBahia ? "Los espejos están bien orientados. Repite los braseros en el orden de la inscripción." :
                        "Las tres luces alcanzan su hogar, pero se apagan: la llama no ha seguido a la noche.";
            return null;
        }

        public void TryLightLens()
        {
            if (busy || !GameState.Has(Ids.RitoTres) || GameState.Has(Ids.FaroEncendido))
                return;
            if (!fourthMirror.Aligned)
            {
                failures++;
                AudioDirector.Sfx("error");
                hud.ShowToast(EnBahia ? "Primero apunta el espejo de la Huella hacia la constelación del este." :
                    "La lente tiembla, pero no prende. Esa luz busca algo que viste antes de saber dónde estabas.", 4.5f);
                return;
            }
            fourthMirror.SetStrength(1f);
            LightBurst.Spawn(lensCenter.position, new Color(1f, 0.9f, 0.65f), particleMaterial, burstCount: 200, speed: 10f, size: 0.5f, lifetime: 3f, radius: 2f);
            GameState.Set(Ids.FaroEncendido);
        }

        void ShowSolvedLights()
        {
            foreach (RitualBrazier b in correctOrder)
            {
                b.Mirror.SnapToSolution();
                b.Mirror.SetStrength(1f);
                b.SetLit(true);
            }
            if (GameState.Has(Ids.FaroEncendido))
            {
                fourthMirror.SnapToSolution();
                fourthMirror.SetStrength(1f);
            }
        }
    }
}
