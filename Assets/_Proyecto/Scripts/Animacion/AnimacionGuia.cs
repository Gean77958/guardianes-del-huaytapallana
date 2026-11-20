using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Recorrido;

namespace Guardianes.Animacion
{
    /// <summary>
    /// Animación procedural de los guías (Don Mateo, Rosa, Ana) armados por ArmarGuias:
    /// respiración, parpadeo, cabeza que sigue al Guardián, boca que se mueve mientras sale el texto,
    /// gestos de brazos al hablar y el bastón de Don Mateo que acompaña la respiración.
    /// Se agrega solo a cada <see cref="DialogoGuia"/> al cargar la escena: no hay que tocar las escenas.
    /// Trabaja sobre la pose inicial de cada pieza (rotaciones/escalas aditivas) y la restaura al desactivarse.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public class AnimacionGuia : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar;
            SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            foreach (var d in FindObjectsByType<DialogoGuia>(FindObjectsSortMode.None))
                if (d.GetComponent<AnimacionGuia>() == null) d.gameObject.AddComponent<AnimacionGuia>();
        }

        struct Pose { public Transform t; public Vector3 pos, esc; public Quaternion rot; }

        DialogoGuia dialogo;
        Transform cabeza, ojoI, ojoD, boca, brazoI, brazoD, baston;
        readonly List<Pose> poses = new List<Pose>();
        readonly List<Transform> pecho = new List<Transform>();
        Pose pCabeza, pBrazoI, pBrazoD, pBaston, pOjoI, pOjoD;
        float fase, proximoParpadeo, parpadeo, gesto, gestoMeta, proximoGesto, habla;
        Quaternion miradaLocal = Quaternion.identity;
        // saludo al ver llegar al Guardián y giro del cuerpo hacia él
        float saludo, proximoSaludo; bool cerca;

        void Start()
        {
            dialogo = GetComponent<DialogoGuia>();
            cabeza = dialogo != null && dialogo.cabeza != null ? dialogo.cabeza : Buscar("Cabeza");
            if (cabeza != null) { ojoI = cabeza.Find("Ojo_I"); ojoD = cabeza.Find("Ojo_D"); }
            brazoI = Buscar("Brazo_I"); brazoD = Buscar("Brazo_D"); baston = Buscar("Baston");
            foreach (var n in new[] { "Torso", "Poncho", "Chaleco", "Banda", "Franja1", "Franja2", "Tablet" })
            { var t = Buscar(n); if (t != null) pecho.Add(t); }

            // boca: pequeña pieza oscura que se abre al hablar
            if (cabeza != null && ojoI != null && cabeza.Find("Boca") == null)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                b.name = "Boca";
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(cabeza, false);
                b.transform.localPosition = new Vector3(0f, -0.075f, 0.14f);
                b.transform.localScale = new Vector3(0.07f, 0.012f, 0.03f);
                var r = ojoI.GetComponent<Renderer>();
                if (r != null) b.GetComponent<Renderer>().sharedMaterial = r.sharedMaterial;
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                boca = b.transform;
            }

            AgregarDetalles();

            pCabeza = Guardar(cabeza); pBrazoI = Guardar(brazoI); pBrazoD = Guardar(brazoD);
            pBaston = Guardar(baston); pOjoI = Guardar(ojoI); pOjoD = Guardar(ojoD);
            foreach (var t in pecho) poses.Add(Guardar(t));
            fase = Random.Range(0f, 10f);
            proximoParpadeo = Time.time + Random.Range(1f, 4f);
        }

        // ------------------------------------------------------------------ detalles del modelo
        /// <summary>
        /// Completa el modelo de primitivas del guía (sin tocar la escena): nariz, orejas, cejas, cabello,
        /// manos y zapatos. Reutiliza los materiales del propio guía (piel y ojos) y crea copias con color.
        /// </summary>
        void AgregarDetalles()
        {
            if (cabeza == null || ojoI == null || transform.Find("Detalles_Guia") != null) return;
            var rCara = cabeza.Find("Cara") != null ? cabeza.Find("Cara").GetComponent<Renderer>() : null;
            var rOjo = ojoI.GetComponent<Renderer>();
            if (rCara == null || rOjo == null) return;
            Material piel = rCara.sharedMaterial, oscuro = rOjo.sharedMaterial;
            Material pelo = Copia(oscuro, new Color(0.09f, 0.06f, 0.05f));
            Material cuero = Copia(oscuro, new Color(0.22f, 0.13f, 0.08f));
            var marca = new GameObject("Detalles_Guia"); marca.transform.SetParent(transform, false);

            Pieza(cabeza, PrimitiveType.Sphere, "Nariz", new Vector3(0f, -0.02f, 0.155f), new Vector3(0.05f, 0.065f, 0.06f), piel);
            Pieza(cabeza, PrimitiveType.Sphere, "Oreja_I", new Vector3(-0.155f, 0f, 0f), new Vector3(0.04f, 0.07f, 0.05f), piel);
            Pieza(cabeza, PrimitiveType.Sphere, "Oreja_D", new Vector3(0.155f, 0f, 0f), new Vector3(0.04f, 0.07f, 0.05f), piel);
            var cejaI = Pieza(cabeza, PrimitiveType.Cube, "Ceja_I", new Vector3(-0.06f, 0.075f, 0.142f), new Vector3(0.065f, 0.012f, 0.02f), pelo);
            var cejaD = Pieza(cabeza, PrimitiveType.Cube, "Ceja_D", new Vector3(0.06f, 0.075f, 0.142f), new Vector3(0.065f, 0.012f, 0.02f), pelo);
            cejaI.localRotation = Quaternion.Euler(0, 0, 8f); cejaD.localRotation = Quaternion.Euler(0, 0, -8f);
            Pieza(cabeza, PrimitiveType.Sphere, "Cabello", new Vector3(0f, 0.03f, -0.035f), new Vector3(0.33f, 0.3f, 0.3f), pelo);

            bool mujer = dialogo != null && (dialogo.nombre.Contains("Rosa") || dialogo.nombre.Contains("Ana"));
            if (mujer)
            {
                // trenza (Rosa) o cola (Ana) por detrás
                var t = Pieza(cabeza, PrimitiveType.Capsule, "Trenza", new Vector3(0f, -0.2f, -0.15f), new Vector3(0.07f, 0.16f, 0.07f), pelo);
                t.localRotation = Quaternion.Euler(-12f, 0, 0);
            }
            else
                Pieza(cabeza, PrimitiveType.Cube, "Bigote", new Vector3(0f, -0.06f, 0.15f), new Vector3(0.09f, 0.015f, 0.02f), pelo);

            // manos al final de cada brazo (hijas del brazo: se mueven con los gestos)
            foreach (var b in new[] { brazoI, brazoD })
            {
                if (b == null) continue;
                var s = b.localScale;
                Pieza(b, PrimitiveType.Sphere, "Mano", new Vector3(0f, -1f, 0f), new Vector3(0.09f / s.x, 0.09f / s.y, 0.09f / s.z), piel);
            }
            // Don Mateo: mano sobre el bastón
            if (baston != null)
            {
                var s = baston.localScale;
                Pieza(baston, PrimitiveType.Sphere, "Mano", new Vector3(-1.4f, 0.24f, 0f), new Vector3(0.1f / s.x, 0.1f / s.y, 0.1f / s.z), piel);
            }
            // zapatos
            Pieza(transform, PrimitiveType.Sphere, "Zapato_I", new Vector3(-0.1f, 0.04f, 0.05f), new Vector3(0.13f, 0.08f, 0.24f), cuero);
            Pieza(transform, PrimitiveType.Sphere, "Zapato_D", new Vector3(0.1f, 0.04f, 0.05f), new Vector3(0.13f, 0.08f, 0.24f), cuero);
        }

        static Material Copia(Material m, Color c)
        {
            var n = new Material(m) { name = m.name + "_Detalle" };
            if (n.HasProperty("_BaseColor")) n.SetColor("_BaseColor", c);
            if (n.HasProperty("_Color")) n.SetColor("_Color", c);
            return n;
        }

        static Transform Pieza(Transform padre, PrimitiveType tipo, string nombre, Vector3 pos, Vector3 escala, Material mat)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localScale = escala;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat;
            return go.transform;
        }

        Transform Buscar(string n)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        static Pose Guardar(Transform t) => t == null ? default : new Pose { t = t, pos = t.localPosition, rot = t.localRotation, esc = t.localScale };

        static void Restaurar(Pose p) { if (p.t == null) return; p.t.localPosition = p.pos; p.t.localRotation = p.rot; p.t.localScale = p.esc; }

        void OnDisable()
        {
            Restaurar(pCabeza); Restaurar(pBrazoI); Restaurar(pBrazoD); Restaurar(pBaston); Restaurar(pOjoI); Restaurar(pOjoD);
            foreach (var p in poses) Restaurar(p);
        }

        void LateUpdate()
        {
            if (dialogo == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool hablando = dialogo.Hablando;
            habla = Mathf.MoveTowards(habla, hablando ? 1f : 0f, dt * 3f);
            fase += dt;

            // ---------- respiración (pecho y poncho se inflan un poco)
            float resp = Mathf.Sin(fase * 2f * Mathf.PI * 0.26f);
            foreach (var p in poses)
                p.t.localScale = new Vector3(p.esc.x * (1f + resp * 0.012f), p.esc.y * (1f + resp * 0.02f), p.esc.z * (1f + resp * 0.015f));

            // ---------- cabeza: sigue al Guardián cuando está cerca; asiente al hablar
            if (cabeza != null)
            {
                var j = RecorridoHUD.Jugador;
                Quaternion objetivo = Quaternion.identity;
                if (j != null)
                {
                    Vector3 dir = (j.position + Vector3.up * 1.4f) - cabeza.position;
                    if (dir.sqrMagnitude < dialogo.radio * dialogo.radio * 6f && dir.sqrMagnitude > 0.01f)
                    {
                        var padre = cabeza.parent;
                        var local = Quaternion.Inverse(padre.rotation) * Quaternion.LookRotation(dir);
                        var e = local.eulerAngles;
                        float yaw = Mathf.Clamp(Mathf.DeltaAngle(0, e.y), -65f, 65f);
                        float pitch = Mathf.Clamp(Mathf.DeltaAngle(0, e.x), -18f, 18f);
                        objetivo = Quaternion.Euler(pitch, yaw, 0f);
                    }
                }
                miradaLocal = Quaternion.Slerp(miradaLocal, objetivo, 1f - Mathf.Exp(-dt * 4f));
                float asiente = habla * (Mathf.Sin(fase * 7.3f) * 3.5f + Mathf.Sin(fase * 3.1f) * 2f);
                float ladeo = Mathf.Sin(fase * 0.9f) * 2.5f + habla * Mathf.Sin(fase * 2.2f) * 3f;
                cabeza.localRotation = pCabeza.rot * miradaLocal * Quaternion.Euler(asiente, 0f, ladeo);
                cabeza.localPosition = pCabeza.pos + Vector3.up * resp * 0.006f;
            }

            // ---------- parpadeo
            if (Time.time >= proximoParpadeo) { parpadeo = 0.13f; proximoParpadeo = Time.time + Random.Range(2f, 5.5f); }
            float ojos = 1f;
            if (parpadeo > 0f) { parpadeo -= dt; ojos = 0.12f; }
            if (ojoI != null) ojoI.localScale = new Vector3(pOjoI.esc.x, pOjoI.esc.y * ojos, pOjoI.esc.z);
            if (ojoD != null) ojoD.localScale = new Vector3(pOjoD.esc.x, pOjoD.esc.y * ojos, pOjoD.esc.z);

            // ---------- boca: se mueve mientras aparecen las letras
            if (boca != null)
            {
                float abre = dialogo.Escribiendo ? 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(fase * 17f) * Mathf.Sin(fase * 5.3f + 1f)) : 0f;
                var s = boca.localScale;
                s.y = Mathf.Lerp(s.y, 0.012f + abre * 0.035f, 1f - Mathf.Exp(-dt * 25f));
                boca.localScale = s;
            }

            // ---------- gestos de brazos al hablar
            if (Time.time >= proximoGesto)
            {
                proximoGesto = Time.time + Random.Range(0.6f, 1.6f);
                gestoMeta = hablando ? Random.Range(0.2f, 1f) : 0f;
            }
            gesto = Mathf.Lerp(gesto, gestoMeta, 1f - Mathf.Exp(-dt * 5f));
            float idle = Mathf.Sin(fase * 1.1f) * 2f;
            // ---------- saludo: levanta la mano y la agita cuando el Guardián se acerca (no mientras habla)
            var jg = RecorridoHUD.Jugador;
            float dj = jg != null ? Vector3.Distance(jg.position, transform.position) : 999f;
            bool ahoraCerca = dj < 16f;
            if (ahoraCerca && !cerca && !hablando && Time.time > proximoSaludo) { saludo = 2.2f; proximoSaludo = Time.time + 25f; }
            cerca = ahoraCerca;
            if (saludo > 0f) saludo -= dt;
            float ola = saludo > 0f && !hablando ? Mathf.Clamp01(Mathf.Min(saludo, 2.2f - saludo) * 3f) : 0f;
            // ---------- el cuerpo gira despacio hacia el Guardián cuando está cerca (al hablar lo gira DialogoGuia)
            if (jg != null && !hablando && dj < 11f)
            {
                var dirC = jg.position - transform.position; dirC.y = 0f;
                if (dirC.sqrMagnitude > 0.05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirC), 1f - Mathf.Exp(-dt * 1.8f));
            }

            Brazo(pBrazoI, -1f, gesto * habla, idle);
            if (ola > 0f && pBrazoD.t != null)
            {
                Vector3 hombro = pBrazoD.pos + Vector3.up * (pBrazoD.esc.y * 0.9f);
                var giro = Quaternion.Euler(-20f * ola, 0f, Mathf.Lerp(6f, 150f, ola) + Mathf.Sin(fase * 11f) * 18f * ola);
                pBrazoD.t.localRotation = giro * pBrazoD.rot;
                pBrazoD.t.localPosition = hombro + giro * (pBrazoD.pos - hombro);
            }
            else Brazo(pBrazoD, 1f, (1f - gesto) * habla * 0.7f + gesto * 0.2f * habla, -idle);

            // ---------- bastón de Don Mateo: acompaña la respiración y se mueve un poco al hablar
            if (baston != null)
                baston.localRotation = pBaston.rot * Quaternion.Euler(resp * 1.2f + habla * Mathf.Sin(fase * 2.6f) * 3f, 0f, 0f);
        }

        /// <summary>Gira el brazo alrededor del hombro (el extremo superior de la cápsula).</summary>
        void Brazo(Pose p, float lado, float intensidad, float idle)
        {
            if (p.t == null) return;
            Vector3 hombro = p.pos + Vector3.up * (p.esc.y * 0.9f);
            var giro = Quaternion.Euler(-35f * intensidad + idle, 0f, lado * (6f + 14f * intensidad));
            p.t.localRotation = giro * p.rot;
            p.t.localPosition = hombro + giro * (p.pos - hombro);
        }
    }
}
