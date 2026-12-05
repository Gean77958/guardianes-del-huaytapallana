using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Ambiente;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;
using Guardianes.UI;

namespace Guardianes.Integracion
{
    /// <summary>
    /// Personajes de la montaña con su propia misión secundaria:
    ///  · Zona 1, don Mamerto (pastor): rescatar una cría de alpaca perdida y llevarla con su rebaño.
    ///  · Zona 2, Lucía (bióloga): fotografiar fauna con la cámara (F / cruceta arriba).
    ///  · Zona 3, Julián (guardaparque): leer las tres balizas de monitoreo del glaciar.
    /// Recompensa: puntos de rango, salud del apu y una entrada en la bitácora.
    /// </summary>
    public class MisionesSecundarias : MonoBehaviour
    {
        public static MisionesSecundarias Instancia { get; private set; }
        static readonly HashSet<string> completas = new HashSet<string>();
        static readonly HashSet<string> fotografiadas = new HashSet<string>();
        public static List<string> Exportar() { var l = new List<string>(completas); foreach (var f in fotografiadas) l.Add("foto:" + f); return l; }
        public static void Importar(List<string> l)
        {
            completas.Clear(); fotografiadas.Clear(); if (l == null) return;
            foreach (var s in l) if (s.StartsWith("foto:")) fotografiadas.Add(s.Substring(5)); else completas.Add(s);
        }
        public static int Completas => completas.Count;
        public static int Fotos => fotografiadas.Count;
        public const int Total = 3;

        enum Fase { SinHablar, Activa, ListaParaEntregar, Hecha }
        string zona, id, nombre, rol; Color color;
        string[] lineasInicio, lineasEspera, lineasFin, lineasDespues;
        Fase fase;
        Transform npc; Vector3 npcPos;
        // rescate
        FaunaRebano cria; bool criaSigue;
        // fotos
        static readonly string[] especiesFoto = { "vicuña", "vizcacha", "cóndor", "llama", "alpaca", "huallata", "taruca" };
        const int FotosMeta = 3;
        int fotosMision;
        // monitoreo
        readonly List<Transform> balizas = new List<Transform>(); readonly HashSet<int> leidas = new HashSet<int>();
        static readonly string[] datosBalizas = {
            "Baliza 1 · Estaca de ablación: el hielo bajó 1,8 m respecto a la marca del año pasado.",
            "Baliza 2 · Temperatura del aire a mediodía: 4 °C sobre la nieve. El sol pega fuerte a esta altura.",
            "Baliza 3 · Laguna al pie del glaciar: el nivel subió con el agua de deshielo de la semana." };

        // UI
        Canvas cv; CanvasGroup gDialogo, gTracker, gFlash; Text tNombre, tLinea, tTracker, tPrompt; CanvasGroup gPrompt;
        string[] lineasActuales; int indice; float letras; bool hablando; float finTracker;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !IntegracionZonas.EsZona(s.name) || FindFirstObjectByType<MisionesSecundarias>() != null) return;
            new GameObject("MisionesSecundarias (runtime)").AddComponent<MisionesSecundarias>();
        }
        public static void Reiniciar() { completas.Clear(); fotografiadas.Clear(); }

        void Awake() { Instancia = this; zona = SceneManager.GetActiveScene().name; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        IEnumerator Start()
        {
            for (int i = 0; i < 60 && (RecorridoHUD.Instancia == null || RecorridoHUD.Instancia.Puntos == null || RecorridoHUD.Instancia.Puntos.Length < 3); i++) yield return null;
            yield return null; yield return null;
            var t = Terrain.activeTerrain; var hud = RecorridoHUD.Instancia;
            if (t == null || hud == null || hud.Puntos == null || hud.Puntos.Length < 3) { enabled = false; yield break; }
            var hitos = new List<Vector3>(); foreach (var p in hud.Puntos) if (p != null) hitos.Add(p.transform.position);
            Definir();
            npcPos = Junto(t, hitos, zona.StartsWith("Zona1") ? 1 : zona.StartsWith("Zona2") ? 2 : 1, 9f);
            npc = CrearNPC(npcPos, hitos[Mathf.Min(1, hitos.Count - 1)]);
            if (completas.Contains(id)) fase = Fase.Hecha;
            if (zona.StartsWith("Zona3")) for (int i = 0; i < 3; i++) balizas.Add(CrearBaliza(Junto(t, hitos, 2 + i * 2 % Mathf.Max(1, hitos.Count - 2), (i % 2 == 0 ? 1 : -1) * 18f), i));
            ConstruirUI();
        }

        void Definir()
        {
            if (zona.StartsWith("Zona1"))
            {
                id = "rescate"; nombre = "Don Mamerto"; rol = "Pastor de alpacas"; color = new Color(0.85f, 0.35f, 0.2f);
                lineasInicio = new[] {
                    "¡Guardián! Qué bueno verte. Soy Mamerto, cuido alpacas en esta puna desde chico.",
                    "Esta mañana la neblina bajó de golpe y una cría se me separó del rebaño. Es chiquita, de lana clara.",
                    "Debe estar asustada entre las rocas, más arriba del sendero. Si la encuentras, acércate despacio: te va a seguir.",
                    "Tráemela aquí, por favor. Sin su madre no aguanta el frío de la noche." };
                lineasEspera = new[] { "¿Ya la viste? Busca hacia arriba del camino. Las crías se esconden donde no sopla el viento." };
                lineasFin = new[] {
                    "¡Ahí está mi chiquita! Mira cómo corre donde su mamá.",
                    "Gracias, Guardián. Aquí arriba todo depende del agua del apu: el pasto del bofedal, las alpacas, nosotros.",
                    "Llévate este dato de pastor: el bofedal es como una esponja. Si se seca, se acaba la puna. Cuídalo." };
                lineasDespues = new[] { "El rebaño está completo gracias a ti. Que el apu te acompañe en el camino." };
            }
            else if (zona.StartsWith("Zona2"))
            {
                id = "fotos"; nombre = "Lucía"; rol = "Bióloga de campo"; color = new Color(0.2f, 0.6f, 0.75f);
                lineasInicio = new[] {
                    "Hola, Guardián. Soy Lucía, estudio la fauna de las laderas del Huaytapallana.",
                    "Contar animales nos dice cómo está el ecosistema: si hay vicuñas, vizcachas y cóndores, la montaña todavía está sana.",
                    "Te presto mi cámara. Con F (o la cruceta arriba del mando) tomas una foto.",
                    "Fotografía " + FotosMeta + " especies distintas y vuelve. Sin acercarte demasiado: una buena foto no asusta a nadie." };
                lineasEspera = new[] { "¿Cómo vas con las fotos? Mira alrededor de las rocas y del agua: ahí se juntan los animales." };
                lineasFin = new[] {
                    "¡Qué buenas fotos! Esto va directo a mi registro de monitoreo.",
                    "Cada año comparamos estas cuentas. Si una especie desaparece de una zona, es una alerta temprana.",
                    "Puedes quedarte con la cámara: todo lo que fotografíes se guarda en tu bitácora." };
                lineasDespues = new[] { "Sigue fotografiando lo que encuentres. Ya llevas " + Fotos + " especies en tu registro." };
            }
            else
            {
                id = "monitoreo"; nombre = "Julián"; rol = "Guardaparque"; color = new Color(0.3f, 0.55f, 0.25f);
                lineasInicio = new[] {
                    "Alto ahí, Guardián. Soy Julián, guardaparque del Área de Conservación del Huaytapallana.",
                    "Desde 2025 esta zona está cerrada al público por el riesgo de desprendimientos. Solo entramos para medir.",
                    "Hay tres balizas de monitoreo cerca del sendero. Ve a cada una, léela con E y regresa con los datos.",
                    "Con esas medidas sabemos cuánto hielo se pierde y si la laguna crece demasiado." };
                lineasEspera = new[] { "Faltan balizas por leer. Busca las estacas con bandera naranja." };
                lineasFin = new[] {
                    "Perfecto. Con estos números actualizamos la alerta para las comunidades de abajo.",
                    "El glaciar se mide como se mide la salud de una persona: con datos, año tras año.",
                    "Gracias por ayudar. Ahora sí, sube al mirador del apu." };
                lineasDespues = new[] { "Los datos ya están en la central. Buen trabajo, Guardián." };
            }
        }

        // ------------------------------------------------------------------ mundo
        static Vector3 Junto(Terrain t, List<Vector3> h, int i, float lado)
        {
            i = Mathf.Clamp(i, 0, h.Count - 2);
            var a = h[i]; var b = h[i + 1]; var d = b - a; d.y = 0; d.Normalize();
            var q = (a + b) * 0.5f + Vector3.Cross(Vector3.up, d) * lado;
            LimiteRecorrido.Alcanzable(q);
            return IntegracionZonas.Suelo(t, new Vector2(q.x, q.z));
        }

        Transform CrearNPC(Vector3 pos, Vector3 mirar)
        {
            var raiz = new GameObject("NPC_" + nombre).transform; raiz.position = pos;
            var d = mirar - pos; d.y = 0; if (d.sqrMagnitude > 0.1f) raiz.rotation = Quaternion.LookRotation(d);
            var piel = IntegracionZonas.Mat("NPC_Piel", new Color(0.62f, 0.43f, 0.32f), 0f);
            var ropa = IntegracionZonas.Mat("NPC_Ropa_" + id, color, 0f);
            var pant = IntegracionZonas.Mat("NPC_Pantalon", new Color(0.18f, 0.17f, 0.2f), 0f);
            var extra = IntegracionZonas.Mat("NPC_Extra_" + id, id == "fotos" ? new Color(0.92f, 0.92f, 0.9f) : id == "monitoreo" ? new Color(0.95f, 0.55f, 0.1f) : new Color(0.3f, 0.2f, 0.12f), 0f);
            IntegracionZonas.Prim(PrimitiveType.Capsule, raiz, new Vector3(0, 0.45f, 0), new Vector3(0.38f, 0.45f, 0.3f), pant);
            IntegracionZonas.Prim(PrimitiveType.Capsule, raiz, new Vector3(0, 1.15f, 0), new Vector3(0.5f, 0.42f, 0.36f), ropa);
            IntegracionZonas.Prim(PrimitiveType.Sphere, raiz, new Vector3(0, 1.72f, 0), Vector3.one * 0.32f, piel);
            if (id == "rescate")
            {
                IntegracionZonas.Prim(PrimitiveType.Cylinder, raiz, new Vector3(0, 1.88f, 0), new Vector3(0.6f, 0.02f, 0.6f), extra);   // sombrero
                IntegracionZonas.Prim(PrimitiveType.Cylinder, raiz, new Vector3(0, 1.96f, 0), new Vector3(0.3f, 0.09f, 0.3f), extra);
                IntegracionZonas.Prim(PrimitiveType.Cylinder, raiz, new Vector3(0.35f, 0.95f, 0.15f), new Vector3(0.04f, 0.95f, 0.04f), extra);   // vara
            }
            else if (id == "fotos")
            {
                IntegracionZonas.Prim(PrimitiveType.Cube, raiz, new Vector3(0, 1.12f, 0.2f), new Vector3(0.52f, 0.7f, 0.1f), extra);   // chaleco claro
                IntegracionZonas.Prim(PrimitiveType.Cube, raiz, new Vector3(0.25f, 1.2f, 0.32f), new Vector3(0.18f, 0.12f, 0.1f), pant);   // cámara
                IntegracionZonas.Prim(PrimitiveType.Sphere, raiz, new Vector3(0, 1.84f, 0), new Vector3(0.36f, 0.18f, 0.36f), ropa);   // gorra
            }
            else
            {
                IntegracionZonas.Prim(PrimitiveType.Cube, raiz, new Vector3(0, 1.15f, 0.19f), new Vector3(0.5f, 0.6f, 0.06f), extra);   // chaleco naranja
                IntegracionZonas.Prim(PrimitiveType.Cylinder, raiz, new Vector3(0, 1.88f, 0), new Vector3(0.5f, 0.02f, 0.5f), ropa);
                IntegracionZonas.Prim(PrimitiveType.Cylinder, raiz, new Vector3(0, 1.95f, 0), new Vector3(0.3f, 0.08f, 0.3f), ropa);
            }
            foreach (var c in raiz.GetComponentsInChildren<Collider>()) Destroy(c);
            var col = raiz.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.95f, 0); col.height = 1.9f; col.radius = 0.35f;
            LimiteRecorrido.Alcanzable(pos);
            return raiz;
        }

        Transform CrearBaliza(Vector3 pos, int i)
        {
            var r = new GameObject("Baliza_Monitoreo_" + (i + 1)).transform; r.position = pos;
            var metal = IntegracionZonas.Mat("Baliza_Metal", new Color(0.7f, 0.72f, 0.75f), 0f);
            var naranja = IntegracionZonas.Mat("Baliza_Bandera", new Color(1f, 0.5f, 0.1f), 0.4f);
            IntegracionZonas.Prim(PrimitiveType.Cylinder, r, new Vector3(0, 1.1f, 0), new Vector3(0.07f, 1.1f, 0.07f), metal);
            IntegracionZonas.Prim(PrimitiveType.Cube, r, new Vector3(0.22f, 2.0f, 0), new Vector3(0.42f, 0.26f, 0.02f), naranja);
            IntegracionZonas.Prim(PrimitiveType.Cube, r, new Vector3(0, 1.2f, 0.06f), new Vector3(0.22f, 0.3f, 0.08f), metal);
            for (int k = 0; k < 5; k++) IntegracionZonas.Prim(PrimitiveType.Cube, r, new Vector3(0, 0.2f + k * 0.3f, 0), new Vector3(0.09f, 0.03f, 0.09f), naranja);
            return r;
        }

        // ------------------------------------------------------------------ juego
        void Update()
        {
            if (npc == null || cv == null) return;
            var j = RecorridoHUD.Jugador; if (j == null) return;
            float dNpc = Vector3.Distance(j.position, npc.position);
            // el NPC mira al Guardián cuando está cerca
            if (dNpc < 10f) { var d = j.position - npc.position; d.y = 0; if (d.sqrMagnitude > 0.1f) npc.rotation = Quaternion.Slerp(npc.rotation, Quaternion.LookRotation(d), Time.deltaTime * 3f); }

            if (hablando) { Dialogo(); return; }

            string prompt = "";
            if (dNpc < 3.5f && !DialogoGuia.AlguienHabla)
            {
                prompt = (Mando.Conectado ? "X" : "T") + " · Hablar con " + nombre;
                if (Entrada.Hablar) Hablar();
            }
            switch (fase)
            {
                case Fase.Activa:
                    if (id == "rescate") Rescate(j);
                    else if (id == "monitoreo") prompt = Monitoreo(j, prompt);
                    break;
            }
            if (id == "fotos" && fase != Fase.SinHablar && Entrada.Foto && Time.timeScale > 0f && !DialogoGuia.AlguienHabla) StartCoroutine(Foto());
            if (!string.IsNullOrEmpty(prompt)) tPrompt.text = prompt;
            gPrompt.alpha = Mathf.MoveTowards(gPrompt.alpha, string.IsNullOrEmpty(prompt) ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            var tr = Tracker();
            if (tr != tTracker.text) { tTracker.text = tr; finTracker = Time.unscaledTime + 8f; }
            bool modoDialogo = GestorHUD.Instancia != null && GestorHUD.Instancia.ModoDialogo;
            bool verTracker = !string.IsNullOrEmpty(tr) && !modoDialogo && (Time.unscaledTime < finTracker || Entrada.Ayuda || dNpc < 12f);
            gTracker.alpha = Mathf.MoveTowards(gTracker.alpha, verTracker ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        }

        string Tracker()
        {
            switch (fase)
            {
                case Fase.SinHablar: return "MISIÓN SECUNDARIA\nHabla con " + nombre + " (" + rol.ToLowerInvariant() + ")";
                case Fase.Activa:
                    if (id == "rescate") return "RESCATE · Cría perdida\n" + (criaSigue ? "Llévala con don Mamerto" : "Busca la cría arriba del sendero");
                    if (id == "fotos") return "FOTOGRAFÍA DE FAUNA\n" + fotosMision + " / " + FotosMeta + " especies  ·  F para fotografiar";
                    return "MONITOREO DEL GLACIAR\n" + leidas.Count + " / 3 balizas leídas";
                case Fase.ListaParaEntregar: return "MISIÓN SECUNDARIA\nVuelve con " + nombre;
                default: return "";
            }
        }

        void Hablar()
        {
            switch (fase)
            {
                case Fase.SinHablar: Empezar(lineasInicio); fase = Fase.Activa; Activar(); break;
                case Fase.Activa: Empezar(lineasEspera); break;
                case Fase.ListaParaEntregar: Empezar(lineasFin); Completar(); break;
                default:
                    if (id == "fotos") lineasDespues = new[] { "Sigue fotografiando lo que encuentres. Ya llevas " + Fotos + " especies en tu registro." };
                    Empezar(lineasDespues); break;
            }
        }

        void Activar()
        {
            if (id == "rescate")
            {
                var t = Terrain.activeTerrain; var hud = RecorridoHUD.Instancia;
                var hitos = new List<Vector3>(); foreach (var p in hud.Puntos) if (p != null) hitos.Add(p.transform.position);
                var pos = Junto(t, hitos, Mathf.Min(3, hitos.Count - 2), -22f);
                cria = FaunaRebano.Crear(FaunaRebano.Tipo.Alpaca, true, pos, pos, 2f, null);
                cria.name = "Cria_Perdida";
                cria.enabled = false;   // quieta y escondida hasta que la encuentren
            }
        }

        void Rescate(Transform j)
        {
            if (cria == null) return;
            var ct = cria.transform;
            float d = Vector3.Distance(j.position, ct.position);
            if (!criaSigue)
            {
                // tiembla un poco donde está y llama a su madre de vez en cuando
                if (Time.frameCount % 400 == 0) GestorAudioClip(ct.position);
                if (d < 4f)
                {
                    criaSigue = true;
                    RecorridoHUD.Instancia?.MostrarAviso("¡La encontraste! Camina despacio: la cría te sigue.", 4f);
                }
                return;
            }
            // sigue al Guardián a unos pasos
            var meta = j.position - j.forward * 2f; var dir = meta - ct.position; dir.y = 0;
            if (dir.sqrMagnitude > 1f)
            {
                ct.rotation = Quaternion.Slerp(ct.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);
                ct.position += ct.forward * Mathf.Clamp(dir.magnitude * 1.2f, 0f, 7f) * Time.deltaTime;
                var t = Terrain.activeTerrain; if (t != null) { var p = ct.position; p.y = t.SampleHeight(p) + t.transform.position.y; ct.position = p; }
            }
            if (Vector3.Distance(ct.position, npc.position) < 7f)
            {
                fase = Fase.ListaParaEntregar;
                // vuelve con el rebaño más cercano
                FaunaRebano madre = null; float dm = float.MaxValue;
                foreach (var f in FaunaRebano.Todos) if (f != cria && !f.cria && f.tipo == FaunaRebano.Tipo.Alpaca) { float dd = (f.transform.position - ct.position).sqrMagnitude; if (dd < dm) { dm = dd; madre = f; } }
                cria.madre = madre; if (madre != null) cria.centro = madre.centro;
                cria.enabled = true;
                RecorridoHUD.Instancia?.MostrarAviso("Habla con don Mamerto.", 4f);
            }
        }

        static void GestorAudioClip(Vector3 p) => Guardianes.Audio.GestorAudio.SfxClipEn(Guardianes.Audio.SintesisAudio.AlarmaVicuna(), p, 0.35f, 60f);

        string Monitoreo(Transform j, string prompt)
        {
            for (int i = 0; i < balizas.Count; i++)
            {
                if (leidas.Contains(i) || balizas[i] == null) continue;
                if (Vector3.Distance(j.position, balizas[i].position) > 3f) continue;
                prompt = (Mando.Conectado ? "Y" : "E") + " · Leer la baliza de monitoreo";
                if (Entrada.Interactuar)
                {
                    leidas.Add(i);
                    Guardianes.Audio.GestorAudio.SfxClip(Guardianes.Audio.SintesisAudio.Campanita(), 0.5f, 1.2f);
                    RecorridoHUD.Instancia?.MostrarAviso(datosBalizas[i], 7f);
                    Rangos.Sumar(10);
                    if (leidas.Count >= 3) fase = Fase.ListaParaEntregar;
                }
                break;
            }
            return prompt;
        }

        IEnumerator Foto()
        {
            var cam = Camera.main; if (cam == null) yield break;
            gFlash.alpha = 1f;
            Guardianes.Audio.GestorAudio.Sfx("ui_click", 0.9f, 0f);
            string vista = null; float mejor = float.MaxValue;
            void Probar(Transform t, string especie)
            {
                if (t == null || !t.gameObject.activeInHierarchy) return;
                var vp = cam.WorldToViewportPoint(t.position + Vector3.up * 0.6f);
                if (vp.z < 1f || vp.z > 70f || vp.x < 0.2f || vp.x > 0.8f || vp.y < 0.15f || vp.y > 0.85f) return;
                float c = Mathf.Abs(vp.x - 0.5f) + Mathf.Abs(vp.y - 0.5f) + vp.z * 0.004f;
                if (c < mejor) { mejor = c; vista = especie; }
            }
            foreach (var v in Vicuna.Todas) Probar(v.transform, "vicuña");
            foreach (var v in Vizcacha.Todas) Probar(v.transform, "vizcacha");
            foreach (var c in Condor.Todos) Probar(c.transform, "cóndor");
            foreach (var f in FaunaRebano.Todos) Probar(f.transform, f.Especie);
            foreach (var f in FindObjectsByType<FaunaPasajera>(FindObjectsSortMode.None)) Probar(f.transform, f.name.StartsWith("Taruca") ? "taruca" : "zorro andino");
            for (float k = 0; k < 0.5f; k += Time.unscaledDeltaTime) { gFlash.alpha = 1f - k * 2f; yield return null; }
            gFlash.alpha = 0f;
            if (vista == null) { RecorridoHUD.Instancia?.MostrarAviso("No hay ningún animal al centro de la foto. Encuádralo y prueba otra vez.", 3f); yield break; }
            bool nueva = fotografiadas.Add(vista);
            if (fase == Fase.Activa && nueva) fotosMision++;
            else if (fase == Fase.Activa && !nueva && fotosMision < FotosMeta) { /* repetida: no suma */ }
            RecorridoHUD.Instancia?.MostrarAviso(nueva ? "Foto: " + vista + ". Nueva especie en tu registro (" + Fotos + ")." : "Foto: " + vista + ". Ya la tenías registrada.", 3.5f);
            if (nueva) { Rangos.Sumar(8); PartidaGuardada.Marcar(); }
            if (fase == Fase.Activa && fotosMision >= FotosMeta) { fase = Fase.ListaParaEntregar; RecorridoHUD.Instancia?.MostrarAviso("¡Tienes " + FotosMeta + " especies! Vuelve con Lucía.", 4f, Guardianes.Recorrido.RecorridoHUD.PrioImportante); }
        }

        void Completar()
        {
            fase = Fase.Hecha; completas.Add(id);
            Rangos.Sumar(50);
            if (IndiceSalud.Instancia != null) IndiceSalud.Instancia.Sumar(4f, id == "rescate" ? "Rescataste la cría de alpaca" : id == "fotos" ? "Registraste la fauna de las laderas" : "Leíste las balizas del glaciar");
            Guardianes.Audio.GestorAudio.Sfx("logro", 0.8f, 0f);
            if (completas.Count >= Total) Logros.Desbloquear("ayudante");
            PartidaGuardada.Marcar();
        }

        // ------------------------------------------------------------------ diálogo
        void Empezar(string[] l)
        {
            lineasActuales = l; indice = 0; letras = 0f; hablando = true;
            var g = FindFirstObjectByType<GuardianJugador>(); if (g != null) g.puedeMoverse = false;
            tNombre.text = nombre.ToUpperInvariant() + "  ·  " + rol;
            Guardianes.Audio.GestorAudio.Sfx("dialogo_abrir", 0.5f, 0f);
        }

        void Dialogo()
        {
            gDialogo.alpha = Mathf.MoveTowards(gDialogo.alpha, 1f, Time.unscaledDeltaTime * 6f);
            gPrompt.alpha = 0f;
            var l = lineasActuales[indice];
            letras += Time.unscaledDeltaTime * 48f;
            tLinea.text = l.Substring(0, Mathf.Min(l.Length, (int)letras));
            if (Entrada.Hablar || Entrada.Interactuar || Entrada.Avanzar || Entrada.Continuar)
            {
                if (letras < l.Length) letras = l.Length;
                else if (++indice >= lineasActuales.Length)
                {
                    hablando = false; gDialogo.alpha = 0f;
                    var g = FindFirstObjectByType<GuardianJugador>(); if (g != null) g.puedeMoverse = true;
                    Guardianes.Audio.GestorAudio.Sfx("dialogo_cerrar", 0.4f, 0f);
                }
                else letras = 0f;
            }
        }

        void ConstruirUI()
        {
            var go = new GameObject("UI_MisionSecundaria", typeof(Canvas), typeof(CanvasScaler)); go.transform.SetParent(transform, false);
            cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 12;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            // diálogo
            var d = Panel(go.transform, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(1100, 170), new Color(0.04f, 0.06f, 0.09f, 0.92f));
            gDialogo = d.gameObject.AddComponent<CanvasGroup>(); gDialogo.alpha = 0f;
            var franja = Panel(d, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8, 170), color); franja.pivot = new Vector2(0, 0.5f);
            tNombre = Txt(d, 20, true, color, new Vector2(32, -16), new Vector2(1040, 28));
            tLinea = Txt(d, 26, false, Color.white, new Vector2(32, -52), new Vector2(1040, 110));
            // seguimiento
            var tr = Panel(go.transform, new Vector2(1f, 0f), new Vector2(-GestorHUD.Margen, 210), new Vector2(380, 70), new Color(0.05f, 0.08f, 0.11f, 0.82f)); tr.pivot = new Vector2(1f, 0f);
            gTracker = tr.gameObject.AddComponent<CanvasGroup>(); gTracker.alpha = 0f;
            tTracker = Txt(tr, 17, false, Color.white, new Vector2(16, -10), new Vector2(350, 54));
            // indicación
            var pr = Panel(go.transform, new Vector2(0.5f, 0f), new Vector2(0, 260), new Vector2(420, 46), new Color(0.05f, 0.08f, 0.11f, 0.85f));
            gPrompt = pr.gameObject.AddComponent<CanvasGroup>(); gPrompt.alpha = 0f;
            tPrompt = Txt(pr, 20, true, Color.white, new Vector2(0, -8), new Vector2(420, 30)); tPrompt.alignment = TextAnchor.MiddleCenter;
            // flash de la cámara
            var fl = Panel(go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), Color.white);
            gFlash = fl.gameObject.AddComponent<CanvasGroup>(); gFlash.alpha = 0f; gFlash.blocksRaycasts = false;
            foreach (var g in new[] { gDialogo, gTracker, gPrompt }) { g.blocksRaycasts = false; g.interactable = false; }
        }

        static RectTransform Panel(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color c)
        {
            var r = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = r.GetComponent<Image>(); im.color = c; im.raycastTarget = false;
            if (tam.x < 3000) { im.sprite = EstiloHUD.Redondo; im.type = Image.Type.Sliced; }
            return r;
        }

        static Text Txt(RectTransform p, int tam, bool negrita, Color c, Vector2 pos, Vector2 caja)
        {
            var r = new GameObject("Texto", typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>(); r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = r.GetComponent<Text>(); t.font = GestorFuente.Fuente(negrita); t.fontSize = tam; t.color = c; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
