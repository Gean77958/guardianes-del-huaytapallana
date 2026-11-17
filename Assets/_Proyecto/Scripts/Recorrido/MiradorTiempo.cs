using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Guardianes.Jugador;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Mirador del tiempo (Zona 3, antes de la pantalla final): la cámara se eleva hacia el nevado y un "fantasma"
    /// de hielo cubre lo que ocupaba el glaciar en 1976; luego se retira año a año hasta 2006 mientras el contador
    /// baja de 40,2 km² a 17,1 km² (dato del INGEMMET, el mismo del hito "Lo que quedaba del hielo").
    /// El hielo actual es el que pinta el terreno (capas de nieve y hielo); el fantasma marca lo perdido.
    /// Se puede saltar con E / Enter / A.
    /// </summary>
    public class MiradorTiempo : MonoBehaviour
    {
        const float AREA_1976 = 40.2f, AREA_2006 = 17.1f;
        const string FUENTE = "INGEMMET, boletín CPG15-086 (cordillera Huaytapallana, 1976–2006)";

        System.Action alTerminar;
        Vector3 mirador;
        Mesh malla; Color[] colores; float[] alturas; bool[] hieloHoy;
        float h1976, hTope;
        Text tAnio, tArea, tTexto; Image barra; CanvasGroup grupo;

        public static void Iniciar(Vector3 mirador, System.Action alTerminar)
        {
            var go = new GameObject("MiradorTiempo (runtime)");
            var m = go.AddComponent<MiradorTiempo>();
            m.mirador = mirador; m.alTerminar = alTerminar;
        }

        IEnumerator Start()
        {
            var g = FindFirstObjectByType<GuardianJugador>(); if (g != null) g.puedeMoverse = false;
            var camTP = FindFirstObjectByType<CamaraTerceraPersona>();
            var cam = Camera.main != null ? Camera.main.transform : camTP != null ? camTP.transform : null;
            var t = Terrain.activeTerrain;
            if (cam == null || t == null) { Terminar(); yield break; }
            if (camTP != null) camTP.enabled = false;

            Vector3 cumbre = ArmarFantasma(t);
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.enabled && c.isRootCanvas) { c.enabled = false; ocultos.Add(c); }   // el HUD no tapa la vista
            ConstruirUI();
            Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 0.8f);

            // cámara: se eleva detrás del mirador mirando al nevado
            Vector3 hacia = cumbre - mirador; hacia.y = 0f; hacia.Normalize();
            Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
            Vector3 p1 = mirador - hacia * 70f + Vector3.up * 75f;
            Quaternion r1 = Quaternion.LookRotation((Vector3.Lerp(mirador, cumbre, 0.55f) + Vector3.up * 20f) - p1);
            for (float k = 0f; k < 1f; k += Time.deltaTime / 2.5f)
            {
                float s = Mathf.SmoothStep(0f, 1f, k);
                cam.SetPositionAndRotation(Vector3.Lerp(p0, p1, s), Quaternion.Slerp(r0, r1, s));
                grupo.alpha = s;
                Pintar(0f);
                if (Saltar()) break;
                yield return null;
            }
            cam.SetPositionAndRotation(p1, r1); grupo.alpha = 1f;

            // 1976 → 2006: el hielo se retira
            float espera = 1.2f;
            while ((espera -= Time.deltaTime) > 0f && !Saltar()) yield return null;
            for (float k = 0f; k <= 1f; k += Time.deltaTime / 7f)
            {
                Pintar(k);
                int anio = Mathf.RoundToInt(Mathf.Lerp(1976f, 2006f, k));
                float area = Mathf.Lerp(AREA_1976, AREA_2006, k);
                tAnio.text = anio.ToString();
                tArea.text = area.ToString("0.0").Replace('.', ',') + " km² de glaciar";
                barra.fillAmount = area / AREA_1976;
                cam.position = p1 + cam.right * Mathf.Sin(k * Mathf.PI) * 6f;
                if (Saltar()) break;
                yield return null;
            }
            Pintar(1f);
            tAnio.text = "2006"; tArea.text = "17,1 km² de glaciar"; barra.fillAmount = AREA_2006 / AREA_1976;
            tTexto.text = "En 30 años la cordillera perdió el <b>57 %</b> de su hielo: el blanco que ves hoy es lo que queda.\n" +
                          "<size=17><i>Fuente: " + FUENTE + "</i></size>\n\n<size=19>E / Enter / A para continuar</size>";
            espera = 9f;
            yield return null;
            while ((espera -= Time.deltaTime) > 0f && !Saltar()) yield return null;
            Terminar();
        }

        readonly System.Collections.Generic.List<Canvas> ocultos = new System.Collections.Generic.List<Canvas>();

        void Terminar()
        {
            foreach (var c in ocultos) if (c != null) c.enabled = true;
            if (malla != null) Destroy(malla);
            var ui = GameObject.Find("UI_MiradorTiempo"); if (ui != null) Destroy(ui);
            alTerminar?.Invoke();
            Destroy(gameObject);
        }

        float inicio = -1f;
        bool Saltar()
        {
            if (inicio < 0f) inicio = Time.unscaledTime;
            if (Time.unscaledTime - inicio < 0.8f) return false;   // que la tecla del reto anterior no lo salte
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
#endif
            return Mando.Avanzar;
        }

        // ------------------------------------------------------------------ hielo fantasma
        /// Malla que sigue el terreno. Hielo de hoy = capas de nieve/hielo del terreno. Hielo de 1976 = lo de hoy
        /// más todo lo que está por encima de la altura h1976, elegida para que el área total sea 40,2/17,1 veces la de hoy.
        Vector3 ArmarFantasma(Terrain t)
        {
            var td = t.terrainData; var o = t.transform.position;
            const float PASO = 6f;
            int nx = Mathf.Max(2, Mathf.RoundToInt(td.size.x / PASO) + 1), nz = Mathf.Max(2, Mathf.RoundToInt(td.size.z / PASO) + 1);
            int n = nx * nz;
            var v = new Vector3[n]; alturas = new float[n]; hieloHoy = new bool[n]; colores = new Color[n];

            // capas de hielo/nieve del terreno
            var capas = td.terrainLayers;
            var esHielo = new bool[capas.Length];
            for (int i = 0; i < capas.Length; i++)
                esHielo[i] = capas[i] != null && (capas[i].name.Contains("Nieve") || capas[i].name.Contains("Hielo"));
            float[,,] alfa = td.GetAlphamaps(0, 0, td.alphamapWidth, td.alphamapHeight);

            Vector3 cumbre = o; float hMax = float.MinValue;
            int nHoy = 0;
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    float u = x / (float)(nx - 1), w = z / (float)(nz - 1);
                    float h = td.GetInterpolatedHeight(u, w);
                    int i = z * nx + x;
                    v[i] = new Vector3(u * td.size.x, h + 0.8f, w * td.size.z);
                    alturas[i] = h;
                    int ax = Mathf.Clamp(Mathf.RoundToInt(u * (td.alphamapWidth - 1)), 0, td.alphamapWidth - 1);
                    int az = Mathf.Clamp(Mathf.RoundToInt(w * (td.alphamapHeight - 1)), 0, td.alphamapHeight - 1);
                    float s = 0f; for (int c = 0; c < capas.Length; c++) if (esHielo[c]) s += alfa[az, ax, c];
                    hieloHoy[i] = s > 0.5f; if (hieloHoy[i]) nHoy++;
                    if (h > hMax) { hMax = h; cumbre = o + new Vector3(v[i].x, h, v[i].z); }
                }
            if (nHoy == 0) nHoy = n / 6;   // por si el terreno no tiene esas capas

            // altura que da el área de 1976: se suman celdas de abajo hacia arriba
            var orden = (float[])alturas.Clone(); System.Array.Sort(orden);
            int quiere = Mathf.Min(n - 1, Mathf.RoundToInt(nHoy * AREA_1976 / AREA_2006));
            int extra = quiere - nHoy, cuenta = 0; h1976 = orden[0];
            for (int k = n - 1; k >= 0 && cuenta < quiere; k--) { cuenta++; h1976 = orden[k]; }
            hTope = hMax;
            if (extra <= 0) h1976 = hMax;

            var tri = new int[(nx - 1) * (nz - 1) * 6]; int ti = 0;
            for (int z = 0; z < nz - 1; z++)
                for (int x = 0; x < nx - 1; x++)
                {
                    int a = z * nx + x, b = a + 1, c = a + nx, d = c + 1;
                    tri[ti++] = a; tri[ti++] = c; tri[ti++] = b; tri[ti++] = b; tri[ti++] = c; tri[ti++] = d;
                }
            malla = new Mesh { name = "Hielo_1976", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            malla.vertices = v; malla.triangles = tri; malla.colors = colores; malla.RecalculateNormals(); malla.RecalculateBounds();

            var go = new GameObject("Hielo_1976");
            go.transform.SetParent(transform, false); go.transform.position = o;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            var baseMat = Resources.Load<Material>("Mota_Polvo");
            if (baseMat != null)
            {
                var mat = new Material(baseMat) { name = "Hielo_Fantasma" };
                mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
                mat.SetColor("_BaseColor", Color.white);
                mr.sharedMaterial = mat;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return cumbre;
        }

        /// k = 0 (1976) … 1 (2006): el borde del hielo perdido sube hasta desaparecer.
        void Pintar(float k)
        {
            if (malla == null) return;
            float h = Mathf.Lerp(h1976, hTope, Mathf.SmoothStep(0f, 1f, k));
            float borde = Mathf.Max(4f, (hTope - h1976) * 0.06f);
            for (int i = 0; i < colores.Length; i++)
            {
                float a = hieloHoy[i] ? 0f : Mathf.Clamp01((alturas[i] - h) / borde) * 0.62f;
                colores[i] = new Color(0.86f, 0.94f, 1f, a);
            }
            malla.colors = colores;
        }

        // ------------------------------------------------------------------ UI
        void ConstruirUI()
        {
            var go = new GameObject("UI_MiradorTiempo", typeof(Canvas), typeof(CanvasScaler));
            var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 40;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            grupo = go.AddComponent<CanvasGroup>(); grupo.alpha = 0f; grupo.blocksRaycasts = false;
            var f = Guardianes.UI.GestorFuente.Fuente(false); var fb = Guardianes.UI.GestorFuente.Fuente(true);

            var caja = Rect(go.transform, "Caja", new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(900, 210));
            caja.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.06f, 0.1f, 0.72f);
            var t0 = Txt(caja, fb, 20, new Color(0.6f, 0.8f, 1f), new Vector2(0, -16), new Vector2(860, 28)); t0.text = "MIRADOR DEL TIEMPO · ASÍ SE VA EL HIELO DEL APU";
            tAnio = Txt(caja, fb, 64, Color.white, new Vector2(0, -44), new Vector2(860, 76)); tAnio.text = "1976";
            tArea = Txt(caja, f, 26, new Color(1, 1, 1, 0.9f), new Vector2(0, -120), new Vector2(860, 34)); tArea.text = "40,2 km² de glaciar";
            var fondo = Rect(caja, "Barra", new Vector2(0.5f, 1f), new Vector2(0, -164), new Vector2(760, 18));
            fondo.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.12f);
            var lleno = Rect(fondo, "Lleno", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 18));
            barra = lleno.gameObject.AddComponent<Image>(); barra.color = new Color(0.75f, 0.9f, 1f);
            barra.type = Image.Type.Filled; barra.fillMethod = Image.FillMethod.Horizontal; barra.fillAmount = 1f;
            barra.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);

            var pie = Rect(go.transform, "Pie", new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1100, 150));
            pie.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.06f, 0.1f, 0.6f);
            tTexto = Txt(pie, f, 24, Color.white, new Vector2(0, -14), new Vector2(1040, 130)); tTexto.supportRichText = true;
            tTexto.text = "El velo blanco marca hasta dónde llegaba el glaciar en 1976.";
        }

        static RectTransform Rect(Transform p, string n, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; return r;
        }

        static Text Txt(Transform p, Font f, int tam, Color c, Vector2 pos, Vector2 caja)
        {
            var r = Rect(p, "Texto", new Vector2(0.5f, 1f), pos, caja);
            var t = r.gameObject.AddComponent<Text>(); t.font = f; t.fontSize = tam; t.color = c; t.alignment = TextAnchor.UpperCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(2, -2);
            return t;
        }
    }
}
