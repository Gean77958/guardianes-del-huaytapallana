#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Ambiente;
using Guardianes.Integracion;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;
using Guardianes.UI;

namespace Guardianes.Pruebas
{
    /// <summary>
    /// Prueba automática del juego completo (solo en el editor): desde el menú hace una partida nueva y recorre
    /// Zona 1 → Zona 2 → Zona 3 → final como lo haría un jugador (teletransportándose entre objetivos y simulando
    /// las teclas): habla con los guías, descubre los lugares, recoge y clasifica la basura, examina hallazgos y
    /// miradores, resuelve la misión del deshielo, observa la fauna de los sectores, lanza todos los eventos,
    /// revisa la cámara junto a rocas, seracs y árboles, guarda a mitad de cada zona, vuelve al menú, CONTINUAR
    /// y comprueba que todo se haya restaurado. Escribe el resultado en Logs/PruebaCompleta.txt.
    /// Menú: Guardianes → Pruebas (en Play) → ★ Prueba completa (con Play en Menu_Inicio).
    /// </summary>
    public class PruebaCompleta : MonoBehaviour
    {
        [UnityEditor.MenuItem("Guardianes/Pruebas (en Play)/★ Prueba completa del juego", priority = 0)]
        static void Menu()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Prueba] Dale Play primero (en Menu_Inicio)."); return; }
            if (FindFirstObjectByType<PruebaCompleta>() != null) return;
            var go = new GameObject("=== PruebaCompleta ===");
            DontDestroyOnLoad(go);
            go.AddComponent<PruebaCompleta>();
        }

        string ruta;
        int errores, fallos, oks;
        readonly Dictionary<string, int> prefsLogros = new Dictionary<string, int>();
        float prefEstrellas, prefIndice; bool habiaEstrellas, habiaIndice;
        readonly List<string> motivos = new List<string>();
        IndiceSalud indiceObservado;

        void Awake()
        {
            ruta = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/PruebaCompleta.txt"));
            File.WriteAllText(ruta, "PRUEBA COMPLETA " + System.DateTime.Now + "\n");
            Application.logMessageReceived += AlLog;
            StartCoroutine(Correr());
        }

        void OnDestroy() { Application.logMessageReceived -= AlLog; }

        void AlLog(string c, string st, LogType t)
        {
            if (t != LogType.Error && t != LogType.Exception && t != LogType.Assert) return;
            errores++;
            Escribir("!! " + t + ": " + c + " | " + (st != null && st.Length > 400 ? st.Substring(0, 400) : st));
        }

        void Escribir(string s) { File.AppendAllText(ruta, "[" + Time.realtimeSinceStartup.ToString("0.0") + "] " + s + "\n"); }
        void Ok(bool c, string s) { if (c) { oks++; Escribir("OK    " + s); } else { fallos++; Escribir("FALLA " + s); } }

        // ================================================================== flujo
        IEnumerator Correr()
        {
            Time.timeScale = 1f;
            GuardarPrefs();
            if (!SceneManager.GetActiveScene().name.StartsWith("Menu")) { SceneManager.LoadScene("Menu_Inicio"); yield return new WaitForSeconds(2f); }
            PartidaGuardada.Borrar();
            Dificultad.Experto = false;
            foreach (var l in Logros.Todos) PlayerPrefs.DeleteKey("logro_" + l.id);
            PlayerPrefs.DeleteKey("record_estrellas"); PlayerPrefs.DeleteKey("record_indice");
            SceneManager.LoadScene("Menu_Inicio");
            yield return new WaitForSeconds(2.5f);
            var jugar = Boton("Boton_JUGAR") ?? Boton("Boton_NUEVA PARTIDA");
            Ok(jugar != null, "menú: botón JUGAR");
            if (jugar == null) yield break;
            jugar.onClick.Invoke();

            for (int z = 1; z <= 3; z++)
            {
                yield return EsperarEscena("Zona" + z, 40f);
                Ok(SceneManager.GetActiveScene().name.StartsWith("Zona" + z), "transición a Zona " + z);
                yield return Zona(z);
                if (fallos > 60) { Escribir("Demasiadas fallas: se detiene."); break; }
            }
            Escribir("RESUMEN: " + oks + " OK · " + fallos + " FALLAS · " + errores + " errores de consola.");
            RestaurarPrefs();
            Destroy(gameObject, 1f);
        }

        IEnumerator Zona(int z)
        {
            yield return EsperarListo();
            Escribir("========== ZONA " + z + " (" + SceneManager.GetActiveScene().name + ")");
            indiceObservado = IndiceSalud.Instancia;
            if (indiceObservado != null) indiceObservado.OnMotivo += AlMotivo;

            // música
            var ga = Guardianes.Audio.GestorAudio.Instancia;
            Ok(ga != null && ga.GetComponentsInChildren<AudioSource>().Any(a => a.isPlaying && a.loop && a.clip != null && a.clip.name.StartsWith("musica")), "música de zona sonando");

            yield return HablarGuia();
            var hud = RecorridoHUD.Instancia;
            var puntos = hud.Puntos.Where(p => p != null).ToList();
            int mitad = puntos.Count / 2;
            for (int i = 0; i < mitad; i++) yield return Descubrir(puntos[i]);
            yield return Residuos(4);
            yield return Hallazgos(2);

            // misión: empezarla y avanzar algo antes de guardar (Zona 2)
            if (MisionDeshielo.Instancia != null) yield return MisionParcial();

            yield return GuardarYContinuar(z);
            yield return EsperarListo();
            hud = RecorridoHUD.Instancia;
            if (indiceObservado != IndiceSalud.Instancia) { indiceObservado = IndiceSalud.Instancia; if (indiceObservado != null) indiceObservado.OnMotivo += AlMotivo; }

            puntos = hud.Puntos.Where(p => p != null).ToList();
            foreach (var p in puntos) if (!p.descubierto) yield return Descubrir(p);
            Ok(hud.Vistos == hud.Total, "todos los lugares descubiertos (" + hud.Vistos + "/" + hud.Total + ")");
            yield return Residuos(99);
            Ok(Residuo.Activos.Count == 0, "camino limpio (quedan " + Residuo.Activos.Count + ")");
            yield return Hallazgos(99);
            yield return Especies();
            yield return Sectores();

            if (MisionDeshielo.Instancia != null)
            {
                yield return PortalBloqueado();
                yield return MisionCompleta();
            }

            if (EventosAmbientales.Instancia != null) yield return EventosAmbientales.Instancia.ProbarTodos(s => Escribir("      " + s));
            yield return Camara();

            Escribir("índice al final de la zona: " + (IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor.ToString("0.0") : "—") +
                     " · logros " + Logros.Conseguidos + "/" + Logros.Todos.Length);
            if (z < 3) yield return Portal();
            else yield return Final();
        }

        void AlMotivo(float c, string m) { motivos.Add((c >= 0 ? "+" : "") + c.ToString("0.0") + " " + m); }

        // ================================================================== acciones
        IEnumerator EsperarEscena(string prefijo, float max)
        {
            float t = 0f;
            while (!SceneManager.GetActiveScene().name.StartsWith(prefijo) && t < max) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(1f);
        }

        IEnumerator EsperarListo()
        {
            float t = 0f;
            while ((RecorridoHUD.Instancia == null || AutoGuardado.Instancia == null || PantallaCarga.Cargando || G() == null) && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(3f);
        }

        static GuardianJugador G() => FindFirstObjectByType<GuardianJugador>();

        void Ir(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y + 0.3f;
            var g = G(); if (g != null) g.Teletransportar(p);
        }

        static Vector3 Al(Vector3 p, Vector3 desde, float d)
        {
            var v = desde - p; v.y = 0f;
            if (v.sqrMagnitude < 0.01f) v = Vector3.back;
            return p + v.normalized * d;
        }

        IEnumerator HablarGuia()
        {
            var dg = DialogoGuia.Todos.FirstOrDefault();
            if (dg == null) { Escribir("sin guía en la zona"); yield break; }
            Ir(dg.transform.position + dg.transform.forward * 2.5f);
            float t = 0f;
            while (!dg.Hablando && t < 4f) { t += Time.deltaTime; if (dg.YaHablo) Entrada.SimularPulsar("Hablar"); yield return null; }
            Ok(dg.Hablando, "el guía " + dg.nombre + " empieza a hablar");
            for (int i = 0; i < 80 && dg.Hablando; i++) { Entrada.SimularPulsar("Avanzar"); yield return new WaitForSeconds(0.2f); }
            Ok(!dg.Hablando && dg.YaHablo, "diálogo con " + dg.nombre + " completo");
            // segunda conversación: respuesta según el progreso
            Entrada.SimularPulsar("Hablar");
            yield return new WaitForSeconds(0.5f);
            Ok(dg.Hablando, "respuesta según progreso al volver a hablar (T)");
            for (int i = 0; i < 60 && dg.Hablando; i++) { Entrada.SimularPulsar("Avanzar"); yield return new WaitForSeconds(0.2f); }
            yield return CerrarModales(3f);
        }

        IEnumerator Descubrir(PuntoInfo p)
        {
            Ir(p.transform.position + Vector3.right * 1.5f);
            yield return new WaitForSeconds(0.35f);
            if (!p.descubierto) Ok(false, "lugar " + p.titulo + " no se descubre al llegar");
        }

        IEnumerator Residuos(int max)
        {
            var rec = RecolectorResiduos.Instancia;
            var kpi = KPIsPartida.Instancia;
            if (rec == null || kpi == null) { Ok(false, "sin recolector o KPIs"); yield break; }
            int hechos = 0;
            foreach (var r in Residuo.Activos.ToList())
            {
                if (hechos >= max) break;
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                var tipo = r.tipo;
                Ir(r.transform.position + Vector3.forward * 0.8f);
                yield return new WaitForSeconds(0.25f);
                Entrada.SimularPulsar("Interactuar");
                yield return new WaitForSeconds(0.25f);
                if (rec.Carga.Count == 0) { Ok(false, "no se pudo recoger " + r.name + " (" + rec.Indicacion + ")"); continue; }
                var c = Contenedor.Todos.Where(x => x != null && x.activo && x.categoria == tipo.categoria)
                                        .OrderBy(x => (x.transform.position - r.transform.position).sqrMagnitude).FirstOrDefault();
                if (c == null) { Ok(false, "no hay contenedor para " + tipo.nombre); continue; }
                int bien0 = kpi.Bien;
                Ir(FrenteA(c));
                yield return new WaitForSeconds(0.25f);
                Entrada.SimularPulsar("Interactuar");
                yield return new WaitForSeconds(0.35f);
                if (kpi.Bien <= bien0) Ok(false, "depósito de " + tipo.nombre + " en " + c.categoria + " no contó (" + rec.Indicacion + ")");
                hechos++;
            }
            Escribir("residuos clasificados en esta pasada: " + hechos + " · KPIs bien " + kpi.Bien + " mal " + kpi.Mal);
        }

        IEnumerator Hallazgos(int max)
        {
            var ex = Exploracion.Instancia;
            if (ex == null) { Ok(false, "sin exploración (hallazgos)"); yield break; }
            int n = 0;
            foreach (var h in FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Hallazgo_")).OrderBy(x => x.name).ToList())
            {
                if (n >= max) break;
                if (h.Find("Brillo") == null) continue;   // ya encontrado
                int antes = ex.Hechos; int motivos0 = motivos.Count(m => m.Contains("Aprendiste"));
                Ir(Al(h.position, G().transform.position, 1.8f));
                yield return new WaitForSeconds(0.4f);
                string ind = ex.Indicacion;
                Entrada.SimularPulsar("Interactuar");
                bool mirador = h.name.Contains("mirador");
                yield return new WaitForSeconds(mirador ? 13.5f : 1.5f);
                Ok(ex.Hechos == antes + 1, h.name + " se examina (indicación «" + ind + "»)");
                Ok(motivos.Count(m => m.Contains("Aprendiste")) > motivos0, h.name + " suma al índice");
                if (mirador) Ok(FindFirstObjectByType<CamaraTerceraPersona>().enabled, "la cámara vuelve tras el mirador");
                n++;
            }
            Escribir("hallazgos: " + ex.Hechos + "/" + ex.Total);
        }

        IEnumerator Especies()
        {
            int antes = GuiaEspecies.Registradas;
            foreach (var v in FindObjectsByType<Vicuna>(FindObjectsSortMode.None).Take(1)) { Ir(Al(v.transform.position, G().transform.position, 18f)); yield return new WaitForSeconds(0.8f); }
            foreach (var v in FindObjectsByType<Vizcacha>(FindObjectsSortMode.None).Take(1)) { Ir(Al(v.transform.position, G().transform.position, 12f)); yield return new WaitForSeconds(0.8f); }
            var q = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("Quenua"));
            if (q != null) { Ir(Al(q.transform.position, G().transform.position, 6f)); yield return new WaitForSeconds(0.8f); }
            var ichu = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("Ichu"));
            if (ichu != null) { Ir(ichu.transform.position + Vector3.right * 2f); yield return new WaitForSeconds(0.8f); }
            var c = FindFirstObjectByType<Condor>();
            if (c != null) { Ir(new Vector3(c.transform.position.x, 0f, c.transform.position.z)); yield return new WaitForSeconds(1f); }
            Escribir("especies registradas: " + antes + " → " + GuiaEspecies.Registradas + "/" + GuiaEspecies.Total);
        }

        IEnumerator Sectores()
        {
            var sz = SectoresZona.Instancia;
            if (sz == null) { Ok(false, "sin sectores"); yield break; }
            foreach (var s in sz.sectores)
            {
                if (s.completo || s.especieVista || s.especie == EspecieSector.Ninguna) continue;
                if (s.especie == EspecieSector.Condor)
                {
                    var c = s.ejemplares.FirstOrDefault(x => x != null);
                    if (c == null) continue;
                    var cam = FindFirstObjectByType<CamaraTerceraPersona>();
                    var cc = c.GetComponent<Condor>();
                    Ir(cc != null ? cc.centro + new Vector3(30f, 0f, 30f) : c.position);
                    yield return new WaitForSeconds(0.5f);
                    float t = 0f;
                    Entrada.SimularMantener("Interactuar", true);
                    while (!s.especieVista && t < 25f)
                    {
                        var d = c.position - G().transform.position;
                        cam.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                        cam.pitch = -15f;
                        t += Time.deltaTime; yield return null;
                    }
                    Entrada.SimularMantener("Interactuar", false);
                }
                else
                {
                    var e = s.ejemplares.Where(x => x != null && x.gameObject.activeInHierarchy).OrderBy(x => s.hitos.Min(h => (h.transform.position - x.position).sqrMagnitude)).FirstOrDefault();
                    if (e != null) { Ir(Al(e.position, G().transform.position, SectoresZona.Radio(s.especie) * 0.6f)); yield return new WaitForSeconds(0.8f); }
                }
                Ok(s.especieVista, "sector " + s.nombre + ": especie " + SectoresZona.Nombre(s.especie) + " observada");
            }
            yield return new WaitForSeconds(0.5f);
            foreach (var s in sz.sectores)
                Ok(s.completo, "sector " + s.nombre + " restaurado (lugares " + s.HitosVistos + "/" + s.HitosTotal + ", residuos " + s.ResiduosBien + "/" + s.ResiduosTotal + ", especie " + (s.EspecieOk ? "sí" : "no") + ")");
        }

        // ------------------------------------------------------------------ misión del deshielo
        IEnumerator CerrarModales(float max)
        {
            var m = MisionDeshielo.Instancia;
            if (m == null || m.HUD == null) yield break;
            float t = 0f;
            while (t < max)
            {
                if (m.HUD.ModalAbierto)
                {
                    var md = m.HUD.ModalActual;
                    int elegir = -1;
                    if (md.opciones != null && md.opciones.Length > 0)
                        for (int i = 0; i < md.opciones.Length; i++) if (md.tachadas == null || i >= md.tachadas.Length || !md.tachadas[i]) { elegir = i; break; }
                    Escribir("      ventana: " + md.titulo + (elegir >= 0 ? " → opción " + (elegir + 1) : ""));
                    m.HUD.Elegir(elegir);
                    t = 0f;
                    yield return new WaitForSeconds(0.5f);
                }
                else { t += 0.25f; yield return new WaitForSeconds(0.25f); }
            }
        }

        IEnumerator MisionParcial()
        {
            var m = MisionDeshielo.Instancia;
            float t = 0f;
            while (m.EtapaActual == MisionDeshielo.Etapa.SinEmpezar && t < 8f) { t += Time.deltaTime; yield return null; }
            Ok(m.EtapaActual == MisionDeshielo.Etapa.Investigando, "misión del deshielo activa tras hablar con Rosa");
            yield return CerrarModales(1.5f);
            yield return Muestra(0);
            yield return Pista(0);
        }

        IEnumerator Muestra(int i)
        {
            var m = MisionDeshielo.Instancia;
            var mu = m.muestras[i];
            Ir(Al(mu.transform.position, G().transform.position, 1.6f));
            yield return new WaitForSeconds(0.4f);
            Entrada.SimularMantener("Interactuar", true);
            float t = 0f;
            while (!m.HUD.ModalAbierto && t < 6f) { t += Time.deltaTime; yield return null; }
            Entrada.SimularMantener("Interactuar", false);
            yield return CerrarModales(2f);
            Ok(m.MuestrasHechas >= i + 1, "muestra " + (i + 1) + " tomada y respondida (" + m.MuestrasHechas + ")");
        }

        IEnumerator Pista(int i)
        {
            var m = MisionDeshielo.Instancia;
            var p = m.pistas[i];
            int antes = m.PistasHechas;
            Ir(Al(p.transform.position, G().transform.position, 1.5f));
            yield return new WaitForSeconds(0.5f);
            Entrada.SimularPulsar("Interactuar");
            yield return new WaitForSeconds(2.4f);
            yield return CerrarModales(2f);
            Ok(m.PistasHechas == antes + 1, "pista " + p.titulo + " examinada");
        }

        IEnumerator PortalBloqueado()
        {
            var s = FindFirstObjectByType<SalidaZona>();
            if (s == null) yield break;
            int z0 = ContinuidadPartida.ZonasCompletas; string esc = SceneManager.GetActiveScene().name;
            Ir(s.transform.position + Vector3.right);
            yield return new WaitForSeconds(3f);
            Ok(!RetoODS.Activo && ContinuidadPartida.ZonasCompletas == z0 && SceneManager.GetActiveScene().name == esc, "el portal de Laderas no deja pasar con la misión sin terminar");
        }

        IEnumerator MisionCompleta()
        {
            var m = MisionDeshielo.Instancia;
            for (int i = m.MuestrasHechas; i < m.muestras.Length; i++) yield return Muestra(i);
            for (int i = 0; i < m.pistas.Length; i++) if (!m.pistas[i].Hecho) yield return Pista(i);
            // vizcachas: desde 19 m, con la cámara apuntándolas
            var cam = FindFirstObjectByType<CamaraTerceraPersona>();
            foreach (var v in FindObjectsByType<Vizcacha>(FindObjectsSortMode.None).OrderBy(v => v.name.StartsWith("Vizcacha_Colonia") ? 0 : 1).ToList())
            {
                if (m.VizcachasObservadas >= m.vizcachasObjetivo) break;
                int antes = m.VizcachasObservadas;
                for (int a = 0; a < 8 && m.VizcachasObservadas == antes; a++)
                {
                    float ang = a * 45f * Mathf.Deg2Rad;
                    var pos = v.transform.position + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 19f;
                    Ir(pos);
                    var d = v.transform.position - G().transform.position;
                    cam.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; cam.pitch = 6f;
                    yield return new WaitForSeconds(1f);
                    Entrada.SimularMantener("Interactuar", true);
                    yield return new WaitForSeconds(m.tiempoObservar + 0.8f);
                    Entrada.SimularMantener("Interactuar", false);
                    yield return new WaitForSeconds(0.3f);
                }
                yield return CerrarModales(1f);
            }
            Ok(m.VizcachasObservadas >= m.vizcachasObjetivo, "vizcachas observadas " + m.VizcachasObservadas + "/" + m.vizcachasObjetivo);
            yield return CerrarModales(1.5f);
            Ok(m.EtapaActual == MisionDeshielo.Etapa.Conclusion, "investigación completa → conclusión (" + m.Hallazgos + "/" + m.TotalHallazgos + ")");
            // conclusión con la guía
            var gu = DialogoGuia.Todos.FirstOrDefault();
            float ind0 = IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor : 0f;
            if (gu != null) Ir(gu.transform.position + gu.transform.forward * 2f);
            yield return new WaitForSeconds(0.6f);
            Entrada.SimularPulsar("Interactuar");
            float t = 0f;
            while (m.EtapaActual != MisionDeshielo.Etapa.Completa && t < 90f)
            {
                if (m.HUD.ModalAbierto) yield return CerrarModales(0.6f);
                else { yield return new WaitForSeconds(0.5f); t += 0.5f; if (m.EtapaActual == MisionDeshielo.Etapa.Conclusion && !m.HUD.ModalAbierto) Entrada.SimularPulsar("Interactuar"); }
                t += 0.6f;
            }
            yield return CerrarModales(3f);
            Ok(m.EtapaActual == MisionDeshielo.Etapa.Completa, "misión del deshielo completa");
            Ok(IndiceSalud.Instancia == null || IndiceSalud.Instancia.Valor >= ind0 || motivos.Any(x => x.Contains("laguna") || x.Contains("deshielo")), "la misión da su recompensa al índice (" + string.Join(" / ", motivos.Skip(Mathf.Max(0, motivos.Count - 3))) + ")");
        }

        // ------------------------------------------------------------------ portal, reto y final
        IEnumerator ResolverReto()
        {
            float t = 0f;
            while (!RetoODS.Activo && t < 6f) { t += Time.deltaTime; yield return null; }
            Ok(RetoODS.Activo, "aparece el Reto ODS");
            int pasos = 0;
            while (RetoODS.Activo && pasos < 40)
            {
                pasos++;
                var correcta = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == "Correcta" && b.gameObject.activeInHierarchy && b.interactable);
                if (correcta != null) { correcta.onClick.Invoke(); yield return new WaitForSeconds(0.5f); continue; }
                var sig = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.activeInHierarchy &&
                          b.GetComponentsInChildren<Text>().Any(x => x.text == "SIGUIENTE" || x.text == "VER RESULTADO" || x.text == "CONTINUAR"));
                if (sig != null) sig.onClick.Invoke();
                yield return new WaitForSeconds(0.5f);
            }
            Ok(!RetoODS.Activo && RetoODS.Completado(RetoODS.ZonaActual()), "Reto ODS completado (" + RetoODS.Aciertos + "/" + RetoODS.Respondidas + ")");
        }

        IEnumerator Portal()
        {
            var s = FindFirstObjectByType<SalidaZona>();
            Ok(s != null, "hay portal");
            if (s == null) yield break;
            Ir(s.transform.position + Vector3.right);
            yield return ResolverReto();
            Ir(s.transform.position + Vector3.right * 1.2f);
            yield return new WaitForSeconds(4f);
        }

        IEnumerator Final()
        {
            var f = FindFirstObjectByType<FinalJuego>();
            Ok(f != null, "hay mirador final");
            if (f == null) yield break;
            Ir(f.transform.position + Vector3.right);
            yield return ResolverReto();
            Ir(f.transform.position + Vector3.right * 1.2f);
            float t = 0f;
            while (GameObject.Find("UI_Final") == null && t < 40f) { Entrada.SimularPulsar("Continuar"); t += 0.3f; yield return new WaitForSeconds(0.3f); }
            var ui = GameObject.Find("UI_Final");
            Ok(ui != null, "aparece la pantalla final");
            if (ui != null)
            {
                var est = ui.GetComponentsInChildren<Text>().FirstOrDefault(x => x.text.Contains("★"));
                int estrellas = est != null ? est.text.Split(new[] { "<color=#F2C033>" }, System.StringSplitOptions.None).Length > 1 ? est.text.Split(new[] { "<color=#F2C033>" }, System.StringSplitOptions.None)[1].TakeWhile(ch => ch == '★').Count() : 0 : -1;
                Escribir("estrellas: " + estrellas + " · índice " + (IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor.ToString("0.0") : "—"));
                Ok(estrellas >= 1, "estrellas en la pantalla final");
                Ok(PlayerPrefs.GetInt("record_estrellas", 0) == estrellas, "récord de estrellas guardado (" + PlayerPrefs.GetInt("record_estrellas", 0) + ")");
                Ok(PlayerPrefs.GetFloat("record_indice", -1f) >= 0f, "récord de índice guardado (" + PlayerPrefs.GetFloat("record_indice", -1f).ToString("0") + ")");
                Ok(!PartidaGuardada.Hay, "al terminar se borra la partida guardada");
                var logros = string.Join(", ", Logros.Todos.Where(l => Logros.Tiene(l.id)).Select(l => l.id));
                Escribir("logros conseguidos (" + Logros.Conseguidos + "/" + Logros.Todos.Length + "): " + logros);
                foreach (var id in new[] { "puna", "glaciar", "explorador", "sectores" }) Ok(Logros.Tiene(id), "logro " + id);
                var volver = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == "Boton_Volver al inicio");
                Ok(volver != null, "botón Volver al inicio");
                if (volver != null) { volver.onClick.Invoke(); yield return EsperarEscena("Menu", 10f); Ok(SceneManager.GetActiveScene().name.StartsWith("Menu"), "vuelve al menú"); }
            }
        }

        // ------------------------------------------------------------------ guardado y carga
        class Foto
        {
            public string escena, mision; public Vector3 pos; public int vistos, residuos, carga, especies, hallazgos, sectores; public float indice; public bool hablo;
            public override string ToString() => escena + " pos " + pos.ToString("0") + " lugares " + vistos + " residuos " + residuos + " carga " + carga + " índice " + indice.ToString("0.0") +
                                                 " especies " + especies + " misión " + mision + " hallazgos " + hallazgos + " sectores " + sectores + " guía " + hablo;
        }

        Foto Tomar()
        {
            var f = new Foto { escena = SceneManager.GetActiveScene().name, pos = G().transform.position, vistos = RecorridoHUD.Instancia.Vistos, residuos = Residuo.Activos.Count,
                carga = RecolectorResiduos.Instancia != null ? RecolectorResiduos.Instancia.Carga.Count : 0, indice = IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor : -1f,
                especies = GuiaEspecies.Registradas, mision = MisionDeshielo.Instancia != null ? MisionDeshielo.Instancia.ExportarEstado() : "-",
                hallazgos = Exploracion.Instancia != null ? Exploracion.Instancia.Hechos : 0,
                sectores = SectoresZona.Instancia != null ? SectoresZona.Instancia.Completos : 0, hablo = DialogoGuia.Todos.Any(d => d.YaHablo) };
            return f;
        }

        IEnumerator GuardarYContinuar(int z)
        {
            // un residuo en la mochila para probar que se restaura
            var r = Residuo.Activos.FirstOrDefault();
            if (r != null) { Ir(r.transform.position + Vector3.forward * 0.8f); yield return new WaitForSeconds(0.25f); Entrada.SimularPulsar("Interactuar"); yield return new WaitForSeconds(0.3f); }
            Ir(G().transform.position + Vector3.right * 4f);
            yield return new WaitForSeconds(1.2f);
            var antes = Tomar();
            PartidaGuardada.GuardarAhora();
            Escribir("guardado:  " + antes);
            SceneManager.LoadScene("Menu_Inicio");
            yield return new WaitForSeconds(2.5f);
            Ok(PartidaGuardada.Hay, "menú: hay partida para CONTINUAR (" + PartidaGuardada.Resumen() + ")");
            var cont = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name.StartsWith("Boton_CONTINUAR"));
            Ok(cont != null, "menú: botón CONTINUAR");
            if (cont == null) yield break;
            cont.onClick.Invoke();
            yield return EsperarEscena(antes.escena, 40f);
            yield return EsperarListo();
            yield return new WaitForSeconds(1f);
            var despues = Tomar();
            Escribir("cargado:   " + despues);
            Ok(despues.escena == antes.escena, "Z" + z + " carga: misma escena");
            Ok(Vector3.Distance(despues.pos, antes.pos) < 2f, "Z" + z + " carga: posición (" + Vector3.Distance(despues.pos, antes.pos).ToString("0.0") + " m)");
            Ok(despues.vistos == antes.vistos, "Z" + z + " carga: lugares descubiertos " + despues.vistos + "/" + antes.vistos);
            Ok(despues.residuos == antes.residuos, "Z" + z + " carga: residuos en el mapa " + despues.residuos + "/" + antes.residuos);
            Ok(despues.carga == antes.carga, "Z" + z + " carga: mochila " + despues.carga + "/" + antes.carga);
            Ok(Mathf.Abs(despues.indice - antes.indice) < 1.01f, "Z" + z + " carga: índice " + despues.indice.ToString("0.0") + "/" + antes.indice.ToString("0.0"));
            Ok(despues.especies == antes.especies, "Z" + z + " carga: especies " + despues.especies + "/" + antes.especies);
            Ok(despues.mision == antes.mision, "Z" + z + " carga: misión " + despues.mision + " / " + antes.mision);
            Ok(despues.hallazgos == antes.hallazgos, "Z" + z + " carga: hallazgos " + despues.hallazgos + "/" + antes.hallazgos);
            Ok(despues.sectores == antes.sectores, "Z" + z + " carga: sectores " + despues.sectores + "/" + antes.sectores);
            Ok(despues.hablo == antes.hablo, "Z" + z + " carga: guía ya habló");
            var obj = FindFirstObjectByType<ObjetivosZona>();
            Ok(obj != null, "Z" + z + " carga: objetivos presentes");
            // deposita lo que lleva en la mochila
            var rec = RecolectorResiduos.Instancia;
            if (rec != null && rec.Carga.Count > 0)
            {
                var tipo = rec.Carga[0];
                var c = Contenedor.Todos.Where(x => x != null && x.activo && x.categoria == tipo.categoria).OrderBy(x => (x.transform.position - G().transform.position).sqrMagnitude).FirstOrDefault();
                if (c != null) { Ir(FrenteA(c)); yield return new WaitForSeconds(0.3f); Entrada.SimularPulsar("Interactuar"); yield return new WaitForSeconds(0.4f); }
                Ok(rec.Carga.Count == 0, "Z" + z + " carga: lo de la mochila se puede depositar");
            }
        }

        // ------------------------------------------------------------------ cámara
        IEnumerator Camara()
        {
            var cam = FindFirstObjectByType<CamaraTerceraPersona>();
            var g = G();
            if (cam == null || g == null) yield break;
            var lugares = new List<Vector3>();
            foreach (var p in RecorridoHUD.Instancia.Puntos) if (p != null) lugares.Add(p.transform.position);
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("Hallazgo_") || t.name == "Bloque_Erratico" || t.name.StartsWith("Serac") || t.name.StartsWith("Quenual") || t.name.StartsWith("Muestra_") || t.name.StartsWith("Pista_"))
                    lugares.Add(t.position);
            var lim = FindFirstObjectByType<LimiteRecorrido>();
            lugares = lugares.OrderBy(x => x.x * 7.31f + x.z).Where((x, i) => i % Mathf.Max(1, lugares.Count / 22) == 0).Take(22).ToList();
            int malos = 0, pruebas = 0;
            var vistos = new HashSet<string>();
            var propios = g.GetComponentsInChildren<Collider>();
            foreach (var l in lugares)
            {
                Ir(l + new Vector3(2.5f, 0f, -2.5f));
                for (int a = 0; a < 8; a++)
                {
                    cam.yaw = a * 45f; cam.pitch = a % 2 == 0 ? 8f : 30f;
                    yield return new WaitForSeconds(0.35f);
                    pruebas++;
                    var cp = cam.transform.position;
                    var t = Terrain.activeTerrain;
                    bool bajoTerreno = t != null && cp.y < t.SampleHeight(cp) + t.transform.position.y - 0.05f;
                    var foco = g.transform.position + Vector3.up * cam.altura;
                    var envuelven = Physics.OverlapSphere(foco, 0.05f, ~0, QueryTriggerInteraction.Ignore);
                    var choques = Physics.OverlapSphere(cp, 0.08f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(c => !propios.Contains(c) && !(c is TerrainCollider) && !envuelven.Contains(c) &&
                                    (c.gameObject.layer == OclusoresCamara.Capa || c.GetComponentInParent<Renderer>() != null || c.GetComponentInChildren<Renderer>() != null)).ToList();
                    if (bajoTerreno || choques.Count > 0)
                    {
                        malos++;
                        string q = bajoTerreno ? "terreno" : string.Join(",", choques.Select(c => Ruta(c.transform)));
                        if (vistos.Add(q)) Escribir("      cámara dentro de: " + q + " en " + cp.ToString("0"));
                    }
                }
            }
            Ok(malos == 0, "cámara: " + malos + " de " + pruebas + " posiciones dentro de geometría");
        }

        static string Ruta(Transform t)
        {
            string s = t.name;
            for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        // ------------------------------------------------------------------ utilidades
        /// Punto a 1,3 m del contenedor desde donde ese contenedor es el más cercano (están en fila, uno junto a otro).
        static Vector3 FrenteA(Contenedor c)
        {
            Vector3 mejor = c.transform.position + Vector3.forward * 1.3f; float margen = float.MinValue;
            for (int a = 0; a < 16; a++)
            {
                float an = a * Mathf.PI / 8f;
                var q = c.transform.position + new Vector3(Mathf.Cos(an), 0f, Mathf.Sin(an)) * 1.3f;
                float otro = float.MaxValue;
                foreach (var o in Contenedor.Todos) if (o != null && o != c && o.activo) otro = Mathf.Min(otro, Vector3.Distance(o.transform.position, q));
                float m = otro - 1.3f;
                if (m > margen) { margen = m; mejor = q; }
            }
            return mejor;
        }

        static Button Boton(string prefijo) => FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name.StartsWith(prefijo));

        void GuardarPrefs()
        {
            foreach (var l in Logros.Todos) prefsLogros[l.id] = PlayerPrefs.GetInt("logro_" + l.id, 0);
            habiaEstrellas = PlayerPrefs.HasKey("record_estrellas"); prefEstrellas = PlayerPrefs.GetInt("record_estrellas", 0);
            habiaIndice = PlayerPrefs.HasKey("record_indice"); prefIndice = PlayerPrefs.GetFloat("record_indice", -1f);
        }

        void RestaurarPrefs()
        {
            foreach (var kv in prefsLogros) { if (kv.Value == 1) PlayerPrefs.SetInt("logro_" + kv.Key, 1); else PlayerPrefs.DeleteKey("logro_" + kv.Key); }
            if (habiaEstrellas) PlayerPrefs.SetInt("record_estrellas", (int)prefEstrellas); else PlayerPrefs.DeleteKey("record_estrellas");
            if (habiaIndice) PlayerPrefs.SetFloat("record_indice", prefIndice); else PlayerPrefs.DeleteKey("record_indice");
            PlayerPrefs.Save();
        }
    }
}
#endif
