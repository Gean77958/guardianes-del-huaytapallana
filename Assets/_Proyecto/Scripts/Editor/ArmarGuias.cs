using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Recorrido;
using R = Guardianes.EditorTools.ArmarRecorridoPuna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Pone el personaje guía de la zona (con su conversación) cerca de "Inicio_Jugador".
    /// Detecta la zona por el nombre de la escena: Zona1/Jhovani → Don Mateo (pastor), Zona2 → Rosa
    /// (guardaparque), Zona3 → Ana (investigadora de glaciares). Repetible: borra "=== GUIA (generado) ===".
    /// Los diálogos usan solo datos con fuente (los mismos del GDD).
    /// </summary>
    public static class ArmarGuias
    {
        const string RAIZ = "=== GUIA (generado) ===";

        internal struct Guia
        {
            public string nombre, rol; public string[] lineas; public Color ropa, detalle, sombrero; public int tipo; // 0 sombrero, 1 gorra, 2 casco
        }

        internal static readonly Guia MATEO = new Guia
        {
            nombre = "Don Mateo", rol = "Pastor de alpacas de la puna", tipo = 0,
            ropa = new Color(0.45f, 0.28f, 0.16f), detalle = new Color(0.85f, 0.2f, 0.35f), sombrero = new Color(0.25f, 0.2f, 0.17f),
            lineas = new[] {
                "¡Allinllachu, Guardián! Soy Don Mateo. Pastoreo mis alpacas aquí, en la puna, al pie del apu.",
                "Para los huancas el Huaytapallana es un apu protector. De sus lagunas nace el río Shullcas, que lleva agua a Huancayo.",
                "Mira allá arriba: la nieve ya solo cubre las cumbres. Entre 1976 y 2006 el glaciar perdió más de la mitad de su hielo.",
                "Recorre los 7 lugares del sendero; cada uno te cuenta algo del apu. Si ves basura, recógela con E y llévala al contenedor de su color.",
                "Cuando los conozcas todos, el portal de piedra te dejará subir a las laderas. ¡Camina sin apuro: aquí arriba el aire es delgado!" }
        };

        internal static readonly Guia ROSA = new Guia
        {
            nombre = "Rosa", rol = "Guardaparque del Área de Conservación Regional Huaytapallana", tipo = 1,
            ropa = new Color(0.25f, 0.42f, 0.22f), detalle = new Color(0.95f, 0.8f, 0.25f), sombrero = new Color(0.2f, 0.32f, 0.17f),
            lineas = new[] {
                "Hola, soy Rosa, guardaparque del Área de Conservación Regional Huaytapallana.",
                "El área se creó en 2011 para cuidar el agua de la región: son 22 406 hectáreas protegidas.",
                "Todo lo que pisas estaba bajo el hielo. Las piedras azul oscuro marcan dónde llegaba el glaciar en 1976; las celestes, en 2006.",
                "Entre esas dos líneas hay 548 metros: eso retrocedió el frente del glaciar en 30 años. Camínalos y lo verás.",
                "¿Por qué se derrite tan rápido? Además del calor, llega hollín de la quema de pastizales y del humo de los carros: se pega al hielo, absorbe el sol y lo derrite.",
                "Ojo con la laguna: la sostiene un dique de morrena, piedras sueltas. En 1990 un aluvión bajó por el Shullcas y dejó más de 3 000 damnificados." }
        };

        internal static readonly Guia ANA = new Guia
        {
            nombre = "Ana", rol = "Investigadora de glaciares", tipo = 2,
            ropa = new Color(0.92f, 0.45f, 0.12f), detalle = new Color(0.15f, 0.2f, 0.3f), sombrero = new Color(0.95f, 0.95f, 0.95f),
            lineas = new[] {
                "¡Llegaste al glaciar! Soy Ana; subo con permiso para medir cuánto hielo le queda al apu.",
                "Desde 2025 esta zona está cerrada al público: el hielo se desprende y puede caer sobre la laguna Lasuntay.",
                "Mira dónde pisas: las grietas están marcadas con banderines rojos. Si caes en una, vuelves al último lugar que descubriste.",
                "La cumbre del Huaytapallana mide unos 5 557 metros. Su hielo y sus lagunas alimentan el agua que llega a Huancayo.",
                "Descubre los últimos lugares y sube al mirador. Ahí veremos cómo quedó el apu después de tu recorrido." }
        };

        internal static Guia GuiaDeEscena(string escena)
        {
            if (escena.StartsWith("Zona2")) return ROSA;
            if (escena.StartsWith("Zona3")) return ANA;
            return MATEO;
        }

        [MenuItem("Guardianes/Diálogos/★ Poner guía de la zona (escena actual)", priority = 1)]
        public static void PonerMenu()
        {
            var t = Terrain.activeTerrain; var g = GameObject.Find("Guardian");
            var inicio = GameObject.Find("Inicio_Jugador");
            if (t == null || (g == null && inicio == null))
            {
                EditorUtility.DisplayDialog("Guía", "Primero arma la zona y su recorrido.", "OK"); return;
            }
            Poner(GuiaDeEscena(EditorSceneManager.GetActiveScene().name));
            var esc = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
        }

        internal static DialogoGuia Poner(Guia d)
        {
            var viejo = GameObject.Find(RAIZ); if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);
            var t = Terrain.activeTerrain;
            var ini = GameObject.Find("Inicio_Jugador");
            var g = GameObject.Find("Guardian");
            Transform refT = ini != null ? ini.transform : g.transform;
            var fw = refT.forward; fw.y = 0; fw.Normalize();
            var der = Vector3.Cross(Vector3.up, fw);
            var p = refT.position + fw * 8f + der * 3.6f;   // a la derecha; los contenedores van a la izquierda
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;

            var npc = Construir(raiz.transform, d, out var cabeza);
            npc.transform.position = p;
            var mira = refT.position - p; mira.y = 0;
            npc.transform.rotation = Quaternion.LookRotation(mira);

            var dg = npc.AddComponent<DialogoGuia>();
            dg.nombre = d.nombre; dg.rol = d.rol; dg.lineas = d.lineas; dg.color = Brillo(d.detalle) > Brillo(d.ropa) ? d.detalle : d.ropa; dg.cabeza = cabeza;
            var cap = npc.AddComponent<CapsuleCollider>(); cap.height = 1.8f; cap.radius = 0.35f; cap.center = new Vector3(0, 0.9f, 0);
            Selection.activeGameObject = npc;
            Debug.Log("[Guía] " + d.nombre + " listo junto al inicio (" + d.lineas.Length + " líneas).");
            return dg;
        }

        static float Brillo(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        static GameObject Construir(Transform padre, Guia d, out Transform cabeza)
        {
            string k = "Guia_" + d.nombre.Replace(" ", "");
            var mRopa = R.Mat(k + "_Ropa", d.ropa, false);
            var mDet = R.Mat(k + "_Detalle", d.detalle, false);
            var mSomb = R.Mat(k + "_Sombrero", d.sombrero, false);
            var mPiel = R.Mat("Guardian_Piel", new Color(0.62f, 0.42f, 0.30f), false);
            var mNegro = R.Mat("Guardian_Ojos", new Color(0.05f, 0.05f, 0.05f), false);
            var mPant = R.Mat(k + "_Pantalon", new Color(0.16f, 0.16f, 0.2f), false);

            var go = new GameObject(d.nombre);
            go.transform.SetParent(padre);
            var c = go.transform;
            R.Pieza(c, PrimitiveType.Capsule, "Piernas", new Vector3(0, 0.45f, 0), new Vector3(0.4f, 0.45f, 0.3f), mPant);
            R.Pieza(c, PrimitiveType.Capsule, "Torso", new Vector3(0, 1.08f, 0), new Vector3(0.48f, 0.36f, 0.34f), mRopa);
            if (d.tipo == 0)
            {
                R.Pieza(c, PrimitiveType.Cylinder, "Poncho", new Vector3(0, 1.08f, 0), new Vector3(0.82f, 0.28f, 0.6f), mRopa);
                R.Pieza(c, PrimitiveType.Cylinder, "Franja1", new Vector3(0, 0.96f, 0), new Vector3(0.84f, 0.03f, 0.62f), mDet);
                R.Pieza(c, PrimitiveType.Cylinder, "Franja2", new Vector3(0, 1.04f, 0), new Vector3(0.83f, 0.02f, 0.61f), mDet);
                var baston = R.Pieza(c, PrimitiveType.Cylinder, "Baston", new Vector3(0.42f, 0.85f, 0.15f), new Vector3(0.05f, 0.85f, 0.05f), mSomb);
                baston.transform.localRotation = Quaternion.Euler(0, 0, -6);
            }
            else
            {
                R.Pieza(c, PrimitiveType.Cube, "Chaleco", new Vector3(0, 1.1f, 0.02f), new Vector3(0.52f, 0.5f, 0.38f), mRopa);
                R.Pieza(c, PrimitiveType.Cube, "Banda", new Vector3(0, 1.0f, 0.03f), new Vector3(0.53f, 0.06f, 0.39f), mDet);
                R.Pieza(c, PrimitiveType.Capsule, "Brazo_I", new Vector3(-0.32f, 1.05f, 0), new Vector3(0.14f, 0.3f, 0.14f), mRopa);
                R.Pieza(c, PrimitiveType.Capsule, "Brazo_D", new Vector3(0.32f, 1.05f, 0), new Vector3(0.14f, 0.3f, 0.14f), mRopa);
                if (d.tipo == 2) R.Pieza(c, PrimitiveType.Cube, "Tablet", new Vector3(0.3f, 0.95f, 0.18f), new Vector3(0.22f, 0.3f, 0.03f), mDet);
            }
            var cab = new GameObject("Cabeza").transform; cab.SetParent(c, false); cab.localPosition = new Vector3(0, 1.58f, 0);
            R.Pieza(cab, PrimitiveType.Sphere, "Cara", Vector3.zero, Vector3.one * 0.32f, mPiel);
            R.Pieza(cab, PrimitiveType.Sphere, "Ojo_I", new Vector3(-0.06f, 0.03f, 0.14f), Vector3.one * 0.05f, mNegro);
            R.Pieza(cab, PrimitiveType.Sphere, "Ojo_D", new Vector3(0.06f, 0.03f, 0.14f), Vector3.one * 0.05f, mNegro);
            if (d.tipo == 0)
            {
                R.Pieza(cab, PrimitiveType.Cylinder, "Ala", new Vector3(0, 0.13f, 0), new Vector3(0.6f, 0.015f, 0.6f), mSomb);
                R.Pieza(cab, PrimitiveType.Cylinder, "Copa", new Vector3(0, 0.22f, 0), new Vector3(0.3f, 0.09f, 0.3f), mSomb);
                R.Pieza(cab, PrimitiveType.Cylinder, "Cinta", new Vector3(0, 0.16f, 0), new Vector3(0.31f, 0.02f, 0.31f), mDet);
            }
            else if (d.tipo == 1)
            {
                R.Pieza(cab, PrimitiveType.Sphere, "Gorra", new Vector3(0, 0.1f, 0), new Vector3(0.34f, 0.2f, 0.34f), mSomb);
                R.Pieza(cab, PrimitiveType.Cube, "Visera", new Vector3(0, 0.08f, 0.18f), new Vector3(0.24f, 0.02f, 0.14f), mSomb);
            }
            else
            {
                R.Pieza(cab, PrimitiveType.Sphere, "Casco", new Vector3(0, 0.08f, 0), new Vector3(0.36f, 0.26f, 0.36f), mSomb);
                R.Pieza(cab, PrimitiveType.Cube, "Lentes", new Vector3(0, 0.04f, 0.15f), new Vector3(0.22f, 0.05f, 0.03f), mDet);
            }
            cabeza = cab;
            return go;
        }
    }
}

namespace Guardianes.EditorTools
{
    public static class ArmarMenuInicio
    {
        [MenuItem("Guardianes/★ Armar menú de inicio (abre Menu_Inicio)", priority = 0)]
        public static void Armar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var esc = EditorSceneManager.OpenScene("Assets/_Proyecto/Escenas/Menu_Inicio.unity", OpenSceneMode.Single);
            var viejo = GameObject.Find("=== MENU (generado) ==="); if (viejo != null) Object.DestroyImmediate(viejo);
            var go = new GameObject("=== MENU (generado) ===");
            go.AddComponent<Guardianes.UI.MenuInicio>();
            if (Camera.main == null) { var c = new GameObject("Main Camera"); try { c.tag = "MainCamera"; } catch { } c.AddComponent<Camera>().clearFlags = CameraClearFlags.SolidColor; c.AddComponent<AudioListener>(); }
            EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
            Debug.Log("[Menú] Menu_Inicio listo: Jugar → Zona1_Puna.");
        }
    }
}
