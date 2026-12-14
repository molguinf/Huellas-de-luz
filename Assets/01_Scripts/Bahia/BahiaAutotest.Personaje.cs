using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HuellasDeLuz.Player;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Revisión en partida del personaje definitivo: Animator y avatar, altura, materiales URP, estados de
    /// Idle, Caminar, Correr y Saltar según el movimiento real, orientación hacia donde avanza y huesos de la ropa.
    /// </summary>
    public partial class BahiaAutotest
    {
        IEnumerator RevisarPersonaje()
        {
            Etapa("Protagonista");
            Animator anim = player.GetComponentInChildren<Animator>();
            var animador = player.GetComponent<AnimadorProtagonista>();
            Comprobar(anim != null && anim.avatar != null && anim.avatar.isHuman && anim.runtimeAnimatorController != null && !anim.applyRootMotion && animador != null,
                $"Animator con avatar humanoide ({anim?.avatar?.name}), controlador {anim?.runtimeAnimatorController?.name}, sin root motion");

            // Altura y materiales.
            Renderer[] mallas = player.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds caja = mallas[0].bounds;
            foreach (Renderer r in mallas)
                caja.Encapsulate(r.bounds);
            float alto = caja.max.y - player.transform.position.y;
            Comprobar(alto > 1.55f && alto < 1.85f, $"altura en el juego {alto:0.00} m (la de las almas y el controlador)");
            bool urp = mallas.SelectMany(r => r.sharedMaterials).All(m => m != null && m.shader.name == "Universal Render Pipeline/Lit"
                && m.GetTexture("_BaseMap") != null && m.GetTexture("_BumpMap") != null && m.GetTexture("_MetallicGlossMap") != null);
            Comprobar(urp, $"materiales URP Lit con color, normal y metálico/suavidad: {string.Join(", ", mallas.Select(r => r.name + "=" + string.Join("/", r.sharedMaterials.Select(m => m != null ? m.name : "FALTA"))))}");

            // Explanada de la plaza del reloj: llana y despejada.
            Vector3 sitio = new Vector3(318f, 88f, 250f);
            yield return Teletransporte(sitio);
            player.transform.rotation = Quaternion.LookRotation(Vector3.right);
            yield return new WaitForSeconds(1.5f);
            Comprobar(Estado(anim) == "Locomocion" && anim.GetFloat(AnimadorProtagonista.Velocidad) < 0.1f, $"quieta: estado {Estado(anim)}, velocidad {anim.GetFloat(AnimadorProtagonista.Velocidad):0.00}");
            yield return FotoJuego("personaje_idle");
            yield return Foto("personaje_frente", player.transform.position + player.transform.forward * 3.2f + Vector3.up * 1.3f, player.transform.position + Vector3.up * 0.9f, 40f);
            yield return Foto("personaje_espalda", player.transform.position - player.transform.forward * 3.2f + Vector3.up * 1.6f, player.transform.position + Vector3.up * 0.9f, 40f);

            // Huesos de la ropa: el movimiento secundario horneado debe llegar al juego.
            Transform falda = player.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Skirt_F_1");
            Quaternion falda0 = falda != null ? falda.localRotation : Quaternion.identity;
            float faldaMax = 0f;

            // Caminar, girar y correr, con la entrada simulada en dirección de mundo.
            IEnumerator Mover(Vector3 dir, bool correr, float segundos, List<float> desvios, List<float> velocidades)
            {
                player.AutomationMove = new Vector2(dir.x, dir.z);
                player.AutomationSprint = correr;
                float fin = Time.time + segundos;
                while (Time.time < fin)
                {
                    yield return null;
                    if (falda != null)
                        faldaMax = Mathf.Max(faldaMax, Quaternion.Angle(falda0, falda.localRotation));
                    Vector3 v = player.GetComponent<CharacterController>().velocity;
                    v.y = 0f;
                    if (v.magnitude > 1f && fin - Time.time < segundos - 0.6f)
                    {
                        desvios.Add(Vector3.Angle(player.transform.forward, v));
                        velocidades.Add(v.magnitude);
                    }
                }
            }
            var desv = new List<float>();
            var vel = new List<float>();
            yield return Mover(Vector3.forward, false, 2.4f, desv, vel);
            float vAndar = vel.Count > 0 ? vel.Average() : 0f;
            Comprobar(Estado(anim) == "Locomocion" && vAndar > 3.5f && vAndar < 4.5f, $"caminando: {vAndar:0.0} m/s, parámetro {anim.GetFloat(AnimadorProtagonista.Velocidad):0.0}, estado {Estado(anim)}");
            yield return FotoJuego("personaje_caminar");
            yield return Foto("personaje_caminar_lado", player.transform.position + player.transform.right * 3.4f + Vector3.up * 1.2f, player.transform.position + Vector3.up * 0.9f, 42f);
            Comprobar(desv.Count > 10 && desv.Max() < 8f, $"mira hacia donde camina: desvío máximo {(desv.Count > 0 ? desv.Max() : -1f):0.0}°");

            // Giro de 90°: lo que tarda en volver a mirar hacia donde va.
            player.AutomationMove = new Vector2(1f, 0f);
            float t0 = Time.time;
            while (Vector3.Angle(player.transform.forward, Vector3.right) > 5f && Time.time - t0 < 2f)
                yield return null;
            Comprobar(Time.time - t0 < 0.4f, $"al girar 90° se orienta en {Time.time - t0:0.00} s");

            desv.Clear();
            vel.Clear();
            yield return Mover(Vector3.right, true, 2.4f, desv, vel);
            float vCorrer = vel.Count > 0 ? vel.Average() : 0f;
            Comprobar(Estado(anim) == "Locomocion" && vCorrer > 6.3f && vCorrer < 7.5f && anim.GetFloat(AnimadorProtagonista.Velocidad) > 6f,
                $"corriendo: {vCorrer:0.0} m/s, parámetro {anim.GetFloat(AnimadorProtagonista.Velocidad):0.0}");
            Comprobar(desv.Count > 10 && desv.Max() < 8f, $"mira hacia donde corre: desvío máximo {(desv.Count > 0 ? desv.Max() : -1f):0.0}°");
            yield return FotoJuego("personaje_correr");
            yield return Foto("personaje_correr_lado", player.transform.position - player.transform.right * 3.4f + Vector3.up * 1.2f, player.transform.position + Vector3.up * 0.9f, 42f);
            Comprobar(falda == null || faldaMax > 2f, $"la falda se mueve con los clips: hasta {faldaMax:0.0}°");

            // Salto corriendo: vuelo, aterrizaje y vuelta a correr.
            var estados = new List<string>();
            player.AutomationJump();
            float s0 = Time.time;
            bool despego = false, aterrizo = false;
            int foto = 0;
            while (Time.time - s0 < 2.2f)
            {
                yield return null;
                string e = Estado(anim);
                if (estados.Count == 0 || estados[estados.Count - 1] != e)
                    estados.Add(e);
                despego |= e == "Aire";
                aterrizo |= despego && e == "Aterrizar";
                if (foto < 6 && Time.time - s0 > foto * 0.12f)
                {
                    foto++;
                    yield return Foto($"personaje_salto_{foto}", player.transform.position - player.transform.right * 3.8f + Vector3.up * 1.4f, player.transform.position + Vector3.up * 1f, 46f);
                }
            }
            Comprobar(despego && aterrizo && Estado(anim) == "Locomocion", $"salto: {string.Join(" → ", estados)}");

            // Parada: vuelve a Idle sin quedarse en otra pose.
            player.AutomationMove = Vector2.zero;
            player.AutomationSprint = false;
            yield return new WaitForSeconds(1.2f);
            Comprobar(Estado(anim) == "Locomocion" && anim.GetFloat(AnimadorProtagonista.Velocidad) < 0.2f, $"se detiene: velocidad {anim.GetFloat(AnimadorProtagonista.Velocidad):0.00}");

            // Salto en el sitio.
            estados.Clear();
            player.AutomationJump();
            s0 = Time.time;
            while (Time.time - s0 < 1.8f)
            {
                yield return null;
                string e = Estado(anim);
                if (estados.Count == 0 || estados[estados.Count - 1] != e)
                    estados.Add(e);
            }
            Comprobar(estados.Contains("Aire") && estados.Contains("Aterrizar") && Estado(anim) == "Locomocion", $"salto en el sitio: {string.Join(" → ", estados)}");
        }

        static string Estado(Animator a)
        {
            AnimatorStateInfo s = a.GetCurrentAnimatorStateInfo(0);
            foreach (string n in new[] { "Locomocion", "Aire", "Aterrizar" })
                if (s.IsName(n))
                    return n;
            return "?";
        }
    }
}
