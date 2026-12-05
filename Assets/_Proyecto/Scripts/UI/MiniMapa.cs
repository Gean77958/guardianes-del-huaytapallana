using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// <summary>
    /// Minimapa circular (arriba a la derecha, debajo del contador): cámara cenital que sigue al Guardián
    /// con el norte arriba, flecha del jugador, lugares por descubrir (dorado), guía (blanco) y portal (celeste).
    /// Los que están lejos se pegan al borde.
    ///
    /// Visibilidad (única fuente de verdad: <see cref="Visible"/>): M fija o suelta el minimapa en el HUD normal
    /// (preferencia «minimapa_visible»; sin preferencia guardada arranca suelto) y mantener F1 / RT (Entrada.Ayuda) lo muestra
    /// mientras se mantiene, sin tocar esa preferencia. La cámara cenital solo está habilitada mientras el mapa se ve (o se
    /// funde); el RenderTexture se crea una vez y no se libera al ocultarlo.
    /// </summary>
    public class MiniMapa : MonoBehaviour
    {
        public float alcance = 70f;        // metros desde el centro hasta el borde
        public float tamano = 250f;        // píxeles en la referencia 1920x1080
        const string PREF = "minimapa_visible";

        public static MiniMapa Instancia { get; private set; }
        /// <summary>El jugador lo dejó fijado con M (preferencia «minimapa_visible»).</summary>
        public bool Fijado { get; private set; }
        /// <summary>Debe verse ahora: fijado con M, o F1/RT mantenido. GestorHUD lo lee para su envoltorio.</summary>
        public bool Visible => Fijado || Guardianes.Jugador.Entrada.Ayuda;

        Camera cam; RenderTexture rt;
        bool activa; int activadaEn;
        RectTransform marco, flecha;
        CanvasGroup grupo;
        readonly List<(Transform objetivo, RectTransform icono, PuntoInfo punto)> iconos = new List<(Transform, RectTransform, PuntoInfo)>();
        float proximaBusqueda;
        static Sprite circulo;

        void Start()
        {
            Instancia = this;
            rt = new RenderTexture(384, 384, 16) { name = "RT_Minimapa" };
            var go = new GameObject("Camara_Minimapa");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = alcance;
            cam.nearClipPlane = 1f; cam.farClipPlane = 1500f;
            cam.targetTexture = rt; cam.depth = -10;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.25f, 0.3f);
            var datos = cam.GetUniversalAdditionalCameraData();
            if (datos != null) { datos.renderShadows = false; datos.renderPostProcessing = false; datos.antialiasing = AntialiasingMode.None; }
            Construir();
            Fijado = PlayerPrefs.GetInt(PREF, 0) == 1;   // sin preferencia guardada: suelto (HUD mínimo); la guardada se respeta
            grupo.alpha = 0f; cam.enabled = false; activa = false;   // LateUpdate lo activa (y lo funde) cuando toca
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; if (rt != null) rt.Release(); }

        static Sprite Circulo()
        {
            if (circulo != null) return circulo;
            int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int i = 0; i < n * n; i++)
            {
                float x = (i % n) - n / 2f + 0.5f, y = (i / n) - n / 2f + 0.5f;
                float d = Mathf.Sqrt(x * x + y * y);
                px[i] = new Color(1, 1, 1, Mathf.Clamp01(n / 2f - d));
            }
            t.SetPixels(px); t.Apply();
            circulo = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return circulo;
        }

        void Construir()
        {
            var cv = new GameObject("UI_Minimapa", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 20;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            var borde = Img(cv.transform, "Borde", new Vector2(1, 1), new Vector2(-40 - 55, -150), tamano + 10, new Color(0.95f, 0.75f, 0.2f, 0.9f));
            borde.pivot = new Vector2(1, 1);
            grupo = borde.gameObject.AddComponent<CanvasGroup>(); grupo.blocksRaycasts = false;
            marco = Img(borde, "Mascara", new Vector2(0.5f, 0.5f), Vector2.zero, tamano, Color.white);
            marco.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var mapa = new GameObject("Mapa", typeof(RectTransform), typeof(RawImage)); var rm = (RectTransform)mapa.transform; rm.SetParent(marco, false);
            rm.anchorMin = Vector2.zero; rm.anchorMax = Vector2.one; rm.offsetMin = rm.offsetMax = Vector2.zero;
            var ri = mapa.GetComponent<RawImage>(); ri.texture = rt; ri.raycastTarget = false; ri.color = new Color(1, 1, 1, 0.95f);

            flecha = Flecha(marco);
            var ayuda = new GameObject("Ayuda", typeof(RectTransform), typeof(Text)); var ra = (RectTransform)ayuda.transform; ra.SetParent(borde, false);
            ra.anchorMin = ra.anchorMax = new Vector2(0.5f, 0f); ra.pivot = new Vector2(0.5f, 1f); ra.anchoredPosition = new Vector2(0, -6); ra.sizeDelta = new Vector2(300, 28);
            var ta = ayuda.GetComponent<Text>(); ta.font = GestorFuente.Fuente(false); ta.fontSize = 17; ta.alignment = TextAnchor.UpperCenter;
            ta.color = new Color(1, 1, 1, 0.75f); ta.text = "M  mapa   ·   J  bitácora"; ta.raycastTarget = false;
            var sh = ayuda.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f);
            var n = new GameObject("N", typeof(RectTransform), typeof(Text)); var rn = (RectTransform)n.transform; rn.SetParent(borde, false);
            rn.anchorMin = rn.anchorMax = new Vector2(0.5f, 1f); rn.anchoredPosition = new Vector2(0, -14); rn.sizeDelta = new Vector2(30, 30);
            var tn = n.GetComponent<Text>(); tn.font = GestorFuente.Fuente(true); tn.fontSize = 20; tn.alignment = TextAnchor.MiddleCenter; tn.color = new Color(0.1f, 0.1f, 0.12f); tn.text = "N";
        }

        static RectTransform Img(Transform p, string n, Vector2 ancla, Vector2 pos, float tam, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = ancla; r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = new Vector2(tam, tam);
            var im = go.GetComponent<Image>(); im.sprite = Circulo(); im.color = c; im.raycastTarget = false;
            return r;
        }

        static RectTransform Flecha(Transform p)
        {
            var go = new GameObject("Jugador", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(30, 30);
            var t = go.GetComponent<Text>(); t.font = GestorFuente.Fuente(true); t.text = "▲"; t.fontSize = 26; t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 0.35f, 0.25f); t.raycastTarget = false;
            var o = go.AddComponent<Outline>(); o.effectColor = Color.white; o.effectDistance = new Vector2(1.5f, -1.5f);
            return r;
        }

        void BuscarObjetivos()
        {
            foreach (var i in iconos) if (i.icono != null) Destroy(i.icono.gameObject);
            iconos.Clear();
            foreach (var p in FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) Agregar(p.transform, new Color(1f, 0.8f, 0.2f), 14, p);
            foreach (var s in FindObjectsByType<SalidaZona>(FindObjectsSortMode.None)) Agregar(s.transform, new Color(0.45f, 0.9f, 1f), 18, null);
            foreach (var g in FindObjectsByType<DialogoGuia>(FindObjectsSortMode.None)) Agregar(g.transform, Color.white, 12, null);
            var fin = FindFirstObjectByType<FinalJuego>(); if (fin != null) Agregar(fin.transform, new Color(0.45f, 0.95f, 0.5f), 18, null);
            flecha.SetAsLastSibling();
        }

        void Agregar(Transform t, Color c, float tam, PuntoInfo p)
        {
            var r = Img(marco, "Icono", new Vector2(0.5f, 0.5f), Vector2.zero, tam, c);
            r.GetComponent<Outline>();
            var o = r.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.7f);
            iconos.Add((t, r, p));
        }

        void LateUpdate()
        {
            if (cam == null) return;
            if (Guardianes.Jugador.Entrada.Mapa && !PanelAjustes.EstaAbierto)
            {
                Fijado = !Fijado;
                PlayerPrefs.SetInt(PREF, Fijado ? 1 : 0);
            }
            var j = RecorridoHUD.Jugador;
            bool mostrar = Visible && j != null;
            if (mostrar && !activa)
            {
                // al mostrarlo: la cámara primero se coloca sobre el jugador y se habilita; la imagen empieza a fundirse
                // en el fotograma siguiente, cuando el RenderTexture ya tiene una imagen actual (no la antigua)
                cam.transform.SetPositionAndRotation(j.position + Vector3.up * 400f, Quaternion.Euler(90f, 0f, 0f));
                proximaBusqueda = 0f; cam.enabled = true; activa = true; activadaEn = Time.frameCount;
            }
            if (activa && Time.frameCount > activadaEn)
            {
                grupo.alpha = Mathf.MoveTowards(grupo.alpha, mostrar ? 1f : 0f, Time.unscaledDeltaTime * 5f);
                if (!mostrar && grupo.alpha <= 0.001f) { grupo.alpha = 0f; cam.enabled = false; activa = false; }   // oculto: la cámara deja de renderizar
            }
            if (!activa || j == null) return;
            if (Time.unscaledTime >= proximaBusqueda) { proximaBusqueda = Time.unscaledTime + 3f; BuscarObjetivos(); }

            cam.transform.SetPositionAndRotation(j.position + Vector3.up * 400f, Quaternion.Euler(90f, 0f, 0f));
            flecha.localRotation = Quaternion.Euler(0, 0, -j.eulerAngles.y);
            float radio = tamano * 0.5f - 10f;
            foreach (var (obj, icono, punto) in iconos)
            {
                if (obj == null || icono == null) continue;
                bool visible = punto == null || !punto.descubierto;
                icono.gameObject.SetActive(visible);
                if (!visible) continue;
                Vector3 d = obj.position - j.position;
                Vector2 v = new Vector2(d.x, d.z) / alcance * (tamano * 0.5f);
                bool lejos = v.magnitude > radio;
                if (lejos) v = v.normalized * radio;
                icono.anchoredPosition = v;
                icono.localScale = Vector3.one * (lejos ? 0.75f : 1f + (punto != null ? 0.15f * Mathf.Sin(Time.time * 4f) : 0f));
            }
        }
    }
}
