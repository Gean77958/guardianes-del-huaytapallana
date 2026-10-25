using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Movimiento de la vegetación con el viento (solo en Play; no cambia nada guardado).
    /// · Ichu: dobla las puntas de las briznas de los trozos "_ichuN" que genera <see cref="IchuPuna"/>
    ///   (cada brizna son 3 vértices: 2 de base fijos + punta). Solo los trozos cerca de la cámara y a ritmo limitado.
    /// · Queñuales: separa en tiempo de ejecución la copa (submesh 1) en un objeto propio dentro de
    ///   "=== VEGETACION ANIMADA (generado) ===" y la inclina sobre su base; el tronco y el CapsuleCollider
    ///   originales no se mueven.
    /// Las ráfagas siguen la misma envolvente que el audio de <see cref="VientoPuna"/> (ciclo de 12 s).
    /// Busca vegetación nueva cada pocos segundos (nunca cada frame) y al desactivarse lo deja todo como estaba.
    /// </summary>
    public class MovimientoVegetacionPuna : MonoBehaviour
    {
        [Header("Viento")]
        [Tooltip("Hacia dónde sopla (se normaliza; y se ignora). Se lee al iniciar.")]
        public Vector3 direccion = new Vector3(0.25f, 0f, -1f);
        [Tooltip("Frecuencia base del balanceo (rad/s).")]
        public float frecuencia = 1.7f;
        [Tooltip("Desfase por metro en la dirección del viento: las ráfagas recorren el campo como una ola.")]
        public float onda = 0.06f;

        [Header("Ichu (proporción de la altura de la brizna)")]
        [Range(0f, 0.4f)] public float inclinacionIchu = 0.10f;
        [Range(0f, 0.3f)] public float balanceoIchu = 0.07f;
        [Range(0f, 0.1f)] public float aleteoIchu = 0.025f;
        [Tooltip("Solo se animan los trozos a esta distancia de la cámara (m).")]
        public float radioIchu = 140f;
        [Tooltip("Actualizaciones por segundo del ichu.")]
        [Range(10f, 60f)] public float frecuenciaIchu = 30f;

        [Header("Queñuales (grados)")]
        [Range(0f, 5f)] public float inclinacionCopa = 1.0f;
        [Range(0f, 5f)] public float balanceoCopa = 1.2f;
        public float frecuenciaCopa = 1.1f;

        [Header("Búsqueda")]
        [Tooltip("Cada cuántos segundos se busca vegetación nueva o regenerada.")]
        public float intervaloBusqueda = 2f;
        public string raizPuna = "=== PUNA (generado) ===";
        public string grupoQuenuales = "Quenuales";

        class Trozo
        {
            public Transform tr; public Mesh malla; public Renderer render;
            public Vector3[] orig, trabajo; public int[] puntas; public float[] alto, fase;
            public bool activo;
        }

        class Partes { public Mesh tronco, copa; public Vector3 pivote; }

        class Arbol
        {
            public MeshFilter mf; public Mesh original; public Transform pivote;
            public Quaternion rot0; public float fase;
        }

        static MovimientoVegetacionPuna instancia;

        readonly List<Trozo> trozos = new List<Trozo>();
        readonly HashSet<int> mallasConocidas = new HashSet<int>();
        readonly List<Arbol> arboles = new List<Arbol>();
        readonly HashSet<int> arbolesConocidos = new HashSet<int>();
        readonly Dictionary<Mesh, Partes> partes = new Dictionary<Mesh, Partes>();
        readonly List<Vector3> tmpV = new List<Vector3>();

        Vector3 dir, lateral;
        Transform contenedorCopas;
        AudioSource audioViento;
        Camera cam;
        float siguienteBusqueda, acumIchu;

        const float CICLO_VIENTO = 12f;

        void OnEnable()
        {
            if (instancia != null && instancia != this)
            {
                Debug.LogWarning("[Vegetación] Ya hay un MovimientoVegetacionPuna activo; se desactiva el de '" + name + "'.", this);
                enabled = false;
                return;
            }
            instancia = this;
            dir = new Vector3(direccion.x, 0f, direccion.z);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            lateral = Vector3.Cross(Vector3.up, dir);
            siguienteBusqueda = 0f;
        }

        void OnDisable()
        {
            if (instancia != this) return;
            instancia = null;
            Restaurar();
        }

        // ------------------------------------------------------------------ búsqueda (cada pocos segundos)
        void Buscar()
        {
            siguienteBusqueda = Time.unscaledTime + Mathf.Max(0.5f, intervaloBusqueda);
            if (cam == null) cam = Camera.main;
            if (audioViento == null)
            {
                var v = FindFirstObjectByType<VientoPuna>();
                if (v != null) audioViento = v.GetComponent<AudioSource>();
            }

            // ichu: trozos nuevos (IchuPuna los recrea al activarse) y descarte de los destruidos
            for (int i = trozos.Count - 1; i >= 0; i--)
                if (trozos[i].malla == null || trozos[i].tr == null) trozos.RemoveAt(i);
            mallasConocidas.Clear();
            foreach (var t in trozos) mallasConocidas.Add(t.malla.GetInstanceID());
            foreach (var ichu in FindObjectsByType<IchuPuna>(FindObjectsSortMode.None))
            {
                var p = ichu.transform;
                for (int i = 0; i < p.childCount; i++)
                {
                    var c = p.GetChild(i);
                    var mf = c.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || !c.name.StartsWith("_ichu", System.StringComparison.Ordinal)) continue;
                    if (mallasConocidas.Add(mf.sharedMesh.GetInstanceID())) PrepararTrozo(c, mf.sharedMesh);
                }
            }

            // queñuales: árboles nuevos y descarte de los destruidos
            for (int i = arboles.Count - 1; i >= 0; i--)
                if (arboles[i].mf == null) { if (arboles[i].pivote != null) Destroy(arboles[i].pivote.gameObject); arboles.RemoveAt(i); }
            arbolesConocidos.Clear();
            foreach (var a in arboles) arbolesConocidos.Add(a.mf.GetInstanceID());
            var puna = GameObject.Find(raizPuna);
            var grupo = puna != null ? puna.transform.Find(grupoQuenuales) : null;
            if (grupo != null)
                for (int i = 0; i < grupo.childCount; i++)
                {
                    var mf = grupo.GetChild(i).GetComponent<MeshFilter>();
                    if (mf != null && arbolesConocidos.Add(mf.GetInstanceID())) PrepararArbol(mf);
                }
        }

        void PrepararTrozo(Transform tr, Mesh m)
        {
            m.GetVertices(tmpV);
            int n = tmpV.Count;
            if (n < 3) return;
            var t = new Trozo { tr = tr, malla = m, render = tr.GetComponent<Renderer>(), orig = tmpV.ToArray() };
            t.trabajo = (Vector3[])t.orig.Clone();
            int puntas = n / 3;
            t.puntas = new int[puntas]; t.alto = new float[puntas]; t.fase = new float[puntas];
            for (int k = 0; k < puntas; k++)
            {
                int i = k * 3 + 2;                                   // IchuPuna.Mata: base-izq, base-der, punta
                var b = (t.orig[i - 1] + t.orig[i - 2]) * 0.5f;
                t.puntas[k] = i;
                t.alto[k] = Mathf.Max(0.05f, t.orig[i].y - b.y);
                var w = tr.TransformPoint(b);
                float azar = Mathf.Repeat(Mathf.Sin(w.x * 12.9898f + w.z * 78.233f) * 43758.5453f, 1f);
                t.fase[k] = -(w.x * dir.x + w.z * dir.z) * onda + azar * 1.2f;   // la ola avanza a favor del viento
            }
            m.MarkDynamic();
            var bb = m.bounds; bb.Expand(0.6f); m.bounds = bb;        // margen para no recalcular límites cada vez
            trozos.Add(t);
        }

        void PrepararArbol(MeshFilter mf)
        {
            var src = mf.sharedMesh;
            var mr = mf.GetComponent<MeshRenderer>();
            if (src == null || mr == null || src.subMeshCount < 2 || mr.sharedMaterials.Length < 2) return;
            if (!partes.TryGetValue(src, out var p)) partes[src] = p = Partir(src);
            if (p == null) return;

            if (contenedorCopas == null)
            {
                contenedorCopas = new GameObject("Copas_Quenua (tiempo de ejecucion)").transform;
                contenedorCopas.SetParent(transform, false);
                contenedorCopas.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            var tr = mf.transform;
            var piv = new GameObject("Copa_" + tr.GetSiblingIndex()).transform;
            piv.SetParent(contenedorCopas, false);
            piv.SetPositionAndRotation(tr.TransformPoint(p.pivote), tr.rotation);
            piv.localScale = tr.lossyScale;
            var malla = new GameObject("Malla");
            malla.transform.SetParent(piv, false);
            malla.transform.localPosition = -p.pivote;
            malla.AddComponent<MeshFilter>().sharedMesh = p.copa;
            var r = malla.AddComponent<MeshRenderer>();
            r.sharedMaterial = mr.sharedMaterials[1];
            r.shadowCastingMode = mr.shadowCastingMode;
            r.receiveShadows = mr.receiveShadows;

            var w = tr.position;
            arboles.Add(new Arbol
            {
                mf = mf, original = src, pivote = piv, rot0 = piv.rotation,
                fase = -(w.x * dir.x + w.z * dir.z) * onda + Mathf.Repeat(w.x * 0.37f + w.z * 0.61f, Mathf.PI * 2f)
            });
            mf.sharedMesh = p.tronco;   // solo cambia lo que se dibuja; el CapsuleCollider sigue igual
        }

        // Tronco (submesh 0, con la copa vacía para no repetir materiales) y copa (submesh 1) en mallas propias.
        static Partes Partir(Mesh src)
        {
            var v = src.vertices; var nrm = src.normals;
            var t0 = src.GetTriangles(0); var t1 = src.GetTriangles(1);
            if (t1.Length == 0) return null;
            var tronco = new Mesh { name = src.name + "_tronco", indexFormat = src.indexFormat, hideFlags = HideFlags.DontSave };
            tronco.SetVertices(v); if (nrm.Length == v.Length) tronco.SetNormals(nrm);
            tronco.subMeshCount = 2; tronco.SetTriangles(t0, 0); tronco.SetTriangles(new int[0], 1); tronco.RecalculateBounds();
            var copa = new Mesh { name = src.name + "_copa", indexFormat = src.indexFormat, hideFlags = HideFlags.DontSave };
            copa.SetVertices(v); if (nrm.Length == v.Length) copa.SetNormals(nrm);
            copa.SetTriangles(t1, 0); copa.RecalculateBounds();

            // pivote: base de la copa, en el centro de su huella
            float minY = float.MaxValue; Vector3 suma = Vector3.zero;
            foreach (int i in t1) { minY = Mathf.Min(minY, v[i].y); suma += v[i]; }
            suma /= t1.Length;
            return new Partes { tronco = tronco, copa = copa, pivote = new Vector3(suma.x, minY, suma.z) };
        }

        // ------------------------------------------------------------------ cada frame
        void LateUpdate()
        {
            if (Time.unscaledTime >= siguienteBusqueda) Buscar();
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float t = Time.time;
            float g = Rafaga();

            // copas: pocas decenas de árboles, cada frame
            var eje = lateral;
            for (int i = 0; i < arboles.Count; i++)
            {
                var a = arboles[i];
                if (a.pivote == null) continue;
                float s = Mathf.Sin(t * frecuenciaCopa + a.fase);
                float ang = inclinacionCopa * g + balanceoCopa * (0.4f + g) * s;
                float ang2 = balanceoCopa * 0.35f * Mathf.Sin(t * frecuenciaCopa * 1.7f + a.fase * 1.3f);
                a.pivote.rotation = Quaternion.AngleAxis(ang, eje) * Quaternion.AngleAxis(ang2, dir) * a.rot0;
            }

            // ichu: a ritmo limitado y solo cerca de la cámara
            acumIchu += dt;
            if (acumIchu < 1f / frecuenciaIchu) return;
            acumIchu = 0f;
            if (cam == null) cam = Camera.main;
            Vector3 c = cam != null ? cam.transform.position : Vector3.zero;
            float r2 = radioIchu * radioIchu;
            float wt = t * frecuencia, wt2 = t * frecuencia * 2.3f;
            float incl = inclinacionIchu * g, bal = balanceoIchu * (0.4f + g);
            for (int k = 0; k < trozos.Count; k++)
            {
                var tz = trozos[k];
                if (tz.malla == null || tz.render == null) continue;
                bool cerca = cam == null || tz.render.bounds.SqrDistance(c) < r2;
                if (!cerca)
                {
                    if (tz.activo) { Subir(tz, tz.orig); tz.activo = false; }
                    continue;
                }
                tz.activo = true;
                Vector3 ld = tz.tr.InverseTransformDirection(dir), ll = tz.tr.InverseTransformDirection(lateral);
                var o = tz.orig; var w = tz.trabajo; var al = tz.alto; var fa = tz.fase; var pu = tz.puntas;
                for (int j = 0; j < pu.Length; j++)
                {
                    float h = al[j];
                    float f = h * (incl + bal * Mathf.Sin(wt + fa[j]));
                    float l = h * aleteoIchu * Mathf.Sin(wt2 + fa[j] * 1.7f);
                    int i = pu[j];
                    var p = o[i];
                    p.x += ld.x * f + ll.x * l;
                    p.z += ld.z * f + ll.z * l;
                    p.y += ld.y * f + ll.y * l - 0.5f * (f * f + l * l) / h;   // la punta baja un poco al doblarse
                    w[i] = p;
                }
                Subir(tz, w);
            }
        }

        static void Subir(Trozo tz, Vector3[] datos)
        {
            tz.malla.SetVertices(datos, 0, datos.Length,
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }

        // Misma envolvente que VientoPuna (0,55 + 0,30·sen(2πt/12) + 0,15·sen(2πt/4 + 1,3)), llevada a 0–1.
        float Rafaga()
        {
            float ta = audioViento != null && audioViento.isPlaying ? audioViento.time : Mathf.Repeat(Time.time, CICLO_VIENTO);
            float r = 0.55f + 0.30f * Mathf.Sin(ta * Mathf.PI * 2f / CICLO_VIENTO) + 0.15f * Mathf.Sin(ta * Mathf.PI * 2f / 4f + 1.3f);
            return Mathf.InverseLerp(0.1f, 1f, r);
        }

        // ------------------------------------------------------------------ restaurar
        void Restaurar()
        {
            foreach (var tz in trozos)
                if (tz.malla != null && tz.activo) Subir(tz, tz.orig);
            trozos.Clear(); mallasConocidas.Clear();

            foreach (var a in arboles)
            {
                if (a.mf != null && a.original != null) a.mf.sharedMesh = a.original;
                if (a.pivote != null) Destroy(a.pivote.gameObject);
            }
            arboles.Clear(); arbolesConocidos.Clear();
            foreach (var p in partes.Values) { if (p == null) continue; Destroy(p.tronco); Destroy(p.copa); }
            partes.Clear();
            if (contenedorCopas != null) { Destroy(contenedorCopas.gameObject); contenedorCopas = null; }
        }
    }
}
