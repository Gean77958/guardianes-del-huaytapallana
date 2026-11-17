using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Guardianes.Ambiente;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Arroyo A: sale al pie del dique de la laguna (filtración por la morrena) y baja por la depresión del cauce del aluvión.
    /// · El eje busca lo más bajo del terreno a ±14 m de la guía, evita hitos, residuos, vizcachas y bloques, y serpentea.
    /// · Se talla un cauce suave (5 m de radio, ~0,55 m de hondo) en la COPIA del terreno; el lecho nunca sube aguas abajo.
    /// · La superficie del agua va 0,2 m sobre el lecho y es horizontal de orilla a orilla: los bordes mueren contra la orilla.
    /// · Cerca del Hito 3 el caudal baja: hilos de 1–1,5 m, tramos secos y pozas (ensanches con lecho plano).
    /// </summary>
    public static partial class AmbientarLaderasPrueba
    {
        const float PROF = 0.55f, R_CAUCE = 5f, LAMINA = 0.2f;

        static string Arroyo(Ctx c, Transform raiz)
        {
            var td = T.terrainData; var o = T.transform.position; var size = td.size; int res = td.heightmapResolution;
            float celda = size.x / (res - 1);
            var g = new GameObject("Arroyo_Deshielo_A").transform; g.SetParent(raiz, false);

            // ---------- obstáculos que el agua rodea
            var obst = new List<(Vector2 p, float r, float peso)>();
            foreach (var h in c.hitos) obst.Add((h, 10f, 0.8f));
            foreach (var q in c.residuos) obst.Add((q, 4f, 0.8f));
            foreach (var v in c.vizcachas) obst.Add((XZ(v), 10f, 0.8f));
            var bloques = new List<Bounds>();
            foreach (var nb in new[] { "Bloques_Aluvion", "Bloques_Erraticos" })
            {
                var grp = GameObject.Find(nb); if (grp == null) continue;
                foreach (var r in grp.GetComponentsInChildren<Renderer>()) { bloques.Add(r.bounds); obst.Add((XZ(r.bounds.center), Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) + 3.5f, 5f)); }
            }
            float Penal(Vector2 q) { float s = 0f; foreach (var (p, r, w) in obst) { float d = Vector2.Distance(p, q); if (d < r) s += (r - d) * w; } return s; }

            // ---------- eje: camino de menor coste sobre una rejilla de 1 m dentro del pasillo del cauce (±24 m).
            // Subir cuesta mucho (el agua baja), los bloques, hitos, residuos y vizcachas son infranqueables.
            var eje = CaminoAgua(c, bloques);
            eje = Suavizado(eje, bloques, 3);
            // meandro suave donde hay sitio
            {
                float fase = c.Rf(0f, 6.28f), ang = 0f;
                var conM = new List<Vector2>();
                for (int i = 0; i < eje.Count; i++)
                {
                    var d = (eje[Mathf.Min(i + 1, eje.Count - 1)] - eje[Mathf.Max(i - 1, 0)]).normalized; var nn = new Vector2(-d.y, d.x);
                    float s = i * 1f;
                    ang += 2f * Mathf.PI / (26f + 18f * Mathf.PerlinNoise(s * 0.012f, 7.7f));
                    float amp = (0.8f + 1.4f * Mathf.PerlinNoise(s * 0.015f, 1.3f)) * Mathf.Clamp01(i / 12f);
                    var q = eje[i] + nn * amp * Mathf.Sin(ang + fase);
                    conM.Add(Bloqueado(c, bloques, q, 1.5f) ? eje[i] : q);
                }
                eje = Suavizado(conM, bloques, 2);
            }
            c.rio = Remuestrear(eje, 1f);
            // el valle no tiene salida al sur (el terreno sube desde z ≈ −430): el arroyo termina donde el lecho
            // tendría que cortar más de 1,4 m, en una poza y un bofedal donde el agua se infiltra en el abanico aluvial
            {
                float b = 0f; int fin = c.rio.Count;
                for (int i = 0; i < c.rio.Count; i++)
                {
                    float h = Alto(c.rio[i]); b = i == 0 ? h - PROF : Mathf.Min(h - PROF, b - 0.002f);
                    if (h - b > 1.4f + PROF && c.rio[i].y < -400f) { fin = i; break; }
                }
                c.rio = c.rio.Take(fin).ToList();
            }
            int n = c.rio.Count;

            // ---------- caudal: normal → reducido e intermitente cerca del Hito 3 → se recupera aguas abajo
            var hito3 = c.hitos.OrderBy(h => Vector2.Distance(h, new Vector2(-74f, -24f))).First();
            var ancho = new float[n]; var poza = new bool[n];
            int iH3 = Enumerable.Range(0, n).OrderBy(i => Vector2.Distance(c.rio[i], hito3)).First();
            int iniRed = Mathf.Max(0, iH3 - 40), finRed = Mathf.Min(n - 1, iH3 + 45);
            var tramos = new List<(int a, int b)>();   // tramos con agua dentro de la zona reducida
            for (int i = iniRed; i <= finRed;)
            {
                int agua = c.r.Next(9, 16), seco = c.r.Next(5, 10);
                tramos.Add((i, Mathf.Min(finRed, i + agua))); i += agua + seco;
            }
            for (int i = 0; i < n; i++)
            {
                float s = i;
                float normal = 2.0f + 1.0f * Mathf.PerlinNoise(s * 0.035f, 4.2f);              // 2–3 m
                if (i < iniRed) ancho[i] = normal * Mathf.Lerp(1f, 0.75f, S01(iniRed - 20, iniRed, i)) * Mathf.Clamp01(0.55f + i / 8f);
                else if (i > finRed) ancho[i] = normal * Mathf.Lerp(0.55f, 1f, S01(finRed, finRed + 60, i));
                else
                {
                    ancho[i] = 0f;
                    foreach (var (a, b) in tramos)
                        if (i >= a && i <= b)
                        {
                            float taper = Mathf.Clamp01(Mathf.Min(i - a, b - i) / 2.5f);
                            ancho[i] = (1.0f + 0.5f * Mathf.PerlinNoise(s * 0.08f, 9f)) * taper;
                        }
                }
            }
            // pozas: ensanche con lecho plano al final de algunos tramos con agua (y dos más aguas abajo)
            var centrosPoza = new List<int>();
            foreach (var (a, b) in tramos) if (b - a > 8 && c.P(0.6)) centrosPoza.Add(b - 3);
            centrosPoza.Add(Mathf.Min(n - 60, finRed + 80)); centrosPoza.Add(n - 6);            // poza intermedia y poza final
            for (int i = n - 3; i < n; i++) ancho[i] *= (n - 1 - i) / 3f;                      // el agua se pierde en la poza final
            foreach (int ip in centrosPoza)
            {
                float rp = c.Rf(1.6f, 2.4f);
                for (int k = -4; k <= 4; k++)
                {
                    int i = ip + k; if (i < 0 || i >= n) continue;
                    poza[i] = true;
                    float f = Mathf.Cos(k / 4.5f * Mathf.PI * 0.5f);
                    ancho[i] = Mathf.Max(ancho[i], Mathf.Lerp(ancho[i], rp * 2f, f));
                }
            }

            // ---------- lecho: nunca sube aguas abajo; en las pozas, plano
            var bed = new float[n]; float maxCorte = 0f;
            for (int i = 0; i < n; i++)
            {
                float h = Alto(c.rio[i]);
                bed[i] = i == 0 ? h - PROF : Mathf.Min(h - PROF, bed[i - 1] - 0.002f);
            }
            foreach (int ip in centrosPoza)
            {
                int a = Mathf.Max(0, ip - 3), b = Mathf.Min(n - 1, ip + 3);
                float plano = bed[b] - 0.12f;
                for (int i = a; i <= b; i++) bed[i] = plano;
                for (int i = b + 1; i < n && bed[i] > bed[i - 1] - 0.002f; i++) bed[i] = bed[i - 1] - 0.002f;
            }
            // pendiente máxima 0,6 m/m (la del pie del dique): en la escarpa de la falla el agua baja en rápidos por una muesca, no en salto vertical
            for (int i = n - 2; i >= 0; i--) bed[i] = Mathf.Min(bed[i], bed[i + 1] + 0.6f);
            for (int i = 0; i < n; i++) maxCorte = Mathf.Max(maxCorte, Alto(c.rio[i]) - bed[i]);

            // ---------- tallar la copia del terreno
            var H = td.GetHeights(0, 0, res, res);
            var nuevo = (float[,])H.Clone();
            bool Protegido(Vector2 q)
            {
                foreach (var b in bloques) if (q.x > b.min.x - 0.3f && q.x < b.max.x + 0.3f && q.y > b.min.z - 0.3f && q.y < b.max.z + 0.3f) return true;
                foreach (var h in c.hitos) if (Vector2.Distance(h, q) < 3f) return true;
                foreach (var r in c.residuos) if (Vector2.Distance(r, q) < 2.5f) return true;
                return false;
            }
            // cada celda toma el lecho del tramo MÁS CERCANO (si no, el tramo de abajo de una cascada rebajaría el de arriba
            // y el agua quedaría suspendida); perfil en artesa: fondo plano de medio ancho y orillas en coseno hasta R
            var mejorD = new Dictionary<int, (float d, float lecho, float R, float fondo)>();
            for (int i = 0; i + 1 < n; i++)
            {
                var a = c.rio[i]; var b = c.rio[i + 1];
                float R = poza[i] ? R_CAUCE + 1.5f : R_CAUCE;
                float fondo = Mathf.Max(0.5f, Mathf.Max(ancho[i], ancho[i + 1]) * 0.5f - 0.25f);
                int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - R - o.x) / celda), x1 = Mathf.CeilToInt((Mathf.Max(a.x, b.x) + R - o.x) / celda);
                int z0 = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - R - o.z) / celda), z1 = Mathf.CeilToInt((Mathf.Max(a.y, b.y) + R - o.z) / celda);
                for (int zi = Mathf.Max(0, z0); zi <= Mathf.Min(res - 1, z1); zi++)
                    for (int xi = Mathf.Max(0, x0); xi <= Mathf.Min(res - 1, x1); xi++)
                    {
                        var q = new Vector2(o.x + xi * celda, o.z + zi * celda);
                        float d = DistSeg(q, a, b, out float t); if (d >= R) continue;
                        int key = zi * res + xi;
                        if (!mejorD.TryGetValue(key, out var prev) || d < prev.d) mejorD[key] = (d, Mathf.Lerp(bed[i], bed[i + 1], t), R, fondo);
                    }
            }
            foreach (var kv in mejorD)
            {
                int zi = kv.Key / res, xi = kv.Key % res;
                var q = new Vector2(o.x + xi * celda, o.z + zi * celda);
                if (Protegido(q)) continue;
                var (d, lecho, R, fondo) = kv.Value;
                float viejo = H[zi, xi] * size.y + o.y;
                float u = Mathf.Clamp01((d - fondo) / Mathf.Max(0.5f, R - fondo));
                float cc = 0.5f + 0.5f * Mathf.Cos(Mathf.PI * u);
                float deseado = Mathf.Lerp(viejo, lecho + 0.05f * d, cc);
                nuevo[zi, xi] = Mathf.Min(nuevo[zi, xi], (deseado - o.y) / size.y);
            }
            // garantía: las 4 celdas alrededor de cada punto del eje (y de los puntos medios) quedan a la altura del lecho,
            // así la interpolación del terreno nunca asoma por encima del agua
            var garant = new Dictionary<int, (float d, float lecho)>();
            for (int i = 0; i < n; i++)
                for (int mitad = 0; mitad < 2; mitad++)
                {
                    if (mitad == 1 && i + 1 >= n) continue;
                    var q = mitad == 0 ? c.rio[i] : (c.rio[i] + c.rio[i + 1]) * 0.5f;
                    float lecho = mitad == 0 ? bed[i] : (bed[i] + bed[i + 1]) * 0.5f;
                    int xi = Mathf.FloorToInt((q.x - o.x) / celda), zi = Mathf.FloorToInt((q.y - o.z) / celda);
                    for (int dz = 0; dz <= 1; dz++) for (int dx = 0; dx <= 1; dx++)
                    {
                        int zz = zi + dz, xx = xi + dx; if (zz < 0 || xx < 0 || zz >= res || xx >= res) continue;
                        var cq = new Vector2(o.x + xx * celda, o.z + zz * celda);
                        float d = Vector2.Distance(cq, q); int key = zz * res + xx;
                        if (!garant.TryGetValue(key, out var pv) || d < pv.d) garant[key] = (d, lecho);   // el punto del eje más cercano manda
                    }
                }
            foreach (var kv in garant)
            {
                int zz = kv.Key / res, xx = kv.Key % res;
                var cq = new Vector2(o.x + xx * celda, o.z + zz * celda); bool bajoBloque = false;
                foreach (var b in bloques) if (cq.x > b.min.x && cq.x < b.max.x && cq.y > b.min.z && cq.y < b.max.z) { bajoBloque = true; break; }
                if (bajoBloque) continue;                       // bajo el eje solo se respeta la huella real de los bloques
                nuevo[zz, xx] = Mathf.Min(nuevo[zz, xx], (kv.Value.lecho - o.y) / size.y);
            }
            td.SetHeights(0, 0, nuevo);
            EditorUtility.SetDirty(td);

            // ---------- superficie del agua (después de tallar)
            c.rioNivel = new List<float>(); c.rioAncho = ancho.ToList();
            for (int i = 0; i < n; i++) c.rioNivel.Add(bed[i] + LAMINA);
            foreach (int ip in centrosPoza) if (ip >= 0 && ip < n) c.pozas.Add((c.rio[ip], ancho[ip] * 0.5f, c.rioNivel[ip]));

            var mat = MaterialArroyo();
            var malla = MallaAgua(c.rio, c.rioNivel, ancho);
            var go = new GameObject("Agua_Arroyo_A"); go.transform.SetParent(g, false);
            go.AddComponent<MeshFilter>().sharedMesh = GuardarMalla(malla, DIR + "/Mallas/Arroyo_A.asset");
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            var an = go.AddComponent<AguaAnimada>(); an.velocidadColor = new Vector2(0f, -1.0f); an.velocidadNormal = new Vector2(0f, -0.7f);

            // ---------- bofedales (llanos húmedos junto al agua) y pasos de piedras
            foreach (var objetivo in new[] { 0.16f, 0.6f, 0.97f })
            {
                int i0 = Mathf.Clamp(Mathf.RoundToInt(objetivo * n), 10, n - 10);
                int mejor = i0; float mejorP = float.MaxValue;
                for (int i = i0 - 40; i <= i0 + 40; i += 4)
                {
                    if (i < 5 || i >= n - 3 || (i > iniRed - 10 && i < finRed + 10)) continue;
                    float p = Pendiente(c.rio[i]); if (p < mejorP) { mejorP = p; mejor = i; }
                }
                var d = (c.rio[Mathf.Min(mejor + 2, n - 1)] - c.rio[mejor - 2]).normalized; var nn = new Vector2(-d.y, d.x);
                float lado = Pendiente(c.rio[mejor] + nn * 9f) < Pendiente(c.rio[mejor] - nn * 9f) ? 1f : -1f;
                c.bofedales.Add((c.rio[mejor] + nn * lado * 6f, c.Rf(10f, 14f)));
            }
            int piedrasPaso = 0;
            var gPasos = new GameObject("Pasos_Piedra").transform; gPasos.SetParent(g, false);
            var sitios = new List<int> { tramos.Count > 0 ? (tramos[0].a + tramos[0].b) / 2 : iH3 };
            foreach (var objetivo in new[] { new Vector2(-122f, -145f), new Vector2(-152f, -255f), new Vector2(-178f, -395f) })
                sitios.Add(Enumerable.Range(0, n).OrderBy(i => Vector2.Distance(c.rio[i], objetivo)).First());
            foreach (int ip0 in sitios)
            {
                int ip = ip0;
                for (int k = 0; k < 12 && (poza[ip] || ancho[ip] < 0.8f); k++) ip = Mathf.Min(n - 2, ip + 1);
                var d = (c.rio[Mathf.Min(ip + 1, n - 1)] - c.rio[Mathf.Max(ip - 1, 0)]).normalized; var nn = new Vector2(-d.y, d.x);
                float w = ancho[ip];
                int cuantas = w > 2.2f ? 4 : 3;
                for (int k = 0; k < cuantas; k++)
                {
                    float u = Mathf.Lerp(-w * 0.5f - 0.35f, w * 0.5f + 0.35f, k / (float)(cuantas - 1));
                    var p = c.rio[ip] + nn * u + d * c.Rf(-0.25f, 0.25f);
                    PiedraPaso(c, gPasos, p, c.rioNivel[ip], bed[ip]); piedrasPaso++;
                }
                c.pasos.Add(c.rio[ip]);
            }

            // ---------- orillas: cantos y algún bloque
            var gOr = new GameObject("Orillas_Rocas").transform; gOr.SetParent(g, false);
            int orilla = 0;
            for (int i = 4; i < n - 2; i += 3)
            {
                if (Ruido(c.rio[i], 0.05f, 31f) < 0.42f || !c.P(0.5)) continue;
                var d = (c.rio[i + 1] - c.rio[i - 1]).normalized; var nn = new Vector2(-d.y, d.x);
                float lado = c.P(0.5) ? 1f : -1f;
                bool grande = c.P(0.08);
                float tam = grande ? c.Rf(1.4f, 2.3f) : c.Rf(0.3f, 1.0f);
                var p = c.rio[i] + nn * lado * (Mathf.Max(ancho[i], 1.6f) * 0.5f + c.Rf(0.5f, 2.6f) + (grande ? 1.5f : 0f));
                if (!Libre(c, p, tam * 0.5f, tam * 0.7f, 3f, permitirRio: true) || c.Choca(p, tam * 0.5f)) continue;
                string m = grande ? Elegir(c, "rock_largeC", "rock_largeE", "stone_largeA") : Elegir(c, "stone_smallTopA", "stone_smallFlatA", "stone_smallFlatB", "rock_tallE");
                Roca(c, gOr, "Decor_Canto_Orilla", m, p, tam, 0.7f, c.P(0.15)); orilla++;
            }

            return "Arroyo A: " + n + " m de cauce, ancho 2–3 m (reducido " + (finRed - iniRed) + " m cerca del Hito 3 con " + tramos.Count + " hilos), " +
                   centrosPoza.Count + " pozas, " + sitios.Count + " pasos (" + piedrasPaso + " piedras planas), " + orilla + " cantos de orilla · corte máx. " + maxCorte.ToString("0.00") + " m";
        }


        static bool Bloqueado(Ctx c, List<Bounds> bloques, Vector2 q, float margenBloque)
        {
            foreach (var b in bloques) if (q.x > b.min.x - margenBloque && q.x < b.max.x + margenBloque && q.y > b.min.z - margenBloque && q.y < b.max.z + margenBloque) return true;
            foreach (var h in c.hitos) if ((h - q).sqrMagnitude < 25f) return true;
            foreach (var r in c.residuos) if ((r - q).sqrMagnitude < 16f) return true;
            foreach (var v in c.vizcachas) if ((XZ(v) - q).sqrMagnitude < 100f) return true;
            return false;
        }

        /// Dijkstra en rejilla de 1 m: de la salida al pie del dique hasta la parte baja (z < −428) por el pasillo del cauce.
        static List<Vector2> CaminoAgua(Ctx c, List<Bounds> bloques)
        {
            const float X0 = -230f, Z0 = -470f, PASO = 1f, PASILLO = 24f;
            int nx = 220, nz = 610;
            var h = new float[nz, nx]; var ok = new bool[nz, nx];
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++)
            {
                var q = new Vector2(X0 + x * PASO, Z0 + z * PASO);
                ok[z, x] = DistPoli(q, CAUCE) < PASILLO && !Bloqueado(c, bloques, q, 2.2f) && Vector2.Distance(q, LAGO) > LAGO_R + 4f;
                if (ok[z, x]) h[z, x] = Alto(q);
            }
            var ini = new Vector2(-48f, 132f);
            int sx = Mathf.RoundToInt((ini.x - X0) / PASO), sz = Mathf.Min(nz - 1, Mathf.RoundToInt((ini.y - Z0) / PASO));
            ok[sz, sx] = true; h[sz, sx] = Alto(ini);
            var dist = new float[nz, nx]; var prev = new int[nz, nx];
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) { dist[z, x] = float.MaxValue; prev[z, x] = -1; }
            var heap = new List<(float d, int id)>();
            void Push(float d, int id) { heap.Add((d, id)); int i = heap.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (heap[p].d <= heap[i].d) break; (heap[p], heap[i]) = (heap[i], heap[p]); i = p; } }
            (float d, int id) Pop()
            {
                var top = heap[0]; heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
                int i = 0; while (true) { int l = 2 * i + 1, r = l + 1, m = i; if (l < heap.Count && heap[l].d < heap[m].d) m = l; if (r < heap.Count && heap[r].d < heap[m].d) m = r; if (m == i) break; (heap[m], heap[i]) = (heap[i], heap[m]); i = m; }
                return top;
            }
            dist[sz, sx] = 0f; Push(0f, sz * nx + sx);
            int fin = -1;
            while (heap.Count > 0)
            {
                var (d, id) = Pop(); int z = id / nx, x = id % nx;
                if (d > dist[z, x]) continue;
                if (Z0 + z * PASO < -428f) { fin = id; break; }
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dz == 0 && dx == 0) continue;
                    int zz = z + dz, xx = x + dx; if (zz < 0 || xx < 0 || zz >= nz || xx >= nx || !ok[zz, xx]) continue;
                    float L = (dx != 0 && dz != 0) ? 1.414f : 1f;
                    float dh = h[zz, xx] - h[z, x];
                    float coste = L * (1f + 0.25f * Mathf.Max(0f, -dh / L)) + Mathf.Max(0f, dh) * 12f;   // bajar suave es lo más barato
                    float nd = d + coste;
                    if (nd < dist[zz, xx]) { dist[zz, xx] = nd; prev[zz, xx] = id; Push(nd, zz * nx + xx); }
                }
            }
            if (fin < 0) throw new System.Exception("No se encontró camino para el arroyo.");
            var pts = new List<Vector2>();
            for (int id = fin; id >= 0; id = prev[id / nx, id % nx]) pts.Add(new Vector2(X0 + (id % nx) * PASO, Z0 + (id / nx) * PASO));
            pts.Reverse();
            return pts;
        }

        /// Media móvil que no mete el eje en los bloques (donde lo haría, conserva el punto original).
        static List<Vector2> Suavizado(List<Vector2> pts, List<Bounds> bloques, int pasadas)
        {
            var r = new List<Vector2>(pts);
            for (int k = 0; k < pasadas; k++)
            {
                var s = new List<Vector2>(r);
                for (int i = 1; i < r.Count - 1; i++)
                {
                    Vector2 acc = Vector2.zero; int n = 0;
                    for (int j = Mathf.Max(0, i - 3); j <= Mathf.Min(r.Count - 1, i + 3); j++) { acc += r[j]; n++; }
                    var q = acc / n; bool dentro = false;
                    foreach (var b in bloques) if (q.x > b.min.x - 1.5f && q.x < b.max.x + 1.5f && q.y > b.min.z - 1.5f && q.y < b.max.z + 1.5f) { dentro = true; break; }
                    s[i] = dentro ? r[i] : q;
                }
                r = s;
            }
            return r;
        }

        static float[] Suavizar(float[] v, int rad)
        {
            var r = new float[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float s = 0f; int k = 0;
                for (int j = Mathf.Max(0, i - rad); j <= Mathf.Min(v.Length - 1, i + rad); j++) { s += v[j]; k++; }
                r[i] = s / k;
            }
            return r;
        }

        /// Cinta de agua horizontal de orilla a orilla; los tramos con ancho 0 quedan secos (sin triángulos).
        static Mesh MallaAgua(List<Vector2> eje, List<float> nivel, float[] ancho)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            float s = 0f; int n = eje.Count;
            for (int i = 0; i < n; i++)
            {
                var d = (eje[Mathf.Min(i + 1, n - 1)] - eje[Mathf.Max(i - 1, 0)]).normalized; var nn = new Vector2(-d.y, d.x);
                if (i > 0) s += Vector2.Distance(eje[i], eje[i - 1]);
                float w = Mathf.Max(ancho[i], 0.05f) * 0.5f;
                for (int k = -1; k <= 1; k++)
                {
                    var q = eje[i] + nn * (k * w);
                    // las orillas nunca quedan en el aire: si la orilla está más baja que la lámina, el borde baja hasta ella
                    float y = k == 0 ? Mathf.Max(nivel[i], Alto(q) + 0.05f) : Mathf.Min(nivel[i], Alto(q) + 0.04f);   // el centro nunca queda bajo tierra (junto a un bloque no se talla)
                    v.Add(new Vector3(q.x, y, q.y));
                    uv.Add(new Vector2(0.5f + k * 0.5f, s / 6f));
                }
            }
            for (int i = 0; i + 1 < n; i++)
            {
                if (ancho[i] <= 0.01f && ancho[i + 1] <= 0.01f) continue;
                int a = i * 3, b = (i + 1) * 3;
                for (int k = 0; k < 2; k++)
                {
                    tr.Add(a + k); tr.Add(b + k); tr.Add(a + k + 1);
                    tr.Add(a + k + 1); tr.Add(b + k); tr.Add(b + k + 1);
                }
            }
            var m = new Mesh { name = "Arroyo_A", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
            m.RecalculateNormals();
            if (m.normals.Length > 0 && m.normals.Average(x => x.y) < 0f)
            {
                for (int i = 0; i < tr.Count; i += 3) { int t = tr[i + 1]; tr[i + 1] = tr[i + 2]; tr[i + 2] = t; }
                m.SetTriangles(tr, 0); m.RecalculateNormals();
            }
            m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }

        static Mesh GuardarMalla(Mesh m, string ruta)
        {
            Carpeta(System.IO.Path.GetDirectoryName(ruta).Replace('\\', '/'));
            var vieja = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (vieja == null) { AssetDatabase.CreateAsset(m, ruta); return m; }
            vieja.Clear(); vieja.indexFormat = m.indexFormat;
            vieja.SetVertices(m.vertices); vieja.SetUVs(0, m.uv); vieja.SetTriangles(m.triangles, 0);
            vieja.SetNormals(m.normals); vieja.SetTangents(m.tangents); vieja.RecalculateBounds();
            EditorUtility.SetDirty(vieja); Object.DestroyImmediate(m);
            return vieja;
        }

        /// Copia propia del material del arroyo (el de Zona 2 no se toca), algo más azul y opaco para que se lea de lejos.
        static Material MaterialArroyo()
        {
            const string ruta = DIR + "/Materiales/Arroyo_Laderas_Prueba.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                Carpeta(DIR + "/Materiales");
                var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Proyecto/Ambientacion/Diseno/Arroyo_Deshielo.mat");
                m = new Material(src); AssetDatabase.CreateAsset(m, ruta);
            }
            var col = new Color(0.42f, 0.74f, 0.86f, 0.9f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.9f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// Piedra plana de paso: asoma 6–14 cm sobre el agua y se apoya en el lecho.
        static void PiedraPaso(Ctx c, Transform g, Vector2 p, float nivel, float lecho)
        {
            string modelo = c.P(0.5) ? "stone_smallFlatA" : "stone_smallFlatB";
            var k = K(modelo);
            float s = c.Rf(0.85f, 1.15f) / Mathf.Max(k.tam.x, k.tam.z);
            float grosor = k.tam.y * s;
            float baseY = nivel + c.Rf(0.06f, 0.14f) - grosor;
            if (baseY > lecho - 0.04f) { s = (nivel + 0.1f - (lecho - 0.06f)) / k.tam.y; grosor = k.tam.y * s; baseY = lecho - 0.06f; }   // más gruesa: que no flote
            var go = InstanciarK(g, "Decor_Piedra_Paso", modelo, false);
            go.transform.position = new Vector3(p.x, baseY - k.minY * s, p.y);
            go.transform.rotation = Quaternion.Euler(c.Rf(-3f, 3f), c.Rf(0f, 360f), c.Rf(-3f, 3f));
            go.transform.localScale = Vector3.one * s;
            c.Ocupar(p, 0.5f);
        }
    }
}
