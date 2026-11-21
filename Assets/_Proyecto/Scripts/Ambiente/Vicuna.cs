using System.Collections.Generic;
using UnityEngine;
using Guardianes.Recorrido;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Vicuña de la puna en tropilla. Las que están cerca forman un grupo con un macho que vigila:
    /// el grupo pasta y recorre su territorio por puntos de paso; el macho levanta la cabeza y mira al Guardián
    /// cuando se acerca, y si sigue acercándose (o llega corriendo) lanza su silbido de alarma y la tropilla huye
    /// junta, lejos del Guardián. Después se calman, se reagrupan y vuelven a pastar.
    /// Las patas y el cuello se animan por código (modelo hecho con primitivas).
    /// </summary>
    public class Vicuna : MonoBehaviour
    {
        public float radio = 25f, velocidad = 1.3f, velHuida = 8f, distanciaMiedo = 14f;
        public float distanciaAlerta = 26f;
        public Transform cuello;
        public Transform[] patas;

        public static readonly List<Vicuna> Todas = new List<Vicuna>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => Todas.Clear();

        enum Estado { Pastar, Caminar, Alerta, Huir, Calmarse, Descansar }
        Estado estado;

        Vector3 hogar, hogar0, destino, desplazamiento;
        float echada, finDescanso;
        float espera, fase, angCuello, giroCabeza, finEstado, velActual;
        Terrain t;
        Vicuna lider;
        readonly List<Vicuna> grupo = new List<Vicuna>();
        int punto;
        Vector3[] ruta;
        Vector3 huirDesde;
        static float ultimoSilbido;
        static Guardianes.Jugador.GuardianJugador guardian;

        public bool EsLider => lider == this;
        public bool Asustada => estado == Estado.Huir;

        void OnEnable() { if (!Todas.Contains(this)) Todas.Add(this); }
        void OnDisable() { Todas.Remove(this); }

        void Start()
        {
            t = Terrain.activeTerrain;
            hogar = hogar0 = transform.position;
            fase = Random.value * 10f;
            espera = Random.Range(0f, 5f);
            FormarGrupo();
        }

        void FormarGrupo()
        {
            if (lider != null) return;
            // la primera vicuña sin grupo funda una tropilla con las cercanas (≤ 30 m)
            lider = this;
            grupo.Add(this);
            foreach (var v in Todas)
            {
                if (v == this || v.lider != null) continue;
                if ((v.transform.position - transform.position).sqrMagnitude > 30f * 30f) continue;
                v.lider = this; grupo.Add(v);
            }
            for (int i = 0; i < grupo.Count; i++)
            {
                var g = grupo[i];
                float a = i * 2.4f; float r = 2.5f + i * 1.6f;
                g.desplazamiento = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            // ruta de patrulla del macho: 4 puntos alrededor de su querencia
            ruta = new Vector3[4];
            float a0 = Random.value * 6.28f;
            for (int i = 0; i < 4; i++)
            {
                float a = a0 + i * Mathf.PI * 0.5f + Random.Range(-0.4f, 0.4f);
                ruta[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radio * Random.Range(0.5f, 1f);
            }
        }

        /// <summary>Asusta a la tropilla desde ese punto (eventos, el Guardián corriendo cerca).</summary>
        public void Asustar(Vector3 desde)
        {
            var l = lider != null ? lider : this;
            l.EmpezarHuida(desde, true);
        }

        void EmpezarHuida(Vector3 desde, bool silbar)
        {
            if (estado == Estado.Huir) return;
            if (silbar && Time.time - ultimoSilbido > 6f)
            {
                ultimoSilbido = Time.time;
                Guardianes.Audio.GestorAudio.SfxClipEn(Guardianes.Audio.SintesisAudio.AlarmaVicuna(), transform.position, 0.8f, 160f);
            }
            foreach (var v in grupo) { v.echada = Mathf.Min(v.echada, 0.3f); v.estado = Estado.Huir; v.huirDesde = desde; v.finEstado = Time.time + Random.Range(3.5f, 5f); }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var j = RecorridoHUD.Jugador;
            if (j != null && (guardian == null || guardian.transform != j)) guardian = j.GetComponent<Guardianes.Jugador.GuardianJugador>();
            var g = guardian;
            if (lider == null) FormarGrupo();
            var l = lider != null ? lider : this;

            // ---------------- el macho decide por la tropilla
            if (l == this && j != null)
            {
                var aJ = transform.position - j.position; aJ.y = 0f;
                float d = aJ.magnitude;
                bool corre = g != null && g.Corriendo;
                if (estado != Estado.Huir)
                {
                    if (d < distanciaMiedo || (corre && d < distanciaAlerta)) EmpezarHuida(j.position, true);
                    else if (d < distanciaAlerta && estado != Estado.Alerta) { estado = Estado.Alerta; finEstado = Time.time + 2f; foreach (var v in grupo) if (v != this) v.estado = Estado.Alerta; }
                    else if (estado == Estado.Alerta && d > distanciaAlerta + 6f) { estado = Estado.Calmarse; finEstado = Time.time + 2.5f; foreach (var v in grupo) if (v != this) { v.estado = Estado.Calmarse; v.finEstado = finEstado; } }
                }
            }

            Vector3 objetivo = transform.position; float v0 = 0f;
            switch (estado)
            {
                case Estado.Huir:
                {
                    var lejos = transform.position - huirDesde; lejos.y = 0f;
                    var centro = l.transform.position + (l == this ? Vector3.zero : desplazamiento * 0.6f);
                    var dir = lejos.normalized * 1f + (centro - transform.position) * (l == this ? 0f : 0.08f);
                    objetivo = transform.position + dir.normalized * 10f;
                    v0 = velHuida * (l == this ? 1f : 1.05f);
                    if (Time.time > finEstado && lejos.magnitude > distanciaAlerta + 8f)
                    {
                        estado = Estado.Calmarse; finEstado = Time.time + 3f;
                        if (l == this) hogar = transform.position;   // nueva querencia, lejos del Guardián
                    }
                    break;
                }
                case Estado.Alerta:
                    v0 = 0f;
                    break;
                case Estado.Descansar:
                    v0 = 0f;
                    if (Time.time > finDescanso) { estado = Estado.Pastar; espera = Random.Range(2f, 5f); }
                    break;
                case Estado.Calmarse:
                    v0 = 0f;
                    if (Time.time > finEstado) { estado = Estado.Pastar; espera = Random.Range(2f, 6f); }
                    break;
                default:
                    if (l == this)
                    {
                        // vuelve poco a poco a su querencia de siempre después de una huida
                        hogar = Vector3.MoveTowards(hogar, hogar0, dt * 0.35f);
                        if (espera > 0f) { espera -= dt; estado = Estado.Pastar; v0 = 0f; }
                        else
                        {
                            estado = Estado.Caminar;
                            if (ruta == null) FormarGrupo();
                            objetivo = hogar + ruta[punto]; v0 = velocidad * Random.Range(0.97f, 1.03f);
                            var d = objetivo - transform.position; d.y = 0f;
                            if (d.sqrMagnitude < 2f)
                            {
                                punto = (punto + 1) % ruta.Length;
                                espera = Random.Range(4f, 12f);
                                // a veces la tropilla se echa a descansar un rato
                                if (Random.value < 0.22f)
                                {
                                    float fin = Time.time + Random.Range(25f, 50f);
                                    foreach (var v in grupo) if (v.estado != Estado.Huir) { v.estado = Estado.Descansar; v.finDescanso = fin + Random.Range(-4f, 4f); }
                                }
                            }
                        }
                    }
                    else
                    {
                        // seguir al macho manteniendo su lugar en la tropilla
                        var meta = l.transform.position + l.transform.rotation * desplazamiento;
                        var d = meta - transform.position; d.y = 0f;
                        if (d.sqrMagnitude > 9f) { estado = Estado.Caminar; objetivo = meta; v0 = Mathf.Lerp(velocidad, velocidad * 2.2f, Mathf.Clamp01((d.magnitude - 3f) / 8f)); }
                        else { estado = Estado.Pastar; v0 = 0f; }
                    }
                    break;
            }

            velActual = Mathf.MoveTowards(velActual, v0, (v0 > velActual ? 6f : 9f) * dt);
            var dirM = objetivo - transform.position; dirM.y = 0f;
            if (velActual > 0.05f && dirM.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirM), (estado == Estado.Huir ? 7f : 4f) * dt);
                transform.position += transform.forward * velActual * dt;
            }
            else if ((estado == Estado.Alerta) && j != null)
            {
                var mira = j.position - transform.position; mira.y = 0f;
                if (mira.sqrMagnitude > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mira), 2.5f * dt);
            }
            if (t != null)
            {
                var p = transform.position;
                echada = Mathf.MoveTowards(echada, estado == Estado.Descansar ? 1f : 0f, dt * (estado == Estado.Descansar ? 0.6f : 2.5f));
                p.y = t.SampleHeight(p) + t.transform.position.y - echada * 0.55f;
                transform.position = p;
            }

            // ---------------- animación
            fase += dt * velActual * 3.2f;
            float amp = velActual > 0.05f ? Mathf.Lerp(18f, 40f, Mathf.Clamp01(velActual / velHuida)) : 0f;
            if (patas != null)
                for (int i = 0; i < patas.Length; i++)
                {
                    if (patas[i] == null) continue;
                    float s = Mathf.Sin(fase + ((i == 0 || i == 3) ? 0f : Mathf.PI));
                    patas[i].localRotation = Quaternion.Euler(s * amp + echada * (i < 2 ? -85f : 85f), 0f, 0f);
                }
            if (cuello != null)
            {
                // pastar: cabeza abajo · alerta: cabeza bien alta mirando al Guardián · huir: estirada
                float meta = estado == Estado.Descansar ? 20f + Mathf.Sin(Time.time * 0.4f + fase) * 15f : estado == Estado.Pastar ? 75f : estado == Estado.Alerta ? -18f : estado == Estado.Huir ? -10f : estado == Estado.Calmarse ? 10f : 0f;
                angCuello = Mathf.MoveTowards(angCuello, meta, 110f * dt);
                float mirar = 0f;
                if (estado == Estado.Alerta && j != null)
                {
                    var loc = transform.InverseTransformPoint(j.position);
                    mirar = Mathf.Clamp(Mathf.Atan2(loc.x, loc.z) * Mathf.Rad2Deg, -50f, 50f);
                }
                giroCabeza = Mathf.Lerp(giroCabeza, mirar, dt * 4f);
                cuello.localRotation = Quaternion.Euler(angCuello + (estado == Estado.Pastar ? Mathf.Sin(Time.time * 2f + fase) * 4f : 0f), giroCabeza, 0f);
            }
        }
    }
}
