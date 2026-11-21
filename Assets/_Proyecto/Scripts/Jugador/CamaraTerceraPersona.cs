using UnityEngine;

namespace Guardianes.Jugador
{
    /// <summary>
    /// Cámara en tercera persona con suavizado cinematográfico. Mouse / stick derecho para mirar, rueda / LB-RB para
    /// acercar, Esc suelta el cursor y un clic lo vuelve a tomar.
    /// No atraviesa nada: hace un barrido esférico contra todo lo sólido de la escena y, además, contra cajas
    /// invisibles que <see cref="OclusoresCamara"/> pone a rocas, seracs, árboles y objetos sin collider propio.
    /// Se acerca rápido cuando algo se interpone y vuelve a su distancia despacio.
    /// Al correr abre un poco el campo de visión y acompaña el paso; al saltar se retrasa y al aterrizar se sacude.
    /// </summary>
    public class CamaraTerceraPersona : MonoBehaviour
    {
        public Transform objetivo;
        public float distancia = 5.5f, altura = 1.6f, sensibilidad = 0.12f;
        public float yaw, pitch = 12f;

        [Header("Suavizado")]
        public float suavizadoGiro = 0.06f;
        public float suavizadoSeguir = 0.08f, suavizadoVertical = 0.16f;
        [Header("Colisión")]
        public float radioColision = 0.32f;
        public float distanciaMinima = 1.1f;
        public float velocidadAlejar = 3f;
        [Header("Sensaciones")]
        public float fovBase = 60f, fovCorrer = 67f;
        public float bobVertical = 0.045f, bobLateral = 0.025f;

        static int ignorar;
        static float sacudida;
        float yawS, pitchS, velYaw, velPitch, distActual, fovVel;
        Vector3 focoS, velFoco; float velFocoY;
        GuardianJugador guardian;
        Camera cam;
        int mascara;
        bool iniciada;

        /// <summary>Sacude la cámara (aterrizajes, desprendimientos, truenos…). Intensidad 0–1.</summary>
        public static void Sacudir(float intensidad) => sacudida = Mathf.Max(sacudida, Mathf.Clamp01(intensidad));

        void Start()
        {
            cam = GetComponent<Camera>();
            if (objetivo != null && Mathf.Approximately(yaw, 0f)) yaw = objetivo.eulerAngles.y;
            if (objetivo != null) guardian = objetivo.GetComponent<GuardianJugador>();
            if (guardian != null) guardian.OnAterrizaje += AlAterrizar;
            if (cam != null) fovBase = cam.fieldOfView > 1f ? cam.fieldOfView : fovBase;
            fovCorrer = fovBase + 7f;
            mascara = ~(1 << 2);   // todo menos Ignore Raycast
            Bloquear(true);
        }

        void OnDestroy() { if (guardian != null) guardian.OnAterrizaje -= AlAterrizar; }

        void AlAterrizar(float intensidad) => Sacudir(0.15f + intensidad * 0.6f);

        static void Bloquear(bool b)
        {
            Cursor.lockState = b ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !b;
            if (b) ignorar = 3;   // al bloquear el cursor el primer delta llega con un salto grande
        }

        void LateUpdate()
        {
            if (objetivo == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (Entrada.Pausa) Bloquear(false);
            if (Entrada.TomarCursor && Cursor.lockState != CursorLockMode.Locked && Time.timeScale > 0f) Bloquear(true);
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                var d = Entrada.MirarRaton;
                if (ignorar > 0) { ignorar--; d = Vector2.zero; }
                if (d.sqrMagnitude > 250f * 250f) d = Vector2.zero;
                yaw += d.x * sensibilidad;
                pitch = Mathf.Clamp(pitch - d.y * sensibilidad, -15f, 50f);
                distancia = Mathf.Clamp(distancia - Entrada.ZoomRueda * 0.004f, 2.5f, 10f);
            }
            var rs = Entrada.MirarStick;
            if (rs.sqrMagnitude > 0f)
            {
                yaw += rs.x * 150f * dt;
                pitch = Mathf.Clamp(pitch - rs.y * 90f * dt, -15f, 50f);
            }
            float zm = Entrada.ZoomMando;
            if (zm != 0f) distancia = Mathf.Clamp(distancia - zm * 5f * dt, 2.5f, 10f);

            // ---------------- giro y seguimiento suaves
            Vector3 focoMeta = objetivo.position + Vector3.up * altura;
            if (!iniciada)
            {
                iniciada = true; yawS = yaw; pitchS = pitch; focoS = focoMeta; distActual = distancia;
            }
            yawS = Mathf.SmoothDampAngle(yawS, yaw, ref velYaw, suavizadoGiro);
            pitchS = Mathf.SmoothDampAngle(pitchS, pitch, ref velPitch, suavizadoGiro);
            float y = Mathf.SmoothDamp(focoS.y, focoMeta.y, ref velFocoY, suavizadoVertical);
            var plano = Vector3.SmoothDamp(new Vector3(focoS.x, 0f, focoS.z), new Vector3(focoMeta.x, 0f, focoMeta.z), ref velFoco, suavizadoSeguir);
            focoS = new Vector3(plano.x, y, plano.z);
            // que nunca se quede muy atrás (teletransportes, carga de partida)
            if ((focoS - focoMeta).sqrMagnitude > 25f) { focoS = focoMeta; velFoco = Vector3.zero; velFocoY = 0f; }

            // ---------------- paso, carrera y sacudida
            Vector3 extra = Vector3.zero; float roll = 0f;
            if (guardian != null)
            {
                float k = guardian.EnSuelo ? Mathf.Clamp01(guardian.Rapidez / guardian.velCorrer) : 0f;
                float fase = guardian.FasePaso;
                extra.y += Mathf.Sin(fase * 2f) * bobVertical * k;
                roll = Mathf.Sin(fase) * bobLateral * 40f * k;
                if (cam != null)
                {
                    float metaFov = guardian.Corriendo ? fovCorrer : fovBase;
                    cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, metaFov, ref fovVel, 0.35f);
                }
            }
            if (sacudida > 0f)
            {
                float s = sacudida * sacudida;
                extra += new Vector3(Mathf.PerlinNoise(Time.time * 25f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 25f) - 0.5f, 0f) * 0.35f * s;
                roll += (Mathf.PerlinNoise(Time.time * 18f, 7f) - 0.5f) * 6f * s;
                sacudida = Mathf.MoveTowards(sacudida, 0f, dt * 1.8f);
            }

            var rot = Quaternion.Euler(pitchS, yawS, 0f);
            Vector3 foco = focoS + extra;
            Vector3 atras = rot * Vector3.back;

            // ---------------- colisión: barrido esférico + terreno
            float libre = distancia;
            int mTotal = mascara | OclusoresCamara.Mascara;
            // lo que ya envuelve al foco (una copa sobre el Guardián, una pared junto a él) no cuenta
            int nDentro = Physics.OverlapSphereNonAlloc(foco, 0.05f, dentro, mTotal, QueryTriggerInteraction.Ignore);
            int nHits = Physics.SphereCastNonAlloc(foco, radioColision, atras, golpes, distancia, mTotal, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nHits; i++)
            {
                var h = golpes[i];
                if (h.distance <= 0f || Ignorar(h.collider, nDentro)) continue;
                libre = Mathf.Min(libre, Mathf.Max(distanciaMinima, h.distance - 0.05f));
            }
            var t = Terrain.activeTerrain;
            if (t != null)
            {
                // muestrea el terreno a lo largo del brazo: en laderas empinadas el punto final no basta
                for (int i = 1; i <= 6; i++)
                {
                    float dd = libre * i / 6f;
                    var q = foco + atras * dd;
                    float suelo = t.SampleHeight(q) + t.transform.position.y + 0.35f;
                    if (q.y < suelo) { libre = Mathf.Max(distanciaMinima, dd - 0.3f); break; }
                }
            }
            distActual = libre < distActual ? libre : Mathf.MoveTowards(distActual, libre, velocidadAlejar * dt);

            Vector3 pos = foco + atras * distActual;
            // si aun así la cámara queda dentro de algo, se acerca hasta salir
            for (int k = 0; k < 12 && distActual > distanciaMinima; k++)
            {
                int n = Physics.OverlapSphereNonAlloc(pos, radioColision * 0.6f, cerca, mTotal, QueryTriggerInteraction.Ignore);
                bool choca = false;
                for (int i = 0; i < n && !choca; i++) if (!Ignorar(cerca[i], nDentro)) choca = true;
                if (!choca) break;
                distActual = Mathf.Max(distanciaMinima, distActual - 0.35f);
                pos = foco + atras * distActual;
            }
            if (t != null)
            {
                float suelo = t.SampleHeight(pos) + t.transform.position.y + 0.35f;
                if (pos.y < suelo) pos.y = suelo;
            }
            // pegado a una roca grande: si a la distancia mínima sigue dentro, la cámara sube por encima del obstáculo
            for (int k = 0; k < 10; k++)
            {
                int n = Physics.OverlapSphereNonAlloc(pos, radioColision * 0.6f, cerca, mTotal, QueryTriggerInteraction.Ignore);
                bool choca = false;
                for (int i = 0; i < n && !choca; i++) if (!Ignorar(cerca[i], nDentro)) choca = true;
                if (!choca) break;
                pos += Vector3.up * 0.45f;
            }
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(foco - pos) * Quaternion.Euler(0f, 0f, roll));
        }

        readonly Collider[] dentro = new Collider[16], cerca = new Collider[16];
        readonly RaycastHit[] golpes = new RaycastHit[24];
        readonly System.Collections.Generic.Dictionary<Collider, bool> invisibles = new System.Collections.Generic.Dictionary<Collider, bool>();

        /// Colliders que la cámara no debe evitar: los del Guardián, las paredes invisibles y lo que envuelve al foco.
        bool Ignorar(Collider c, int nDentro)
        {
            if (c == null) return true;
            for (int i = 0; i < nDentro; i++) if (dentro[i] == c) return true;
            if (!invisibles.TryGetValue(c, out bool inv))
            {
                inv = EsDelJugador(c.transform) ||
                      (c.gameObject.layer != OclusoresCamara.Capa && !(c is TerrainCollider) && c.GetComponentInParent<Renderer>() == null && c.GetComponentInChildren<Renderer>() == null);
                invisibles[c] = inv;
            }
            return inv;
        }

        bool EsDelJugador(Transform t)
        {
            for (; t != null; t = t.parent) if (t == objetivo) return true;
            return false;
        }
    }
}
