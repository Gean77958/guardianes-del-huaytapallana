using UnityEngine;

namespace Guardianes.Animacion
{
    /// <summary>
    /// Prendas andinas para los modelos de Mixamo: un poncho (o lliclla) generado por código con franjas tejidas,
    /// colgado del pecho para que acompañe la animación, y los sombreros de los guías antiguos pasados a la cabeza nueva.
    /// </summary>
    public static class RopaAndina
    {
        // paletas de tejido de la sierra central: fondo y franjas
        static readonly Color[][] Paletas =
        {
            new[] { new Color(0.55f, 0.08f, 0.10f), new Color(0.95f, 0.75f, 0.10f), new Color(0.10f, 0.45f, 0.30f), new Color(0.85f, 0.20f, 0.45f) },
            new[] { new Color(0.12f, 0.16f, 0.35f), new Color(0.90f, 0.30f, 0.15f), new Color(0.95f, 0.85f, 0.55f), new Color(0.20f, 0.55f, 0.45f) },
            new[] { new Color(0.35f, 0.22f, 0.14f), new Color(0.85f, 0.15f, 0.20f), new Color(0.95f, 0.90f, 0.80f), new Color(0.15f, 0.35f, 0.65f) },
        };

        public static GameObject Poncho(Animator an, int paleta, float largo = 0.5f, float ancho = 1f, float fondo = 1f)
        {
            if (an == null || !an.isHuman) return null;
            var pecho = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            var cuello = an.GetBoneTransform(HumanBodyBones.Neck);
            var hombroI = an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var hombroD = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (pecho == null || cuello == null) return null;
            var raiz = an.transform;
            float hombros = hombroI != null && hombroD != null ? Vector3.Distance(hombroI.position, hombroD.position) : 0.34f;

            var go = new GameObject("Poncho");
            go.transform.SetParent(pecho, false);
            go.transform.position = cuello.position + raiz.up * 0.015f;
            go.transform.rotation = raiz.rotation;
            go.transform.localScale = Vector3.one;
            var s = go.transform.lossyScale; go.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

            go.AddComponent<MeshFilter>().sharedMesh = Malla(hombros * 0.5f * ancho, largo, fondo);
            var r = go.AddComponent<MeshRenderer>();
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Poncho_Tejido" };
            m.SetTexture("_BaseMap", Tejido(paleta));
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_Cull", 0f);   // se ve por dentro al levantar los brazos
            r.sharedMaterial = m;
            return go;
        }

        /// Cono abierto abajo: cuello estrecho, cae sobre los hombros y se abre hasta la cintura.
        static Mesh Malla(float rHombro, float largo, float fondo)
        {
            const int seg = 32, filas = 10;
            var v = new Vector3[(seg + 1) * (filas + 1)]; var uv = new Vector2[v.Length];
            var tri = new int[seg * filas * 6];
            for (int f = 0; f <= filas; f++)
            {
                float t = f / (float)filas;
                // perfil: del cuello (0.09) a los hombros (rápido) y luego cae casi recto
                float sube = Mathf.Clamp01(t * 5f);
                float rad = Mathf.Lerp(0.075f, rHombro + 0.03f, 1f - (1f - sube) * (1f - sube)) + t * 0.07f;
                float y = -Mathf.Lerp(0f, largo, t);
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    // más ancho a los lados que adelante y atrás, como un poncho sobre los hombros
                    float rx = rad * 1.02f, rz = rad * Mathf.Lerp(0.85f, 0.8f, sube) * fondo;
                    int k = f * (seg + 1) + i;
                    v[k] = new Vector3(Mathf.Sin(a) * rx, y, Mathf.Cos(a) * rz + 0.035f * sube);
                    uv[k] = new Vector2(i / (float)seg * 3f, 1f - t);
                }
            }
            int q = 0;
            for (int f = 0; f < filas; f++)
                for (int i = 0; i < seg; i++)
                {
                    int a = f * (seg + 1) + i, b = a + seg + 1;
                    tri[q++] = a; tri[q++] = b; tri[q++] = a + 1;
                    tri[q++] = a + 1; tri[q++] = b; tri[q++] = b + 1;
                }
            var m = new Mesh { name = "Poncho" }; m.vertices = v; m.uv = uv; m.triangles = tri;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static readonly System.Collections.Generic.Dictionary<int, Texture2D> texturas = new System.Collections.Generic.Dictionary<int, Texture2D>();
        static Texture2D Tejido(int p)
        {
            p = Mathf.Abs(p) % Paletas.Length;
            if (texturas.TryGetValue(p, out var t) && t != null) return t;
            var c = Paletas[p];
            const int W = 128, H = 256;
            t = new Texture2D(W, H, TextureFormat.RGB24, true) { name = "Tejido_" + p, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color[W * H];
            var rnd = new System.Random(31 + p);
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)H;
                // franjas horizontales (pallay): una ancha abajo con rombos, dos delgadas arriba
                Color baseC = c[0];
                bool ancha = v < 0.22f && v > 0.08f, del1 = v > 0.42f && v < 0.46f, del2 = v > 0.6f && v < 0.63f, borde = v < 0.04f;
                for (int x = 0; x < W; x++)
                {
                    Color col = baseC;
                    if (borde) col = c[3];
                    else if (del1) col = c[1];
                    else if (del2) col = c[3];
                    else if (ancha)
                    {
                        float u = (x % 32) / 32f, w = (v - 0.08f) / 0.14f;
                        float rombo = Mathf.Abs(u - 0.5f) + Mathf.Abs(w - 0.5f);
                        col = rombo < 0.28f ? c[2] : rombo < 0.38f ? c[1] : c[3] * 0.85f;
                    }
                    // hilo: ruido fino para que no se vea plano
                    float n = 0.9f + 0.1f * (float)rnd.NextDouble() + ((x + y) % 2 == 0 ? 0.03f : -0.03f);
                    px[y * W + x] = col * n;
                }
            }
            t.SetPixels(px); t.Apply(true);
            texturas[p] = t;
            return t;
        }

        static readonly string[] PiezasSombrero = { "Ala", "Copa", "Cinta", "Gorra", "Visera", "Casco", "Lentes" };

        /// Copia el sombrero del modelo antiguo (centrado en la cabeza vieja) sobre la cabeza del modelo nuevo.
        public static void Sombrero(Transform cabezaVieja, Animator an)
        {
            if (cabezaVieja == null || an == null || !an.isHuman) return;
            var cabeza = an.GetBoneTransform(HumanBodyBones.Head); if (cabeza == null) return;
            var raiz = an.transform;
            var cont = new GameObject("Sombrero").transform;
            cont.SetParent(cabeza, false);
            cont.position = cabeza.position + raiz.up * 0.085f;
            cont.rotation = raiz.rotation;
            // la cabeza antigua medía 0,32; una cabeza real, unos 0,23
            float k = 0.23f / 0.32f;
            var ls = cont.lossyScale; cont.localScale = new Vector3(k / ls.x, k / ls.y, k / ls.z);
            int n = 0;
            foreach (Transform h in cabezaVieja)
            {
                if (System.Array.IndexOf(PiezasSombrero, h.name) < 0) continue;
                var c = Object.Instantiate(h.gameObject, cont);
                c.name = h.name;
                c.transform.localPosition = Vector3.Scale(cabezaVieja.InverseTransformPoint(h.position), Vector3.one);
                c.transform.localRotation = Quaternion.Inverse(cabezaVieja.rotation) * h.rotation;
                c.transform.localScale = h.localScale;
                foreach (var col in c.GetComponentsInChildren<Collider>(true)) Object.Destroy(col);
                foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                n++;
            }
            if (n == 0) Object.Destroy(cont.gameObject);
        }
    }
}
