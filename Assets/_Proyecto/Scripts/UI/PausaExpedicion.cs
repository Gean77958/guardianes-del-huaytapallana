using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Guardianes.UI.EstiloLibro.F;
using M = Guardianes.UI.EstiloMenus;

namespace Guardianes.UI
{
    /// <summary>
    /// Presentación del menú de pausa como un alto en la expedición: el juego sigue visible al fondo, a la izquierda las
    /// opciones en etiquetas de papel y a la derecha el mapa topográfico real de la cordillera (curvas de nivel calculadas
    /// del modelo de elevación AWS Terrain Tiles que ya usa el juego) con la fotografía de la zona actual.
    /// Solo dibuja: las acciones llegan de RecorridoHUD, que conserva Pausar(), Time.timeScale y la navegación.
    /// </summary>
    public static class PausaExpedicion
    {
        // posición del Lasuntay (máximo del modelo de elevación) en el mapa, en coordenadas normalizadas (x, y desde abajo)
        static readonly Vector2 Cumbre = new Vector2(0.277f, 0.533f);

        public static GameObject Construir(Transform padre, string escena, Action continuar, Action cuaderno, Action menu, Action ajustes, Action salir)
        {
            var raiz = M.Pleno(padre, "Pausa");
            var velo = raiz.gameObject.AddComponent<Image>(); velo.color = new Color(0.02f, 0.07f, 0.09f, 0.42f);
            M.Vineta(raiz, 0.6f);

            // ---------- opciones (primero, para que sean el primer Button de la jerarquía)
            var col = M.Caja(raiz, "Opciones", new Vector2(0f, 0.5f), new Vector2(360f, -50f), new Vector2(520f, 760f), new Vector2(0.5f, 0.5f));
            var cab = M.Img(col, EstiloLibro.S("Libro/Ficha"), new Vector2(0.5f, 0.5f), new Vector2(0f, 262f), new Vector2(500f, 150f), Color.white, true, 2.4f);
            cab.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            var ic = M.Img(cab.rectTransform, M.Ico("Jugar"), new Vector2(0.5f, 0.5f), new Vector2(0f, 38f), new Vector2(44f, 44f), EstiloLibro.Sepia); ic.preserveAspect = true;
            var tt = M.Texto(cab.rectTransform, "Expedición en pausa", F.Negrita, 38f, EstiloLibro.Tinta, new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(460f, 50f));
            tt.enableWordWrapping = false;
            var tz = M.Texto(cab.rectTransform, NombreZona(escena), F.Cursiva, 20f, EstiloLibro.Sepia, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(460f, 28f));
            cab.gameObject.AddComponent<EntradaSuave>().desde = new Vector2(-40f, 0f);

            var lista = new List<Selectable>();
            float y = 120f; int i = 0;
            void B(string t, string icono, Action a, bool principal = false)
            {
                var b = M.Boton(col, t, icono, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(470f, 78f), () => a(), principal, 30f);
                var e = b.gameObject.AddComponent<EntradaSuave>(); e.desde = new Vector2(-50f, 0f); e.retraso = 0.05f + 0.05f * i; e.duracion = 0.3f;
                lista.Add(b); y -= 92f; i++;
            }
            B("Continuar", "Continuar", continuar, true);
            B("Cuaderno", "Libro", cuaderno);
            B("Menú principal", "Inicio", menu);
            B("Ajustes", "Ajustes", ajustes);
            B("Salir", "Salir", salir);
            M.Encadenar(lista);
            var pista = M.Texto(col, "<b>Esc</b> / <b>Start</b>  continuar", F.Sans, 17f, M.A(M.Crema, 0.75f), new Vector2(0.5f, 0.5f), new Vector2(0f, y + 14f), new Vector2(470f, 26f));

            // ---------- mapa topográfico
            var mapaSp = M.S("MapaTopo");
            var mapa = M.Caja(raiz, "Mapa", new Vector2(0.5f, 0.5f), new Vector2(300f, -40f), new Vector2(1080f, 676f));
            mapa.localRotation = Quaternion.Euler(0f, 0f, 1.2f);
            M.Img(mapa, EstiloExpedicion.Velo, new Vector2(0.5f, 0.5f), new Vector2(10f, -16f), new Vector2(1160f, 750f), new Color(0f, 0f, 0f, 0.55f));
            if (mapaSp != null) M.Img(mapa, mapaSp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 676f), Color.white);
            else EstiloExpedicion.Papel(M.Img(mapa, null, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 676f), Color.white));

            // rótulo del mapa
            var rot = EstiloLibro.Rotulo(mapa, "Cordillera del Huaytapallana", new Vector2(40f, -34f), 24f, F.Grabado);
            // cumbre: marca y nombre
            var pc = new Vector2((Cumbre.x - 0.5f) * 1080f, (Cumbre.y - 0.5f) * 676f);
            var marca = M.Img(mapa, EstiloExpedicion.Recurso("Hud/Rombo"), new Vector2(0.5f, 0.5f), pc, new Vector2(26f, 26f), M.Terracota);
            marca.preserveAspect = true;
            var tc = M.Texto(mapa, "Nevado Lasuntay", F.Semi, 20f, EstiloLibro.Tinta, new Vector2(0.5f, 0.5f), pc + new Vector2(110f, 18f), new Vector2(200f, 28f), TextAlignmentOptions.MidlineLeft);
            tc.rectTransform.pivot = new Vector2(0f, 0.5f); tc.rectTransform.anchoredPosition = pc + new Vector2(20f, 18f);
            // brújula
            var br = EstiloLibro.S("Ilus/Brujula");
            if (br != null) M.Img(mapa, br, new Vector2(1f, 1f), new Vector2(-96f, -96f), new Vector2(150f, 150f), M.A(EstiloLibro.Tinta, 0.8f)).preserveAspect = true;
            // fotografía de la zona actual
            var tex = Resources.Load<Texture2D>(Fondo(escena));
            if (tex != null)
            {
                var sp = Sprite.Create(tex, new Rect(320f, 120f, 1280f, 900f), new Vector2(0.5f, 0.5f), 100f); sp.name = "ZonaActual";
                var foto = EstiloLibro.Foto(mapa, sp, new Vector2(-180f, 160f), new Vector2(280f, 204f), 4f, true, new Vector2(1f, 0f));
            }
            // leyenda y fuente del relieve
            var ley = M.Texto(mapa, "Curvas de nivel cada 50 m  ·  Relieve: AWS Terrain Tiles (Mapzen / Tilezen; SRTM, NASA)", F.Sans, 14f, M.A(EstiloLibro.Tinta, 0.88f),
                              new Vector2(0f, 0f), new Vector2(40f, 26f), new Vector2(760f, 20f), TextAlignmentOptions.MidlineLeft);
            ley.rectTransform.pivot = new Vector2(0f, 0.5f);
            var am = mapa.gameObject.AddComponent<AparecerUI>(); am.desde = new Vector2(30f, -20f); am.duracion = 0.3f;

            raiz.gameObject.AddComponent<SeleccionAlAbrir>().objetivo = lista[0].gameObject;
            return raiz.gameObject;
        }

        static string NombreZona(string e) => e.StartsWith("Zona1") ? "Zona 1 · Puna" : e.StartsWith("Zona2") ? "Zona 2 · Laderas" : e.StartsWith("Zona3") ? "Zona 3 · Glaciar" : "";
        static string Fondo(string e) => e.StartsWith("Zona1") ? "Fondos/Zona1_Puna" : e.StartsWith("Zona2") ? "Fondos/Zona2_Laderas" : e.StartsWith("Zona3") ? "Fondos/Zona3_Glaciar" : "Fondos/Menu";

        /// Al abrir la pausa deja seleccionado "Continuar" (teclado y mando navegan desde ahí).
        class SeleccionAlAbrir : MonoBehaviour
        {
            public GameObject objetivo;
            void OnEnable() { StartCoroutine(Sel()); }
            IEnumerator Sel() { yield return null; M.Seleccionar(objetivo); }
        }
    }
}
