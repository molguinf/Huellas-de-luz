using System;
using System.Collections.Generic;
using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Mecánica central «Ecos del Pasado» para un elemento con sus tres variantes de escena (mismo pivote):
    /// &lt;ID&gt;_Presente (ruina), &lt;ID&gt;_Eco (reconstrucción espectral, con su hijo «Colision») y &lt;ID&gt;_Restaurado.
    ///
    /// Fases: Presente → Apareciendo → Activo → (Sosteniendo) → Desvaneciendo → Presente, o → Restaurado (permanente).
    /// Reglas del documento maestro (§05):
    ///  · eco temporal de referencia 25 s, aviso visual y sonoro a 8 s del final;
    ///  · si la protagonista está encima al expirar, el eco la sigue sosteniendo hasta que pisa suelo que no es eco;
    ///  · reactivar no tiene penalización: renueva el tiempo;
    ///  · la colisión solo existe mientras el eco se ve sólido (desde el 35 % de la aparición);
    ///  · la restauración es permanente y la guarda el acertijo, no este componente.
    /// Lo usan A0 (arcada), A1 (tres tramos) y, más adelante, A3 (canales, sin temporizador) y A5 (escalera).
    /// </summary>
    public class EcoDelPasado : MonoBehaviour
    {
        public enum Fase { Presente, Apareciendo, Activo, Sosteniendo, Desvaneciendo, Restaurado }

        public const float DuracionReferencia = 25f;
        public const float AvisoFinal = 8f;
        const float TiempoAparicion = 1.4f, TiempoDesvanecer = 0.9f, UmbralSolido = 0.35f;
        static readonly int Aparicion = Shader.PropertyToID("_Aparicion");
        static readonly List<EcoDelPasado> todos = new List<EcoDelPasado>();

        public string Id { get; private set; }
        public string Nombre { get; private set; }
        public Fase Estado { get; private set; } = Fase.Presente;
        public GameObject Presente { get; private set; }
        public GameObject Eco { get; private set; }
        public GameObject Restaurado { get; private set; }
        public float Restante { get; private set; }
        public float Duracion { get; private set; } = DuracionReferencia;
        public bool SinLimite { get; private set; }
        /// <summary>Se puede pisar: eco materializado (o sosteniendo) o restaurado.</summary>
        public bool Solido => Estado == Fase.Restaurado || ((Estado == Fase.Apareciendo || Estado == Fase.Activo || Estado == Fase.Sosteniendo) && aparicion >= UmbralSolido);
        public bool Recordado => Estado == Fase.Apareciendo || Estado == Fase.Activo || Estado == Fase.Sosteniendo;
        public bool EnAviso => Recordado && !SinLimite && Restante <= AvisoFinal;
        public float Fraccion => SinLimite ? 1f : Mathf.Clamp01(Restante / Duracion);
        public int VecesRecordado { get; private set; }
        public int Sostenimientos { get; private set; }
        public static IReadOnlyList<EcoDelPasado> Todos => todos;

        public event Action<EcoDelPasado> Cambio;

        PlayerController protagonista;
        Collider[] colisionEco = Array.Empty<Collider>();
        Renderer[] rendEco = Array.Empty<Renderer>();
        ParticleSystem particulas;
        MaterialPropertyBlock bloque;
        float aparicion, ultimoEncima;
        bool avisado;

        public static EcoDelPasado Crear(Transform padre, string id, string nombre, Transform raizZona, PlayerController protagonista)
        {
            Transform p = raizZona.Find("Presente/" + id + "_Presente");
            Transform e = raizZona.Find("EcoTemporal/" + id + "_Eco");
            Transform r = raizZona.Find("Restaurado/" + id + "_Restaurado");
            if (e == null || r == null)
                throw new InvalidOperationException($"Ruinas: faltan las variantes de {id} en {raizZona.name} (EcoTemporal/Restaurado).");
            var go = new GameObject("Eco_" + id);
            go.transform.SetParent(padre, false);
            var eco = go.AddComponent<EcoDelPasado>();
            eco.Configurar(id, nombre, p != null ? p.gameObject : null, e.gameObject, r.gameObject, protagonista);
            return eco;
        }

        void Configurar(string id, string nombre, GameObject presente, GameObject ecoGo, GameObject restaurado, PlayerController player)
        {
            Id = id; Nombre = nombre; Presente = presente; Eco = ecoGo; Restaurado = restaurado; protagonista = player;
            colisionEco = Eco.GetComponentsInChildren<Collider>(true);
            var lista = new List<Renderer>();
            foreach (Renderer r in Eco.GetComponentsInChildren<Renderer>(true))
                if (!(r is ParticleSystemRenderer)) lista.Add(r);
            rendEco = lista.ToArray();
            particulas = Eco.GetComponentInChildren<ParticleSystem>(true);
            bloque = new MaterialPropertyBlock();
            // Estado inicial del contrato de la escena: ruina visible, eco y restaurado apagados.
            Eco.SetActive(false);
            Restaurado.SetActive(false);
            if (Presente != null) Presente.SetActive(true);
            PonerAparicion(0f);
            ActivarColision(false);
        }

        void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }
        void OnDisable() => todos.Remove(this);

        /// <summary>¿Este colisionador pertenece a un eco temporal (no es suelo seguro)?</summary>
        public static bool EsTemporal(Collider c)
        {
            if (c == null) return false;
            foreach (EcoDelPasado e in todos)
                if (e.Estado != Fase.Restaurado && e.Eco != null && c.transform.IsChildOf(e.Eco.transform)) return true;
            // Cualquier pieza de un grupo EcoTemporal, aunque no tenga controlador (prevención para A3–A5).
            for (Transform t = c.transform; t != null; t = t.parent)
                if (t.name == "EcoTemporal") return true;
            return false;
        }

        /// <summary>Despierta el eco. Si ya estaba despierto, renueva su tiempo sin penalización.</summary>
        public bool Recordar(float duracion = DuracionReferencia, bool sinLimite = false)
        {
            if (Estado == Fase.Restaurado) return false;
            Duracion = Mathf.Max(1f, duracion);
            SinLimite = sinLimite;
            Restante = Duracion;
            avisado = false;
            VecesRecordado++;
            if (Estado == Fase.Presente || Estado == Fase.Desvaneciendo)
            {
                Eco.SetActive(true);
                if (particulas != null) { particulas.Clear(); particulas.Play(); }
                Estado = Fase.Apareciendo;
                SonidosRuinas.Tocar("eco", 0.9f);
            }
            else if (Estado == Fase.Sosteniendo) Estado = Fase.Activo;
            Cambio?.Invoke(this);
            return true;
        }

        /// <summary>Lo deja en piedra para siempre. Con «inmediato» (al cargar) no hay transición.</summary>
        public void Restaurar(bool inmediato)
        {
            if (Estado == Fase.Restaurado) return;
            Restaurado.SetActive(true);
            if (Presente != null) Presente.SetActive(false);
            Estado = Fase.Restaurado;
            if (inmediato)
            {
                Eco.SetActive(false);
                PonerAparicion(0f);
                ActivarColision(false);
            }
            else
            {
                // El eco se enciende un instante sobre la piedra y se apaga: se ve el paso de recuerdo a piedra,
                // también en los tramos cuyo eco ya se había ido. La piedra restaurada ya sostiene.
                Eco.SetActive(true);
                ActivarColision(false);
                PonerAparicion(1f);
                if (particulas != null) { particulas.Play(); particulas.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
                desvanecerTrasRestaurar = 1.6f;
            }
            Cambio?.Invoke(this);
        }

        float desvanecerTrasRestaurar;

        /// <summary>¿La protagonista se apoya en (o está justo encima de) este eco?</summary>
        public bool ProtagonistaEncima()
        {
            if (protagonista == null || !Eco.activeInHierarchy) return false;
            Vector3 pie = protagonista.transform.position;
            foreach (RaycastHit hit in Physics.RaycastAll(pie + Vector3.up * 0.4f, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore))
                if (Array.IndexOf(colisionEco, hit.collider) >= 0) return true;
            // En el aire (un salto sobre el tablero): dentro de la planta del eco y por encima de su superficie.
            foreach (Collider c in colisionEco)
            {
                if (c == null || !c.enabled) continue;
                Bounds b = c.bounds;
                if (pie.x > b.min.x - 0.3f && pie.x < b.max.x + 0.3f && pie.z > b.min.z - 0.3f && pie.z < b.max.z + 0.3f &&
                    pie.y > b.max.y - 1.2f && pie.y < b.max.y + 4f && !protagonista.IsGrounded)
                    return true;
            }
            return false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            switch (Estado)
            {
                case Fase.Apareciendo:
                    aparicion = Mathf.MoveTowards(aparicion, 1f, dt / TiempoAparicion);
                    PonerAparicion(aparicion);
                    if (aparicion >= UmbralSolido) ActivarColision(true);
                    if (aparicion >= 1f)
                    {
                        Estado = Fase.Activo;
                        // Con el recuerdo entero, la ruina deja de verse por dentro: no hay dos piedras en el mismo sitio.
                        if (Presente != null) Presente.SetActive(false);
                        Cambio?.Invoke(this);
                    }
                    Contar(dt);
                    break;
                case Fase.Activo:
                    Contar(dt);
                    if (EnAviso) Parpadear();
                    if (!SinLimite && Restante <= 0f)
                    {
                        if (ProtagonistaEncima()) { Estado = Fase.Sosteniendo; Sostenimientos++; Cambio?.Invoke(this); }
                        else EmpezarDesvanecer();
                    }
                    break;
                case Fase.Sosteniendo:
                    // Sigue en pie mientras ella esté encima; medio segundo después de bajarse, se va.
                    Parpadear();
                    if (ProtagonistaEncima()) ultimoEncima = Time.time;
                    else if (Time.time - ultimoEncima > 0.5f) EmpezarDesvanecer();
                    break;
                case Fase.Desvaneciendo:
                    aparicion = Mathf.MoveTowards(aparicion, 0f, dt / TiempoDesvanecer);
                    PonerAparicion(aparicion);
                    if (aparicion <= 0f)
                    {
                        Eco.SetActive(false);
                        Estado = Fase.Presente;
                        Cambio?.Invoke(this);
                    }
                    break;
                case Fase.Restaurado:
                    if (desvanecerTrasRestaurar > 0f)
                    {
                        desvanecerTrasRestaurar -= dt;
                        PonerAparicion(Mathf.Clamp01(desvanecerTrasRestaurar / 1.6f));
                        if (desvanecerTrasRestaurar <= 0f) Eco.SetActive(false);
                    }
                    break;
            }
        }

        void Contar(float dt)
        {
            if (SinLimite) return;
            Restante = Mathf.Max(0f, Restante - dt);
            if (!avisado && Restante <= AvisoFinal)
            {
                avisado = true;
                SonidosRuinas.Tocar("aviso", 0.8f);
                Cambio?.Invoke(this);
            }
        }

        void Parpadear()
        {
            // Aviso visual: el eco titila cada vez más rápido, sin dejar de verse sólido (nunca baja del 55 %).
            float rapidez = Estado == Fase.Sosteniendo ? 7f : Mathf.Lerp(7f, 2.5f, Restante / AvisoFinal);
            PonerAparicion(0.78f + 0.22f * Mathf.Cos(Time.time * rapidez * Mathf.PI));
        }

        void EmpezarDesvanecer()
        {
            Estado = Fase.Desvaneciendo;
            // La colisión se va antes que la imagen: lo que se ve desvanecerse ya no sostiene.
            ActivarColision(false);
            if (Presente != null) Presente.SetActive(true);
            if (particulas != null) particulas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            aparicion = Mathf.Min(aparicion, 0.85f);
            SonidosRuinas.Tocar("desvanece", 0.8f);
            Cambio?.Invoke(this);
        }

        void ActivarColision(bool activa)
        {
            foreach (Collider c in colisionEco) if (c != null) c.enabled = activa;
        }

        void PonerAparicion(float valor)
        {
            foreach (Renderer r in rendEco)
            {
                if (r == null) continue;
                r.GetPropertyBlock(bloque);
                bloque.SetFloat(Aparicion, valor);
                r.SetPropertyBlock(bloque);
            }
        }

        /// <summary>Apaga un eco al instante (reinicio del mundo o pruebas). Nunca se usa con la protagonista encima.</summary>
        public void Olvidar()
        {
            if (Estado == Fase.Restaurado) return;
            ActivarColision(false);
            Eco.SetActive(false);
            if (Presente != null) Presente.SetActive(true);
            aparicion = 0f;
            PonerAparicion(0f);
            Estado = Fase.Presente;
            Cambio?.Invoke(this);
        }

        /// <summary>Pruebas: adelanta el reloj del eco.</summary>
        public void AdelantarTiempo(float segundos) => Restante = Mathf.Max(0f, Restante - segundos);
    }
}
