using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;
using P = Guardianes.EditorTools.CrearPruebaArteHolotna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Recorrido libre en Carlos_ArtTest (solo esa escena; nada de esto entra en la build ni toca las zonas).
    ///
    /// Por qué hacía falta: LimiteRecorrido se crea solo al dar Play en cualquier escena con hitos
    /// ([RuntimeInitializeOnLoadMethod] + SceneManager.sceneLoaded) y Carlos_ArtTest tiene 7 hitos. La versión
    /// anterior de esta herramienta solo lo apagaba si se entraba a Play desde su menú; con el botón Play normal no
    /// actuaba y el corredor de 40 m seguía activo.
    ///
    /// Ahora hay dos capas:
    ///   1. En la escena hay un LimiteRecorrido DESACTIVADO ("=== PRUEBAS (solo Carlos_ArtTest) ==="). El propio
    ///      LimiteRecorrido.Crear() no crea otro si ya existe uno, así que el corredor nunca se arma ni pone apachetas.
    ///   2. Con cualquier forma de entrar a Play, mientras la escena activa sea Carlos_ArtTest, este vigilante apaga
    ///      cualquier LimiteRecorrido que esté activo (por si alguien borra o activa el de la capa 1).
    /// Se conserva el límite del mundo (GuardianJugador.limiteMundo, ±490 m) y todas las mecánicas.
    /// Los 48 bordes de la laguna siguen activos; una opción aparte los apaga solo si bajo el agua hay suelo.
    /// </summary>
    [InitializeOnLoad]
    public static class ProbarCarlosArtTest
    {
        const string MENU = "Guardianes/Pruebas/";
        const string RAIZ_PRUEBAS = "=== PRUEBAS (solo Carlos_ArtTest) ===";
        const string LIMITE_PRUEBAS = "LimiteRecorrido (desactivado: recorrido libre)";
        const string K_LIMITE = "Guardianes.ProbarArtTest.LimiteActivo";   // false por defecto = recorrido libre
        const string K_SIN_BORDES = "Guardianes.ProbarArtTest.SinBordes";
        const string K_SALTO = "Guardianes.ProbarArtTest.SaltoInicial";
        const string K_VERIF = "Guardianes.ProbarArtTest.Verificando";
        static readonly Vector3 NEVADO = new Vector3(-150f, 330f, 2050f);

        static readonly List<Collider> bordesApagados = new List<Collider>();
        static bool avisado;

        static ProbarCarlosArtTest()
        {
            EditorApplication.playModeStateChanged += CambioPlay;
            EditorApplication.update += Vigilar;
            EditorApplication.update += PasoVerificacion;
        }

        static bool EsPrueba => SceneManager.GetActiveScene().path == P.PRUEBA;
        static bool EnPrueba => EditorApplication.isPlaying && EsPrueba;

        // ================================================================== preparar la escena (capa 1)
        [MenuItem(MENU + "Preparar Carlos_ArtTest para recorrido libre", priority = 0)]
        static void PrepararMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Prueba ArtTest] Sal de Play para preparar la escena."); return; }
            if (!AbrirPrueba(true)) return;
            Debug.Log("[Prueba ArtTest] " + Preparar());
        }

        /// Idempotente: crea (o reutiliza) un LimiteRecorrido desactivado en su propia raíz y guarda la escena.
        static string Preparar()
        {
            var esc = SceneManager.GetActiveScene();
            if (esc.path != P.PRUEBA) return "La escena activa no es Carlos_ArtTest; no se modificó nada.";
            var raiz = P.BuscarRaiz(esc, RAIZ_PRUEBAS);
            if (raiz == null)
            {
                raiz = new GameObject(RAIZ_PRUEBAS);
                SceneManager.MoveGameObjectToScene(raiz, esc);
                Undo.RegisterCreatedObjectUndo(raiz, "Preparar recorrido libre");
            }
            var t = raiz.transform.Find(LIMITE_PRUEBAS);
            if (t == null)
            {
                var go = new GameObject(LIMITE_PRUEBAS);
                Undo.RegisterCreatedObjectUndo(go, "Preparar recorrido libre");
                go.transform.SetParent(raiz.transform, false);
                t = go.transform;
            }
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);   // activo: así LimiteRecorrido.Crear() lo encuentra
            var lim = t.GetComponent<LimiteRecorrido>();
            if (lim == null) lim = Undo.AddComponent<LimiteRecorrido>(t.gameObject);
            lim.enabled = false;                                          // desactivado: nunca arma el corredor
            EditorUtility.SetDirty(lim);
            int otros = 0;
            foreach (var l in Object.FindObjectsByType<LimiteRecorrido>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (l != lim) otros++;
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            return "Carlos_ArtTest preparada: '" + RAIZ_PRUEBAS + "/" + LIMITE_PRUEBAS + "' (componente desactivado)" +
                   (otros > 0 ? "; ojo: hay " + otros + " LimiteRecorrido más guardados en la escena." : ".");
        }

        // ================================================================== menús de Play
        [MenuItem(MENU + "▶ Play en Carlos_ArtTest desde la orilla sur", priority = 1)]
        static void PlayOrillaSur()
        {
            if (EditorApplication.isPlaying || !AbrirPrueba(true)) return;
            SessionState.SetString(K_SALTO, "sur");
            EditorApplication.EnterPlaymode();
        }

        [MenuItem(MENU + "Límite de 40 m activo (como en las zonas)", priority = 20)]
        static void AlternarLimite()
        {
            bool activo = !SessionState.GetBool(K_LIMITE, false);
            SessionState.SetBool(K_LIMITE, activo);
            var lim = Object.FindFirstObjectByType<LimiteRecorrido>(FindObjectsInactive.Include);
            if (activo && lim != null) lim.enabled = true;               // se arma el corredor real, para comparar
            Aviso(activo ? "Límite de 40 m activo, como en las zonas." : "Recorrido libre: sin límite de 40 m.");
        }
        [MenuItem(MENU + "Límite de 40 m activo (como en las zonas)", true)]
        static bool AlternarLimiteOk() { Menu.SetChecked(MENU + "Límite de 40 m activo (como en las zonas)", SessionState.GetBool(K_LIMITE, false)); return EnPrueba; }

        [MenuItem(MENU + "Bordes de la laguna desactivados (caminar por el fondo)", priority = 21)]
        static void AlternarBordes()
        {
            if (SessionState.GetBool(K_SIN_BORDES, false)) { RestaurarBordes(); SessionState.SetBool(K_SIN_BORDES, false); Aviso("Bordes de la laguna activos otra vez."); return; }
            if (!SueloBajoElAgua(out string informe)) { Debug.LogWarning("[Prueba ArtTest] " + informe); Aviso("No se quitan los bordes: " + informe); return; }
            SessionState.SetBool(K_SIN_BORDES, true);
            ApagarBordes();
            Aviso("Bordes de la laguna desactivados. " + informe);
        }
        [MenuItem(MENU + "Bordes de la laguna desactivados (caminar por el fondo)", true)]
        static bool AlternarBordesOk() { Menu.SetChecked(MENU + "Bordes de la laguna desactivados (caminar por el fondo)", SessionState.GetBool(K_SIN_BORDES, false)); return EnPrueba; }

        [MenuItem(MENU + "Ir a la orilla sur (vista al nevado) #&1", priority = 40)] static void IrSur() => Saltar("sur");
        [MenuItem(MENU + "Ir a la orilla norte (bloques de morrena) #&2", priority = 41)] static void IrNorte() => Saltar("norte");
        [MenuItem(MENU + "Ir a la orilla este (Hito 3) #&3", priority = 42)] static void IrEste() => Saltar("este");
        [MenuItem(MENU + "Ir a la orilla oeste #&4", priority = 43)] static void IrOeste() => Saltar("oeste");
        [MenuItem(MENU + "Ir a la orilla sur (vista al nevado) #&1", true)] static bool IrSurOk() => EnPrueba;
        [MenuItem(MENU + "Ir a la orilla norte (bloques de morrena) #&2", true)] static bool IrNorteOk() => EnPrueba;
        [MenuItem(MENU + "Ir a la orilla este (Hito 3) #&3", true)] static bool IrEsteOk() => EnPrueba;
        [MenuItem(MENU + "Ir a la orilla oeste #&4", true)] static bool IrOesteOk() => EnPrueba;

        // ================================================================== ciclo de Play (capa 2)
        static void CambioPlay(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode) avisado = false;
            if (s == PlayModeStateChange.ExitingPlayMode || s == PlayModeStateChange.EnteredEditMode)
            {
                // la escena vuelve sola a su estado guardado; además se reactiva lo tocado y se borran las opciones
                RestaurarBordes();
                SessionState.EraseBool(K_LIMITE); SessionState.EraseBool(K_SIN_BORDES); SessionState.EraseString(K_SALTO);
            }
        }

        /// Cada tick del editor en Play dentro de Carlos_ArtTest, entre o no por los menús.
        static void Vigilar()
        {
            if (!EnPrueba) return;
            if (!SessionState.GetBool(K_LIMITE, false))
            {
                int apagados = 0;
                foreach (var l in Object.FindObjectsByType<LimiteRecorrido>(FindObjectsSortMode.None))
                    if (l.enabled) { l.enabled = false; apagados++; }
                if (apagados > 0 || !avisado)
                {
                    avisado = true;
                    Debug.Log("[Prueba ArtTest] Recorrido libre en Carlos_ArtTest" + (apagados > 0 ? " (se apagaron " + apagados + " LimiteRecorrido activos)." : "."));
                }
            }
            if (SessionState.GetBool(K_SIN_BORDES, false)) ApagarBordes();

            string salto = SessionState.GetString(K_SALTO, "");
            if (salto.Length > 0 && Object.FindFirstObjectByType<GuardianJugador>() != null && Time.frameCount > 2)
            {
                SessionState.SetString(K_SALTO, "");
                Saltar(salto);
            }
        }

        // ================================================================== bordes de la laguna
        static List<Collider> Bordes()
        {
            var l = new List<Collider>();
            var rec = P.BuscarRaiz(SceneManager.GetActiveScene(), "=== RECORRIDO (generado) ===");
            var g = rec != null ? rec.transform.Find("Borde_Laguna") : null;
            if (g != null) l.AddRange(g.GetComponentsInChildren<Collider>(true));
            return l;
        }

        static void ApagarBordes() { foreach (var c in Bordes()) if (c.enabled) { c.enabled = false; bordesApagados.Add(c); } }
        static void RestaurarBordes() { foreach (var c in bordesApagados) if (c != null) c.enabled = true; bordesApagados.Clear(); }

        /// Recorre la laguna cada 2 m: bajo el agua debe haber un collider (el terreno). Informa la profundidad máxima.
        static bool SueloBajoElAgua(out string informe)
        {
            if (!Laguna(out Vector2 c, out float nivel)) { informe = "no se encontró la laguna."; return false; }
            var bordes = Bordes();
            if (bordes.Count == 0) { informe = "no hay bordes que quitar."; return false; }
            var t = Terrain.activeTerrain;
            if (t == null) { informe = "no hay terreno."; return false; }
            var gj = Object.FindFirstObjectByType<GuardianJugador>();
            float pendMax = gj != null && gj.TryGetComponent(out CharacterController cc) ? cc.slopeLimit : 45f;
            int muestras = 0, sinSuelo = 0, empinadas = 0; float hondo = 0f, rMax = 0f;
            foreach (var b in bordes) rMax = Mathf.Max(rMax, Vector2.Distance(c, new Vector2(b.transform.position.x, b.transform.position.z)));
            var ignorar = new HashSet<Collider>(bordes);
            for (float x = -rMax; x <= rMax; x += 2f)
                for (float z = -rMax; z <= rMax; z += 2f)
                {
                    var p = new Vector3(c.x + x, nivel + 6f, c.y + z);
                    if (t.SampleHeight(p) + t.transform.position.y >= nivel) continue;   // fuera del agua
                    muestras++;
                    bool suelo = false;
                    foreach (var h in Physics.RaycastAll(p, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (ignorar.Contains(h.collider) || h.collider.GetComponentInParent<GuardianJugador>() != null) continue;
                        suelo = true; hondo = Mathf.Max(hondo, nivel - h.point.y);
                        if (Vector3.Angle(h.normal, Vector3.up) > pendMax) empinadas++;
                        break;
                    }
                    if (!suelo) sinSuelo++;
                }
            if (muestras == 0) { informe = "no se encontró agua sobre el terreno."; return false; }
            if (sinSuelo > 0) { informe = sinSuelo + " de " + muestras + " puntos de la laguna no tienen suelo con collider: el Guardián podría caer."; return false; }
            informe = "Hay suelo en los " + muestras + " puntos comprobados: el Guardián camina por el fondo, hasta " + hondo.ToString("0.0") + " m bajo el agua" +
                      (empinadas > 0 ? " (" + Mathf.RoundToInt(100f * empinadas / muestras) + " % del fondo supera " + pendMax.ToString("0") + "°: ahí puede atascarse)." : ".");
            return true;
        }

        // ================================================================== saltos a las orillas
        static void Saltar(string orilla)
        {
            if (!EnPrueba) return;
            var gj = Object.FindFirstObjectByType<GuardianJugador>();
            if (gj == null || !PuntoOrilla(orilla, out Vector3 pos, out Vector3 dir, out string nombre)) { Aviso("No se encontró el Guardián, el terreno o la laguna."); return; }
            if (SessionState.GetBool(K_LIMITE, false)) { SessionState.SetBool(K_LIMITE, false); Vigilar(); }   // el límite lo devolvería
            Mover(gj, pos, dir);
            Aviso("Guardián en la " + nombre + ".");
        }

        static void Mover(GuardianJugador gj, Vector3 pos, Vector3 dir)
        {
            var cc = gj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            gj.transform.SetPositionAndRotation(pos, dir.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(dir, Vector3.up) : gj.transform.rotation);
            if (cc != null) cc.enabled = true;
            if (gj.camara != null) gj.camara.yaw = gj.transform.eulerAngles.y;
        }

        /// Punto 6 m tierra adentro desde la línea del agua en la dirección de esa orilla, sobre el terreno.
        static bool PuntoOrilla(string orilla, out Vector3 pos, out Vector3 dir, out string nombre)
        {
            pos = dir = Vector3.zero;
            float ang;
            switch (orilla)
            {
                case "norte": ang = 115f; nombre = "orilla norte (bloques de morrena)"; break;
                case "este": ang = 10f; nombre = "orilla este (Hito 3)"; break;
                case "oeste": ang = 180f; nombre = "orilla oeste"; break;
                default: ang = 270f; nombre = "orilla sur (vista al nevado)"; break;
            }
            var t = Terrain.activeTerrain;
            if (t == null || !Laguna(out Vector2 c, out float nivel)) return false;
            var d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            float r = 5f;
            for (; r < 140f; r += 0.5f)
            {
                var q = c + d * r;
                if (t.SampleHeight(new Vector3(q.x, 0f, q.y)) + t.transform.position.y > nivel + 0.05f) break;
            }
            var p2 = c + d * (r + 6f);
            pos = new Vector3(p2.x, Alto(t, p2) + 0.15f, p2.y);
            Vector3 mirar = orilla == "sur" ? NEVADO : new Vector3(c.x, pos.y, c.y);
            dir = mirar - pos; dir.y = 0f; dir.Normalize();
            return true;
        }

        static float Alto(Terrain t, Vector2 p) => t.SampleHeight(new Vector3(p.x, 0f, p.y)) + t.transform.position.y;

        static bool Laguna(out Vector2 centro, out float nivel)
        {
            var esc = SceneManager.GetActiveScene();
            Transform l = null;
            var agua = P.BuscarRaiz(esc, MejorarAguaGlaciarPrueba.RAIZ);
            if (agua != null) l = agua.transform.Find("Laguna_Turquesa");
            if (l == null) { var puna = P.BuscarRaiz(esc, "=== PUNA (generado) ==="); if (puna != null) l = puna.transform.Find("Laguna"); }
            centro = l != null ? new Vector2(l.position.x, l.position.z) : Vector2.zero;
            nivel = l != null ? l.position.y - (l.name == "Laguna_Turquesa" ? 0.02f : 0f) : 0f;
            return l != null;
        }

        static void Aviso(string texto)
        {
            Debug.Log("[Prueba ArtTest] " + texto);
            if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso(texto, 4f);
        }

        static bool AbrirPrueba(bool preguntar)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(P.PRUEBA) == null) { Debug.LogError("[Prueba ArtTest] No existe " + P.PRUEBA); return false; }
            if (EsPrueba) return true;
            if (preguntar && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
            return true;
        }

        // ================================================================== modo batch: preparar y verificar EN PLAY
        /// "Unity.exe -batchmode -projectPath . -executeMethod Guardianes.EditorTools.ProbarCarlosArtTest.BatchPrepararYVerificar"
        /// (sin -quit: el método sale solo). Prepara la escena, entra a Play con el botón normal (sin menús) y comprueba
        /// durante varios segundos que el límite no existe ni se reactiva, que el Guardián llega a las 4 orillas y a
        /// puntos lejanos, que limiteMundo sigue actuando y que hitos, HUD, índice y recolector funcionan.
        public static void BatchPrepararYVerificar()
        {
            try
            {
                AbrirPrueba(false);
                Debug.Log("[Prueba ArtTest] " + Preparar());
                SessionState.SetInt(K_VERIF, 1);
                SessionState.SetFloat(K_VERIF + ".t0", -1f);
                EditorApplication.EnterPlaymode();   // tras la recarga de dominio sigue PasoVerificacion
            }
            catch (System.Exception e) { Debug.LogError("[Prueba ArtTest] " + e); EditorApplication.Exit(1); }
        }

        static readonly List<string> fallos = new List<string>();
        static int paso; static float tPaso; static Vector3 objetivo; static string objetivoNombre;
        static readonly string[] orillas = { "sur", "norte", "este", "oeste" };

        static void PasoVerificacion()
        {
            int estado = SessionState.GetInt(K_VERIF, 0);
            if (estado == 0) return;
            if (!EditorApplication.isPlaying)
            {
                if (estado == 2 && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    int f = SessionState.GetInt(K_VERIF + ".fallos", 0);
                    SessionState.EraseInt(K_VERIF);
                    Debug.Log("[Prueba ArtTest] VERIFICACIÓN EN PLAY: " + (f == 0 ? "OK" : f + " FALLOS"));
                    EditorApplication.Exit(f == 0 ? 0 : 4);
                }
                return;
            }
            if (estado != 1) return;
            float t = Time.realtimeSinceStartup;
            if (SessionState.GetFloat(K_VERIF + ".t0", -1f) < 0f) { SessionState.SetFloat(K_VERIF + ".t0", t); paso = 0; tPaso = t; fallos.Clear(); return; }
            if (t - tPaso < 1.5f) return;                     // deja correr varios frames entre pasos (Update/LateUpdate reales)
            tPaso = t;
            var gj = Object.FindFirstObjectByType<GuardianJugador>();
            var terreno = Terrain.activeTerrain;
            void Ok(bool c, string m) { Debug.Log("[Prueba ArtTest] " + (c ? "OK  " : "FALLO ") + m); if (!c) fallos.Add(m); }

            switch (paso)
            {
                case 0:
                    Ok(EsPrueba, "la escena en Play es Carlos_ArtTest");
                    Ok(gj != null && terreno != null, "hay Guardián y terreno");
                    var todos = Object.FindObjectsByType<LimiteRecorrido>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    int activos = 0; foreach (var l in todos) if (l.enabled) activos++;
                    Ok(activos == 0, "ningún LimiteRecorrido activo (" + todos.Length + " en escena, " + activos + " activos)");
                    Ok(GameObject.Find("LimiteRecorrido (runtime)") == null, "no se creó 'LimiteRecorrido (runtime)'");
                    Ok(GameObject.Find("Apachetas_Limite") == null, "no se armaron las apachetas del corredor");
                    Ok(RecorridoHUD.Instancia != null, "HUD del recorrido activo");
                    Ok(IndiceSalud.Instancia != null, "índice de salud activo (" + (IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor.ToString("0") : "-") + ")");
                    Ok(RecolectorResiduos.Instancia != null, "recolector de residuos activo");
                    Ok(Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None).Length == 7, "7 hitos en escena");
                    int bordesOn = 0; foreach (var b in Bordes()) if (b.enabled) bordesOn++;
                    Ok(bordesOn == 48, "48 bordes de la laguna activos (" + bordesOn + ")");
                    Ok(SueloBajoElAgua(out string inf), "suelo bajo el agua: " + inf);
                    break;
                case 1: case 3: case 5: case 7:                       // saltar a una orilla
                {
                    string o = orillas[(paso - 1) / 2];
                    PuntoOrilla(o, out objetivo, out Vector3 dir, out objetivoNombre);
                    Mover(gj, objetivo, dir);
                    break;
                }
                case 2: case 4: case 6: case 8:                       // ¿sigue allí tras varios frames?
                {
                    float d = Vector2.Distance(new Vector2(gj.transform.position.x, gj.transform.position.z), new Vector2(objetivo.x, objetivo.z));
                    Ok(d < 1.5f, "el Guardián sigue en la " + objetivoNombre + " tras 1,5 s (desvío " + d.ToString("0.0") + " m; a " +
                                 P.DistSendero(new Vector2(objetivo.x, objetivo.z)).ToString("0") + " m del sendero)");
                    break;
                }
                case 9:                                               // caminar de verdad con el CharacterController, lejos del corredor
                {
                    var p0 = new Vector3(-300f, 0f, -300f); p0.y = Alto(terreno, new Vector2(p0.x, p0.z)) + 0.2f;
                    Mover(gj, p0, Vector3.right);
                    var cc = gj.GetComponent<CharacterController>();
                    for (int i = 0; i < 60; i++) cc.Move(new Vector3(0.25f, -0.05f, 0f));   // 15 m hacia el este
                    objetivo = gj.transform.position; objetivoNombre = "zona suroeste (-300, -300), a pie";
                    Ok(gj.transform.position.x > p0.x + 8f, "el Guardián camina 15 m lejos del corredor (avanzó " + (gj.transform.position.x - p0.x).ToString("0.0") + " m)");
                    break;
                }
                case 10:
                {
                    float d = Vector2.Distance(new Vector2(gj.transform.position.x, gj.transform.position.z), new Vector2(objetivo.x, objetivo.z));
                    Ok(d < 1.5f, "sigue en la " + objetivoNombre + " (a " + P.DistSendero(new Vector2(objetivo.x, objetivo.z)).ToString("0") + " m del sendero; desvío " + d.ToString("0.0") + " m)");
                    var todos2 = Object.FindObjectsByType<LimiteRecorrido>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    int activos2 = 0; foreach (var l in todos2) if (l.enabled) activos2++;
                    Ok(activos2 == 0 && GameObject.Find("LimiteRecorrido (runtime)") == null, "el límite no se reactivó ni se recreó tras " + (t - SessionState.GetFloat(K_VERIF + ".t0", t)).ToString("0") + " s de Play");
                    // límite del mundo: más allá de ±490 m debe recolocarlo
                    var borde = new Vector3(497f, 0f, 0f); borde.y = Alto(terreno, new Vector2(490f, 0f)) + 0.5f;
                    Mover(gj, borde, Vector3.right);
                    break;
                }
                case 11:
                    Ok(Mathf.Abs(gj.transform.position.x) <= 490.01f, "limiteMundo sigue activo: x = " + gj.transform.position.x.ToString("0.0") + " (puesto en 497)");
                    // hitos: ir al Hito 3 y comprobar que se descubre
                    var h3 = GameObject.Find("Hito_3_Laguna");
                    if (h3 != null) { var p = h3.transform.position + new Vector3(3f, 0f, 0f); p.y = Alto(terreno, new Vector2(p.x, p.z)) + 0.2f; Mover(gj, p, Vector3.left); }
                    break;
                case 12:
                {
                    var hito3 = GameObject.Find("Hito_3_Laguna");
                    var pi = hito3 != null ? hito3.GetComponent<PuntoInfo>() : null;
                    Ok(pi != null && pi.descubierto, "el Hito 3 se descubre al acercarse (hitos funcionan)");
                    SessionState.SetInt(K_VERIF + ".fallos", fallos.Count);
                    SessionState.SetInt(K_VERIF, 2);
                    EditorApplication.ExitPlaymode();
                    break;
                }
            }
            paso++;
        }
    }
}
