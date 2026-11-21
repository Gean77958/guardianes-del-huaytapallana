using System.Collections.Generic;
using UnityEngine;
using Guardianes.Recorrido;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Cóndor andino. Planea en círculos sobre una térmica que se desplaza despacio, se inclina en las curvas y
    /// aletea solo de vez en cuando (casi nunca bate las alas: aprovecha el aire caliente que sube).
    /// De tanto en tanto baja a pasar sobre el Guardián para mirarlo y vuelve a ganar altura; si el Guardián se
    /// queda quieto mucho rato, la pasada es más baja. <see cref="centro"/> es su querencia (lo usan los sectores).
    /// </summary>
    public class Condor : MonoBehaviour
    {
        public Vector3 centro;
        public float radio = 120f, altura = 80f, velAngular = 0.10f, desfase;
        public Transform alaI, alaD;

        public static readonly List<Condor> Todos = new List<Condor>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => Todos.Clear();

        enum Estado { Planear, Pasada, Subir }
        Estado estado;
        float ang, proximaPasada, inclinacion, aleteoHasta, tPasada, quietoDesde;
        Vector3 deriva, pasadaIni, pasadaFin, pasadaCentro, velocidad;
        bool sonoPasada;

        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); }

        void Start()
        {
            ang = desfase;
            proximaPasada = Time.time + Random.Range(40f, 90f);
        }

        /// <summary>Hace que baje a pasar sobre ese punto (eventos ambientales).</summary>
        public void PasarSobre(Vector3 p)
        {
            if (estado != Estado.Planear) return;
            estado = Estado.Pasada; tPasada = 0f; sonoPasada = false;
            pasadaIni = transform.position;
            var t = Terrain.activeTerrain;
            float suelo = t != null ? t.SampleHeight(p) + t.transform.position.y : p.y;
            var dir = p - transform.position; dir.y = 0f; dir = dir.sqrMagnitude > 1f ? dir.normalized : transform.forward;
            pasadaCentro = new Vector3(p.x, suelo + Random.Range(16f, 24f), p.z);
            pasadaFin = pasadaCentro + dir * 140f + Vector3.up * 30f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var antes = transform.position;
            var j = RecorridoHUD.Jugador;

            // la térmica se mueve despacio con el viento
            deriva = new Vector3(Mathf.Sin(Time.time * 0.013f + desfase) * 35f, 0f, Mathf.Cos(Time.time * 0.011f + desfase * 2f) * 35f);

            if (j != null)
            {
                var gj = j.GetComponent<Guardianes.Jugador.GuardianJugador>();
                if (gj != null && gj.SeMueve) quietoDesde = Time.time;
                if (estado == Estado.Planear && Time.time > proximaPasada)
                {
                    proximaPasada = Time.time + Random.Range(70f, 140f);
                    if ((j.position - transform.position).magnitude < 450f)
                    {
                        Vector3 destino = j.position;
                        PasarSobre(destino);
                    }
                }
            }

            Vector3 meta;
            switch (estado)
            {
                case Estado.Pasada:
                {
                    tPasada += dt / 9f;
                    float k = Mathf.SmoothStep(0f, 1f, tPasada);
                    // curva suave: entra, pasa bajo por el centro y sale subiendo
                    var a = Vector3.Lerp(pasadaIni, pasadaCentro, k);
                    var b = Vector3.Lerp(pasadaCentro, pasadaFin, k);
                    meta = Vector3.Lerp(a, b, k);
                    if (!sonoPasada && tPasada > 0.4f) { sonoPasada = true; Guardianes.Audio.GestorAudio.SfxEn("condor", transform.position, 0.9f, 300f); aleteoHasta = Time.time + 1.2f; }
                    if (tPasada >= 1f) { estado = Estado.Subir; tPasada = 0f; }
                    transform.position = Vector3.SmoothDamp(transform.position, meta, ref velocidad, 0.35f);
                    break;
                }
                case Estado.Subir:
                {
                    var c = centro + deriva;
                    var pos0 = c + new Vector3(Mathf.Cos(ang) * radio, altura, Mathf.Sin(ang) * radio);
                    transform.position = Vector3.SmoothDamp(transform.position, pos0, ref velocidad, 4f, 22f);
                    if ((transform.position - pos0).sqrMagnitude < 25f) estado = Estado.Planear;
                    aleteoHasta = Mathf.Max(aleteoHasta, Time.time + 0.2f);
                    break;
                }
                default:
                {
                    ang += velAngular * dt;
                    float r = radio * (1f + 0.15f * Mathf.Sin(ang * 0.7f));
                    float h = altura + 8f * Mathf.Sin(ang * 0.5f) + Mathf.Sin(Time.time * 0.05f + desfase) * 10f;
                    var c = centro + deriva;
                    meta = c + new Vector3(Mathf.Cos(ang) * r, h, Mathf.Sin(ang) * r);
                    transform.position = Vector3.SmoothDamp(transform.position, meta, ref velocidad, 1.2f);
                    if (Random.value < dt * 0.04f) aleteoHasta = Time.time + Random.Range(1.2f, 2.2f);
                    break;
                }
            }

            // orientación: mira hacia donde vuela y se inclina según cuánto dobla
            var mov = (transform.position - antes) / dt;
            var plano = new Vector3(mov.x, 0f, mov.z);
            if (plano.sqrMagnitude > 0.5f)
            {
                var rotMeta = Quaternion.LookRotation(mov.normalized);
                float giro = Vector3.SignedAngle(transform.forward, plano, Vector3.up);
                inclinacion = Mathf.Lerp(inclinacion, Mathf.Clamp(-giro * 6f, -35f, 35f), dt * 2f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotMeta, dt * 2.5f) ;
                transform.rotation = Quaternion.Euler(transform.eulerAngles.x, transform.eulerAngles.y, inclinacion);
            }

            // alas: planea casi siempre; aletea al subir o al salir de la pasada
            float ala = Time.time < aleteoHasta ? Mathf.Sin(Time.time * Mathf.PI * 3f) * 24f : 4f + Mathf.Sin(Time.time * 1.3f + desfase) * 2f;
            if (alaI != null) alaI.localRotation = Quaternion.Euler(0f, 0f, ala);
            if (alaD != null) alaD.localRotation = Quaternion.Euler(0f, 0f, -ala);
        }
    }
}
