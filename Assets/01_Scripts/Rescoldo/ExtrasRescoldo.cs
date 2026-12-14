using System;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    internal sealed class ExtrasRescoldo : MonoBehaviour
    {
        internal const string Brecha = "rescoldo.extra.brecha", Trozo = "rescoldo.extra.trozo",
            Flor = "rescoldo.extra.flor", FlorEntregada = "rescoldo.extra.lia_flor",
            Fermin = "rescoldo.extra.fermin";
        PasoRescoldo paso;
        GameObject sendaBrecha, repisasTrozo, liaFlor;
        Transform figuraFermin, fragmento;
        Vector3[] sur, llegadaTrozo;
        Vector3 puntoFermin, puestoLia;
        ProgresoRescoldo Estado => paso.Estado;
        bool SegundaVuelta => Estado.Tiene(FinalRescoldo.A4);
        bool UltimaVuelta => Estado.Tiene(FinalRescoldo.A6);

        public void Conectar(PasoRescoldo enlace)
        {
            paso=enlace;
            PrepararBrecha();
            PrepararTrozo();
            PrepararFermin();
            PrepararLia();
        }

        GameObject Grupo(string nombre)
        {
            var g=new GameObject(nombre);
            g.transform.SetParent(transform,false);
            return g;
        }

        void PrepararBrecha()
        {
            sendaBrecha=Grupo("Senda secreta de la Brecha");
            Vector3[] inicio=FinalRescoldoMapa.HaciaBrecha;
            sur=new[] { RescoldoMapa.Celdas_Pie+new Vector3(-5f,74.06f,2f),new Vector3(-277.4f,80.09f,-41f), inicio[0] };
            foreach(var ruta in new[] {sur,inicio,FinalRescoldoMapa.SalidaBrecha})
                paso.Camino("Cornisa de la Brecha",ruta).transform.SetParent(sendaBrecha.transform,true);
            foreach(var p in FinalRescoldoMapa.RepisasBrecha)
                Disco(sendaBrecha.transform,"Repisa de la Brecha",p+Vector3.up*.04f,2.6f);
            Vector3 mirador=FinalRescoldoMapa.SalidaBrecha[FinalRescoldoMapa.SalidaBrecha.Length-1];
            paso.Plataforma(sendaBrecha.transform,"Umbral de la muesca",mirador+Vector3.up*.08f,new Vector2(6,6));
            Banco(sendaBrecha.transform,mirador+new Vector3(1.05f,.1f,.88f),"Contemplar desde la Brecha",
                () => paso.Sesion.Hud.AbrirDialogo("La Brecha",new[] {
                    "Mucho más abajo, entre las nubes, el faro de la Bahía sigue encendido.",
                    "La luz que dejaste allí todavía alcanza a quien llega." },() => Estado.Activar(Brecha)));
            Vector3 valle = mirador + Vector3.down*78f + Vector3.back*29f;
            paso.Pieza(sendaBrecha.transform,"Faro lejano entre nubes",valle,new Vector3(1.6f,4.4f,1.6f),paso.Piedra);
            paso.Pieza(sendaBrecha.transform,"Luz lejana de la Bahía",valle+Vector3.up*2.2f,Vector3.one*1.15f,paso.Brasa,false,PrimitiveType.Sphere);
        }

        void PrepararTrozo()
        {
            repisasTrozo=Grupo("Repisas del escalón roto");
            Vector3[] repisas=FinalRescoldoMapa.Trozo;
            Vector3 primera=repisas[0];
            llegadaTrozo=new[] {paso.PuntoPie+new Vector3(1.3f,.04f,1.4f), primera+Vector3.left*1.04f};
            paso.Camino("Acceso a las repisas",llegadaTrozo).transform.SetParent(repisasTrozo.transform,true);
            foreach(var p in repisas) Disco(repisasTrozo.transform,"Repisa de la caída",p,1.5f);
            Vector3 final=repisas[repisas.Length-1];
            fragmento=paso.Pieza(repisasTrozo.transform,"Trozo del escalón roto",final+Vector3.up*.24f,
                new Vector3(.53f,.32f,.43f),paso.Hierro);
            fragmento.rotation=Quaternion.Euler(19,32,18);
            paso.Accion(repisasTrozo.transform,final,() => "Recoger el trozo del escalón roto",
                () => Estado.Activar(Trozo),() => !Estado.Tiene(Trozo));
        }

        void PrepararFermin()
        {
            puntoFermin=RescoldoMapa.Fermin;
            if(SendaRescoldo.Suelo(puntoFermin,paso.Sesion.Protagonista.transform,out Vector3 suelo)) puntoFermin=suelo;
            var sitio=Grupo("Banco de Fermín");
            Banco(sitio.transform,puntoFermin,() => "Sentarte con Fermín",HablarFermin,() => Estado.Tiene(ContenidoRescoldo.Conversacion));
            figuraFermin=paso.Figura(sitio.transform,"Fermín",puntoFermin+new Vector3(-.79f,.25f,-.04f),new Color(.29f,.20f,.17f),false);
            figuraFermin.localScale=new Vector3(.94f,.69f,.94f);
        }

        void HablarFermin()
        {
            int visita=UltimaVuelta ? 3 : SegundaVuelta ? 2 : 1;
            string línea=visita==1 ? "Me senté un momento a descansar. Luego dejé que cada día decidiera por mí." :
                visita==2 ? "Mira la ceniza. Al fin sube. Quizá yo también pueda levantarme." :
                "El escalón que dejé es pequeño. Da igual. Ha servido a la siguiente persona.";
            paso.Sesion.Hud.AbrirDialogo("Fermín",new[] {línea},() =>
            {
                Estado.PonerValor(Fermin,Mathf.Max(visita,Estado.Valor(Fermin)));
                if(visita==3) Estado.Activar(Fermin);
            });
        }

        void PrepararLia()
        {
            liaFlor=Grupo("Despedida de Lía");
            puestoLia=paso.PuntoPie+new Vector3(-1.55f,.03f,2.6f);
            paso.Plataforma(liaFlor.transform,"Rellano del regalo",puestoLia,new Vector2(2f,1.8f));
            paso.Figura(liaFlor.transform,"Lía · despedida",puestoLia+Vector3.left*.43f,new Color(.24f,.14f,.27f),false);
            paso.Accion(liaFlor.transform,puestoLia,() => "Entregar la flor de vidrio a Lía",() => EntregarFlor(paso),
                () => Estado.Tiene(Flor) && !Estado.Tiene(FlorEntregada));
            paso.Pieza(liaFlor.transform,"Flor",puestoLia+new Vector3(-.47f,1.03f,.19f),Vector3.one*.10f,
                paso.Brasa,false,PrimitiveType.Sphere).gameObject.SetActive(false);
        }

        internal static void EntregarFlor(PasoRescoldo paso)
        {
            paso.Sesion.Hud.AbrirDialogo("Lía",new[] { "¿Ciro hizo esto con el escalón? Creí que solo iba a quedar mi caída.",
                "Gracias. Me llevo la flor y dejo la cadena." },() => paso.Estado.Activar(FlorEntregada));
        }

        void Banco(Transform padre, Vector3 p, string texto, Action acción) =>
            Banco(padre,p,() => texto,acción,null);

        void Banco(Transform padre,Vector3 p,Func<string> texto,Action acción,Func<bool> disponible)
        {
            paso.Pieza(padre,"Banco de piedra",p+Vector3.up*.32f,new Vector3(1.9f,.22f,.57f),paso.Piedra);
            for(int i=-1;i<=1;i+=2)
                paso.Pieza(padre,"Pata tallada",p+new Vector3(.73f*i,.13f,0),new Vector3(.24f,.26f,.43f),paso.Piedra);
            paso.Accion(padre,p+Vector3.forward*.68f,texto,acción,disponible);
        }

        void Disco(Transform padre,string nombre,Vector3 p,float radio)
        {
            var roca=paso.Pieza(padre,nombre,p-Vector3.up*.22f,new Vector3(2*radio,.22f,2*radio),
                paso.Piedra,false,PrimitiveType.Cylinder);
            roca.gameObject.AddComponent<MeshCollider>().sharedMesh=roca.GetComponent<MeshFilter>().sharedMesh;
        }

        public void Restaurar()
        {
            sendaBrecha.SetActive(Estado.Tiene(ContenidoRescoldo.A1));
            repisasTrozo.SetActive(Estado.Tiene(PasoRescoldo.A2));
            fragmento.gameObject.SetActive(!Estado.Tiene(Trozo));
            liaFlor.SetActive(Estado.Tiene(Flor) && Estado.Tiene(FinalRescoldo.A4));
            liaFlor.transform.Find("Flor").gameObject.SetActive(Estado.Tiene(FlorEntregada));
            figuraFermin.localScale = SegundaVuelta ? Vector3.one : new Vector3(.94f,.69f,.94f);
            figuraFermin.position = puntoFermin+new Vector3(-.79f,SegundaVuelta ? 0f : .25f,-.04f);
        }

        public bool Permitido(Vector3 p)
        {
            if(Estado.Tiene(ContenidoRescoldo.A1))
            {
                foreach(var ruta in new[] {sur,FinalRescoldoMapa.HaciaBrecha,FinalRescoldoMapa.SalidaBrecha})
                    if(PasoRescoldo.Sobre(p,ruta,5.3f)) return true;
                if(PasoRescoldo.Sobre(p,FinalRescoldoMapa.RepisasBrecha,5.3f)) return true;
            }
            if(Estado.Tiene(PasoRescoldo.A2) && (PasoRescoldo.Sobre(p,llegadaTrozo,5f) ||
                PasoRescoldo.Sobre(p,FinalRescoldoMapa.Trozo,5f))) return true;
            return false;
        }
    }
}
