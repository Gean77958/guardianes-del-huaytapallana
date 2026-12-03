using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Guardianes.Privado
{
    /// <summary>
    /// PRUEBA EXPERIMENTAL (no es un sistema de producción). Dibuja las matas de un área con Graphics.RenderMeshInstanced:
    /// agrupa por celda de 8 m, malla y material, conserva las transformaciones originales, elige el LOD por instancia con
    /// la misma fórmula y umbrales del LODGroup y solo deja proyectar sombra al LOD0. Mientras está activo apaga los
    /// MeshRenderer originales; al desactivarlo los vuelve a encender. Solo vive en Play y no se guarda en la escena.
    /// </summary>
    public class InstanciadoIchu : MonoBehaviour
    {
        public Transform raizArea;          // p. ej. Area_C_Alta
        public float tamCelda = 8f;

        class Inst { public Vector3 refPunto; public float tam; public float[] umbral; public List<(Mesh m, Material mat, Matrix4x4 mtx, int capa)>[] partes; public int celda; }
        class Celda { public Bounds b; public bool tieneB; public Dictionary<(Mesh, Material, int, int), List<Matrix4x4>> lotes = new Dictionary<(Mesh, Material, int, int), List<Matrix4x4>>(); }

        readonly List<Inst> insts = new List<Inst>();
        readonly List<Celda> celdas = new List<Celda>();
        readonly List<MeshRenderer> originales = new List<MeshRenderer>();
        readonly List<LODGroup> grupos = new List<LODGroup>();
        public bool activo { get; private set; }
        public int ultimasLlamadas, ultimasInstancias;

        public void Preparar()
        {
            insts.Clear(); celdas.Clear(); originales.Clear(); grupos.Clear();
            var mapa = new Dictionary<Vector2Int, int>();
            foreach (var g in raizArea.GetComponentsInChildren<LODGroup>(true))
            {
                grupos.Add(g);
                var lods = g.GetLODs();
                var s = g.transform.lossyScale;
                var inst = new Inst
                {
                    refPunto = g.transform.TransformPoint(g.localReferencePoint),
                    tam = g.size * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)),
                    umbral = new float[lods.Length],
                    partes = new List<(Mesh, Material, Matrix4x4, int)>[lods.Length]
                };
                Bounds bi = default; bool hay = false;
                for (int l = 0; l < lods.Length; l++)
                {
                    inst.umbral[l] = lods[l].screenRelativeTransitionHeight;
                    inst.partes[l] = new List<(Mesh, Material, Matrix4x4, int)>();
                    foreach (var r in lods[l].renderers)
                    {
                        var mr = r as MeshRenderer; var mf = r ? r.GetComponent<MeshFilter>() : null;
                        if (mr == null || mf == null || mf.sharedMesh == null) continue;
                        originales.Add(mr);
                        inst.partes[l].Add((mf.sharedMesh, mr.sharedMaterial, r.transform.localToWorldMatrix, r.gameObject.layer));
                        if (!hay) { bi = r.bounds; hay = true; } else bi.Encapsulate(r.bounds);
                    }
                }
                var k = new Vector2Int(Mathf.FloorToInt(inst.refPunto.x / tamCelda), Mathf.FloorToInt(inst.refPunto.z / tamCelda));
                if (!mapa.TryGetValue(k, out int ci)) { ci = celdas.Count; mapa[k] = ci; celdas.Add(new Celda()); }
                inst.celda = ci;
                // los límites de la celda abarcan TODAS las hojas de sus matas en cualquier LOD: nada se recorta en el borde
                var c = celdas[ci]; if (!c.tieneB) { c.b = bi; c.tieneB = true; } else c.b.Encapsulate(bi);
                insts.Add(inst);
            }
            foreach (var c in celdas) c.b.Expand(0.25f);
        }

        public void Activar(bool on)
        {
            if (insts.Count == 0) Preparar();
            activo = on;
            foreach (var r in originales) r.enabled = !on;
            foreach (var g in grupos) g.enabled = !on;
        }

        public int Celdas => celdas.Count;
        public int Instancias => insts.Count;

        void LateUpdate()
        {
            if (!activo) return;
            var cam = Camera.main; if (cam == null) return;
            float tanMitad = Mathf.Tan(Mathf.Deg2Rad * cam.fieldOfView * 0.5f), sesgo = QualitySettings.lodBias;
            var pc = cam.transform.position;
            foreach (var c in celdas) foreach (var l in c.lotes.Values) l.Clear();
            // LOD por instancia con la misma fórmula del LODGroup (altura relativa en pantalla x lodBias)
            foreach (var i in insts)
            {
                float d = Vector3.Distance(pc, i.refPunto);
                float h = cam.orthographic ? i.tam * 0.5f / cam.orthographicSize : i.tam * 0.5f / (Mathf.Max(d, 0.001f) * tanMitad);
                h *= sesgo;
                int lod = -1; for (int l = 0; l < i.umbral.Length; l++) if (h >= i.umbral[l]) { lod = l; break; }
                if (lod < 0) continue;   // más allá del último umbral: el LODGroup original también la ocultaba
                var lotes = celdas[i.celda].lotes;
                foreach (var p in i.partes[lod])
                {
                    var key = (p.m, p.mat, lod, p.capa);
                    if (!lotes.TryGetValue(key, out var lista)) { lista = new List<Matrix4x4>(64); lotes[key] = lista; }
                    lista.Add(p.mtx);
                }
            }
            int llamadas = 0, n = 0;
            foreach (var c in celdas)
                foreach (var kv in c.lotes)
                {
                    if (kv.Value.Count == 0) continue;
                    var rp = new RenderParams(kv.Key.Item2)
                    {
                        worldBounds = c.b, layer = kv.Key.Item4, receiveShadows = true,
                        shadowCastingMode = kv.Key.Item3 == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        lightProbeUsage = LightProbeUsage.BlendProbes, reflectionProbeUsage = ReflectionProbeUsage.Off,
                    };
                    Graphics.RenderMeshInstanced(rp, kv.Key.Item1, 0, kv.Value);
                    llamadas++; n += kv.Value.Count;
                }
            ultimasLlamadas = llamadas; ultimasInstancias = n;
        }
    }
}
