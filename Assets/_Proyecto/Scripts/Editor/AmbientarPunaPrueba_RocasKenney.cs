using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Rocas de la ambientación de la Puna con modelos Kenney Nature Kit ya importados (Terceros/Kenney_NatureKit/Modelos).
    /// · Escala SIEMPRE uniforme (proporciones originales del modelo).
    /// · Materiales propios por instancia: Diseno/Bloque_Roca (cuerpo) y Diseno/Bloque_Liquen (parte superior / variante).
    ///   No se modifica ningún FBX ni su importación.
    /// · Collider (MeshCollider convexo) solo en piezas grandes: altura ≥ 1,4 m o anchura ≥ 2,5 m.
    /// </summary>
    public static partial class AmbientarPunaPrueba
    {
        const string KDIR = "Assets/_Proyecto/Terceros/Kenney_NatureKit/Modelos/";
        const float COL_ALTO = 1.4f, COL_ANCHO = 2.5f;

        class ModeloK { public string n; public GameObject go; public Vector3 tam; }
        static Dictionary<string, ModeloK> catK;
        static Material matRoca, matLiquen;

        static ModeloK K(string n)
        {
            if (catK == null) catK = new Dictionary<string, ModeloK>();
            if (catK.TryGetValue(n, out var m) && m.go != null) return m;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(KDIR + n + ".fbx");
            if (go == null) throw new System.Exception("No existe el modelo Kenney " + n);
            var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            m = new ModeloK { n = n, go = go, tam = b.size }; catK[n] = m; return m;
        }

        static void MaterialesK()
        {
            matRoca = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Proyecto/Ambientacion/Diseno/Bloque_Roca.mat");
            matLiquen = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Proyecto/Ambientacion/Diseno/Bloque_Liquen.mat");
            if (matRoca == null || matLiquen == null) throw new System.Exception("Faltan Bloque_Roca / Bloque_Liquen.");
        }

        /// Coloca un modelo Kenney con la base en el terreno. «s» = escala uniforme.
        static GameObject RocaKenney(Transform padre, string nombre, string modelo, Vector2 p, float rotY, float s, float inclinar, bool todoLiquen)
        {
            if (matRoca == null) MaterialesK();
            var k = K(modelo);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(k.go, padre);
            go.name = nombre;
            Asentar(go.transform, p, rotY, Vector3.one * s, 0.03f * s * k.tam.y, inclinar);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                    ms[i] = todoLiquen || (ms[i] != null && ms[i].name.Contains("Liquen")) ? matLiquen : matRoca;   // la «hierba» de Kenney → liquen
                r.sharedMaterials = ms;
            }
            float alto = k.tam.y * s, ancho = Mathf.Max(k.tam.x, k.tam.z) * s;
            if (alto >= COL_ALTO || ancho >= COL_ANCHO)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = true; }
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        /// Elige modelo y escala para una pieza de «ancho» × «alto» (m). grupoAlto = afloramientos principales R1 y R2.
        static (string modelo, float s, float inclinar) ElegirK(string tipo, float ancho, float alto, bool grupoAlto, System.Random r)
        {
            float asp = alto / Mathf.Max(0.05f, ancho);
            string[] losas = { "rock_largeC", "rock_largeE", "stone_largeA" };
            switch (tipo)
            {
                case "Decor_Penasco":
                    if (grupoAlto) return ("stone_tallA", Mathf.Clamp(alto / K("stone_tallA").tam.y, 2.5f, 5f), 0.15f);   // masa principal alta
                    { var m = losas[r.Next(3)]; return (m, Mathf.Clamp(ancho / MaxXZ(m), 1.6f, 4f), 0.4f); }           // R3-R5 y marcos: medianas
                case "Decor_Roca":
                    if (grupoAlto && alto > 0.9f) { var m = r.NextDouble() < 0.5 ? "rock_tallA" : "stone_tallB"; return (m, Mathf.Clamp(alto / K(m).tam.y, 1.2f, 3f), 0.25f); }
                    if (asp > 0.6f) return ("stone_tallB", Mathf.Clamp(alto / K("stone_tallB").tam.y, 0.4f, 2.6f), 0.4f);
                    if (asp > 0.3f) return ("stone_smallTopA", Mathf.Clamp(ancho / MaxXZ("stone_smallTopA"), 0.8f, 5f), 0.5f);
                    { var m = losas[r.Next(3)]; return (m, Mathf.Clamp(ancho / MaxXZ(m), 0.6f, 3.5f), 0.5f); }
                case "Decor_LajaMirador":
                    return ("stone_largeA", Mathf.Clamp(ancho / MaxXZ("stone_largeA"), 1.2f, 2.4f), 0.85f);
                default: // Decor_Piedra: piedras sueltas y pedregal
                    if (asp < 0.35f) { var m = r.NextDouble() < 0.5 ? "stone_smallFlatA" : "stone_smallFlatB"; return (m, Mathf.Clamp(ancho / MaxXZ(m), 0.6f, 3f), 0.8f); }
                    if (r.NextDouble() < 0.3) return ("rock_tallE", Mathf.Clamp(ancho / MaxXZ("rock_tallE"), 0.5f, 2.2f), 0.6f);
                    return ("stone_smallTopA", Mathf.Clamp(ancho / MaxXZ("stone_smallTopA"), 0.5f, 2.6f), 0.7f);
            }
        }

        static float MaxXZ(string m) { var t = K(m).tam; return Mathf.Max(t.x, t.z); }

        static bool EsMallaPropiaDeRoca(Mesh m)
        {
            if (m == null) return false;
            var p = AssetDatabase.GetAssetPath(m);
            return p.StartsWith("Assets/_Proyecto/Ambientacion/Puna/Mallas/Malla_Roca_") || p.StartsWith("Assets/_Proyecto/Ambientacion/Diseno/Malla_Bloque_");
        }

        /// Sustituye EN SU SITIO cada roca de la ambientación que usa una malla propia por un modelo Kenney
        /// (mismo nombre, padre, orden, posición y orientación). No toca vegetación, bofedal, suelo ni abra.
        /// También deja con escala uniforme y materiales propios las piezas Kenney que ya había (pináculos y losas).
        public static string SustituirRocasPropias()
        {
            var esc = EscenaPrueba(); MaterialesK();
            var raiz = CrearPruebaArteHolotna.BuscarRaiz(esc, RAIZ);
            if (raiz == null) return "No hay ambientación.";
            var rnd = new System.Random(7700);
            var usados = new Dictionary<string, int>(); var porTipo = new Dictionary<string, int>(); var mallasViejas = new Dictionary<string, int>();
            int sustituidas = 0, conCol = 0;
            var lista = raiz.GetComponentsInChildren<MeshFilter>(true).Where(mf => !PrefabUtility.IsPartOfPrefabInstance(mf.gameObject) && EsMallaPropiaDeRoca(mf.sharedMesh)).ToList();
            foreach (var mf in lista)
            {
                var go = mf.gameObject; var b = go.GetComponent<Renderer>().bounds;
                string tipo = System.Text.RegularExpressions.Regex.Replace(go.name, @"_\d+$", "");
                bool grupoAlto = go.transform.GetComponentsInParent<Transform>().Any(t => t.name.Contains("R1+Q1") || t.name.Contains("R2+Q2"));
                var (modelo, s, incl) = ElegirK(tipo, Mathf.Max(b.size.x, b.size.z), b.size.y, grupoAlto, rnd);
                bool liquen = tipo == "Decor_Piedra" ? rnd.NextDouble() < 0.18 : tipo == "Decor_Roca" && rnd.NextDouble() < 0.12;
                var padre = go.transform.parent; int orden = go.transform.GetSiblingIndex();
                var nuevo = RocaKenney(padre, go.name, modelo, new Vector2(b.center.x, b.center.z), go.transform.eulerAngles.y, s, incl, liquen);
                nuevo.transform.SetSiblingIndex(orden);
                Undo.RegisterCreatedObjectUndo(nuevo, "Rocas Kenney");
                if (nuevo.GetComponentInChildren<Collider>() != null) conCol++;
                string vieja = mf.sharedMesh.name;
                mallasViejas[vieja] = mallasViejas.TryGetValue(vieja, out int v0) ? v0 + 1 : 1;
                usados[modelo] = usados.TryGetValue(modelo, out int v1) ? v1 + 1 : 1;
                porTipo[tipo] = porTipo.TryGetValue(tipo, out int v2) ? v2 + 1 : 1;
                Undo.DestroyObjectImmediate(go);
                sustituidas++;
            }

            // piezas Kenney anteriores (pináculos y losas): escala uniforme, materiales propios y regla de collider
            int normalizadas = 0;
            foreach (var tr in raiz.GetComponentsInChildren<Transform>(true).Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && (t.name.StartsWith("Decor_Pinaculo") || t.name.StartsWith("Decor_Losa"))).ToList())
            {
                var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(tr.gameObject);
                string modelo = src != null ? System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(src)) : null;
                if (modelo == null || !modelo.StartsWith("rock_") && !modelo.StartsWith("stone_")) continue;
                var sc = tr.localScale;
                float s = tr.name.StartsWith("Decor_Pinaculo") ? sc.y : (sc.x + sc.z) * 0.5f;     // pináculo conserva su altura; losa, su planta
                var p = new Vector2(tr.position.x, tr.position.z); float rotY = tr.eulerAngles.y;
                var padre = tr.parent; int orden = tr.GetSiblingIndex(); string nombre = tr.name;
                Undo.DestroyObjectImmediate(tr.gameObject);
                var nuevo = RocaKenney(padre, nombre, modelo, p, rotY, s, nombre.StartsWith("Decor_Pinaculo") ? 0.2f : 0.6f, false);
                nuevo.transform.SetSiblingIndex(orden);
                Undo.RegisterCreatedObjectUndo(nuevo, "Rocas Kenney");
                if (nuevo.GetComponentInChildren<Collider>() != null) conCol++;
                usados[modelo] = usados.TryGetValue(modelo, out int v3) ? v3 + 1 : 1;
                normalizadas++;
            }

            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            var sb = new StringBuilder();
            sb.AppendLine(sustituidas + " rocas de malla propia sustituidas por Kenney · " + normalizadas + " piezas Kenney anteriores normalizadas · " + conCol + " con collider (solo grandes)");
            sb.AppendLine("por tipo: " + string.Join(", ", porTipo.Select(kv => kv.Key + " " + kv.Value)));
            sb.AppendLine("mallas propias que dejaron de usarse aquí: " + string.Join(", ", mallasViejas.OrderBy(kv => kv.Key).Select(kv => kv.Key + " ×" + kv.Value)));
            sb.AppendLine("modelos Kenney usados ahora: " + string.Join(", ", usados.OrderBy(kv => kv.Key).Select(kv => kv.Key + " ×" + kv.Value)));
            return sb.ToString();
        }
    }
}
