using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Mecanicas;

namespace Guardianes.UI
{
    /// <summary>
    /// Acabado de los paneles que crean OTROS sistemas en la Puna de prueba (solo Carlos_ArtTest). GestorHUD ya ordena
    /// el HUD y dibuja sus propios elementos (instrumento de rumbo, columna izquierda); aquí solo se retoca, una vez,
    /// lo que construyen RecorridoHUD, HUDMecanicas, GuiaEspecies y MiniMapa, sin cambiar su lógica.
    ///
    /// · Veladura difuminada (EstiloExpedicion.Velo) en lugar de cajas: tarjeta de dato, avisos, mensaje de depósito,
    ///   mochila, indicaciones de tecla, tarjeta de especie y controles. Los avisos dejan de ser rojos (lo eran también
    ///   para las buenas noticias).
    /// · Progreso: solo «ESPECIES n/5» («LUGARES n/7» duplicaba la ficha de la parada con otro alcance).
    /// · Minimapa: bisel tierra con un filete ocre en lugar del aro dorado saturado; debajo, el sector que se pisa
    ///   (dónde estoy) y las teclas, con «M minimapa» (M solo lo muestra u oculta).
    /// · Mochila: un pulso breve del panel «LLEVAS» al recoger un residuo.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class AcabadoExpedicion : MonoBehaviour
    {
        public const string Escena = "Carlos_ArtTest";

        readonly HashSet<string> hechos = new HashSet<string>();
        float proximaBusqueda, finBusqueda = 40f;

        RectTransform carga; Text tAyuda;
        RecolectorResiduos recolector; int cargaVista;
        float pulsoCarga = 1f;
        float proximoLugar; string lugarVisto;

        /// <summary>Paneles retocados (para las pruebas).</summary>
        public int Retocados => hechos.Count;

        // ------------------------------------------------------------------ arranque (solo Carlos_ArtTest)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            if (SceneManager.GetActiveScene().name != Escena) return;
            if (FindFirstObjectByType<AcabadoExpedicion>() != null) return;
            new GameObject("AcabadoExpedicion (runtime)").AddComponent<AcabadoExpedicion>();
        }

        void OnDestroy() { if (recolector != null) recolector.OnCargaCambio -= AlCambiarCarga; }

        // ------------------------------------------------------------------ bucle
        void LateUpdate()
        {
            // los paneles aparecen en momentos distintos (algunos al primer uso): se buscan cada 0,5 s un rato
            if (Time.unscaledTime >= proximaBusqueda && Time.timeSinceLevelLoad < finBusqueda)
            {
                proximaBusqueda = Time.unscaledTime + 0.5f;
                Retocar();
            }
            if (recolector == null && RecolectorResiduos.Instancia != null)
            {
                recolector = RecolectorResiduos.Instancia; cargaVista = recolector.Carga.Count;
                recolector.OnCargaCambio += AlCambiarCarga;
            }
            // mochila: 1 → 1,05 → 1 en 0,35 s
            if (carga != null && pulsoCarga < 1f)
            {
                pulsoCarga = Mathf.Min(1f, pulsoCarga + Time.unscaledDeltaTime / 0.35f);
                carga.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(pulsoCarga * Mathf.PI));
            }
            // bajo el minimapa: dónde estoy (el sector que se pisa)
            if (tAyuda != null && Time.unscaledTime >= proximoLugar)
            {
                proximoLugar = Time.unscaledTime + 0.5f;
                var z = SectoresZona.Instancia;
                string lugar = z != null && z.Actual != null ? z.Actual.nombre : "";
                if (lugar != lugarVisto)
                {
                    lugarVisto = lugar;
                    tAyuda.text = (lugar.Length > 0 ? "<b>" + lugar + "</b>\n" : "") +
                                  "<size=14><color=#FFFFFFAA>M  minimapa   ·   J  bitácora</color></size>";
                }
            }
        }

        void AlCambiarCarga()
        {
            int n = recolector != null ? recolector.Carga.Count : 0;
            if (n > cargaVista) pulsoCarga = 0f;   // solo al recoger, no al depositar
            cargaVista = n;
        }

        // ------------------------------------------------------------------ retoques (una vez por panel)
        void Retocar()
        {
            Una("progreso", PulsoHuaytapallana.Buscar("Canvas_GestorHUD", null, "Progreso"), r =>
            {
                var ts = r.GetComponentsInChildren<Text>(true);
                if (ts.Length >= 2)
                {
                    ts[0].enabled = false;                                   // LUGARES n/7
                    ts[1].rectTransform.anchoredPosition = new Vector2(16f, -9f);
                    r.sizeDelta = new Vector2(r.sizeDelta.x, 40f);
                }
            });
            // lectura (dato, especie, depósito): veladura más densa; contexto breve (avisos, teclas): más ligera
            Una("tarjeta", PulsoHuaytapallana.Buscar("Canvas_Recorrido", "GH_tarjeta", "Tarjeta"), r => EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.8f));
            Una("especie", PulsoHuaytapallana.Buscar("UI_GuiaEspecies", "GH_especiesTarjeta", "Panel"), r => EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.8f));
            Una("mensaje", PulsoHuaytapallana.Buscar("Canvas_Mecanicas", "GH_mensaje", "Mensaje"), r => EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.8f));
            // avisos: el panel era rojo fijo (0,6; 0,12; 0,1) para todo, también para buenas noticias («Acopio habilitado»,
            // «¡Sector restaurado!»); el rojo arcilla queda para errores y deterioro
            Una("aviso", PulsoHuaytapallana.Buscar("Canvas_Recorrido", "GH_aviso", "Aviso"), r => EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.7f));
            Una("carga", PulsoHuaytapallana.Buscar("Canvas_Mecanicas", "GH_carga", "Carga"), r =>
            {
                carga = r;
                EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.65f);
            });
            Una("indicacion", PulsoHuaytapallana.Buscar("Canvas_Mecanicas", "GH_indicacionRecolector", "Indicacion"), r => EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.65f));
            Una("observar", PulsoHuaytapallana.Buscar("Canvas_Sectores", "GH_indicacionObservar", "Panel_Observar"), r => EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.65f));
            Una("controles", PulsoHuaytapallana.Buscar("Canvas_Recorrido", "GH_controles", "Controles"), r => EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.45f));
            Una("minimapa", PulsoHuaytapallana.Buscar("UI_Minimapa", "GH_minimapa", "Borde"), Minimapa);
        }

        void Una(string clave, RectTransform r, System.Action<RectTransform> retoque)
        {
            if (r == null || hechos.Contains(clave)) return;
            if (r.GetComponent<Image>() == null && clave != "minimapa") return;
            retoque(r);
            hechos.Add(clave);
        }

        /// Bisel tierra + filete ocre; debajo, dónde estoy y las teclas.
        void Minimapa(RectTransform borde)
        {
            var im = borde.GetComponent<Image>();
            if (im != null) im.color = new Color(EstiloExpedicion.Tierra.r, EstiloExpedicion.Tierra.g, EstiloExpedicion.Tierra.b, 0.92f);
            var mascara = borde.Find("Mascara") as RectTransform;
            if (mascara != null && im != null)
            {
                var go = new GameObject("Filete_Ocre", typeof(RectTransform), typeof(Image));
                var r = (RectTransform)go.transform; r.SetParent(borde, false);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = mascara.anchoredPosition; r.sizeDelta = mascara.sizeDelta + new Vector2(3f, 3f);
                var f = go.GetComponent<Image>(); f.sprite = im.sprite; f.color = EstiloExpedicion.Ocre; f.raycastTarget = false;
                go.transform.SetSiblingIndex(0);   // detrás del mapa: asoma solo como un aro fino
            }
            foreach (Transform h in borde)
            {
                if (h.name != "Ayuda") continue;
                var t = h.GetComponent<Text>(); if (t == null) continue;
                tAyuda = t;
                ((RectTransform)h).sizeDelta = new Vector2(320f, 44f);
                // el minimapa va al 84 %: letra algo mayor para que se lea a 16 px reales
                t.supportRichText = true; t.lineSpacing = 0.9f; t.fontSize = 19; t.color = EstiloExpedicion.Crema;
                t.verticalOverflow = VerticalWrapMode.Overflow;
            }
        }
    }
}
