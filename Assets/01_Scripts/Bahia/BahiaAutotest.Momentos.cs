using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Revisión en partida de los momentos tranquilos y bellos: sentarse a mirar, las cuerdas que vuelven solas
    /// y el descenso en el viento. Las fotos de estas partes son las de la cámara del juego tal cual la ve quien juega.
    /// </summary>
    public partial class BahiaAutotest
    {
        // ------------------------------------------------------------------ Bancos

        IEnumerator RevisarBancos()
        {
            Etapa("Bancos");
            var anim = player.GetComponent<AnimacionProtagonista>();
            var bancos = FindObjectsByType<BancoContemplar>().OrderBy(b => b.name).ToList();
            foreach (BancoContemplar b in bancos)
            {
                Vector3 junto = Junto(b.transform.position);
                yield return Teletransporte(junto);
                yield return new WaitForSeconds(0.6f);
                yield return Pulsar("mirar");
                yield return new WaitForSeconds(3.5f);
                bool sentada = b.Sentada && anim.Actual == AnimacionProtagonista.Postura.Banco && anim.Peso > 0.95f && player.Guiada;
                string vista = CamaraVe(out float distancia);
                Comprobar(sentada && vista == null && distancia < 14f,
                    $"{b.name}: sentada {sentada}, cámara a {distancia:0.0} m{(vista != null ? ", tapada por " + vista : ", la ve")}");
                Vector3 ojos = player.transform.position + Vector3.up * 1.2f;
                bool abierta = !Physics.Raycast(ojos, (b.MiraHacia - ojos).normalized, out RaycastHit muro, 25f, ~0, QueryTriggerInteraction.Ignore) || muro.collider.GetComponentInParent<PlayerController>() != null;
                Say($"  {b.name}: banco girado {b.Desvio:0}° respecto a su vista; vista {(abierta ? "despejada" : "tapada por " + muro.collider.name + " a " + muro.distance.ToString("0.0") + " m")}");
                yield return FotoJuego("banco_" + b.name);
                float tope = Time.time + 8f;
                while (b.Sentada && Time.time < tope)
                    yield return null;
                yield return new WaitForSeconds(1f);
                Comprobar(!b.Sentada && !player.Guiada && player.IsGrounded && anim.Peso < 0.05f, $"{b.name}: se levanta y vuelve a andar");
            }
        }

        /// <summary>Un sitio libre junto a un punto, con suelo firme debajo, donde quepa de pie.</summary>
        Vector3 Junto(Vector3 p)
        {
            foreach (float r in new[] { 1.3f, 1.8f, 2.4f })
                for (int a = 0; a < 360; a += 30)
                {
                    Vector3 q = p + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    if (!Physics.Raycast(q + Vector3.up * 1.5f, Vector3.down, out RaycastHit h, 2.5f, ~0, QueryTriggerInteraction.Ignore) || h.normal.y < 0.85f)
                        continue;
                    q = h.point;
                    if (!Physics.CheckCapsule(q + Vector3.up * 0.5f, q + Vector3.up * 1.5f, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                        return q;
                }
            return p + Vector3.up * 0.6f;
        }

        /// <summary>Nombre de lo que tapa a la protagonista desde la cámara del juego, o null si se la ve.</summary>
        string CamaraVe(out float distancia)
        {
            Vector3 c = Camera.main.transform.position, cab = player.transform.position + Vector3.up * 1.1f;
            distancia = Vector3.Distance(c, cab);
            foreach (var (a, b) in new[] { (c, cab), (cab, c) })
                foreach (RaycastHit h in Physics.RaycastAll(a, b - a, Vector3.Distance(a, b), ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider.GetComponentInParent<PlayerController>() == null)
                        return h.collider.name;
            return null;
        }

        // ------------------------------------------------------------------ Cuerdas de las campanas

        IEnumerator RevisarCampanas()
        {
            Etapa("Cuerdas de las campanas");
            GameState.Set(BahiaIds.EloyMet);
            GameState.Set(BahiaIds.NoaMet);
            Comprobar(BahiaGuion.Objective().Contains("(0/4)"), $"objetivo antes de soltar: «{BahiaGuion.Objective()}»");
            Comprobar(BahiaGrafo.Destinos().Contains(BahiaMapa.Campana_1), "el medallón señala la primera campana");
            var hilos = FindObjectsByType<CuerdaDeLuz>().OrderBy(h => h.name).ToList();
            var cuerdas = FindObjectsByType<CuerdaCampana>().OrderBy(c => c.name).ToList();
            Comprobar(hilos.Count == 4 && hilos.All(h => !h.Llegada), "cuatro hilos, ninguno ha llegado");

            yield return Teletransporte(BahiaMapa.Campana_1 + new Vector3(1.6f, 0.2f, 1.2f));
            yield return new WaitForSeconds(0.6f);
            yield return Pulsar("Soltar");
            Vector3 vista = new Vector3(462f, 112f, 226f), mitad = (BahiaMapa.Campana_1 + BahiaMapa.Cuerdas) / 2f;
            yield return new WaitForSeconds(1.0f);
            var linea = hilos[0].GetComponent<LineRenderer>();
            int puntos = linea.positionCount;
            Comprobar(puntos > 1 && puntos < 48 && !cuerdas[0].CanInteract, $"el hilo de luz va de camino ({puntos} puntos) y la cuerda aún no está");
            yield return Foto("cuerda_viaja_1", vista, mitad, 55f);
            yield return new WaitForSeconds(0.9f);
            yield return Foto("cuerda_viaja_2", vista, mitad, 55f);
            float tope = Time.time + 10f;
            while (!hilos[0].Llegada && Time.time < tope)
                yield return null;
            yield return new WaitForSeconds(1f);
            Comprobar(hilos[0].Llegada && cuerdas[0].CanInteract && linea.positionCount == 48, "la cuerda llega al puesto de Noa y queda unida a su campana");
            Comprobar(BahiaGuion.Objective().Contains("(1/4)"), $"objetivo tras la primera: «{BahiaGuion.Objective()}»");

            // Las otras tres, una tras otra.
            string[] banderas = { BahiaIds.Campana2, BahiaIds.Campana3, BahiaIds.Campana4 };
            foreach (string f in banderas)
            {
                GameState.Set(f);
                yield return new WaitForSeconds(0.4f);
            }
            tope = Time.time + 15f;
            while (hilos.Any(h => !h.Llegada) && Time.time < tope)
                yield return null;
            yield return new WaitForSeconds(1.5f);
            Comprobar(hilos.All(h => h.Llegada) && cuerdas.All(c => c.CanInteract), "las cuatro cuerdas están en el puesto");
            Comprobar(Has(BahiaIds.CampanasLibres), "la regla de las cuatro campanas se cumple");
            string obj = BahiaGuion.Objective();
            Comprobar(obj.Contains("toca la canción"), $"objetivo con las cuerdas de vuelta: «{obj}»");
            Comprobar(BahiaGrafo.Destinos().Contains(BahiaMapa.Cuerdas), "el medallón señala las cuerdas, no a Noa");
            Branch rama = Guion.Speakers["noa"].Pick();
            Comprobar(rama != null && rama.Lines.Any(l => l.Contains("cuerdas")), $"Noa explica qué hacer: «{rama?.Lines[0]}»");
            yield return Foto("cuerdas_en_el_puesto", new Vector3(441f, 103f, 236f), BahiaMapa.Cuerdas + Vector3.up * 3f, 58f);
            yield return Foto("hilos_hasta_las_campanas", new Vector3(430f, 118f, 222f), new Vector3(490f, 108f, 240f), 62f);
        }

        // ------------------------------------------------------------------ Descenso

        IEnumerator RevisarDescenso()
        {
            Etapa("Descenso al puerto");
            DescensoDelViento.PermitirEnPruebas = true;
            var d = FindAnyObjectByType<DescensoDelViento>();
            var anim = player.GetComponent<AnimacionProtagonista>();
            Vector3[] r = BahiaMapa.Bajada_Puerto;
            Vector3 atras = r[0] - r[1];
            atras.y = 0f;
            yield return Teletransporte(r[0] + atras.normalized * 5f);
            yield return new WaitForSeconds(0.8f);
            int regresos = regreso.Regresos;
            float tope = Time.time + 12f;
            while (!d.Deslizando && Time.time < tope)
            {
                Vector3 haciaAbajo = r[1] - player.transform.position;
                haciaAbajo.y = 0f;
                haciaAbajo.Normalize();
                player.AutomationMove = new Vector2(haciaAbajo.x, haciaAbajo.z);
                player.AutomationSprint = false;
                yield return null;
            }
            player.AutomationMove = Vector2.zero;
            Comprobar(d.Deslizando, "al empezar a bajar, el viento la lleva");
            float inicio = Time.time;
            yield return new WaitForSeconds(1.2f);
            Comprobar(AudioDirector.MusicaActual == "descenso" && anim.Actual == AnimacionProtagonista.Postura.Deslizar, $"suena la música del descenso ({AudioDirector.MusicaActual}) y se agacha para deslizarse");
            int foto = 0;
            // Se inclina un poco a cada lado, como haría quien juega.
            while (d.Deslizando && Time.time - inicio < 45f)
            {
                float t = Time.time - inicio;
                player.AutomationMove = new Vector2(Mathf.Sin(t * 0.9f), 0f);
                if (foto < 4 && t > 2f + foto * 3f)
                {
                    foto++;
                    string vista = CamaraVe(out float dist);
                    Say($"  deslizándose: {t:0.0} s, en {player.transform.position}, cámara a {dist:0.0} m{(vista != null ? ", tapada por " + vista : "")}");
                    yield return FotoJuego($"descenso_{foto}");
                }
                yield return null;
            }
            player.AutomationMove = Vector2.zero;
            float duracion = Time.time - inicio;
            yield return new WaitForSeconds(1.2f);
            Vector3 fin = r[r.Length - 1];
            Comprobar(!d.Deslizando && Plano(player.transform.position - fin) < 4f && !player.Guiada && player.IsGrounded,
                $"llega al puerto de pie en {duracion:0.0} s; está en {player.transform.position}, a {Plano(player.transform.position - fin):0.0} m del final");
            Comprobar(d.VelocidadMaxima > 8f && d.VelocidadMaxima <= 13.5f, $"velocidad máxima {d.VelocidadMaxima:0.0} m/s");
            Comprobar(regreso.Regresos == regresos, "la marea no la devuelve durante el descenso");
            // Subir andando no la vuelve a lanzar.
            yield return Andar(r.Reverse().ToArray(), "Subida a pie desde el puerto");
            Comprobar(d.Descensos == 1 && !d.Deslizando, "subir andando no dispara el descenso");
            DescensoDelViento.PermitirEnPruebas = false;
        }

        IEnumerator FotoJuego(string nombre)
        {
            yield return null;
            Camera cam = Camera.main;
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
        }
    }
}
