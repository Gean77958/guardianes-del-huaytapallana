using System.Collections.Generic;
using UnityEngine;
using Guardianes.Jugador;
using Guardianes.Mecanicas;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Área jugable compacta: el Guardián solo puede alejarse un corredor del recorrido real de la zona
    /// (inicio → lugares en orden → salida), de unos 40 m a cada lado. Si algún residuo, contenedor o guía queda
    /// fuera, se le abre un ramal estrecho para que siempre se pueda llegar. Lo de más allá queda como paisaje de fondo.
    /// Al tocar el borde avisa ("zona protegida") y no deja seguir. Se arma solo al dar Play en cada zona.
    /// </summary>
    public class LimiteRecorrido : MonoBehaviour
    {
        public float ancho = 40f, anchoRamal = 7f;
        readonly List<Vector2> linea = new List<Vector2>();
        readonly List<Vector2> ramalA = new List<Vector2>(), ramalB = new List<Vector2>();
        Transform jugador; CharacterController cc;
        float proximoAviso;

        static readonly List<Vector3> pendientesExtra = new List<Vector3>();
        bool listo;

        /// <summary>
        /// Abre un ramal hasta ese punto aunque quede lejos del recorrido (misiones, descubrimientos, miradores).
        /// Se puede llamar antes o después de que el área jugable se arme.
        /// </summary>
        public static void Alcanzable(Vector3 p)
        {
            var l = FindFirstObjectByType<LimiteRecorrido>();
            if (l != null && l.listo) l.RamalHasta(p); else pendientesExtra.Add(p);
        }

        void RamalHasta(Vector3 pos)
        {
            var p = new Vector2(pos.x, pos.z);
            var q = Cercano(p);
            if (Vector2.Distance(p, q) <= ancho - 3f) return;
            ramalA.Add(q); ramalB.Add(p + (p - q).normalized * 6f);
        }

        static bool registrado;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }

        static void Crear()
        {
            if (FindFirstObjectByType<LimiteRecorrido>() != null) return;
            if (FindFirstObjectByType<SalidaZona>() == null && FindFirstObjectByType<PuntoInfo>() == null) return;
            new GameObject("LimiteRecorrido (runtime)").AddComponent<LimiteRecorrido>();
        }

        void Start()
        {
            // recorrido: inicio → lugares (del más cercano al siguiente) → salida
            var pendientes = new List<Vector3>();
            foreach (var p in FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) pendientes.Add(p.transform.position);
            var ini = GameObject.Find("Inicio_Jugador");
            var gj = FindFirstObjectByType<GuardianJugador>();
            Vector3 actual = ini != null ? ini.transform.position : gj != null ? gj.transform.position : Vector3.zero;
            linea.Add(new Vector2(actual.x, actual.z));
            while (pendientes.Count > 0)
            {
                int k = 0; float dm = float.MaxValue;
                for (int i = 0; i < pendientes.Count; i++)
                {
                    float d = (pendientes[i] - actual).sqrMagnitude;
                    if (d < dm) { dm = d; k = i; }
                }
                actual = pendientes[k]; pendientes.RemoveAt(k);
                linea.Add(new Vector2(actual.x, actual.z));
            }
            foreach (var s in FindObjectsByType<SalidaZona>(FindObjectsSortMode.None))
                linea.Add(new Vector2(s.transform.position.x, s.transform.position.z));
            if (linea.Count < 2) { enabled = false; return; }

            // lo que quede fuera del corredor (residuos, contenedores, guías) se conecta con un ramal estrecho
            void Ramal(Component c)
            {
                if (c == null) return;
                var p = new Vector2(c.transform.position.x, c.transform.position.z);
                var q = Cercano(p);
                if (Vector2.Distance(p, q) <= ancho - 3f) return;
                ramalA.Add(q); ramalB.Add(p + (p - q).normalized * 5f);
            }
            foreach (var r in FindObjectsByType<Residuo>(FindObjectsSortMode.None)) Ramal(r);
            foreach (var c in FindObjectsByType<Contenedor>(FindObjectsSortMode.None)) Ramal(c);
            foreach (var g in FindObjectsByType<DialogoGuia>(FindObjectsSortMode.None)) Ramal(g);
            foreach (var e in pendientesExtra) RamalHasta(e);
            pendientesExtra.Clear();
            listo = true;
            Apachetas();
            Debug.Log("[Límite] Área jugable: " + ancho.ToString("0") + " m a cada lado del recorrido (" + (linea.Count - 1) + " tramos) y " + ramalA.Count + " ramales.");
        }

        void LateUpdate()
        {
            if (jugador == null)
            {
                var gj = FindFirstObjectByType<GuardianJugador>();
                if (gj == null) return;
                jugador = gj.transform; cc = gj.GetComponent<CharacterController>();
            }
            var p = jugador.position;
            var p2 = new Vector2(p.x, p.z);
            var q = Cercano(p2);
            var d = p2 - q;
            if (d.sqrMagnitude <= ancho * ancho) return;
            var dentro = q + d.normalized * ancho;   // borde del corredor: pared invisible
            float mejor = (dentro - p2).sqrMagnitude;
            for (int i = 0; i < ramalA.Count; i++)
            {
                var c = Seg(p2, ramalA[i], ramalB[i]);
                var dc = p2 - c;
                if (dc.sqrMagnitude <= anchoRamal * anchoRamal) return;   // dentro de un ramal
                var b = c + dc.normalized * anchoRamal;
                float db = (b - p2).sqrMagnitude;
                if (db < mejor) { mejor = db; dentro = b; }
            }

            var t = Terrain.activeTerrain;
            float y = t != null ? Mathf.Max(p.y, t.SampleHeight(new Vector3(dentro.x, 0, dentro.y)) + t.transform.position.y) : p.y;
            if (cc != null) cc.enabled = false;
            jugador.position = new Vector3(dentro.x, y, dentro.y);
            if (cc != null) cc.enabled = true;

            if (Time.time >= proximoAviso && RecorridoHUD.Instancia != null)
            {
                proximoAviso = Time.time + 6f;
                RecorridoHUD.Instancia.MostrarAviso("Más allá es zona protegida: vuelve al sendero del Huaytapallana.", 3f);
            }
        }

        // Apachetas (montículos de piedra que marcan caminos andinos) a lo largo del borde: el límite se ve.
        void Apachetas()
        {
            var mat = Resources.Load<Material>("Apacheta_Limite");
            var t = Terrain.activeTerrain != null ? Terrain.activeTerrain : FindFirstObjectByType<Terrain>();
            if (mat == null || t == null) { Debug.LogWarning("[Límite] Sin material o terreno para las apachetas."); return; }
            var raiz = new GameObject("Apachetas_Limite").transform; raiz.SetParent(transform, false);
            var malla = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            var puestas = new List<Vector2>();
            var rnd = new System.Random(linea.Count * 31);
            for (int i = 0; i < linea.Count - 1; i++)
            {
                Vector2 a = linea[i], b = linea[i + 1];
                float largo = Vector2.Distance(a, b);
                if (largo < 1f) continue;
                var dir = (b - a) / largo; var nor = new Vector2(-dir.y, dir.x);
                for (float s = 0f; s <= largo; s += 26f)
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        var p = a + dir * s + nor * lado * (ancho + 1.5f);
                        if (Vector2.Distance(p, Cercano(p)) < ancho) continue;          // esquina: cae dentro del corredor
                        bool cerca = false;
                        foreach (var q in puestas) if ((q - p).sqrMagnitude < 15f * 15f) { cerca = true; break; }
                        for (int k = 0; k < ramalA.Count && !cerca; k++) if ((Seg(p, ramalA[k], ramalB[k]) - p).sqrMagnitude < (anchoRamal + 3f) * (anchoRamal + 3f)) cerca = true;
                        if (cerca) continue;
                        var td = t.terrainData; var o = t.transform.position;
                        float u = (p.x - o.x) / td.size.x, v = (p.y - o.z) / td.size.z;
                        if (u < 0.01f || u > 0.99f || v < 0.01f || v > 0.99f) continue;
                        puestas.Add(p);
                        Apacheta(raiz, p, t, malla, mat, rnd);
                    }
            }
            Debug.Log("[Límite] " + puestas.Count + " apachetas marcan el borde.");
        }

        static void Apacheta(Transform padre, Vector2 p, Terrain t, Mesh malla, Material mat, System.Random r)
        {
            float y = t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y;
            var go = new GameObject("Apacheta"); go.transform.SetParent(padre, false);
            go.transform.position = new Vector3(p.x, y - 0.1f, p.y);
            go.transform.rotation = Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0);
            float h = 0f, ancho0 = 0.9f + (float)r.NextDouble() * 0.3f;
            int n = 4 + r.Next(2);
            for (int k = 0; k < n; k++)
            {
                float w = ancho0 * (1f - k * 0.17f), alto = w * 0.42f;
                var piedra = new GameObject("Piedra_" + k);
                piedra.transform.SetParent(go.transform, false);
                piedra.transform.localPosition = new Vector3(((float)r.NextDouble() - 0.5f) * 0.08f, h + alto * 0.45f, ((float)r.NextDouble() - 0.5f) * 0.08f);
                piedra.transform.localRotation = Quaternion.Euler(((float)r.NextDouble() - 0.5f) * 14f, (float)r.NextDouble() * 360f, ((float)r.NextDouble() - 0.5f) * 14f);
                piedra.transform.localScale = new Vector3(w, alto, w * (0.8f + (float)r.NextDouble() * 0.3f));
                piedra.AddComponent<MeshFilter>().sharedMesh = malla;
                piedra.AddComponent<MeshRenderer>().sharedMaterial = mat;
                h += alto * 0.8f;
            }
        }

        static Vector2 Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return a + ab * k;
        }

        /// <summary>Distancia horizontal al sendero principal (infinito si el recorrido aún no está armado).</summary>
        public static float DistanciaSendero(Vector3 p)
        {
            if (cache == null) cache = FindFirstObjectByType<LimiteRecorrido>();
            var l = cache;
            if (l == null || !l.listo || l.linea.Count < 2) return float.MaxValue;
            var q = new Vector2(p.x, p.z);
            return Vector2.Distance(l.Cercano(q), q);
        }
        static LimiteRecorrido cache;
        /// <summary>Puntos del sendero principal (vacío si aún no está armado).</summary>
        public static List<Vector2> Linea { get { if (cache == null) cache = FindFirstObjectByType<LimiteRecorrido>(); return cache != null && cache.listo ? cache.linea : new List<Vector2>(); } }
        public static bool Listo { get { var l = FindFirstObjectByType<LimiteRecorrido>(); return l != null && l.listo; } }

        Vector2 Cercano(Vector2 p)
        {
            Vector2 mejor = linea[0]; float dm = float.MaxValue;
            for (int i = 0; i < linea.Count - 1; i++)
            {
                Vector2 a = linea[i], ab = linea[i + 1] - a;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                var c = a + ab * k; float d = (c - p).sqrMagnitude;
                if (d < dm) { dm = d; mejor = c; }
            }
            return mejor;
        }

        void OnDrawGizmos()
        {
            if (linea.Count < 2) return;
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
            for (int i = 0; i < linea.Count - 1; i++)
                Gizmos.DrawLine(new Vector3(linea[i].x, 0, linea[i].y), new Vector3(linea[i + 1].x, 0, linea[i + 1].y));
        }
    }
}
