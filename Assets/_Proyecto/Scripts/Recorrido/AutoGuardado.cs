using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Jugador;
using Guardianes.Mecanicas;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Guarda la partida sola mientras se juega (cada 20 s y un segundo después de cada avance) y, al continuar
    /// una partida guardada a mitad de zona, deja todo como estaba: el Guardián en su sitio, los lugares ya
    /// descubiertos, la basura que ya no está, la mochila, la guía, la misión, los sectores y los hallazgos.
    /// Cada residuo tiene un identificador estable (su orden en la escena), así el guardado no depende de nombres.
    /// </summary>
    public class AutoGuardado : MonoBehaviour
    {
        public static AutoGuardado Instancia { get; private set; }
        readonly Dictionary<Residuo, string> ids = new Dictionary<Residuo, string>();
        readonly Dictionary<string, Residuo> porId = new Dictionary<string, Residuo>();
        float proximo, marcadoEn = -1f;
        int hallazgosMision = -1;
        bool restaurado;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !s.name.StartsWith("Zona")) return;
            if (FindFirstObjectByType<AutoGuardado>() != null) return;
            var a = new GameObject("AutoGuardado (runtime)").AddComponent<AutoGuardado>();
            a.Identificar();
            // la basura que ya no estaba se quita antes de que los sectores y los objetivos la cuenten
            var p = PartidaGuardada.Pendiente;
            if (p != null && p.escena == s.name)
                foreach (var id in p.residuosFuera) if (a.porId.TryGetValue(id, out var r) && r != null) r.gameObject.SetActive(false);
        }

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Identificar()
        {
            var todos = FindObjectsByType<Residuo>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .OrderBy(r => Mathf.Round(r.transform.position.x * 10f)).ThenBy(r => Mathf.Round(r.transform.position.z * 10f)).ThenBy(r => r.name).ToList();
            for (int i = 0; i < todos.Count; i++) { ids[todos[i]] = "r" + i; porId["r" + i] = todos[i]; }
        }

        IEnumerator Start()
        {
            var rec = RecolectorResiduos.Instancia;
            if (rec != null) rec.OnDeposito += (a, b, c) => PartidaGuardada.Marcar();
            var sz = SectoresZona.Instancia;
            if (sz != null) sz.OnSectorCompleto += s => PartidaGuardada.Marcar();
            // espera a que ContinuidadPartida ajuste el índice (frame 3) y a que todo haya arrancado
            for (int i = 0; i < 5; i++) yield return null;
            var p = PartidaGuardada.Pendiente;
            if (p != null && p.escena == SceneManager.GetActiveScene().name) Restaurar(p);
            PartidaGuardada.LimpiarPendiente();
            restaurado = true;
            proximo = Time.unscaledTime + 20f;
            PartidaGuardada.GuardarAhora();
        }

        void Restaurar(PartidaGuardada.Datos d)
        {
            var g = FindFirstObjectByType<GuardianJugador>();
            if (g != null)
            {
                LimiteRecorrido.Alcanzable(new Vector3(d.px, d.py, d.pz));   // el límite del sendero no empuja al Guardián de donde guardó
                g.Teletransportar(new Vector3(d.px, d.py + 0.2f, d.pz));
                g.transform.rotation = Quaternion.Euler(0f, d.yaw, 0f);
                if (g.camara != null) g.camara.yaw = d.yaw;
            }
            var hud = RecorridoHUD.Instancia;
            if (hud != null && hud.Puntos != null)
                foreach (var pi in hud.Puntos) if (pi != null && d.hitos.Contains(pi.name)) hud.RestaurarDescubierto(pi);
            if (d.guiaHablo) foreach (var dg in FindObjectsByType<DialogoGuia>(FindObjectsSortMode.None)) dg.MarcarHablado();
            var rec = RecolectorResiduos.Instancia;
            if (rec != null && d.carga.Count > 0)
            {
                var tipos = new Dictionary<string, TipoResiduo>();
                foreach (var r in ids.Keys) if (r != null && r.tipo != null) tipos[r.tipo.name] = r.tipo;
                rec.RestaurarCarga(d.carga.Where(tipos.ContainsKey).Select(n => tipos[n]));
            }
            var mis = MisionDeshielo.Instancia;
            if (mis != null)
            {
                if (!string.IsNullOrEmpty(d.mision)) mis.RestaurarEstado(d.mision);
                else if (d.deshielo) mis.RestaurarCompleta();
            }
            var sz = SectoresZona.Instancia;
            if (sz != null) foreach (var n in d.sectores) sz.RestaurarCompleto(n);
            if (hud != null) hud.MostrarAviso("Partida recuperada: sigues donde lo dejaste.", 4f);
        }

        /// <summary>Completa los datos de guardado con el estado de la zona.</summary>
        public static void Llenar(PartidaGuardada.Datos d)
        {
            var a = Instancia;
            var g = FindFirstObjectByType<GuardianJugador>();
            if (g != null)
            {
                var p = g.transform.position;
                d.px = p.x; d.py = p.y; d.pz = p.z;
                d.yaw = g.camara != null ? g.camara.yaw : g.transform.eulerAngles.y;
            }
            var hud = RecorridoHUD.Instancia;
            if (hud != null && hud.Puntos != null)
                foreach (var pi in hud.Puntos) if (pi != null && pi.descubierto) d.hitos.Add(pi.name);
            if (a != null)
                foreach (var kv in a.ids) if (kv.Key != null && !kv.Key.gameObject.activeSelf) d.residuosFuera.Add(kv.Value);
            var rec = RecolectorResiduos.Instancia;
            if (rec != null) foreach (var t in rec.Carga) if (t != null) d.carga.Add(t.name);
            foreach (var dg in FindObjectsByType<DialogoGuia>(FindObjectsSortMode.None)) if (dg.YaHablo) d.guiaHablo = true;
            var m = MisionDeshielo.Instancia;
            d.deshielo = m != null && m.EtapaActual == MisionDeshielo.Etapa.Completa;
            d.mision = m != null ? m.ExportarEstado() : "";
            var sz = SectoresZona.Instancia;
            if (sz != null && sz.sectores != null) foreach (var s in sz.sectores) if (s.completo) d.sectores.Add(s.nombre);
            d.hallazgos = Guardianes.Integracion.Exploracion.Exportar();
            d.rango = Guardianes.UI.Rangos.Puntos;
            d.secundarias = Guardianes.Integracion.MisionesSecundarias.Exportar();
        }

        void Update()
        {
            if (!restaurado) return;
            var m = MisionDeshielo.Instancia;
            if (m != null && m.Hallazgos + (int)m.EtapaActual * 100 != hallazgosMision) { hallazgosMision = m.Hallazgos + (int)m.EtapaActual * 100; PartidaGuardada.Marcar(); }
            if (PartidaGuardada.Sucio && marcadoEn < 0f) marcadoEn = Time.unscaledTime;
            bool tocaPorAvance = marcadoEn >= 0f && Time.unscaledTime - marcadoEn > 1f;
            if ((tocaPorAvance || Time.unscaledTime >= proximo) && Time.timeScale > 0f && !Ocupado())
            {
                proximo = Time.unscaledTime + 20f; marcadoEn = -1f;
                PartidaGuardada.GuardarAhora();
            }
        }

        static bool Ocupado()
        {
            var hud = Guardianes.UI.GestorHUD.Instancia;
            return (hud != null && hud.ModoDialogo) || Guardianes.UI.RetoODS.Activo || Guardianes.UI.PantallaCarga.Cargando;
        }

        void OnApplicationQuit() { if (restaurado) PartidaGuardada.GuardarAhora(); }
        void OnApplicationPause(bool p) { if (p && restaurado) PartidaGuardada.GuardarAhora(); }
    }
}
