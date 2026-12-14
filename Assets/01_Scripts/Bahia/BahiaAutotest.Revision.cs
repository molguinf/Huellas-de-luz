using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Revisión dentro de una partida real (-prueba revision): personajes apoyados en el suelo, recorrido del agua
    /// tramo a tramo con los partidores de verdad, y el árbol que brota. Hace fotos con la cámara del juego.
    /// </summary>
    public partial class BahiaAutotest
    {
        string dirFotos;

        IEnumerator Revision()
        {
            dirFotos = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(reportPath ?? "revision.txt")), "fotos");
            Directory.CreateDirectory(dirFotos);
            if (partes.Contains("protagonista")) yield return RevisarPersonaje();
            if (partes.Contains("personajes")) yield return RevisarPersonajes();
            if (partes.Contains("agua")) yield return RevisarAgua();
            if (partes.Contains("bancos")) yield return RevisarSinBancos();
            if (partes.Contains("campanas")) yield return RevisarCampanas();
            if (partes.Contains("descenso")) yield return RevisarDescenso();
            if (partes.Contains("interfaz")) yield return RevisarInterfaz();
        }

        // ------------------------------------------------------------------ Personajes

        IEnumerator RevisarPersonajes()
        {
            Etapa("Personajes");
            var almas = FindObjectsByType<SoulMotion>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(a => a.name).ToList();
            foreach (SoulMotion alma in almas)
            {
                GameObject go = alma.gameObject;
                bool activa = go.activeSelf;
                go.SetActive(true);
                (float hueco, string suelo, string[] dentro) = Apoyo(go);
                bool bien = Mathf.Abs(hueco) < 0.35f && dentro.Length == 0;
                string texto = $"{go.name} en {go.transform.position}: suelo «{suelo}» a {hueco:+0.00;-0.00} m de los pies{(dentro.Length > 0 ? "; atraviesa " + string.Join(", ", dentro) : "")}";
                if (go.name.Contains("guardian_inicio") || go.name.Contains("tadeo"))
                    Comprobar(bien, texto);
                else
                    Say((bien ? "  bien: " : "  AVISO: ") + texto);
                Vector3 p = go.transform.position;
                Vector3 f = go.transform.forward;
                f.y = 0f;
                f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
                var propios = new HashSet<Collider>(go.GetComponentsInChildren<Collider>(true));
                List<Collider> decorado = Temporales(p, 25f);
                Vector3 cerca = Despejado(p, f, 4.0f, 1.3f, propios), lejos = Despejado(p, (f + Vector3.Cross(Vector3.up, f) * 0.6f).normalized, 11f, 4f, propios);
                foreach (Collider c in decorado)
                    DestroyImmediate(c);
                yield return Foto(go.name + "_cerca", cerca, p + Vector3.up * 0.9f, 42f);
                yield return Foto(go.name + "_entorno", lejos, p + Vector3.up * 0.8f, 52f);
                go.SetActive(activa);
            }

            // Hablar con ellos, llegando a pie: si están metidos en algo, no se puede.
            yield return Teletransporte(BahiaMapa.Despertar);
            yield return Ir(BahiaMapa.Guardian_Inicio + new Vector3(1.6f, 0f, -1.6f), "Andando hasta el Guardián");
            yield return Pulsar("farol");
            Comprobar(Has(BahiaIds.GuardianInicio), "se habla con el Guardián en la playa");
            yield return Teletransporte(BahiaMapa.Paso[7]);
            yield return Ir(BahiaMapa.Tadeo + new Vector3(1.4f, 0f, -1.2f), "Andando hasta Tadeo");
            yield return Pulsar("caminante");
            Comprobar(Has(BahiaIds.TadeoMet), "se habla con Tadeo");
        }

        /// <summary>Distancia del pie al suelo y lo que atraviesa el cuerpo. Mide también contra la decoración sin colisión cercana.</summary>
        (float hueco, string suelo, string[] dentro) Apoyo(GameObject alma)
        {
            Vector3 p = alma.transform.position;
            List<Collider> temporales = Temporales(p, 8f);
            var propios = new HashSet<Collider>(alma.GetComponentsInChildren<Collider>(true));
            float hueco = 99f;
            string suelo = "ninguno";
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                if (propios.Contains(h.collider))
                    continue;
                hueco = p.y - h.point.y;
                suelo = h.collider.name;
                break;
            }
            string[] dentro = Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.45f, 0.3f, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => !propios.Contains(c) && c.GetComponentInParent<PlayerController>() == null).Select(c => c.name).Distinct().ToArray();
            foreach (Collider c in temporales)
                DestroyImmediate(c);
            return (hueco, suelo, dentro);
        }

        /// <summary>Un punto de vista desde el que se vea a la persona. Se acerca si no hay hueco (cuevas, terrazas).
        /// Se comprueba en los dos sentidos: un rayo no choca con la cara de atrás de una malla.</summary>
        static Vector3 Despejado(Vector3 p, Vector3 frente, float distancia, float alto, HashSet<Collider> propios)
        {
            Vector3 mira = p + Vector3.up * 1.0f;
            foreach (float f in new[] { 1f, 0.6f, 0.35f, 0.22f })
                foreach (float h in new[] { alto, alto * 0.5f + 0.6f })
                    for (int k = 0; k < 12; k++)
                    {
                        float giro = (k % 2 == 0 ? 1 : -1) * (k + 1) / 2 * 30f;
                        Vector3 desde = p + Quaternion.Euler(0f, giro, 0f) * frente * distancia * f + Vector3.up * Mathf.Max(h * f, 1.2f);
                        if (Libre(desde, mira, propios) && Libre(mira, desde, propios) && !Physics.CheckSphere(desde, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                            return desde;
                    }
            return p + frente * 1.5f + Vector3.up * 1.4f;
        }

        static bool Libre(Vector3 a, Vector3 b, HashSet<Collider> propios)
        {
            foreach (RaycastHit h in Physics.RaycastAll(a, b - a, Vector3.Distance(a, b), ~0, QueryTriggerInteraction.Ignore))
                if (!propios.Contains(h.collider) && h.collider.GetComponentInParent<PlayerController>() == null)
                    return false;
            return true;
        }

        /// <summary>Colisión provisional en la decoración cercana, para medir y encuadrar también contra lo que no se pisa.</summary>
        static List<Collider> Temporales(Vector3 p, float radio)
        {
            var temporales = new List<Collider>();
            foreach (MeshRenderer mr in FindObjectsByType<MeshRenderer>())
            {
                if (mr.GetComponent<Collider>() != null || mr.GetComponentInParent<SoulMotion>() != null || !mr.enabled)
                    continue;
                if (mr.sharedMaterial != null && mr.sharedMaterial.renderQueue >= 2500)
                    continue;
                if ((mr.bounds.ClosestPoint(p) - p).sqrMagnitude > radio * radio)
                    continue;
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null)
                    continue;
                var c = mr.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = mf.sharedMesh;
                temporales.Add(c);
            }
            Physics.SyncTransforms();
            return temporales;
        }

        // ------------------------------------------------------------------ Agua

        static readonly (string nombre, Vector3 desde, Vector3 hacia)[] VistasAgua =
        {
            ("01_Manantial_y_estanque", new Vector3(632f, 124f, 338f), new Vector3(648f, 119f, 356f)),
            ("02_Compuerta_y_bajada", new Vector3(628f, 121f, 340f), new Vector3(616f, 113f, 351f)),
            ("03_Rellano_P1", new Vector3(602f, 117f, 338f), new Vector3(612f, 112f, 349f)),
            ("04_Terrazas_P2_P3", new Vector3(548f, 114f, 309f), new Vector3(548f, 106f, 324f)),
            ("05_Poza_del_arbol", new Vector3(515f, 111f, 344f), new Vector3(505f, 107f, 353f)),
            ("06_Cano_al_acueducto", new Vector3(510f, 112f, 318f), new Vector3(521f, 104f, 297f)),
            ("07_Acueducto_y_tramo_caido", new Vector3(536f, 118f, 316f), new Vector3(552f, 98f, 282f)),
            ("08_Desague_P4", new Vector3(468f, 104f, 334f), new Vector3(484f, 84f, 319f)),
            ("09_Desague_P2", new Vector3(592f, 114f, 318f), new Vector3(579f, 98f, 296f)),
            ("10_Jardines_general", new Vector3(560f, 168f, 268f), new Vector3(566f, 106f, 336f)),
        };

        static readonly (string de, string a)[] Uniones =
        {
            ("Manantial", "Estanque"), ("Estanque", "Estanque_P1"), ("Estanque_P1", "P1_T1"), ("Estanque_P1", "P1_Arbol"),
            ("P1_T1", "P2_T2"), ("P1_T1", "P2_Desague"), ("P2_Desague", "Cascada_P2"), ("P2_T2", "P3_Arbol"), ("P2_T2", "P3_Acueducto"),
            ("P1_Arbol", "Poza_Arbol"), ("P3_Arbol", "Poza_Arbol"), ("Poza_Arbol", "Arbol_P4"), ("Arbol_P4", "P4_Acueducto"), ("Arbol_P4", "P4_Desague"),
            ("P4_Desague", "Cascada_P4"), ("P3_Acueducto", "Cano_Acueducto"), ("P4_Acueducto", "Cano_Acueducto"), ("Cano_Acueducto", "Acueducto"),
            ("Acueducto", "Cascada_Acueducto"),
        };

        IEnumerator RevisarAgua()
        {
            Etapa("Agua de los Jardines");
            var red = FindAnyObjectByType<RedDeAgua>();
            var arbol = FindAnyObjectByType<ArbolQueRevive>();
            yield return Teletransporte(BahiaMapa.Paseo_Jardines[3]);
            yield return new WaitForSeconds(1f);
            Comprobar(arbol != null && arbol.Progreso == 0f && Brotes(arbol) == 0, "el árbol empieza seco, sin hojas");
            Comprobar(Mathf.Abs(red.Nivel("Estanque") - 0.25f) < 0.02f, $"el estanque tiene poca agua antes de abrir la compuerta ({red.Nivel("Estanque"):0.00})");
            RevisarUniones(red);
            foreach (var v in VistasAgua)
                yield return Foto("agua_antes_" + v.nombre, v.desde, v.hacia, 55f);

            // Alba ya ha contado lo de Rocío (eso lo prueba la partida completa): los partidores se pueden girar.
            GameState.Set(BahiaIds.AlbaMet);
            GameState.Set(BahiaIds.AlbaRuta);
            GameState.Set("alba.cuenta");
            var p = red.Partidores;

            // 1. Directo al árbol: un hilo que no llena la poza.
            red.Recalcular();
            yield return Esperar(() => Has("agua.solo.arbol"), 60f, "el agua directa al árbol solo lo moja");
            Comprobar(red.Nivel("Estanque") > 0.98f, "el estanque se ha llenado");
            Comprobar(Mathf.Abs(red.Nivel(RedDeAgua.Poza) - 0.35f) < 0.05f, $"la poza apenas recibe agua ({red.Nivel(RedDeAgua.Poza):0.00})");
            Comprobar(arbol.Progreso == 0f, "con un hilo de agua el árbol sigue seco");
            yield return Foto("agua_1_hilo_al_arbol", VistasAgua[4].desde, VistasAgua[4].hacia, 55f);
            yield return Foto("agua_1_estanque_lleno", VistasAgua[0].desde, VistasAgua[0].hacia, 55f);

            // 2. Por las terrazas y al desagüe del segundo partidor.
            yield return Girar(p[0], BahiaMapa.Partidor_P1);
            yield return Esperar(() => red.Nivel("Cascada_P2") > 0.98f, 60f, "el desagüe del segundo partidor cae por el acantilado");
            yield return Foto("agua_2_desague_P2", VistasAgua[8].desde, VistasAgua[8].hacia, 55f);
            Comprobar(red.Nivel("P1_Arbol") < 0.02f, "el canal directo al árbol se vacía al cambiar el partidor");

            // 3. Directo al acueducto: llega, pero el árbol sigue seco.
            yield return Girar(p[1], BahiaMapa.Partidor_P2);
            yield return Esperar(() => Has("agua.solo.reloj"), 60f, "el agua directa al acueducto olvida el árbol");
            Comprobar(red.Nivel("Acueducto") > 0.98f && red.Nivel("Cascada_Acueducto") > 0.98f, "el agua corre por el acueducto y cae por el tramo caído");
            Comprobar(arbol.Progreso == 0f, "el árbol sigue seco");
            yield return Foto("agua_3_cano_al_acueducto", VistasAgua[5].desde, VistasAgua[5].hacia, 55f);
            yield return Foto("agua_3_acueducto", VistasAgua[6].desde, VistasAgua[6].hacia, 55f);

            // 4. Al árbol por el camino largo, pero el cuarto partidor la tira: la poza se llena y el árbol no revive.
            yield return Girar(p[2], BahiaMapa.Partidor_P3);
            yield return Esperar(() => red.Nivel("Cascada_P4") > 0.98f, 60f, "el desagüe del cuarto partidor cae por el acantilado");
            Comprobar(red.Nivel(RedDeAgua.Poza) > 0.98f && arbol.Progreso == 0f, "la poza se llena, pero el agua se pierde y el árbol no revive");
            Comprobar(red.Nivel("Acueducto") < 0.02f, "el acueducto se vacía");
            yield return Foto("agua_4_desague_P4", VistasAgua[7].desde, VistasAgua[7].hacia, 55f);

            // 5. La solución: el árbol brota mientras el agua sigue hacia el acueducto.
            yield return Ir(BahiaMapa.Partidor_P4 + new Vector3(1.4f, 0f, 0f), "Al cuarto partidor");
            yield return Girar(p[3], BahiaMapa.Partidor_P4);
            var progresos = new List<float>();
            var brotes = new List<int>();
            int foto = 0;
            float tope = Time.time + 90f;
            while ((!Has(BahiaIds.AguaLlega) || arbol.Progreso < 1f) && Time.time < tope)
            {
                if (arbol.Progreso > 0f && arbol.Progreso < 1f && foto < 6 && (progresos.Count == 0 || arbol.Progreso - progresos[progresos.Count - 1] > 0.14f))
                {
                    progresos.Add(arbol.Progreso);
                    brotes.Add(Brotes(arbol));
                    yield return Foto($"arbol_brota_{++foto}_{arbol.Progreso:0.00}", new Vector3(516f, 110f, 344f), new Vector3(505f, 110f, 356f), 50f);
                }
                yield return null;
            }
            yield return Escenas();
            Say($"  brotes por foto: {string.Join(", ", progresos.Select((v, i) => $"{v:0.00}→{brotes[i]} ramilletes"))}");
            Comprobar(Has(BahiaIds.AguaLlega), "el agua llega por el camino largo");
            Comprobar(progresos.Count >= 3 && brotes.Zip(brotes.Skip(1), (a, b) => b > a).All(x => x), "las hojas aparecen poco a poco, rama a rama");
            Comprobar(arbol.Progreso >= 1f && Brotes(arbol) == TotalBrotes(arbol), "el árbol termina con todas sus hojas");
            foreach (string t in new[] { "Estanque", "Estanque_P1", "P1_T1", "P2_T2", "P3_Arbol", RedDeAgua.Poza, "Arbol_P4", "P4_Acueducto", "Cano_Acueducto", "Acueducto", "Cascada_Acueducto" })
                if (red.Nivel(t) < 0.98f)
                    Fallo($"el tramo {t} no está lleno al final ({red.Nivel(t):0.00})");
            foreach (string t in new[] { "P1_Arbol", "P2_Desague", "Cascada_P2", "P4_Desague", "Cascada_P4", "P3_Acueducto" })
                if (red.Nivel(t) > 0.02f)
                    Fallo($"el tramo {t} sigue con agua al final ({red.Nivel(t):0.00})");
            yield return new WaitForSeconds(3f);
            foreach (var v in VistasAgua)
                yield return Foto("agua_final_" + v.nombre, v.desde, v.hacia, 55f);
        }

        IEnumerator Esperar(System.Func<bool> cond, float segundos, string que)
        {
            float tope = Time.time + segundos;
            while (!cond() && Time.time < tope)
                yield return null;
            Comprobar(cond(), que);
        }

        static int Brotes(ArbolQueRevive a) => a == null ? 0 : CampoBrotes(a).Count(t => t.gameObject.activeSelf);
        static int TotalBrotes(ArbolQueRevive a) => CampoBrotes(a).Length;

        static Transform[] CampoBrotes(ArbolQueRevive a)
        {
            var f = typeof(ArbolQueRevive).GetField("ramilletes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (Transform[])f.GetValue(a);
        }

        /// <summary>Cada tramo empieza donde acaba el anterior y el agua nunca sube.</summary>
        void RevisarUniones(RedDeAgua red)
        {
            foreach ((string de, string a) in Uniones)
            {
                Renderer r1 = de == "Manantial" ? GameObject.Find("Agua_Manantial")?.GetComponent<Renderer>() : red.Agua(de);
                Renderer r2 = red.Agua(a);
                if (r1 == null || r2 == null)
                {
                    Fallo($"falta el agua de {(r1 == null ? de : a)}");
                    continue;
                }
                (Vector3 fin, float radio1) = Extremo(r1, false);
                (Vector3 ini, float radio2) = Extremo(r2, true);
                float hueco = Plano(fin - ini) - radio1 - radio2;
                float sube = ini.y - fin.y;
                Comprobar(hueco < 1.0f && sube < 0.25f, $"{de} → {a}: hueco {Mathf.Max(hueco, 0f):0.00} m, el agua {(sube > 0f ? "sube" : "baja")} {Mathf.Abs(sube):0.00} m");
            }
        }

        /// <summary>Punto donde empieza o acaba una cinta de agua, o el centro y radio de un agua quieta.</summary>
        static (Vector3 punto, float radio) Extremo(Renderer r, bool inicio)
        {
            Mesh m = r.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] v = m.vertices;
            if (r.name == "Agua_Estanque" || r.name == "Agua_Poza_Arbol")
                return (r.transform.position, m.bounds.extents.x);
            Vector3 a = inicio ? (v[0] + v[1]) / 2f : (v[v.Length - 2] + v[v.Length - 1]) / 2f;
            return (r.transform.TransformPoint(a), 0f);
        }

        // ------------------------------------------------------------------ Fotos

        IEnumerator Foto(string nombre, Vector3 desde, Vector3 hacia, float fov)
        {
            yield return null;
            Camera cam = Camera.main;
            Transform t = cam.transform;
            Vector3 p0 = t.position;
            Quaternion r0 = t.rotation;
            float f0 = cam.fieldOfView;
            t.SetPositionAndRotation(desde, Quaternion.LookRotation(hacia - desde, Vector3.up));
            cam.fieldOfView = fov;
            if (MareaDeNubes.Instancia != null)
                MareaDeNubes.Instancia.transform.position = new Vector3(desde.x, 0f, desde.z);
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dirFotos, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Destroy(tex);
            rt.Release();
            Destroy(rt);
            t.SetPositionAndRotation(p0, r0);
            cam.fieldOfView = f0;
        }
    }
}
