using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Intro
{
    /// <summary>
    /// La caricia de la introducción: lo único que se añade a las animaciones de la protagonista (que sigue de pie con su
    /// Animator). Solo mueve un brazo, con IK de dos huesos, después del Animator: la mano baja hasta el lomo de la
    /// perrita, lo recorre desde el cuello hacia atrás apoyada en él, se levanta un poco y vuelve.
    /// Para que no lo atraviese, la altura de la mano sale de la superficie real del lomo (rayos contra la malla de la
    /// perrita, en cada fotograma, porque respira y se mueve), no de una medida fija.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public class CariciaIntro : MonoBehaviour
    {
        const float Grosor = 0.012f;     // holgura mínima entre la mano y el pelo
        const float Ciclo = 2.4f;        // una pasada y la vuelta
        const float Levante = 0.05f;     // cuánto se levanta la mano al volver

        Animator animator;
        Transform[] brazoD, brazoI;      // hombro (brazo), codo (antebrazo), mano
        Transform perrita;
        readonly List<MeshCollider> superficie = new List<MeshCollider>();
        float peso, objetivoPeso, fase;
        bool derecha;

        public bool Activa => objetivoPeso > 0f;
        /// <summary>Peso actual (0–1): las pruebas lo usan para saber si la mano está en el lomo.</summary>
        public float Peso => peso;
        /// <summary>Distancia (m) entre la palma y la superficie del lomo en el último fotograma en contacto.</summary>
        public float UltimaHolgura { get; private set; }

        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman) { enabled = false; return; }
            brazoD = Brazo(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            brazoI = Brazo(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
        }

        Transform[] Brazo(HumanBodyBones a, HumanBodyBones b, HumanBodyBones c)
        {
            Transform x = animator.GetBoneTransform(a), y = animator.GetBoneTransform(b), z = animator.GetBoneTransform(c);
            return x != null && y != null && z != null ? new[] { x, y, z } : null;
        }

        /// <summary>Empieza a acariciar a esta perrita (con la mano del lado en que está).</summary>
        public void Empezar(Transform perro)
        {
            if (!enabled) return;
            if (perrita != perro) Superficie(perro);
            perrita = perro;
            Vector3 punto = Centro();
            derecha = brazoI == null || (brazoD != null &&
                (brazoD[0].position - punto).sqrMagnitude <= (brazoI[0].position - punto).sqrMagnitude);
            fase = 0f;
            tramoListo = false;
            objetivoPeso = 1f;
        }

        public void Parar() => objetivoPeso = 0f;

        /// <summary>Colisionadores de malla (sin física, solo para los rayos) en el cuerpo y la cabeza de la perrita.</summary>
        void Superficie(Transform perro)
        {
            foreach (MeshCollider c in superficie)
                if (c != null) Destroy(c);
            superficie.Clear();
            foreach (MeshFilter f in perro.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || f.name.StartsWith("Pata") || f.name.StartsWith("Cola")) continue;
                var c = f.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = f.sharedMesh;
                c.convex = false;
                superficie.Add(c);
            }
        }

        Renderer cuerpoRender;

        /// <summary>Centro del cuerpo (sin cabeza ni patas).</summary>
        Vector3 Centro()
        {
            if (cuerpoRender == null || !cuerpoRender.transform.IsChildOf(perrita))
            {
                Transform c = perrita.Find("Cuerpo") ?? FindDeep(perrita, "Cuerpo");
                cuerpoRender = c != null ? c.GetComponent<Renderer>() : perrita.GetComponentInChildren<Renderer>();
            }
            return cuerpoRender != null ? cuerpoRender.bounds.center : perrita.position;
        }

        static Transform FindDeep(Transform t, string n)
        {
            foreach (Transform h in t.GetComponentsInChildren<Transform>(true))
                if (h.name == n) return h;
            return null;
        }

        /// <summary>Altura de la superficie del lomo bajo el punto (x, z); NaN si allí no hay perrita.</summary>
        float Altura(Vector3 p)
        {
            var rayo = new Ray(new Vector3(p.x, p.y + 1.5f, p.z), Vector3.down);
            float mejor = float.NaN;
            foreach (MeshCollider c in superficie)
                if (c != null && c.Raycast(rayo, out RaycastHit h, 3f) && (float.IsNaN(mejor) || h.point.y > mejor))
                    mejor = h.point.y;
            return mejor;
        }

        // Tramo de la caricia, en el espacio de la perrita (se elige al empezar: la parte de cabeza, cuello y lomo que
        // la mano alcanza de verdad sin que el brazo se estire del todo ni la mano entre en la falda).
        Vector3 tramoA, tramoB;
        bool tramoListo;

        void LateUpdate()
        {
            peso = Mathf.MoveTowards(peso, objetivoPeso, Time.deltaTime / 0.8f);
            if (peso <= 0f || perrita == null) { tramoListo = peso > 0f && tramoListo; return; }
            Transform[] brazo = derecha ? brazoD : brazoI;
            if (brazo == null) return;
            Physics.SyncTransforms();

            Transform hombro = brazo[0], codo = brazo[1], mano = brazo[2];
            float alcance = ((codo.position - hombro.position).magnitude + (mano.position - codo.position).magnitude) * 0.94f;
            float largoMano = Largo(mano, derecha ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
            if (!tramoListo && !ElegirTramo(hombro.position, alcance, largoMano))
            {
                objetivoPeso = peso = 0f;
                Debug.LogWarning("CARICIA la perrita está fuera del alcance del brazo; no se acaricia");
                return;
            }

            Vector3 manoAnimada = mano.position;
            Vector3 a = perrita.TransformPoint(tramoA), b = perrita.TransformPoint(tramoB);

            fase += Time.deltaTime / Ciclo;
            float f = fase % 1f;
            float u, alto;
            if (f < 0.6f) { u = Mathf.SmoothStep(0f, 1f, f / 0.6f); alto = 0f; }                    // pasada, apoyada
            else { float g = (f - 0.6f) / 0.4f; u = 1f - Mathf.SmoothStep(0f, 1f, g); alto = Mathf.Sin(g * Mathf.PI) * Levante; }

            Vector3 dedos = Dedos(a, b);
            Vector3 palma = Vector3.Lerp(a, b, u);
            Vector3 objetivo = Muneca(palma, dedos, largoMano, out float suelo) + Vector3.up * alto;
            UltimaHolgura = objetivo.y - alto - suelo;

            // Al entrar y salir, la mano sube por encima del lomo antes de posarse (nunca lo cruza).
            float w = Mathf.SmoothStep(0f, 1f, peso);
            Vector3 destino = Vector3.Lerp(manoAnimada, objetivo, w) + Vector3.up * Mathf.Sin(w * Mathf.PI) * 0.1f;
            Vector3 fuera = Vector3.ProjectOnPlane(hombro.position - transform.position, Vector3.up).normalized;
            Vector3 polo = hombro.position + fuera * 0.3f - Vector3.up * 0.3f - transform.forward * 0.1f;
            DosHuesos(hombro, codo, mano, destino, polo);

            // La mano conserva su postura natural respecto al antebrazo (nada de girar la muñeca). Su punto más bajo
            // (muñeca, nudillos o punta de los dedos) se apoya en el pelo: si se hunde, el brazo sube; si flota, baja.
            // Al volver de cada pasada queda «alto» por encima, a propósito.
            HumanBodyBones medio = derecha ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal;
            for (int i = 0; i < 3; i++)
            {
                float hueco = Hueco(mano, medio);
                if (float.IsNaN(hueco)) break;
                float ajuste = (alto - hueco) * w;
                if (Mathf.Abs(ajuste) < 0.002f) break;
                destino += Vector3.up * ajuste;
                DosHuesos(hombro, codo, mano, destino, polo);
            }
        }

        /// <summary>Distancia (m) del punto de la mano más cercano al pelo, menos la holgura (negativa si se hunde);
        /// NaN si no hay perrita debajo de la mano.</summary>
        float Hueco(Transform mano, HumanBodyBones medio)
        {
            Transform m = animator.GetBoneTransform(medio);
            Vector3 nudillo = m != null ? m.position : mano.position + (mano.position - mano.parent.position).normalized * 0.05f;
            Vector3 punta = nudillo + (nudillo - mano.position) * 0.6f;
            float menor = float.NaN;
            foreach (Vector3 q in new[] { mano.position, nudillo, punta })
            {
                float h = Altura(q);
                if (float.IsNaN(h)) continue;
                float g = q.y - (h + Grosor);
                if (float.IsNaN(menor) || g < menor) menor = g;
            }
            return menor;
        }

        /// <summary>Dedos en el sentido de la pasada (alejándose de ella), un poco hacia abajo para seguir la curva.</summary>
        Vector3 Dedos(Vector3 a, Vector3 b)
        {
            Vector3 d = Vector3.ProjectOnPlane(b - a, Vector3.up);
            if (d.sqrMagnitude < 1e-5f) d = Vector3.ProjectOnPlane(perrita.position - transform.position, Vector3.up);
            d.Normalize();
            return Quaternion.AngleAxis(15f, Vector3.Cross(Vector3.up, d)) * d;
        }

        /// <summary>Dónde va el hueso de la mano para que la palma descanse sobre la superficie (sin hundirse).</summary>
        Vector3 Muneca(Vector3 palma, Vector3 dedos, float largoMano, out float suelo)
        {
            Vector3 muneca = palma - dedos * largoMano * 0.5f;
            suelo = float.NegativeInfinity;
            foreach (Vector3 q in new[] { palma, muneca, palma + dedos * largoMano * 0.5f })
            {
                float h = Altura(q);
                if (!float.IsNaN(h)) suelo = Mathf.Max(suelo, h);
            }
            if (float.IsNegativeInfinity(suelo)) suelo = palma.y;
            return new Vector3(muneca.x, suelo + Grosor + (muneca.y - palma.y), muneca.z);
        }

        /// <summary>
        /// Recorre la línea de la cabeza al centro del cuerpo y se queda con el trozo (hasta 14 cm) que la muñeca
        /// alcanza y que queda fuera de la falda. Falso si no hay ninguno.
        /// </summary>
        bool ElegirTramo(Vector3 hombro, float alcance, float largoMano)
        {
            Transform cab = FindDeep(perrita, "Cabeza");
            Renderer rc = cab != null ? cab.GetComponent<Renderer>() : null;
            Vector3 cuerpo = Centro();
            Vector3 cabeza = rc != null ? rc.bounds.center : cuerpo + perrita.forward * 0.2f;
            Vector3 ella = transform.position;
            const int N = 16;
            int primero = -1, ultimo = -1;
            var puntos = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                Vector3 p = Vector3.Lerp(cabeza, cuerpo, i / (float)(N - 1));
                float h = Altura(p);
                if (float.IsNaN(h)) continue;
                p.y = h;
                puntos[i] = p;
                Vector3 dedos = Vector3.ProjectOnPlane(p - ella, Vector3.up).normalized;
                Vector3 m = Muneca(p, dedos, largoMano, out _);
                bool alcanza = (m - hombro).magnitude <= alcance;
                bool fueraDeFalda = Vector3.ProjectOnPlane(p - ella, Vector3.up).magnitude >= 0.27f;
                if (alcanza && fueraDeFalda)
                {
                    if (primero < 0) primero = i;
                    if (ultimo == i - 1 || ultimo < 0) ultimo = i;
                }
            }
            if (primero < 0) return false;
            Vector3 a = puntos[primero], b = puntos[ultimo];
            // Empieza en lo más cercano a ella y se aleja como mucho 14 cm.
            if (Vector3.ProjectOnPlane(b - ella, Vector3.up).sqrMagnitude < Vector3.ProjectOnPlane(a - ella, Vector3.up).sqrMagnitude)
                (a, b) = (b, a);
            if ((b - a).magnitude > 0.14f) b = a + (b - a).normalized * 0.14f;
            if ((b - a).magnitude < 0.03f) b = a + Vector3.ProjectOnPlane(a - ella, Vector3.up).normalized * 0.03f;
            tramoA = perrita.InverseTransformPoint(a);
            tramoB = perrita.InverseTransformPoint(b);
            tramoListo = true;
            Debug.Log($"CARICIA tramo de {(b - a).magnitude:0.00} m, a {Vector3.ProjectOnPlane(a - ella, Vector3.up).magnitude:0.00} m de ella");
            return true;
        }

        float Largo(Transform mano, HumanBodyBones medio)
        {
            Transform m = animator.GetBoneTransform(medio);
            return m != null ? Mathf.Clamp((m.position - mano.position).magnitude * 1.6f, 0.06f, 0.2f) : 0.1f;
        }

        /// <summary>IK analítico de dos huesos, con el codo hacia el polo.</summary>
        static void DosHuesos(Transform a, Transform b, Transform c, Vector3 objetivo, Vector3 polo)
        {
            float la = (b.position - a.position).magnitude, lb = (c.position - b.position).magnitude;
            Vector3 pa = a.position, hacia = objetivo - pa;
            float d = Mathf.Clamp(hacia.magnitude, Mathf.Abs(la - lb) + 1e-3f, (la + lb) * 0.999f);
            Vector3 dir = hacia.normalized;
            float cos = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
            float ang = Mathf.Acos(cos);
            Vector3 plano = Vector3.ProjectOnPlane(polo - pa, dir);
            plano = plano.sqrMagnitude > 1e-6f ? plano.normalized : Vector3.ProjectOnPlane(Vector3.down, dir).normalized;
            Vector3 codo = pa + (dir * Mathf.Cos(ang) + plano * Mathf.Sin(ang)) * la;
            a.rotation = Quaternion.FromToRotation(b.position - pa, codo - pa) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, pa + dir * d - b.position) * b.rotation;
        }
    }
}
