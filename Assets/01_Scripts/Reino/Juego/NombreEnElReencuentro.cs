using System.Collections;
using HuellasDeLuz.Save;
using HuellasDeLuz.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// SEGUNDO Y ÚLTIMO USO RESERVADO de los nombres de la historia (Docs/NOMBRES_DE_LA_HISTORIA.md). Es el único script
    /// del Mundo 6 que los lee; el resto del mundo no los conoce.
    ///  · El nombre de la perrita: una vez, cuando ella la reconoce en el horizonte. Pequeño, en cursiva de oro, abajo:
    ///    como algo que la protagonista dice en voz baja. La perrita no habla.
    ///  · El nombre de quien juega: una vez, al final, sobre la luz, antes de los créditos. Responde al nombre que abrió
    ///    el juego en el negro, con el mismo tratamiento.
    /// Sin nombres (partidas antiguas) no aparece nada y la escena funciona igual.
    /// Pendiente de autorización: añadir este archivo a la lista de Editor/NombresDeLaHistoriaUso.cs.
    /// </summary>
    public static class NombreEnElReencuentro
    {
        public static bool Hay => NombresDeLaHistoria.ParaElReencuentro(out _, out _);
        public static bool HayPerrita => NombresDeLaHistoria.HayPerrita;
        public static bool HayJugador => NombresDeLaHistoria.HayJugador;

        public static IEnumerator SusurrarPerrita(Transform padre)
        {
            if (!NombresDeLaHistoria.HayPerrita) yield break;
            yield return Mostrar(padre, NombresDeLaHistoria.Perrita + "…", 40, new Vector2(0f, -330f), 3.6f);
        }

        public static IEnumerator NombreFinal(Transform padre)
        {
            if (!NombresDeLaHistoria.HayJugador) yield break;
            yield return Mostrar(padre, NombresDeLaHistoria.Jugador + ".", 50, new Vector2(0f, 20f), 4.2f);
        }

        static IEnumerator Mostrar(Transform padre, string texto, int tam, Vector2 pos, float segundos)
        {
            RectTransform lienzo = UiKit.Canvas(padre, "Nombre_Reencuentro", 45);
            var grupo = lienzo.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = 0f;
            grupo.blocksRaycasts = false;
            Text t = UiKit.Label(lienzo, "Nombre", texto, tam, EstiloHuellas.Oro, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), pos, new Vector2(1400f, 90f));
            t.font = EstiloHuellas.Cursiva;
            t.supportRichText = false;
            var sombra = t.gameObject.AddComponent<Shadow>();
            sombra.effectColor = new Color(0.25f, 0.16f, 0.06f, 0.45f);
            sombra.effectDistance = new Vector2(1.5f, -1.5f);
            for (float k = 0f; k < segundos; k += Time.unscaledDeltaTime)
            {
                grupo.alpha = Mathf.Min(Mathf.Clamp01(k / 1.4f), Mathf.Clamp01((segundos - k) / 1.4f));
                yield return null;
            }
            Object.Destroy(lienzo.gameObject);
        }
    }
}
