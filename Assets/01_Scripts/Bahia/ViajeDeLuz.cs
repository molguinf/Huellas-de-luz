using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Save;
using HuellasDeLuz.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Las Piedras de Luz despiertas están unidas entre sí: la duración del mundo viene de lo que hay en él, no de andar otra vez lo andado.
    /// Al tocar una se abre un menú con todas las piedras despiertas, cada una con una imagen del lugar al que lleva,
    /// y se elige adónde ir.
    /// </summary>
    public class ViajeDeLuz : Interactable
    {
        static readonly List<ViajeDeLuz> todas = new List<ViajeDeLuz>();
        static readonly Dictionary<string, RenderTexture> imagenes = new Dictionary<string, RenderTexture>();

        [SerializeField] string id = "";
        [SerializeField] string nombre = "";
        [SerializeField] GameHUD hud = null;

        bool viajando;
        GameObject menu;
        PlayerInteractor quien;
        readonly List<ViajeDeLuz> opciones = new List<ViajeDeLuz>();

        /// <summary>Hay un menú de viaje abierto (el menú de pausa no reacciona a Esc mientras tanto).</summary>
        public static bool MenuAbierto { get; private set; }

        string Bandera => "checkpoint." + id;

        /// <summary>«el Paso» → «El Paso», para el título de la tarjeta.</summary>
        string Titulo => string.IsNullOrEmpty(nombre) ? id : char.ToUpper(nombre[0]) + nombre.Substring(1);

        List<ViajeDeLuz> Destinos()
        {
            var r = new List<ViajeDeLuz>();
            int yo = todas.IndexOf(this);
            for (int i = 1; i < todas.Count; i++)
            {
                ViajeDeLuz v = todas[(yo + i) % todas.Count];
                if (GameState.Has(v.Bandera))
                    r.Add(v);
            }
            return r;
        }

        static string Hacia(string destino) => destino.StartsWith("el ") ? "al " + destino.Substring(3) : "a " + destino;

        public override string Prompt
        {
            get
            {
                List<ViajeDeLuz> d = Destinos();
                return d.Count == 1 ? "Viajar " + Hacia(d[0].nombre) : "Viajar por las Piedras de Luz";
            }
        }

        public override bool CanInteract => base.CanInteract && !viajando && !MenuAbierto && GameState.Has(Bandera) && Destinos().Count > 0;

        protected override void OnEnable()
        {
            base.OnEnable();
            todas.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            todas.Remove(this);
            if (menu != null)
                Cerrar();
        }

        public override void Interact(PlayerInteractor interactor)
        {
            List<ViajeDeLuz> d = Destinos();
            if (d.Count == 0)
                return;
            quien = interactor;
            AbrirMenu(d);
        }

        // ------------------------------------------------------------------ Menú

        void AbrirMenu(List<ViajeDeLuz> destinos)
        {
            opciones.Clear();
            opciones.AddRange(destinos);
            MenuAbierto = true;
            quien.Suspended = true;
            if (quien.Player != null) quien.Player.InputEnabled = false;
            CursorLock.SetLocked(false);
            AudioDirector.Sfx("pista", 0.5f);

            menu = new GameObject("Menu_PiedrasDeLuz", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = menu.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = menu.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform fondo = UiKit.FullScreen(menu.transform, "Fondo", new Color(0.02f, 0.03f, 0.07f, 0.88f));
            var centro = new Vector2(0.5f, 0.5f);
            Text titulo = UiKit.Label(fondo, "Titulo", "Piedras de Luz", 56, EstiloHuellas.Perla, TextAnchor.MiddleCenter, centro, new Vector2(0f, 390f), new Vector2(1200f, 80f));
            titulo.font = EstiloHuellas.Cursiva;
            UiKit.Label(fondo, "Subtitulo", "Estás en " + nombre + ". ¿Adónde quieres ir?", 28, EstiloHuellas.Niebla, TextAnchor.MiddleCenter, centro, new Vector2(0f, 322f), new Vector2(1200f, 44f)).font = EstiloHuellas.Cursiva;

            // Rejilla de tarjetas: hasta cuatro por fila.
            int n = destinos.Count, porFila = Mathf.Min(4, n), filas = Mathf.CeilToInt(n / (float)porFila);
            Vector2 tam = new Vector2(380f, 290f);
            float sep = 28f;
            for (int i = 0; i < n; i++)
            {
                int fila = i / porFila, col = i % porFila;
                int enFila = Mathf.Min(porFila, n - fila * porFila);
                float x = (col - (enFila - 1) * 0.5f) * (tam.x + sep);
                float y = 80f - fila * (tam.y + sep) + (filas - 1) * (tam.y + sep) * 0.5f - 40f;
                Tarjeta(fondo, destinos[i], i, new Vector2(x, y), tam);
            }
            Button cerrar = UiKit.Button(fondo, "Quedarme aquí  [Esc]", centro, new Vector2(0f, -430f), new Vector2(420f, 60f), Cerrar);
            cerrar.GetComponentInChildren<Text>().fontSize = 28;
        }

        void Tarjeta(RectTransform padre, ViajeDeLuz destino, int indice, Vector2 pos, Vector2 tam)
        {
            Button b = UiKit.Button(padre, destino.Titulo, new Vector2(0.5f, 0.5f), pos, tam, () => Elegir(destino));
            var rect = (RectTransform)b.transform;
            // La imagen arriba, el nombre abajo.
            var img = new GameObject("Imagen", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var ir = (RectTransform)img.transform;
            ir.SetParent(rect, false);
            ir.anchorMin = new Vector2(0f, 0f);
            ir.anchorMax = new Vector2(1f, 1f);
            ir.offsetMin = new Vector2(10f, 62f);
            ir.offsetMax = new Vector2(-10f, -10f);
            img.texture = Imagen(destino);
            img.raycastTarget = false;
            Text t = b.GetComponentInChildren<Text>();
            var tr = (RectTransform)t.transform;
            tr.anchorMin = new Vector2(0f, 0f);
            tr.anchorMax = new Vector2(1f, 0f);
            tr.pivot = new Vector2(0.5f, 0f);
            tr.offsetMin = new Vector2(8f, 8f);
            tr.offsetMax = new Vector2(-8f, 56f);
            t.alignment = TextAnchor.MiddleCenter;
            t.text = (indice + 1) + " · " + destino.Titulo;
            t.fontSize = 30;
            t.font = EstiloHuellas.Texto;
        }

        /// <summary>Foto del lugar, hecha una vez desde la llegada a la piedra, un poco por detrás y por encima.</summary>
        static Texture Imagen(ViajeDeLuz v)
        {
            if (imagenes.TryGetValue(v.id, out RenderTexture rt) && rt != null && rt.IsCreated())
                return rt;
            Checkpoint c = Checkpoint.Find(v.id);
            Vector3 p = c != null ? c.SpawnPosition : v.transform.position;
            Quaternion q = c != null ? c.SpawnRotation : v.transform.rotation;
            Vector3 adelante = q * Vector3.forward;
            adelante.y = 0f;
            if (adelante.sqrMagnitude < 0.01f) adelante = Vector3.forward;
            adelante.Normalize();
            Vector3 ojo = p - adelante * 5f + Vector3.up * 3.2f;
            // Que la foto no salga dentro de una roca.
            if (Physics.Linecast(p + Vector3.up * 1.5f, ojo, out RaycastHit h, ~(1 << 2), QueryTriggerInteraction.Ignore))
                ojo = h.point + (p + Vector3.up * 1.5f - ojo).normalized * 0.5f;

            rt = new RenderTexture(512, 360, 16) { name = "Vista_" + v.id };
            rt.Create();
            var go = new GameObject("Camara_Vista_" + v.id);
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.enabled = false;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 1500f;
            cam.targetTexture = rt;
            go.transform.SetPositionAndRotation(ojo, Quaternion.LookRotation(p + adelante * 14f + Vector3.up * 1.2f - ojo));
            UnityEngine.Camera principal = UnityEngine.Camera.main;
            if (principal != null)
            {
                cam.clearFlags = principal.clearFlags;
                cam.backgroundColor = principal.backgroundColor;
                cam.cullingMask = principal.cullingMask;
            }
            cam.Render();
            cam.targetTexture = null;
            Object.Destroy(go);
            imagenes[v.id] = rt;
            return rt;
        }

        void Update()
        {
            if (menu == null)
                return;
            Keyboard k = Keyboard.current;
            if (k == null)
                return;
            if (k.escapeKey.wasPressedThisFrame)
            {
                Cerrar();
                return;
            }
            for (int i = 0; i < opciones.Count && i < 9; i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame || k[Key.Numpad1 + i].wasPressedThisFrame)
                {
                    Elegir(opciones[i]);
                    return;
                }
        }

        void Elegir(ViajeDeLuz destino)
        {
            if (menu == null || viajando)
                return;
            Destroy(menu);
            menu = null;
            CursorLock.SetLocked(true);
            StartCoroutine(Viajar(quien, destino));
        }

        void Cerrar()
        {
            if (menu != null)
                Destroy(menu);
            menu = null;
            CursorLock.SetLocked(true);
            if (quien != null)
            {
                quien.Suspended = false;
                if (quien.Player != null) quien.Player.InputEnabled = true;
            }
            // Un fotograma de margen: la misma pulsación de Esc no abre la pausa.
            StartCoroutine(SoltarMenu());
        }

        IEnumerator SoltarMenu()
        {
            yield return null;
            MenuAbierto = false;
        }

        IEnumerator Viajar(PlayerInteractor interactor, ViajeDeLuz destino)
        {
            viajando = true;
            AudioDirector.Sfx("pista", 0.7f);
            interactor.Suspended = true;
            yield return hud.FadeTo(1f, 0.5f, new Color(1f, 0.9f, 0.7f));
            Checkpoint c = Checkpoint.Find(destino.id);
            interactor.Player.Teleport(c.SpawnPosition, c.SpawnRotation);
            yield return new WaitForSeconds(0.25f);
            yield return hud.FadeTo(0f, 0.7f);
            if (interactor.Player != null) interactor.Player.InputEnabled = true;
            interactor.Suspended = false;
            MenuAbierto = false;
            viajando = false;
        }
    }
}
