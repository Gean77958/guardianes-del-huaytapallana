using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;
using P = Guardianes.EditorTools.CrearPruebaArteHolotna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Prototipo SOLO para Carlos_ArtTest: misiones por sector (SectoresZona) en su propia raíz
    /// "=== SECTORES (prueba) ===" y reparto equilibrado de los 15 residuos existentes (5 por sector), moviendo los que
    /// sobran en un sector al que le faltan (sin duplicar ni borrar ninguno). Repetir el menú es seguro: si ya hay 5 por
    /// sector no mueve nada.
    ///   · Pampa de la Apacheta: hitos 1, 2 y 5 · observar un queñual.
    ///   · Laguna y bofedal: hitos 3 y 4 · observar el cóndor que sobrevuela el oeste de la laguna.
    ///   · Mirador del apu: hitos 6 y 7 · observar las vicuñas que pastan cerca del mirador.
    /// </summary>
    /// Solo para la prueba en Play: lee la tecla E desde el bucle del juego.
    public class SondaTecla : MonoBehaviour
    {
        public bool pulsada;
        void Update() { var k = UnityEngine.InputSystem.Keyboard.current; pulsada = k != null && k.eKey.isPressed; }
    }

    public static class ArmarSectoresPrueba
    {
        const string RAIZ = "=== SECTORES (prueba) ===";
        const string U = "Armar sectores";
        const int POR_SECTOR = 5;

        static readonly (string nombre, string[] hitos, EspecieSector especie, string alCompletar)[] DEF =
        {
            ("Pampa de la Apacheta", new[] { "Hito_1_", "Hito_2_", "Hito_5_" }, EspecieSector.Quenual,
                "Los queñuales de la pampa siguen en pie y el camino de la apacheta está limpio."),
            ("Laguna y bofedal", new[] { "Hito_3_", "Hito_4_" }, EspecieSector.Condor,
                "La orilla y el bofedal quedan sin basura: el agua de deshielo llega limpia a la laguna."),
            ("Mirador del apu", new[] { "Hito_6_", "Hito_7_" }, EspecieSector.Vicuna,
                "Las vicuñas pastan tranquilas cerca del mirador: la puna limpia también es su casa."),
        };

        [MenuItem("Guardianes/Pruebas/Armar sectores en Carlos_ArtTest", priority = 61)]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Sectores] Sal de Play."); return; }
            if (SceneManager.GetActiveScene().path != P.PRUEBA)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
            }
            var log = new List<string>();
            bool ok = Armar(log);
            foreach (var l in log) Debug.Log("[Sectores] " + l);
            EditorUtility.DisplayDialog("Sectores", (ok ? "Listo.\n\n" : "No se armó.\n\n") + string.Join("\n", log), "OK");
        }

        /// Unity.exe -batchmode -projectPath . -executeMethod Guardianes.EditorTools.ArmarSectoresPrueba.BatchArmarYVerificar -salida <carpeta capturas>
        public static void BatchArmarYVerificar()
        {
            try
            {
                EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
                var log = new List<string>();
                bool ok = Armar(log);
                foreach (var l in log) Debug.Log("[Sectores] " + l);
                if (!ok) { EditorApplication.Exit(2); return; }
                var a = System.Environment.GetCommandLineArgs(); string dir = Path.GetFullPath("Library/Capturas/Sectores");
                for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-salida") dir = a[i + 1];
                SessionState.SetString(K_VERIF + ".dir", dir);
                SessionState.SetInt(K_VERIF, 1);
                EditorApplication.EnterPlaymode();
            }
            catch (System.Exception e) { Debug.LogError("[Sectores] " + e); EditorApplication.Exit(1); }
        }

        // ================================================================== armar
        static bool Armar(List<string> log)
        {
            var esc = SceneManager.GetActiveScene();
            if (esc.path != P.PRUEBA) { log.Add("La escena activa no es Carlos_ArtTest."); return false; }
            var rec = P.BuscarRaiz(esc, "=== RECORRIDO (generado) ===");
            var hitos = rec != null ? rec.transform.Find("Hitos_Informacion") : null;
            if (hitos == null) { log.Add("Falta RECORRIDO/Hitos_Informacion."); return false; }

            var sectores = new List<Sector>();
            var usados = new HashSet<PuntoInfo>();
            foreach (var d in DEF)
            {
                var lista = new List<PuntoInfo>();
                foreach (var pref in d.hitos)
                    foreach (Transform h in hitos)
                        if (h.name.StartsWith(pref) && h.TryGetComponent(out PuntoInfo pi)) { lista.Add(pi); usados.Add(pi); }
                if (lista.Count != d.hitos.Length) { log.Add(d.nombre + ": se esperaban " + d.hitos.Length + " hitos y hay " + lista.Count + "."); return false; }
                sectores.Add(new Sector { nombre = d.nombre, hitos = lista.ToArray(), especie = d.especie, alCompletar = d.alCompletar });
            }
            int total = hitos.GetComponentsInChildren<PuntoInfo>(true).Length;
            if (usados.Count != total) { log.Add("Hay " + total + " hitos y los sectores cubren " + usados.Count + "."); return false; }

            if (!Redistribuir(sectores, log)) return false;

            var raiz = P.BuscarRaiz(esc, RAIZ);
            if (raiz == null) { raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, esc); Undo.RegisterCreatedObjectUndo(raiz, U); }
            for (int i = raiz.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);
            var go = new GameObject("SectoresZona");
            Undo.RegisterCreatedObjectUndo(go, U);
            go.transform.SetParent(raiz.transform, false);
            var z = go.AddComponent<SectoresZona>();
            z.sectores = sectores.ToArray();
            z.recompensa = 5f;
            EditorUtility.SetDirty(z);
            // prototipo de equilibrio: ganancia decreciente solo en esta escena (las zonas no cambian)
            var indice = Object.FindFirstObjectByType<IndiceSalud>();
            if (indice != null) { Undo.RecordObject(indice, U); indice.gananciaDecreciente = true; EditorUtility.SetDirty(indice); log.Add("Índice de salud: ganancia decreciente activada en Carlos_ArtTest (base × (100 − índice) / 60)."); }
            else log.Add("Aviso: no hay IndiceSalud en la escena.");
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            foreach (var s in sectores)
            {
                var n = new List<string>(); foreach (var h in s.hitos) n.Add(h.name);
                log.Add(s.nombre + ": " + string.Join(", ", n) + " · especie " + SectoresZona.Nombre(s.especie) + " (radio " + SectoresZona.Radio(s.especie) + " m)");
            }
            log.Add("3 sectores cubren los " + total + " hitos; recompensa +" + z.recompensa + " por sector.");
            return true;
        }

        static Sector SectorDe(List<Sector> ss, Vector3 p)
        {
            Sector mejor = null; float dm = float.MaxValue;
            foreach (var s in ss) foreach (var h in s.hitos)
            {
                var d = h.transform.position - p; d.y = 0f;
                if (d.sqrMagnitude < dm) { dm = d.sqrMagnitude; mejor = s; }
            }
            return mejor;
        }

        // ================================================================== reparto de residuos (5 por sector)
        static bool Redistribuir(List<Sector> ss, List<string> log)
        {
            var residuos = new List<Residuo>(Object.FindObjectsByType<Residuo>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            if (residuos.Count != ss.Count * POR_SECTOR) { log.Add("Se esperaban " + ss.Count * POR_SECTOR + " residuos y hay " + residuos.Count + "; no se reparte."); return false; }
            var de = new Dictionary<Sector, List<Residuo>>();
            foreach (var s in ss) de[s] = new List<Residuo>();
            foreach (var r in residuos) de[SectorDe(ss, r.transform.position)].Add(r);
            string Conteo() { var l = new List<string>(); foreach (var s in ss) l.Add(s.nombre + " " + de[s].Count); return string.Join(", ", l); }
            log.Add("Residuos por sector antes: " + Conteo());

            var t = P.BuscarTerreno();
            var sitio = new SitioResiduo(ss, t);
            int movidos = 0;
            foreach (var receptor in ss)
            {
                while (de[receptor].Count < POR_SECTOR)
                {
                    // donante: el sector con más residuos; se mueve su residuo más alejado de sus propios hitos
                    Sector donante = null; foreach (var s in ss) if (de[s].Count > POR_SECTOR && (donante == null || de[s].Count > de[donante].Count)) donante = s;
                    if (donante == null) { log.Add("No hay residuos que sobren para " + receptor.nombre + "."); return false; }
                    Residuo r = null; float peor = -1f;
                    foreach (var x in de[donante])
                    {
                        float dh = float.MaxValue;
                        foreach (var h in donante.hitos) { var d = h.transform.position - x.transform.position; d.y = 0f; dh = Mathf.Min(dh, d.magnitude); }
                        if (dh > peor) { peor = dh; r = x; }
                    }
                    if (!sitio.Buscar(receptor, out Vector3 p, out string info)) { log.Add("Sin sitio libre en " + receptor.nombre + " (" + info + ")."); return false; }
                    float sobre = r.transform.position.y - (t.SampleHeight(r.transform.position) + t.transform.position.y);
                    var antes = r.transform.position;
                    Undo.RecordObject(r.transform, U);
                    r.transform.position = new Vector3(p.x, t.SampleHeight(p) + t.transform.position.y + Mathf.Clamp(sobre, -0.05f, 0.3f), p.z);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r.transform);
                    Undo.RecordObject(r, U);
                    r.cercaLaguna = false;                                   // ya no está junto a la laguna
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                    de[donante].Remove(r); de[receptor].Add(r); sitio.Ocupar(p);
                    movidos++;
                    log.Add("Movido " + r.name + " (" + (r.tipo != null ? r.tipo.nombre : "?") + ") de " + donante.nombre + " " + antes.ToString("F0") + " → " + receptor.nombre + " " + r.transform.position.ToString("F0") + " · " + info);
                }
            }
            log.Add("Residuos por sector después: " + Conteo() + " (" + movidos + " movidos, total " + residuos.Count + ").");
            return true;
        }

        /// Sitios para residuos: en el sector, a 12–60 m de un hito suyo (fuera del radio de 9 m con que se descubre),
        /// a 3–18 m del sendero (visible sin pisarlo), lejos de contenedores, acopios, flora, rocas y otros residuos.
        class SitioResiduo
        {
            readonly List<Sector> ss; readonly Terrain t;
            readonly List<Bounds> obst = new List<Bounds>();
            readonly List<Vector2> otros = new List<Vector2>(), cont = new List<Vector2>(), hitos = new List<Vector2>();
            readonly List<Vector2> quenuales = new List<Vector2>(), vicunas = new List<Vector2>();
            readonly Vector2 lago; readonly float rLago, nivel;

            public SitioResiduo(List<Sector> ss, Terrain t)
            {
                this.ss = ss; this.t = t;
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (r is ParticleSystemRenderer || r.GetComponentInParent<Residuo>() != null) continue;
                    var b = r.bounds; if (b.size.x > 25f || b.size.z > 25f) continue;
                    obst.Add(b);
                }
                foreach (var r in Object.FindObjectsByType<Residuo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) otros.Add(XZ(r.transform.position));
                foreach (var c in Object.FindObjectsByType<Contenedor>(FindObjectsSortMode.None)) cont.Add(XZ(c.transform.position));
                foreach (var p in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) hitos.Add(XZ(p.transform.position));
                foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (mr.name.StartsWith("Quenua")) quenuales.Add(XZ(mr.transform.position));
                foreach (var v in Object.FindObjectsByType<Guardianes.Ambiente.Vicuna>(FindObjectsSortMode.None)) vicunas.Add(XZ(v.transform.position));
                var agua = P.BuscarRaiz(SceneManager.GetActiveScene(), MejorarAguaGlaciarPrueba.RAIZ);
                var lag = agua != null ? agua.transform.Find("Laguna_Turquesa") : null;
                lago = lag != null ? XZ(lag.position) : P.LAGO; nivel = lag != null ? lag.position.y : 35.6f; rLago = P.LAGO_R + 10f;
            }

            public void Ocupar(Vector3 p) => otros.Add(XZ(p));

            public bool Buscar(Sector s, out Vector3 mejorP, out string info)
            {
                mejorP = Vector3.zero; info = ""; float mejor = float.MinValue; int n = 0;
                foreach (var h in s.hitos)
                {
                    var hc = XZ(h.transform.position);
                    for (float r = 12f; r <= 60f; r += 3f)
                        for (float a = 0f; a < 360f; a += 15f)
                        {
                            var p = hc + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r;
                            var p3 = new Vector3(p.x, 0f, p.y); p3.y = t.SampleHeight(p3) + t.transform.position.y;
                            if (SectorDe(ss, p3) != s) continue;
                            float ds = P.DistSendero(p); if (ds < 3f || ds > 18f) continue;
                            bool ok = true;
                            foreach (var q in hitos) if ((q - p).sqrMagnitude < 144f) { ok = false; break; }
                            if (!ok) continue;
                            foreach (var q in cont) if ((q - p).sqrMagnitude < 144f) { ok = false; break; }   // lejos de contenedores y acopios
                            if (!ok) continue;
                            // fuera del alcance de la especie del sector: observarla es una acción aparte, no un efecto de recoger
                            if (s.especie == EspecieSector.Quenual) foreach (var q in quenuales) if ((q - p).sqrMagnitude < 15f * 15f) { ok = false; break; }
                            if (s.especie == EspecieSector.Vicuna) foreach (var q in vicunas) if ((q - p).sqrMagnitude < 52f * 52f) { ok = false; break; }   // 24 m + 25 m que deambulan
                            if (!ok) continue;
                            if ((p - lago).sqrMagnitude < rLago * rLago && p3.y < nivel + 0.5f) continue;   // agua
                            var td = t.terrainData; var o = t.transform.position;
                            if (td.GetSteepness((p.x - o.x) / td.size.x, (p.y - o.z) / td.size.z) > 22f) continue;
                            foreach (var b in obst) if (b.SqrDistance(p3) < 2.5f * 2.5f && b.max.y > p3.y - 0.5f) { ok = false; break; }
                            if (!ok) continue;
                            float dmin = float.MaxValue; foreach (var q in otros) dmin = Mathf.Min(dmin, (q - p).sqrMagnitude);
                            dmin = Mathf.Sqrt(dmin);
                            if (dmin < 20f) continue;
                            n++;
                            float puntaje = Mathf.Min(dmin, 60f) - 0.5f * Mathf.Abs(ds - 7f) - 0.15f * r;   // repartido, junto al sendero, cerca del hito
                            if (puntaje > mejor) { mejor = puntaje; mejorP = p3; info = "a " + r.ToString("0") + " m de " + h.name + ", " + ds.ToString("0") + " m del sendero, " + dmin.ToString("0") + " m del residuo más cercano"; }
                        }
                }
                if (n == 0) info = "ningún candidato cumple las condiciones";
                return n > 0;
            }
        }

        static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);

        // ================================================================== verificación EN PLAY
        const string K_VERIF = "Guardianes.Sectores.Verificando";
        static IEnumerator<float> rutina; static float esperar; static readonly List<string> fallos = new List<string>();

        [InitializeOnLoadMethod]
        static void Registrar() => EditorApplication.update += Paso;

        static void Paso()
        {
            int estado = SessionState.GetInt(K_VERIF, 0);
            if (estado == 0) return;
            if (!EditorApplication.isPlaying)
            {
                if (estado == 2 && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    int f = SessionState.GetInt(K_VERIF + ".fallos", 0);
                    SessionState.EraseInt(K_VERIF);
                    Debug.Log("[Sectores] VERIFICACIÓN EN PLAY: " + (f == 0 ? "OK" : f + " FALLOS"));
                    EditorApplication.Exit(f == 0 ? 0 : 4);
                }
                return;
            }
            if (estado != 1) return;
            if (rutina == null) { rutina = Prueba(); esperar = Time.realtimeSinceStartup + 2f; fallos.Clear(); }
            if (Time.realtimeSinceStartup < esperar) return;
            bool sigue;
            try { sigue = rutina.MoveNext(); }
            catch (System.Exception e) { Debug.LogError("[Sectores] " + e); fallos.Add("excepción"); sigue = false; }
            if (sigue) { esperar = Time.realtimeSinceStartup + rutina.Current; return; }
            SessionState.SetInt(K_VERIF + ".fallos", fallos.Count);
            SessionState.SetInt(K_VERIF, 2);
            rutina = null;
            EditorApplication.ExitPlaymode();
        }

        static void Ok(bool c, string m) { Debug.Log("[Sectores] " + (c ? "OK  " : "FALLO ") + m); if (!c) fallos.Add(m); }

        static void Mover(GuardianJugador gj, Vector3 pos)
        {
            var t = Terrain.activeTerrain;
            pos.y = t.SampleHeight(pos) + t.transform.position.y + 0.15f;
            var cc = gj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            gj.transform.position = pos;
            if (cc != null) cc.enabled = true;
        }

        static Contenedor ContenedorPara(Vector3 desde, CategoriaResiduo cat, bool correcto)
        {
            Contenedor mejor = null; float dm = float.MaxValue;
            foreach (var c in Contenedor.Todos)
                if (c != null && c.activo && (c.categoria == cat) == correcto)
                { float d = (c.transform.position - desde).sqrMagnitude; if (d < dm) { dm = d; mejor = c; } }
            return mejor;
        }

        /// Deposita lo que lleva (todo bien clasificado) en el acopio activo más cercano y comprueba que cada
        /// clasificación correcta sume exactamente la ganancia real (base 3 × (100 − índice) / 60 si es decreciente).
        static IEnumerator<float> Vaciar(GuardianJugador gj, RecolectorResiduos rec)
        {
            var ind = IndiceSalud.Instancia;
            while (rec.Carga.Count > 0)
            {
                var tipo = rec.Carga[rec.Seleccion];
                var c = ContenedorPara(gj.transform.position, tipo.categoria, true);
                if (c == null) { Ok(false, "no hay contenedor activo para " + tipo.nombre); yield break; }
                Mover(gj, c.transform.position + c.transform.forward * 0.9f); yield return 0.25f;
                int n = rec.Carga.Count; float antes = ind.Valor;
                rec.Interactuar();
                float esperado = ind.gananciaDecreciente ? IndiceSalud.GananciaReal(rec.puntosCorrecto, antes) : rec.puntosCorrecto;
                depositosBien++;
                if (!Mathf.Approximately(ind.UltimoCambio, esperado)) { depositosMalCalculados++; Debug.Log("[Sectores] ganancia " + ind.UltimoCambio + " distinta de la esperada " + esperado + " con índice " + antes); }
                yield return 0.15f;
                if (rec.Carga.Count != n - 1) { Ok(false, "no se pudo depositar " + tipo.nombre); yield break; }
            }
        }
        static int depositosBien, depositosMalCalculados;

        static IEnumerator<float> Recoger(GuardianJugador gj, RecolectorResiduos rec, Residuo r)
        {
            Mover(gj, r.transform.position + Vector3.right); yield return 0.2f;
            int n = rec.Carga.Count; rec.Interactuar(); yield return 0.15f;
            if (rec.Carga.Count != n + 1) Ok(false, "no se pudo recoger " + r.name);
        }

        // ------------------------------------------------------------------ teclado virtual (Input System real)
        static UnityEngine.InputSystem.Keyboard teclado;
        static UnityEngine.InputSystem.InputSettings ajustesOriginales;
        /// Pulsa o suelta E en un teclado virtual: pasa por la acción Player/Interact igual que una tecla real.
        static void TeclaE(bool pulsada)
        {
            if (teclado == null) return;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(teclado, pulsada
                ? new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.E)
                : new UnityEngine.InputSystem.LowLevel.KeyboardState());
        }

        /// Cámara del Guardián mirando hacia el cóndor (o girada «desvio» grados), lo más arriba que permite la cámara.
        static void Apuntar(GuardianJugador gj, Transform objetivo, float desvio = 0f)
        {
            var d = objetivo.position - gj.transform.position; d.y = 0f;
            gj.camara.yaw = Quaternion.LookRotation(d).eulerAngles.y + desvio;
            gj.camara.pitch = -15f;                                   // el mínimo de CamaraTerceraPersona: mirar al cielo
        }

        static string TextoValorHUD()
        {
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None)) if (t.text.EndsWith(" / 100")) return t.text;
            return "";
        }

        static bool PopupCon(string valor)
        {
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None)) if (t.isActiveAndEnabled && t.text.Contains(valor)) return true;
            return false;
        }

        /// Lleva el índice a un valor exacto: primero sube por encima con Sumar y luego baja con Restar (las bajadas son exactas).
        static void Fijar(IndiceSalud ind, float objetivo)
        {
            if (ind.Valor < objetivo + 1f) ind.Sumar(1000f, "prueba: subir");
            ind.Restar(ind.Valor - objetivo, "prueba: fijar " + objetivo);
        }

        static IEnumerator<float> Prueba()
        {
            var gj = Object.FindFirstObjectByType<GuardianJugador>();
            var rec = RecolectorResiduos.Instancia; var ind = IndiceSalud.Instancia; var z = SectoresZona.Instancia;
            var hud = Object.FindFirstObjectByType<HUDSectores>();
            string dir = SessionState.GetString(K_VERIF + ".dir", Path.GetFullPath("Library/Capturas/Sectores"));
            Directory.CreateDirectory(dir);
            depositosBien = depositosMalCalculados = 0;
            Ok(SceneManager.GetActiveScene().path == P.PRUEBA, "la escena en Play es Carlos_ArtTest");
            Ok(gj != null && rec != null && ind != null && z != null && hud != null && RecorridoHUD.Instancia != null && gj != null && gj.camara != null,
               "Guardián, cámara, recolector, índice, SectoresZona, panel de sectores y HUD activos");
            if (gj == null || rec == null || ind == null || z == null || hud == null || gj.camara == null) yield break;
            Ok(ind.gananciaDecreciente && Mathf.Approximately(ind.Valor, 40f), "la escena usa la ganancia decreciente y el índice empieza en " + ind.Valor.ToString("0.#"));
            // en modo batch no hay ventana Game con foco y el Input System manda el teclado al editor, no al juego:
            // durante la prueba se usa una COPIA en memoria de los ajustes que envía la entrada al juego (el asset no se toca)
            ajustesOriginales = UnityEngine.InputSystem.InputSystem.settings;
            var ajustes = Object.Instantiate(ajustesOriginales);
            ajustes.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            ajustes.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEngine.InputSystem.InputSystem.settings = ajustes;
            teclado = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("Teclado_Prueba");
            teclado.MakeCurrent();
            yield return 0.3f;
            // comprobación previa: el evento se aplica en la siguiente actualización del Input System (se espera hasta 1 s)
            // se lee desde el bucle del juego (SondaTecla.Update): desde el editor el Input System devuelve otra copia del estado
            var sonda = new GameObject("_SondaTecla").AddComponent<SondaTecla>();
            bool llega = false, suelta = false;
            for (float t = 0f; t < 1f && !llega; t += 0.05f) { TeclaE(true); yield return 0.05f; llega = sonda.pulsada; }
            for (float t = 0f; t < 1f && !suelta; t += 0.05f) { TeclaE(false); yield return 0.05f; suelta = !sonda.pulsada; }
            Object.Destroy(sonda.gameObject);
            Ok(llega && suelta, "el teclado virtual llega al juego (E pulsada y soltada)");

            // ---- reparto
            var unicos = new HashSet<int>(); foreach (var r in Residuo.Activos) unicos.Add(r.GetInstanceID());
            int todos = Object.FindObjectsByType<Residuo>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Ok(Residuo.Activos.Count == 15 && unicos.Count == 15 && todos == 15, "15 residuos en escena, sin duplicados");
            foreach (var s in z.sectores) Ok(s.ResiduosTotal == 5 && s.ejemplares.Count > 0, s.nombre + ": 5 residuos y " + s.ejemplares.Count + " ejemplares de " + SectoresZona.Nombre(s.especie));
            yield return 0.6f;
            Ok(hud.TextoActual.Contains("Sectores restaurados: 0/3"), "panel al empezar: «Sectores restaurados: 0/3»");
            Captura(dir, "01_inicio_pampa_0de3", gj);

            // ================================================================ índice: 40, 70 y 90 con acciones reales
            var pampa = z.sectores[0];
            var lp = new List<Residuo>(pampa.residuos);
            var inicio = ContenedorPara(gj.transform.position, CategoriaResiduo.Plastico, true);   // contenedores del inicio (activos)
            float valorAntes = 0f;
            IEnumerator<float> Clasificar(Residuo r, bool bien)
            {
                var e = Recoger(gj, rec, r); while (e.MoveNext()) yield return e.Current;
                var tipo = rec.Carga[rec.Seleccion];
                Contenedor c = null; float dm = float.MaxValue;
                foreach (var x in Contenedor.Todos)
                    if (x.activo && x.Estacion == null && (x.categoria == tipo.categoria) == bien)
                    { float d = (x.transform.position - inicio.transform.position).sqrMagnitude; if (d < dm) { dm = d; c = x; } }
                Mover(gj, c.transform.position + c.transform.forward * 0.9f); yield return 0.3f;
                valorAntes = ind.Valor; rec.Interactuar(); yield return 0.6f;
            }
            // 40
            var it = Clasificar(lp[0], true); while (it.MoveNext()) yield return it.Current;
            Ok(Mathf.Approximately(valorAntes, 40f) && Mathf.Approximately(ind.UltimoCambio, 3f) && Mathf.Approximately(ind.Valor, 43f),
               "con índice 40, una clasificación correcta suma +" + ind.UltimoCambio.ToString("0.###") + " → " + ind.Valor.ToString("0.###"));
            Ok(TextoValorHUD() == "43 / 100", "HUD del índice: «" + TextoValorHUD() + "»");
            // 70
            Fijar(ind, 70f); yield return 0.3f;
            it = Clasificar(lp[1], true); while (it.MoveNext()) yield return it.Current;
            string pop15 = (1.5f).ToString("0.#");
            Ok(Mathf.Approximately(valorAntes, 70f) && Mathf.Approximately(ind.UltimoCambio, 1.5f) && Mathf.Approximately(ind.Valor, 71.5f),
               "con índice 70, la misma acción suma +" + ind.UltimoCambio.ToString("0.###") + " → " + ind.Valor.ToString("0.###"));
            Ok(TextoValorHUD() == (71.5f).ToString("0.#") + " / 100" && PopupCon("+" + pop15), "HUD «" + TextoValorHUD() + "» y texto flotante «+" + pop15 + "» visibles");
            Captura(dir, "02_indice_70_suma_1coma5", gj);
            // 90
            Fijar(ind, 90f); yield return 0.3f;
            it = Clasificar(lp[2], true); while (it.MoveNext()) yield return it.Current;
            string pop05 = (0.5f).ToString("0.#");
            Ok(Mathf.Approximately(valorAntes, 90f) && Mathf.Approximately(ind.UltimoCambio, 0.5f) && Mathf.Approximately(ind.Valor, 90.5f),
               "con índice 90, la misma acción suma +" + ind.UltimoCambio.ToString("0.###") + " → " + ind.Valor.ToString("0.###"));
            Ok(TextoValorHUD() == (90.5f).ToString("0.#") + " / 100" && PopupCon("+" + pop05), "HUD «" + TextoValorHUD() + "» y texto flotante «+" + pop05 + "»");
            // penalización intacta
            it = Clasificar(lp[3], false); while (it.MoveNext()) yield return it.Current;
            Ok(Mathf.Approximately(ind.UltimoCambio, -2f) && Mathf.Approximately(ind.Valor, 88.5f),
               "penalización intacta: contenedor equivocado con 90,5 → " + ind.UltimoCambio.ToString("+0.#;-0.#") + " → " + ind.Valor.ToString("0.###"));
            // sin redondeos que pierdan ganancias pequeñas
            Fijar(ind, 99.9f); float a99 = ind.Valor; ind.Sumar(3f, "prueba: ganancia pequeña");
            Ok(ind.UltimoCambio > 0f && Mathf.Abs(ind.UltimoCambio - IndiceSalud.GananciaReal(3f, a99)) < 1e-5f && ind.Valor > a99,
               "las ganancias pequeñas se conservan: con " + a99.ToString("0.0") + " suma +" + ind.UltimoCambio.ToString("0.#####"));
            // rango 0–100
            ind.Sumar(100000f, "prueba: tope"); float tope = ind.Valor;
            ind.Restar(100000f, "prueba: suelo"); float suelo = ind.Valor;
            Ok(Mathf.Approximately(tope, 100f) && Mathf.Approximately(suelo, 0f), "rango 0–100 respetado (tope " + tope + ", suelo " + suelo + ")");
            // umbral de la segunda estrella (FinalJuego usa índice ≥ 70; FinalJuego no está en esta escena: se comprueba valor y HUD)
            Fijar(ind, 69.95f); yield return 0.3f;
            string h6995 = TextoValorHUD(); bool e6995 = ind.Valor >= 70f;
            Fijar(ind, 70f); yield return 0.3f;
            string h70 = TextoValorHUD(); bool e70 = ind.Valor >= 70f;
            Ok(!e6995 && h6995 == (69.9f).ToString("0.#") + " / 100" && e70 && h70 == "70 / 100",
               "umbral de 70: con 69,95 el HUD muestra «" + h6995 + "» y no hay segunda estrella; con 70 muestra «" + h70 + "» y sí");
            Fijar(ind, 40f); yield return 0.3f;
            Ok(Mathf.Approximately(ind.Valor, 40f), "índice devuelto a 40 para recorrer los sectores como en una partida");

            var premios = new Dictionary<string, int>(); var premioOk = new Dictionary<string, bool>();
            System.Action<float, string> oyente = (c, m) =>
            {
                if (m == null || !m.EndsWith(" restaurado")) return;
                premios.TryGetValue(m, out int n); premios[m] = n + 1;
                float antes = ind.Valor - c;                       // Cambiar ya aplicó el cambio
                premioOk[m] = Mathf.Approximately(c, IndiceSalud.GananciaReal(z.recompensa, antes));
            };
            ind.OnMotivo += oyente;

            for (int si = 0; si < z.sectores.Length; si++)
            {
                var s = z.sectores[si];
                string N = s.nombre;
                Mover(gj, s.hitos[0].transform.position + new Vector3(3f, 0f, 2f)); yield return 0.8f;
                Ok(z.Actual == s && hud.TextoActual.Contains(N.ToUpperInvariant()), "al entrar, el panel muestra «" + N + "»");

                foreach (var h in s.hitos) { Mover(gj, h.transform.position + new Vector3(2f, 0f, 1f)); yield return 0.6f; }
                Ok(s.HitosOk && !s.completo, N + ": hitos " + s.HitosVistos + "/" + s.HitosTotal + " y NO se completa solo con ellos");

                // recoger todo lo que queda (vaciando al llenarse); lo último se queda en la mochila sin clasificar
                foreach (var r in new List<Residuo>(s.residuos))
                {
                    if (!r.gameObject.activeSelf) continue;
                    if (rec.Carga.Count >= rec.capacidad) { var v = Vaciar(gj, rec); while (v.MoveNext()) yield return v.Current; }
                    var e = Recoger(gj, rec, r); while (e.MoveNext()) yield return e.Current;
                }
                yield return 0.4f;
                Ok(s.ResiduosRecogidos == 5 && s.ResiduosBien < 5 && !s.completo, N + ": 5/5 recogidos y " + s.ResiduosBien + "/5 clasificados → aún NO completo");

                if (si == 1)
                {
                    var tipo = rec.Carga[rec.Seleccion];
                    var mal = ContenedorPara(gj.transform.position, tipo.categoria, false);
                    Mover(gj, mal.transform.position + mal.transform.forward * 0.9f); yield return 0.3f;
                    int b0 = s.ResiduosBien; rec.Interactuar(); yield return 0.4f;
                    Residuo devuelto = null; foreach (var r in s.residuos) if (r.gameObject.activeSelf) devuelto = r;
                    Ok(Mathf.Approximately(ind.UltimoCambio, -2f) && s.ResiduosBien == b0 && devuelto != null && !s.completo,
                       N + ": contenedor equivocado → −2, el residuo vuelve al suelo y el sector sigue incompleto");
                    Captura(dir, "03_error_clasificacion", gj);
                    if (devuelto != null) { var e = Recoger(gj, rec, devuelto); while (e.MoveNext()) yield return e.Current; }
                }
                var vac = Vaciar(gj, rec); while (vac.MoveNext()) yield return vac.Current;
                yield return 0.3f;
                Ok(s.ResiduosOk, N + ": bien clasificados " + s.ResiduosBien + "/5");

                if (s.especie == EspecieSector.Condor)
                {
                    Ok(!s.especieVista && !s.completo, N + ": con hitos y residuos hechos, el cóndor NO se registró por cercanía");
                    var cond = s.ejemplares[0];
                    var cc = cond.GetComponent<Guardianes.Ambiente.Condor>();
                    // a) justo debajo del cóndor, con E mantenida 3 s: fuera de pantalla → no se registra
                    bool vistaA = false;
                    for (float t = 0f; t < 3f; t += 0.1f)
                    {
                        Mover(gj, cond.position + new Vector3(4f, 0f, 0f)); Apuntar(gj, cond); TeclaE(true);
                        yield return 0.1f;
                        vistaA |= z.CondorEnVista;
                    }
                    TeclaE(false); yield return 0.2f;
                    Ok(!s.especieVista && !vistaA, N + ": debajo del cóndor (a ~67 m sobre la cabeza) con E mantenida 3 s: fuera de pantalla, NO se registra");
                    // b) desde el centro de su vuelo pero mirando al lado contrario, E mantenida 3 s → no se registra
                    var centro = cc != null ? cc.centro : cond.position;
                    Mover(gj, centro);
                    bool vistaB = false;
                    for (float t = 0f; t < 3f; t += 0.1f) { Apuntar(gj, cond, 180f); TeclaE(true); yield return 0.1f; vistaB |= z.CondorEnVista; }
                    TeclaE(false); yield return 0.2f;
                    Ok(!s.especieVista && !vistaB && z.ProgresoObservar == 0f, N + ": mirando al lado contrario con E mantenida 3 s: NO se registra");
                    // c) a la vista, sin pulsar: aparece la indicación pero no avanza
                    for (float t = 0f; t < 1f; t += 0.1f) { Apuntar(gj, cond); yield return 0.1f; }
                    Ok(z.CondorEnVista && hud.TextoObservar.StartsWith("Mantén E · Observar cóndor") && z.ProgresoObservar == 0f && !s.especieVista,
                       N + ": a la vista aparece «" + hud.TextoObservar + "» y sin pulsar no avanza");
                    // d) mantener 0,8 s y soltar → se cancela
                    float maxP = 0f;
                    for (float t = 0f; t < 0.8f; t += 0.05f) { Apuntar(gj, cond); TeclaE(true); yield return 0.05f; maxP = Mathf.Max(maxP, z.ProgresoObservar); }
                    Captura(dir, "04_condor_observando", gj);
                    float barra = hud.ProgresoMostrado;
                    TeclaE(false);
                    for (float t = 0f; t < 0.4f; t += 0.05f) { Apuntar(gj, cond); yield return 0.05f; }
                    Ok(maxP > 0.3f && maxP < 1f && barra > 0.2f && z.ProgresoObservar == 0f && !s.especieVista,
                       N + ": mantener 0,8 s llena la barra hasta " + Mathf.RoundToInt(maxP * 100f) + " % y al soltar se cancela (vuelve a 0, sin registro)");
                    // e) mantener y girar la cámara a mitad → se cancela aunque siga pulsada
                    maxP = 0f;
                    for (float t = 0f; t < 0.7f; t += 0.05f) { Apuntar(gj, cond); TeclaE(true); yield return 0.05f; maxP = Mathf.Max(maxP, z.ProgresoObservar); }
                    for (float t = 0f; t < 1.2f; t += 0.05f) { Apuntar(gj, cond, 120f); TeclaE(true); yield return 0.05f; }
                    float pGiro = z.ProgresoObservar; TeclaE(false); yield return 0.2f;
                    Ok(maxP > 0.2f && pGiro == 0f && !s.especieVista, N + ": si el cóndor sale de la pantalla a mitad (llegó a " + Mathf.RoundToInt(maxP * 100f) + " %), se cancela aunque E siga pulsada");
                    // f) mantener con el cóndor a la vista el tiempo requerido → se registra
                    float t0 = Time.time, tReg = -1f;
                    for (float t = 0f; t < 2.5f && tReg < 0f; t += 0.05f)
                    {
                        Apuntar(gj, cond); TeclaE(true); yield return 0.05f;
                        if (s.especieVista) tReg = Time.time - t0;
                    }
                    TeclaE(false); yield return 0.5f;
                    Ok(s.especieVista && tReg >= 1.4f && s.especieDetalle.Contains("en pantalla"),
                       N + ": manteniendo E con el cóndor a la vista se registra a los " + tReg.ToString("0.00") + " s (" + s.especieDetalle + ")");
                    Ok(s.completo, N + ": sector completo tras observar el cóndor");
                }
                else
                {
                    bool yaVista = s.especieVista;
                    Ok(yaVista || !s.completo, N + ": sin observar la especie NO se completa");
                    Transform cerca = null; float dm = float.MaxValue;
                    foreach (var t in s.ejemplares) if (t != null) { var d = t.position - gj.transform.position; d.y = 0f; if (d.sqrMagnitude < dm) { dm = d.sqrMagnitude; cerca = t; } }
                    Mover(gj, cerca.position + new Vector3(SectoresZona.Radio(s.especie) * 0.5f, 0f, 0f)); yield return 0.8f;
                    Ok(s.especieVista && s.completo, N + ": " + SectoresZona.Nombre(s.especie) + " observado (" + s.especieDetalle + ") → sector completo");
                }
                string motivo = "Sector " + N + " restaurado";
                yield return 1.5f;
                premios.TryGetValue(motivo, out int veces); premioOk.TryGetValue(motivo, out bool bienCalculado);
                Ok(veces == 1 && bienCalculado, N + ": recompensa entregada una sola vez y con la ganancia decreciente (base 5)");
                Ok(hud.TextoActual.Contains("Sectores restaurados: " + (si + 1) + "/3"), "el panel muestra «Sectores restaurados: " + (si + 1) + "/3»");
                Captura(dir, "05_" + (si + 1) + "_restaurado_" + (si + 1) + "de3", gj);
            }
            ind.OnMotivo -= oyente;
            UnityEngine.InputSystem.InputSystem.RemoveDevice(teclado); teclado = null;
            if (ajustesOriginales != null) { var tmp = UnityEngine.InputSystem.InputSystem.settings; UnityEngine.InputSystem.InputSystem.settings = ajustesOriginales; if (tmp != ajustesOriginales) Object.Destroy(tmp); }

            Ok(depositosBien > 0 && depositosMalCalculados == 0, "las " + depositosBien + " clasificaciones correctas del recorrido sumaron exactamente 3 × (100 − índice) / 60");
            Ok(z.Completos == 3, "los 3 sectores restaurados");
            int limites = 0; foreach (var l in Object.FindObjectsByType<LimiteRecorrido>(FindObjectsSortMode.None)) if (l.enabled) limites++;
            int abiertos = 0; foreach (var e in EstacionAcopio.Todas) if (e.Activa) abiertos++;
            Ok(RecorridoHUD.Instancia != null && limites == 0 && abiertos == 2 && rec.capacidad == 3, "HUD anterior, recorrido libre, acopios (2 abiertos) y capacidad 3 intactos");
            Ok(ind.Valor < 100f, "zona completa sin errores de más: el índice termina en " + ind.Valor.ToString("0.0") + " (con las reglas anteriores se llegaba a 100)");
            Captura(dir, "06_final_3de3", gj);
            var k = KPIsPartida.Instancia;
            Debug.Log("[Sectores] KPIs: recogidos " + (k != null ? k.Recogidos : -1) + ", bien " + (k != null ? k.Bien : -1) + ", mal " + (k != null ? k.Mal : -1) + ", índice final " + ind.Valor.ToString("0.00"));
        }

        // ================================================================== capturas reales del HUD
        /// Renderiza la cámara del juego y TODOS los canvas del HUD (se pasan un momento a "Screen Space - Camera") en una
        /// textura de 1920×1080 y otra de 1280×1024, y mide si el panel de sectores se cruza con otro panel visible.
        static void Captura(string dir, string nombre, GuardianJugador gj)
        {
            var cam = Camera.main;
            if (cam == null) { Ok(false, "sin cámara para capturar " + nombre); return; }
            foreach (var (w, h) in new[] { (1920, 1080), (1280, 1024) })
            {
                var canvases = new List<(Canvas c, RenderMode m, Camera wc, float pd)>();
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) canvases.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
                var rt = new RenderTexture(w, h, 24);
                var prevT = cam.targetTexture;
                cam.targetTexture = rt;
                foreach (var x in canvases) { x.c.renderMode = RenderMode.ScreenSpaceCamera; x.c.worldCamera = cam; x.c.planeDistance = 0.5f; }
                Canvas.ForceUpdateCanvases();
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, nombre + "_" + w + "x" + h + ".png"), tex.EncodeToPNG());
                RenderTexture.active = prev;

                // superposición: el panel de sectores y (si está visible) la indicación «Mantén E» frente a cada panel
                // con imagen visible del resto del HUD
                var hud = Object.FindFirstObjectByType<HUDSectores>();
                if (hud != null && hud.Panel != null)
                {
                    var propios = new List<(string n, RectTransform r)> { ("panel de sectores", hud.Panel) };
                    if (hud.PanelObservar != null && hud.TextoObservar.Length > 0) propios.Add(("indicación «Mantén E»", hud.PanelObservar));
                    foreach (var (pn, pr) in propios)
                    {
                        var rp = Pantalla(pr, cam);
                        var choques = new List<string>();
                        foreach (var img in Object.FindObjectsByType<Image>(FindObjectsSortMode.None))
                        {
                            if (img.transform.IsChildOf(pr) || !img.isActiveAndEnabled || img.color.a < 0.05f) continue;
                            var cg = img.GetComponentInParent<CanvasGroup>(); if (cg != null && cg.alpha < 0.05f) continue;
                            var ri = Pantalla((RectTransform)img.transform, cam);
                            if (ri.width * ri.height > 0.5f * w * h || ri.width < 2f || ri.height < 2f) continue;   // fondos a pantalla completa
                            if (rp.Overlaps(ri)) choques.Add(img.canvas.rootCanvas.name + "/" + img.name);
                        }
                        Ok(choques.Count == 0, "captura " + nombre + " " + w + "×" + h + ": " + pn + " (" + rp.xMin.ToString("0") + "–" + rp.xMax.ToString("0") + " × " +
                                               rp.yMin.ToString("0") + "–" + rp.yMax.ToString("0") + " px) sin cruzarse con otros paneles" + (choques.Count > 0 ? ": " + string.Join(", ", choques) : ""));
                    }
                }
                foreach (var x in canvases) { x.c.renderMode = x.m; x.c.worldCamera = x.wc; x.c.planeDistance = x.pd; }
                cam.targetTexture = prevT;
                Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            }
        }

        static Rect Pantalla(RectTransform r, Camera cam)
        {
            var c = new Vector3[4]; r.GetWorldCorners(c);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in c) { var s = cam.WorldToScreenPoint(p); x0 = Mathf.Min(x0, s.x); y0 = Mathf.Min(y0, s.y); x1 = Mathf.Max(x1, s.x); y1 = Mathf.Max(y1, s.y); }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
    }
}
