using HuellasDeLuz.Bahia;
using HuellasDeLuz.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>El descenso al puerto en el viento: estelas en los pies, ráfagas que pasan y el sonido del aire.</summary>
    public static partial class BahiaBuilder
    {
        static void Descenso()
        {
            Transform p = player.transform;
            var estelas = new[] { Estela(p, "LeftFoot"), Estela(p, "RightFoot") };

            // Ráfagas: trazos finos que vienen de delante y pasan junto a ella. Viajan con la protagonista.
            var go = new GameObject("Viento_Rafagas");
            go.transform.SetParent(p, false);
            go.transform.localPosition = new Vector3(0f, 1.2f, 7f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
            main.startColor = new Color(0.8f, 0.88f, 1f, 0.45f);
            main.maxParticles = 220;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7f, 3.5f, 1f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            vel.z = new ParticleSystem.MinMaxCurve(-26f, -18f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.09f;
            r.lengthScale = 2f;
            r.sharedMaterial = matParticula;
            r.shadowCastingMode = ShadowCastingMode.Off;

            var sonido = new GameObject("Viento_Sonido").AddComponent<AudioSource>();
            sonido.transform.SetParent(p, false);
            sonido.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/Amb_Viento.ogg");
            sonido.loop = true;
            sonido.playOnAwake = false;
            sonido.volume = 0f;
            sonido.spatialBlend = 0f;

            // Polvo de luz que levantan los pies al deslizarse, como nieve.
            var polvoGo = new GameObject("Descenso_Polvo");
            polvoGo.transform.SetParent(p, false);
            polvoGo.transform.localPosition = new Vector3(0f, 0.08f, -0.2f);
            var polvo = polvoGo.AddComponent<ParticleSystem>();
            polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pm = polvo.main;
            pm.loop = true;
            pm.playOnAwake = false;
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            pm.startColor = new Color(0.88f, 0.92f, 1f, 0.8f);
            pm.gravityModifier = 0.15f;
            pm.maxParticles = 300;
            var pe = polvo.emission;
            pe.rateOverTime = 0f;
            var psh = polvo.shape;
            psh.shapeType = ParticleSystemShapeType.Cone;
            psh.angle = 35f;
            psh.radius = 0.35f;
            polvoGo.transform.localRotation = Quaternion.Euler(-150f, 0f, 0f);
            var pcol = polvo.colorOverLifetime;
            pcol.enabled = true;
            var pg = new Gradient();
            pg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.75f, 0.85f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            pcol.color = pg;
            var ppr = polvoGo.GetComponent<ParticleSystemRenderer>();
            ppr.sharedMaterial = matParticula;
            ppr.shadowCastingMode = ShadowCastingMode.Off;

            // Cámara propia del descenso: se mueve por código, con prioridad sobre la de juego.
            var camGo = new GameObject("CM Descenso");
            camGo.transform.SetParent(systems, false);
            var cam = camGo.AddComponent<CinemachineCamera>();
            cam.Priority = 60;
            LensSettings lens = cam.Lens;
            lens.FieldOfView = 52f;
            lens.NearClipPlane = 0.2f;
            lens.FarClipPlane = 6000f;
            cam.Lens = lens;
            camGo.SetActive(false);

            Transform t = Node("Descenso_del_Viento", BahiaMapa.Bajada_Puerto[0]);
            var descenso = t.gameObject.AddComponent<DescensoDelViento>();
            Set(descenso, ("ruta", BahiaMapa.Bajada_Puerto), ("player", player), ("interactor", interactor), ("postura", player.GetComponent<PosturaDeDescenso>()),
                ("estelas", estelas), ("viento", ps), ("polvo", polvo), ("sonido", sonido), ("particulas", matParticula), ("camara", cam), ("hud", hud));
            PuertaDelViento(descenso, BahiaMapa.Bajada_Puerto);
        }

        static TrailRenderer Estela(Transform p, string hueso)
        {
            Transform pie = null;
            foreach (Transform b in p.GetComponentsInChildren<Transform>())
                if (b.name == hueso)
                    pie = b;
            var go = new GameObject("Estela_" + hueso);
            go.transform.SetParent(pie != null ? pie : p, false);
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = matHilo;
            tr.time = 0.9f;
            tr.minVertexDistance = 0.15f;
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.16f), new Keyframe(1f, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.85f, 0.92f, 1f), 0f), new GradientColorKey(new Color(0.55f, 0.7f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.emitting = false;
            tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.receiveShadows = false;
            return tr;
        }
    }
}
