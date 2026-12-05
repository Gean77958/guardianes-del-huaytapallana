using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Guardianes.Audio;
using F = Guardianes.UI.EstiloLibro.F;
using M = Guardianes.UI.EstiloMenus;

namespace Guardianes.UI
{
    /// <summary>
    /// Ventana de Ajustes armada por código (sirve en el menú y en la pausa), presentada como un cuaderno de expedición:
    /// SONIDO (general, música, ambiente, efectos) · PANTALLA (pantalla completa, calidad gráfica) · JUEGO (dificultad).
    /// Mismos valores y persistencia que antes: GestorAudio.Vol*, Screen.fullScreen, QualitySettings + PlayerPrefs "calidad",
    /// Dificultad.Experto; al cerrar se llama a PlayerPrefs.Save().
    /// Uso: PanelAjustes.Abrir();
    /// </summary>
    public static class PanelAjustes
    {
        static GameObject abierto;

        public static bool EstaAbierto => abierto != null;

        public static void Abrir(Action alCerrar = null)
        {
            if (abierto != null) return;
            M.AsegurarEventSystem();
            var cv = M.Lienzo("UI_Ajustes", 80);
            abierto = cv.gameObject;
            var raiz = cv.transform;

            var velo = M.Pleno(raiz, "Velo").gameObject.AddComponent<Image>(); velo.color = new Color(0.02f, 0.05f, 0.06f, 0.84f);
            var libro = M.Libro(raiz, new Vector2(1440f, 820f), out var izq, out var der);
            libro.gameObject.AddComponent<AparecerUI>().desde = new Vector2(0f, -40f);
            float pw = izq.sizeDelta.x, ancho = pw - 108f;
            var controles = new List<Selectable>();

            // ---------- página izquierda: sonido
            M.Encabezado(izq, "Ajustes", "Ajustes");
            M.Seccion(izq, "SONIDO", new Vector2(54f, -124f), ancho);
            float y = -146f;
            controles.Add(M.Deslizador(izq, "Sonido", "General", new Vector2(54f, y), ancho, GestorAudio.VolGeneral, v => GestorAudio.VolGeneral = v)); y -= 74f;
            controles.Add(M.Deslizador(izq, "Musica", "Música", new Vector2(54f, y), ancho, GestorAudio.VolMusica, v => GestorAudio.VolMusica = v)); y -= 74f;
            controles.Add(M.Deslizador(izq, "Ico/Hoja", "Ambiente", new Vector2(54f, y), ancho, GestorAudio.VolAmbiente, v => GestorAudio.VolAmbiente = v)); y -= 74f;
            controles.Add(M.Deslizador(izq, "Efectos", "Efectos", new Vector2(54f, y), ancho, GestorAudio.VolEfectos, v => { GestorAudio.VolEfectos = v; GestorAudio.Sfx("ui_hover", 0.8f, 0f); }));
            var ichu = EstiloLibro.S("Ilus/Ichu");
            if (ichu != null) { var im = M.Img(izq, ichu, new Vector2(0f, 0f), new Vector2(150f, 130f), new Vector2(200f, 200f), M.A(EstiloLibro.Sepia, 0.55f)); im.preserveAspect = true; }

            // ---------- página derecha: pantalla y juego
            M.Encabezado(der, "Pantalla", "Pantalla y juego");
            M.Seccion(der, "PANTALLA", new Vector2(54f, -124f), ancho);
            bool completa = Screen.fullScreen;
            controles.Add(M.Casilla(der, "Pantalla", "Pantalla completa", new Vector2(54f, -146f), ancho, () => completa, () =>
            {
                completa = !completa;
                Screen.fullScreen = completa;
            }));
            controles.Add(M.Selector(der, "Calidad", "Calidad gráfica", new Vector2(54f, -220f), ancho, Calidad, d =>
            {
                int n = Mathf.Max(1, QualitySettings.names.Length);
                QualitySettings.SetQualityLevel(((QualitySettings.GetQualityLevel() + d) % n + n) % n, true);
                PlayerPrefs.SetInt("calidad", QualitySettings.GetQualityLevel());
            }));

            M.Seccion(der, "JUEGO", new Vector2(54f, -326f), ancho);
            controles.Add(M.Selector(der, "Ico/Huella", "Dificultad", new Vector2(54f, -348f), ancho, () => Dificultad.Nombre, d => { Dificultad.Experto = !Dificultad.Experto; }));
            var exp = M.Texto(der, "Experto: el aliento dura menos, los errores restan el doble, cargas menos residuos y hay que acercarse más a cada lugar. Se aplica al entrar a la siguiente zona.",
                              F.Cursiva, 18f, EstiloLibro.Sepia, new Vector2(0f, 1f), new Vector2(84f, -428f), new Vector2(ancho - 40f, 90f), TextAlignmentOptions.TopLeft);

            var guardado = M.Texto(der, "Los cambios se guardan solos.", F.Cursiva, 18f, M.A(EstiloLibro.Sepia, 0.85f), new Vector2(0f, 0f),
                                   new Vector2(60f, 70f), new Vector2(300f, 30f), TextAlignmentOptions.MidlineLeft);
            guardado.rectTransform.pivot = new Vector2(0f, 0.5f);
            var volver = M.Boton(der, "Volver", "Volver", new Vector2(1f, 0f), new Vector2(-150f, 70f), new Vector2(250f, 64f), () => Cerrar(alCerrar), false, 24f);
            controles.Add(volver);
            M.Encadenar(controles);

            cv.gameObject.AddComponent<CerrarConVolver>().alCerrar = alCerrar;
            cv.gameObject.AddComponent<SeleccionInicial>().objetivo = controles[0].gameObject;
        }

        public static void Cerrar(Action alCerrar = null)
        {
            if (abierto != null) UnityEngine.Object.Destroy(abierto);
            abierto = null;
            PlayerPrefs.Save();
            alCerrar?.Invoke();
        }

        static string Calidad()
        {
            var n = QualitySettings.names;
            int q = QualitySettings.GetQualityLevel();
            return q >= 0 && q < n.Length ? n[q] : q.ToString();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AplicarGuardado()
        {
            if (PlayerPrefs.HasKey("calidad"))
            {
                int q = PlayerPrefs.GetInt("calidad");
                if (q >= 0 && q < QualitySettings.names.Length) QualitySettings.SetQualityLevel(q, true);
            }
        }

        /// Cierra con Esc o B. En las zonas, Esc ya lo gestiona la pausa (RecorridoHUD), así que aquí solo se atiende B.
        class CerrarConVolver : MonoBehaviour
        {
            public Action alCerrar; bool enZona;
            void Start() { enZona = FindFirstObjectByType<Guardianes.Recorrido.RecorridoHUD>() != null; }
            void Update()
            {
#if ENABLE_INPUT_SYSTEM
                var k = UnityEngine.InputSystem.Keyboard.current; var g = UnityEngine.InputSystem.Gamepad.current;
                bool esc = !enZona && k != null && k.escapeKey.wasPressedThisFrame;
                bool b = g != null && g.buttonEast.wasPressedThisFrame;
                if (esc || b) Cerrar(alCerrar);
#endif
            }
        }

        class SeleccionInicial : MonoBehaviour
        {
            public GameObject objetivo;
            IEnumerator Start() { yield return null; M.Seleccionar(objetivo); }
        }
    }
}
