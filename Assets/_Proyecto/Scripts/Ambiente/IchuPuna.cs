using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Genera matas de ichu (Jarava ichu) sobre el terreno. Las mallas se crean al
    /// cargar la escena (no se guardan), así el repositorio no se llena de datos.
    /// </summary>
    [ExecuteAlways]
    public class IchuPuna : MonoBehaviour
    {
        public Terrain terreno;
        public int semilla = 7;
        public int matas = 7000;
        public float area = 660f;
        public Vector2 lagoCentro;
        public float lagoRadio = 55f;
        public Vector2[] sendero;
        public float pendienteMax = 32f;
        [Tooltip("No pone ichu más allá de esta coordenada Z (útil en zonas más altas).")]
        public float zMax = 99999f;
        public Material[] tonos = new Material[3];

        const int CEL = 8;
        readonly List<GameObject> trozos = new List<GameObject>();

        void OnEnable() { Generar(); }
        void OnDisable() { Limpiar(); }

        void Limpiar()
        {
            foreach (var t in trozos)
            {
                if (t == null) continue;
                var mf = t.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    if (Application.isPlaying) Destroy(mf.sharedMesh); else DestroyImmediate(mf.sharedMesh);
                }
                if (Application.isPlaying) Destroy(t); else DestroyImmediate(t);
            }
            trozos.Clear();
            // restos de una recarga anterior
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (c.name.StartsWith("_ichu")) { if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); }
            }
        }

        static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
            return Vector2.Distance(p, a + ab * t);
        }

        float DistSendero(Vector2 p)
        {
            if (sendero == null || sendero.Length < 2) return 9999f;
            float m = 9999f;
            for (int i = 0; i < sendero.Length - 1; i++) m = Mathf.Min(m, DistSeg(p, sendero[i], sendero[i + 1]));
            return m;
        }

        public void Generar()
        {
            Limpiar();
            if (terreno == null || terreno.terrainData == null || tonos == null || tonos.Length < 3) return;
            var td = terreno.terrainData;
            Vector3 tp = terreno.transform.position;
            var r = new System.Random(semilla);
            int n = CEL * CEL;
            var verts = new List<Vector3>[n];
            var norms = new List<Vector3>[n];
            var tris = new List<int>[n, 3];
            for (int i = 0; i < n; i++)
            {
                verts[i] = new List<Vector3>(); norms[i] = new List<Vector3>();
                for (int k = 0; k < 3; k++) tris[i, k] = new List<int>();
            }
            Vector3 origen = transform.position;
            float mitad = area * 0.5f;
            int puestos = 0, intentos = 0;
            while (puestos < matas && intentos < matas * 6)
            {
                intentos++;
                float x = (float)(r.NextDouble() * area - mitad);
                float z = (float)(r.NextDouble() * area - mitad);
                var p2 = new Vector2(x, z);
                float dl = Vector2.Distance(p2, lagoCentro);
                if (dl < lagoRadio * 1.15f) continue;
                if (dl < lagoRadio * 2.0f && r.NextDouble() < 0.75) continue; // bofedal: pasto corto
                if (DistSendero(p2) < 2.6f) continue;
                if (z > zMax + Mathf.PerlinNoise(x * 0.02f, 3f) * 60f - 30f) continue;
                float nx = (x - tp.x) / td.size.x, nz = (z - tp.z) / td.size.z;
                if (nx < 0 || nx > 1 || nz < 0 || nz > 1) continue;
                if (td.GetSteepness(nx, nz) > pendienteMax) continue;
                // manchas: el ichu crece en grupos
                float man = Mathf.PerlinNoise(x * 0.025f + 11f, z * 0.025f + 3f);
                if (r.NextDouble() > 0.25 + man) continue;
                float y = td.GetInterpolatedHeight(nx, nz) + tp.y;

                int cx = Mathf.Clamp((int)((x + mitad) / area * CEL), 0, CEL - 1);
                int cz = Mathf.Clamp((int)((z + mitad) / area * CEL), 0, CEL - 1);
                int ci = cz * CEL + cx;
                int tono = r.Next(3);
                Mata(verts[ci], norms[ci], tris[ci, tono], new Vector3(x, y - 0.05f, z) - origen, 0.7f + (float)r.NextDouble() * 0.8f, r);
                puestos++;
            }
            for (int i = 0; i < n; i++)
            {
                if (verts[i].Count == 0) continue;
                var m = new Mesh { name = "_ichu" + i, indexFormat = IndexFormat.UInt32 };
                m.hideFlags = HideFlags.DontSave;
                m.SetVertices(verts[i]); m.SetNormals(norms[i]);
                m.subMeshCount = 3;
                for (int k = 0; k < 3; k++) m.SetTriangles(tris[i, k], k);
                m.RecalculateBounds();
                var go = new GameObject("_ichu" + i);
                go.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = tonos;
                mr.shadowCastingMode = ShadowCastingMode.On;
                trozos.Add(go);
            }
        }

        static void Mata(List<Vector3> v, List<Vector3> nr, List<int> t, Vector3 c, float s, System.Random r)
        {
            int hojas = 9 + r.Next(5);
            for (int b = 0; b < hojas; b++)
            {
                float ang = (float)(r.NextDouble() * Mathf.PI * 2);
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var der = new Vector3(-dir.z, 0, dir.x);
                float off = (float)r.NextDouble() * 0.10f * s;
                float inc = Mathf.Lerp(12f, 42f, (float)r.NextDouble()) * Mathf.Deg2Rad;
                float h = Mathf.Lerp(0.5f, 0.95f, (float)r.NextDouble()) * s;
                float w = 0.045f * s;
                Vector3 bas = c + dir * off;
                Vector3 punta = bas + dir * h * Mathf.Sin(inc) + Vector3.up * h * Mathf.Cos(inc);
                int i0 = v.Count;
                v.Add(bas - der * w); v.Add(bas + der * w); v.Add(punta);
                var nn = (Vector3.up + dir * 0.35f).normalized;
                nr.Add(nn); nr.Add(nn); nr.Add(nn);
                t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1);
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
            }
        }
    }
}
