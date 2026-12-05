using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Ambiente;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.Integracion
{
    /// <summary>
    /// Lleva a las tres zonas oficiales los sistemas que nacieron en las escenas de prueba de Gean:
    ///  · Misiones por sector (SectoresZona + HUDSectores) en Zona 1, 2 y 3, con recompensa al Índice de Salud.
    ///  · La misión «El secreto del deshielo» (MisionDeshielo, PuntoInvestigacion, HUDMisionDeshielo) en la Zona 2,
    ///    obligatoria para cruzar el portal (ver SalidaZona).
    /// Se arma solo al cargar cada zona, a partir de lo que ya hay en la escena (hitos, desagüe, morrenas, bloques,
    /// fauna y guía); no depende de ninguna escena de prueba. Si la escena ya trae estos sistemas, no hace nada.
    /// </summary>
    public static class IntegracionZonas
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        public static bool EsZona(string n) => n.StartsWith("Zona1") || n.StartsWith("Zona2") || n.StartsWith("Zona3");

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !EsZona(s.name)) return;
            if (Object.FindFirstObjectByType<SectoresZona>() == null) ArmarSectores(s.name);
            if (s.name.StartsWith("Zona2") && Object.FindFirstObjectByType<MisionDeshielo>() == null) ArmarDeshielo();
        }

        // =================================================================== sectores
        struct DefSector
        {
            public string nombre, alCompletar; public EspecieSector[] especies;
            /// Síntesis de hallazgos (modalidad A), una línea por hecho con su fuente. Vacía = el sector queda sin síntesis (modalidad B).
            public string sintesis;
            /// Títulos de los lugares que respaldan la síntesis: solo se entrega si el sector tiene exactamente esos lugares.
            public string[] hitosEsperados;
            /// Marcar solo con texto, alcance y fuente verificados y asociados a esos lugares.
            public bool sintesisValidada;
        }

        static DefSector[] Definicion(string zona)
        {
            if (zona.StartsWith("Zona2"))
                return new[]
                {
                    new DefSector { nombre = "Valle del aluvión", especies = new[] { EspecieSector.Vicuna, EspecieSector.Quenual, EspecieSector.Condor },
                        alCompletar = "Por este cauce bajó el aluvión de 1990: un valle limpio deja correr el agua sin taponarse." },
                    new DefSector { nombre = "Morrenas", especies = new[] { EspecieSector.Vizcacha, EspecieSector.Vicuna, EspecieSector.Condor },
                        alCompletar = "Las vizcachas vuelven a tomar sol en las piedras cuando nadie las molesta." },
                    new DefSector { nombre = "Laguna Lasuntay", especies = new[] { EspecieSector.Condor, EspecieSector.Vizcacha },
                        alCompletar = "Sin basura en la orilla, el agua que baja al Shullcas llega más limpia a Huancayo." },
                };
            if (zona.StartsWith("Zona3"))
                return new[]
                {
                    new DefSector { nombre = "Morrena del glaciar", especies = new[] { EspecieSector.Vizcacha, EspecieSector.Condor },
                        alCompletar = "Estas piedras sueltas las dejó el hielo al retirarse: aquí todo lo que se tira se queda." },
                    new DefSector { nombre = "Campo de grietas", especies = new[] { EspecieSector.Condor, EspecieSector.Vizcacha },
                        alCompletar = "La basura sobre la nieve absorbe calor y acelera el deshielo, igual que el hollín." },
                    new DefSector { nombre = "Pie del nevado", especies = new[] { EspecieSector.Condor },
                        alCompletar = "El apu queda limpio hasta donde llega el hielo." },
                };
            return new[]
            {
                new DefSector { nombre = "Pajonal", especies = new[] { EspecieSector.Vicuna, EspecieSector.Quenual, EspecieSector.Condor },
                    alCompletar = "El ichu sujeta el suelo y guarda la humedad de la puna." },
                // Pajonal: sus lugares son El apu de los huancas y la Apacheta (tradición andina). No hay una fuente ecológica
                // que los respalde ni una tradición cultural validada: sin síntesis (modalidad B).
                // Bofedal: Laguna de origen glaciar, Bofedal y Queñual. Un hecho por lugar, cada uno con su fuente y su alcance.
                new DefSector { nombre = "Bofedal", especies = new[] { EspecieSector.Quenual, EspecieSector.Vicuna, EspecieSector.Condor },
                    alCompletar = "El bofedal es una esponja: guarda el agua de lluvia y del deshielo y la suelta poco a poco.",
                    hitosEsperados = new[] { "Laguna de origen glaciar", "Bofedal", "Queñual, sembrador de agua" },
                    sintesisValidada = true,
                    sintesis =
                        // Laguna de origen glaciar · Autoridad Nacional del Agua, 16/01/2019 («Reanudan coordinaciones para delimitar faja marginal del río Shullcas»)
                        "El río Shullcas nace de las descargas de las lagunas Chuspicocha y Lasuntay, ubicadas al pie del nevado Huaytapallana. " +
                        "Sus aguas tienen usos poblacionales y agrícolas en la jurisdicción. (ANA, 16/01/2019)\n" +
                        // Bofedal · Ross et al. (2023), Hydrological Processes 37(8), e14940, doi:10.1002/hyp.14940. Campo: cuenca Vilcanota-Urubamba (sur del Perú); no son mediciones del Huaytapallana
                        "Los bofedales son humedales altoandinos que pueden almacenar agua y contribuir al flujo de los cursos de agua durante la estación seca. " +
                        "Su comportamiento hidrológico depende de las características de cada cuenca, como el suelo, la vegetación y la topografía. " +
                        "(Ross et al., 2023, Hydrological Processes 37(8); estudio en la cuenca Vilcanota-Urubamba)\n" +
                        // Queñual · Sánchez Carrión y Palomino Cadenas (2025), South Sustainability 6(2), doi:10.21142/ss-0602-2025-e129. Información general de bosques de Polylepis
                        "Los bosques andinos de Polylepis cumplen funciones importantes para la conservación: contribuyen al control de la erosión, " +
                        "la regulación del agua, la biodiversidad y el almacenamiento de carbono. La fragmentación, la tala y la quema amenazan estos ecosistemas. " +
                        "(Sánchez Carrión y Palomino Cadenas, 2025, South Sustainability 6(2); información general sobre bosques de Polylepis)" },
                // Abra del apu: Más calor en el valle y Mirador del Huaytapallana. La síntesis recoge solo el dato glaciar del mirador;
                // el dato de temperatura del otro lugar no se usa (su simplificación no se presenta como síntesis).
                new DefSector { nombre = "Abra del apu", especies = new[] { EspecieSector.Condor, EspecieSector.Vicuna },
                    alCompletar = "Desde aquí el agua de la puna empieza su camino hacia el Shullcas.",
                    hitosEsperados = new[] { "Más calor en el valle", "Mirador del Huaytapallana" },
                    sintesisValidada = true,
                    sintesis =
                        // Mirador del Huaytapallana · Bulege-Gutiérrez y Custodio (2020), Tecnología y ciencias del agua 11(2), doi:10.24850/j-tyca-2020-02-06 (datos de Zubieta y Lagos, 1976–2006). Dato histórico
                        "Entre 1976 y 2006, la superficie glaciar de la cordillera Huaytapallana disminuyó de 35,6 a 14,5 km², una reducción de alrededor del 59 % en ese periodo. " +
                        "Es un dato histórico, no la superficie glaciar actual. " +
                        "(Bulege-Gutiérrez y Custodio, 2020, Tecnología y ciencias del agua 11(2), con datos de Zubieta y Lagos)" },
            };
        }

        static void ArmarSectores(string zona)
        {
            var hitos = Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)
                              .OrderBy(h => h.name, System.StringComparer.Ordinal).ToArray();
            if (hitos.Length < 3) return;
            var defs = Definicion(zona);
            int n = Mathf.Min(defs.Length, hitos.Length);
            // reparto en tramos seguidos del recorrido: 7 hitos → 2 · 3 · 2
            var grupos = new List<PuntoInfo[]>();
            int ini = 0;
            for (int i = 0; i < n; i++)
            {
                int cant = hitos.Length / n + (i == n / 2 ? hitos.Length % n : 0);
                grupos.Add(hitos.Skip(ini).Take(cant).ToArray()); ini += cant;
            }

            var sectores = new Sector[n];
            for (int i = 0; i < n; i++)
            {
                sectores[i] = new Sector { nombre = defs[i].nombre, hitos = grupos[i], alCompletar = defs[i].alCompletar };
                EntregarSintesis(sectores[i], defs[i]);
            }
            // especie: la primera de la lista que tenga ejemplares observables dentro del sector
            for (int i = 0; i < n; i++)
            {
                sectores[i].especie = EspecieSector.Ninguna;
                foreach (var e in defs[i].especies)
                    if (HayEjemplar(e, sectores, i)) { sectores[i].especie = e; break; }
            }

            var go = new GameObject("Sistema_Sectores (runtime)");
            var sz = go.AddComponent<SectoresZona>();
            sz.sectores = sectores;
            sz.recompensa = 5f;
        }

        /// <summary>
        /// Pasa la síntesis de la definición al sector (Sector.TieneSintesis lo deja en modalidad A). El reparto de hitos va por
        /// orden de nombre, así que solo se entrega si el sector tiene exactamente los lugares que la respaldan; si no, el sector
        /// queda sin síntesis (modalidad B) y se avisa en consola, para no atar un texto a lugares que no corresponden.
        /// </summary>
        static void EntregarSintesis(Sector s, DefSector d)
        {
            if (string.IsNullOrWhiteSpace(d.sintesis)) return;
            var titulos = s.hitos.Where(h => h != null).Select(h => h.titulo).ToArray();
            bool coincide = d.hitosEsperados != null && titulos.Length == d.hitosEsperados.Length && d.hitosEsperados.All(x => titulos.Contains(x));
            if (!coincide)
            {
                Debug.LogWarning("[IntegracionZonas] El sector '" + s.nombre + "' no tiene los lugares esperados para su síntesis (" +
                                 string.Join(" · ", titulos) + "): queda sin síntesis.");
                return;
            }
            s.sintesis = d.sintesis;
            s.sintesisValidada = d.sintesisValidada;   // registroCulturalValidado no se toca: no hay tradición cultural validada
        }

        static bool HayEjemplar(EspecieSector e, Sector[] sectores, int idx)
        {
            IEnumerable<Vector3> lugares;
            switch (e)
            {
                case EspecieSector.Vicuna: lugares = Object.FindObjectsByType<Vicuna>(FindObjectsSortMode.None).Select(v => v.transform.position); break;
                case EspecieSector.Vizcacha: lugares = Object.FindObjectsByType<Vizcacha>(FindObjectsSortMode.None).Select(v => v.transform.position); break;
                case EspecieSector.Condor: lugares = Object.FindObjectsByType<Condor>(FindObjectsSortMode.None).Select(c => c.centro); break;
                case EspecieSector.Quenual:
                    lugares = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Quenua")).Select(r => r.transform.position); break;
                default: return false;
            }
            int abiertos = 0;
            foreach (var p in lugares)
            {
                int mejor = -1; float dm = float.MaxValue, dh = float.MaxValue;
                for (int i = 0; i < sectores.Length; i++)
                    foreach (var h in sectores[i].hitos)
                    {
                        var d = h.transform.position - p; d.y = 0f;
                        float m = d.magnitude;
                        if (m < dm) { dm = m; mejor = i; }
                        dh = Mathf.Min(dh, m);
                    }
                if (mejor != idx) continue;
                if (e != EspecieSector.Condor && dh < SectoresZona.LejosDeHito) continue;
                if (e != EspecieSector.Condor && dm > 70f) continue;   // demasiado lejos del recorrido para ir a verlo
                // el sendero abre un ramal hasta el ejemplar para que se pueda llegar a observarlo
                if (e == EspecieSector.Condor) return true;
                Guardianes.Recorrido.LimiteRecorrido.Alcanzable(p);
                if (++abiertos >= 3) return true;
            }
            return abiertos > 0;
        }

        // =================================================================== misión del deshielo (Zona 2)
        static readonly Vector2 LAGO = new Vector2(-20f, 225f);
        const float LAGO_R = 72f;
        static readonly Vector2[] MORRENA_E = { new Vector2(172, -150), new Vector2(166, 30), new Vector2(152, 180), new Vector2(138, 340) };
        static readonly Vector2[] SENDERO =
        {
            new Vector2(60, -450), new Vector2(70, -330), new Vector2(40, -200), new Vector2(55, -80),
            new Vector2(95, 40), new Vector2(110, 150), new Vector2(85, 250), new Vector2(60, 330), new Vector2(30, 392)
        };

        static void ArmarDeshielo()
        {
            var t = Terrain.activeTerrain;
            if (t == null) return;
            var raiz = new GameObject("=== MISIÓN DESHIELO (runtime) ===").transform;

            var mGota = Mat("Mision_Gota", new Color(0.2f, 0.55f, 0.95f), 0.7f);
            var mPista = Mat("Mision_Destello", new Color(1f, 0.78f, 0.3f), 3f);
            var mBase = Mat("Mision_Base", Color.white, 0f);
            var mMadera = Mat("Mision_Estaca", new Color(0.45f, 0.33f, 0.22f), 0f);
            var mLuz = Mat("Mision_LuzAlerta", new Color(1f, 0.15f, 0.1f), 4f);
            var mMetal = Mat("Mision_Metal", new Color(0.62f, 0.65f, 0.68f), 0f);
            var mPanel = Mat("Mision_PanelSolar", new Color(0.08f, 0.12f, 0.28f), 0f);

            // ---------- muestras: aguas arriba por el desagüe de la laguna (cauce del aluvión)
            var agua = GameObject.Find("Desague_Laguna");
            Vector3[] vAgua = new Vector3[0];
            if (agua != null && agua.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null && mf.sharedMesh.isReadable)
                vAgua = mf.sharedMesh.vertices.Select(v => agua.transform.TransformPoint(v)).ToArray();
            Vector3 Orilla(Vector2 q)
            {
                if (vAgua.Length == 0) return Suelo(t, q);
                var c = vAgua.OrderBy(v => (new Vector2(v.x, v.z) - q).sqrMagnitude).First();
                var dir = new Vector2(c.x, c.z) - q;
                return Suelo(t, new Vector2(c.x, c.z) + (dir.sqrMagnitude > 0.01f ? -dir.normalized * 2.2f : Vector2.zero));
            }
            var gM = Hijo(raiz, "Muestras_Arroyo");
            var m1 = Muestra(gM, 1, Orilla(new Vector2(-92, -40)), mGota, mMadera, mBase,
                "Muestra 1 · Tramo bajo del arroyo", "8 °C", 8f, new Color(0.62f, 0.68f, 0.66f), "gris lechosa y turbia",
                "arena fina y limo, granos redondeados", 0.15f, false,
                "El agua está turbia y gris, aunque hoy no ha llovido. ¿Qué la enturbia?",
                new[] { "Polvo de roca muy fino que el glaciar muele al moverse: la «harina glaciar».", "Basura que la gente arrojó al arroyo.", "Algas que crecen en el agua fría." }, 0,
                "Bien visto. El glaciar funciona como una lija gigante: al moverse muele la roca hasta dejarla en polvo. Ese polvo, la «harina glaciar», queda flotando en el agua y le da su color gris o turquesa.",
                "Agua a 8 °C, turbia por la harina glaciar (roca molida por el hielo). Sedimento fino y de granos redondeados.");
            var m2 = Muestra(gM, 2, Orilla(new Vector2(-76, 52)), mGota, mMadera, mBase,
                "Muestra 2 · Tramo medio", "5 °C", 5f, new Color(0.52f, 0.72f, 0.72f), "gris turquesa",
                "grava y cantos rodados", 0.5f, false,
                "Río abajo el agua estaba a 8 °C; aquí está a 5 °C. ¿Qué te dice eso?",
                new[] { "Que el sol calienta más aquí arriba.", "Que el agua nace de algo más frío, río arriba.", "Que aquí brota agua caliente bajo la tierra." }, 1,
                "Exacto. Mientras baja, el agua se entibia con el sol y el aire. Si río arriba está más fría, su origen es algo muy frío: hay que seguir subiendo.",
                "Agua a 5 °C: más fría que río abajo. Sedimento de grava y cantos rodados.");
            var m3 = Muestra(gM, 3, Orilla(new Vector2(-50, 122)), mGota, mMadera, mBase,
                "Muestra 3 · Bajo la laguna", "2 °C", 2f, new Color(0.45f, 0.78f, 0.8f), "turquesa lechosa, helada",
                "piedras angulosas mezcladas con arena", 0.85f, true,
                "Aquí las piedras tienen aristas filosas; río abajo eran redondas. ¿Por qué?",
                new[] { "Alguien las rompió con un martillo.", "Son de un tipo de roca distinto.", "Recién se soltaron de la morrena: el agua aún no las ha pulido al arrastrarlas." }, 2,
                "¡Eso es! El arroyo arrastra las piedras y, golpe a golpe, les gasta las aristas. Estas acaban de soltarse de la morrena que represa la laguna: el agua nace justo ahí arriba, del deshielo.",
                "Agua a 2 °C, turquesa por la harina glaciar. Piedras angulosas: recién salen de la morrena que represa la laguna.");

            // ---------- pistas en las morrenas
            var gP = Hijo(raiz, "Pistas_Morrenas");
            Vector2 refBloque = SENDERO[2];
            Transform bloque = null; float db = float.MaxValue;
            foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (tr.name != "Bloque_Erratico") continue;
                float d = DistSendero(new Vector2(tr.position.x, tr.position.z));
                if (d > 34f) continue;
                float dd = (new Vector2(tr.position.x, tr.position.z) - refBloque).sqrMagnitude;
                if (dd < db) { db = dd; bloque = tr; }
            }
            Vector3 pBloque = Suelo(t, refBloque + new Vector2(-16f, 6f));
            if (bloque != null)
            {
                var r = bloque.GetComponentInChildren<Renderer>(); float ext = r != null ? Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) : 1.5f;
                var q = new Vector2(bloque.position.x, bloque.position.z);
                var hacia = CercanoSendero(q) - q;
                pBloque = Suelo(t, q + (hacia.sqrMagnitude > 0.01f ? hacia.normalized : Vector2.right) * (ext + 1.2f));
            }
            var p1 = Pista(gP, 1, pBloque, bloque, EfectoPista.Estrias, mPista, "Roca rayada por el hielo", "Estrías",
                "Este bloque tiene rayas paralelas: son estrías glaciares. El hielo arrastró la roca valle abajo y la rayó con las piedras que llevaba atrapadas. El glaciar llegó hasta aquí.",
                "un bloque enorme cerca del sendero, en la parte baja del valle");
            // morrena lateral: el punto de la loma este que queda más cerca del sendero, un poco hacia ella
            Vector2 mor = MORRENA_E[1]; float dmor = float.MaxValue; Vector2 desde = SENDERO[4];
            foreach (var a in MORRENA_E)
                foreach (var s in SENDERO) { float d = (a - s).sqrMagnitude; if (d < dmor) { dmor = d; mor = a; desde = s; } }
            var pMor = Vector2.Lerp(desde, mor, Mathf.Clamp01(46f / Mathf.Max(1f, Mathf.Sqrt(dmor))));
            var p2 = Pista(gP, 2, Suelo(t, pMor), null, EfectoPista.Brillo, mPista, "Morrena lateral", "Morrena",
                "Una loma larga de piedras de todos los tamaños, mezcladas sin orden. El río ordena las piedras por tamaño; el hielo no. Es el borde que el glaciar empujó a su costado: marca lo ancho que fue.",
                "la loma de piedras del borde este del valle");
            var dique = LAGO + new Vector2(Mathf.Cos(-75f * Mathf.Deg2Rad), Mathf.Sin(-75f * Mathf.Deg2Rad)) * LAGO_R * 1.12f;
            var p3 = Pista(gP, 3, Suelo(t, dique), null, EfectoPista.Piedras, mPista, "Dique de morrena", "Sin cemento",
                "La laguna está represada por la morrena: piedras y arena sueltas, sin nada que las una. Una ola por un bloque de hielo que cae o una crecida pueden romper un dique así y causar un aluvión.",
                "la orilla sur de la laguna, sobre el desagüe");

            // ---------- colonia de vizcachas junto al arroyo (copias de una vizcacha de la zona)
            var modelo = Object.FindObjectsByType<Vizcacha>(FindObjectsSortMode.None).OrderBy(v => v.name).FirstOrDefault();
            if (modelo != null)
            {
                var gV = Hijo(raiz, "Colonia_Vizcachas");
                var baseC = new Vector2(m1.transform.position.x, m1.transform.position.z) + new Vector2(14f, 8f);
                var sitios = new[] { baseC, baseC + new Vector2(9f, -7f), new Vector2(m2.transform.position.x + 13f, m2.transform.position.z - 4f) };
                for (int i = 0; i < sitios.Length; i++)
                {
                    var v = Object.Instantiate(modelo.gameObject, gV);
                    v.name = "Vizcacha_Colonia_" + (i + 1);
                    v.transform.SetPositionAndRotation(Suelo(t, sitios[i]) + Vector3.up * 0.05f, Quaternion.Euler(0f, 160f + i * 40f, 0f));
                    LimiteRecorrido.Alcanzable(v.transform.position);
                }
            }

            // ---------- encuentro con la guía y estación de alerta temprana
            var enc = Hijo(raiz, "Encuentro_Guia");
            enc.position = Suelo(t, dique + new Vector2(16f, -10f));
            var mira = Suelo(t, dique) - enc.position; mira.y = 0f;
            enc.rotation = Quaternion.LookRotation(mira.sqrMagnitude > 0.01f ? mira : Vector3.forward);
            var est = Hijo(raiz, "Estacion_Alerta");
            est.position = Suelo(t, dique + new Vector2(5f, 4f));
            Prim(PrimitiveType.Cylinder, est, new Vector3(0, 1.5f, 0), new Vector3(0.12f, 1.5f, 0.12f), mMetal);
            var panel = Prim(PrimitiveType.Cube, est, new Vector3(0, 2.6f, 0.25f), new Vector3(0.9f, 0.05f, 0.6f), mPanel); panel.localRotation = Quaternion.Euler(-35f, 0, 0);
            Prim(PrimitiveType.Cube, est, new Vector3(0, 1.1f, -0.15f), new Vector3(0.4f, 0.5f, 0.25f), mMetal);
            var luz = Prim(PrimitiveType.Sphere, est, new Vector3(0, 3.1f, 0), Vector3.one * 0.22f, mLuz);
            var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(luz, false);
            l.type = LightType.Point; l.color = new Color(1f, 0.2f, 0.15f); l.range = 7f; l.intensity = 3f; l.shadows = LightShadows.None;
            est.gameObject.SetActive(false);

            foreach (var x in new Component[] { m1, m2, m3, p1, p2, p3 }) LimiteRecorrido.Alcanzable(x.transform.position);
            LimiteRecorrido.Alcanzable(enc.position);

            var ctl = new GameObject("MisionDeshielo").AddComponent<MisionDeshielo>();
            ctl.transform.SetParent(raiz, false);
            p1.corto = "estrías glaciares"; p2.corto = "morrena lateral"; p3.corto = "dique de piedras sueltas";
            ctl.muestras = new[] { m1, m2, m3 };
            ctl.pistas = new[] { p1, p2, p3 };
            ctl.puntoEncuentro = enc; ctl.estacionMonitoreo = est.gameObject; ctl.luzEstacion = luz;
            foreach (var p in ctl.muestras.Concat(ctl.pistas)) { p.matFrasco = mMetal; p.matLiquido = mBase; p.matRastro = mBase; }
        }

        // ------------------------------------------------------------------ ayudas
        static float DistSendero(Vector2 p) => (CercanoSendero(p) - p).magnitude;

        static Vector2 CercanoSendero(Vector2 p)
        {
            Vector2 mejor = SENDERO[0]; float dm = float.MaxValue;
            for (int i = 0; i < SENDERO.Length - 1; i++)
            {
                var a = SENDERO[i]; var b = SENDERO[i + 1]; var ab = b - a;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                var c = a + ab * k; float d = (p - c).sqrMagnitude;
                if (d < dm) { dm = d; mejor = c; }
            }
            return mejor;
        }

        static PuntoInvestigacion Muestra(Transform padre, int n, Vector3 pos, Material gota, Material madera, Material blanco, string titulo, string cifra,
            float temp, Color colorAgua, string descAgua, string sed, float grano, bool anguloso, string pregunta, string[] ops, int correcta, string explicacion, string hallazgo)
        {
            var go = new GameObject("Muestra_" + n);
            go.transform.SetParent(padre, false); go.transform.position = pos;
            var p = go.AddComponent<PuntoInvestigacion>();
            p.tipo = TipoInvestigacion.Muestra; p.orden = n; p.titulo = titulo; p.cifra = cifra; p.hallazgo = hallazgo; p.fuente = "Lectura de campo";
            p.temperatura = temp; p.colorAgua = colorAgua; p.descripcionAgua = descAgua; p.sedimento = sed; p.granoSedimento = grano; p.anguloso = anguloso;
            p.pregunta = pregunta; p.opciones = ops; p.correcta = correcta; p.explicacion = explicacion; p.radio = 4f;
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0.9f, 0.6f, 0f), new Vector3(0.08f, 0.6f, 0.08f), madera).name = "Estaca";
            var marca = new GameObject("Marcador").transform; marca.SetParent(go.transform, false); marca.localPosition = new Vector3(0f, 2.1f, 0f);
            Prim(PrimitiveType.Sphere, marca, Vector3.zero, new Vector3(0.38f, 0.5f, 0.38f), gota);
            Prim(PrimitiveType.Cylinder, marca, new Vector3(0, -0.45f, 0), new Vector3(0.9f, 0.01f, 0.9f), gota);
            p.marcador = marca;
            return p;
        }

        static PuntoInvestigacion Pista(Transform padre, int n, Vector3 pos, Transform objetivo, EfectoPista ef, Material mat, string titulo, string cifra, string hallazgo, string zona)
        {
            var go = new GameObject("Pista_" + n + "_" + titulo.Replace(' ', '_'));
            go.transform.SetParent(padre, false); go.transform.position = pos;
            var p = go.AddComponent<PuntoInvestigacion>();
            p.tipo = TipoInvestigacion.Pista; p.orden = n; p.titulo = titulo; p.cifra = cifra; p.hallazgo = hallazgo; p.zona = zona;
            p.fuente = "Pista de campo"; p.efecto = ef; p.objetivo = objetivo; p.radio = 3.5f; p.radioVisible = 32f;
            var marca = new GameObject("Destello").transform; marca.SetParent(go.transform, false); marca.localPosition = new Vector3(0f, 1.3f, 0f);
            var c = Prim(PrimitiveType.Cube, marca, Vector3.zero, Vector3.one * 0.32f, mat); c.localRotation = Quaternion.Euler(45f, 0f, 45f);
            p.marcador = marca;
            return p;
        }

        static Transform Hijo(Transform padre, string n) { var t = new GameObject(n).transform; t.SetParent(padre, false); return t; }

        internal static Vector3 Suelo(Terrain t, Vector2 q)
        {
            var p = new Vector3(q.x, 0f, q.y);
            p.y = t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
            return p;
        }

        internal static Transform Prim(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Material m)
        {
            var go = GameObject.CreatePrimitive(tipo);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false); go.transform.localPosition = pos; go.transform.localScale = escala;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        internal static Material Mat(string nombre, Color c, float emision)
        {
            if (mats.TryGetValue(nombre, out var m) && m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(sh) { name = nombre };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            m.SetFloat("_Smoothness", 0.35f);
            if (emision > 0f)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emision);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            mats[nombre] = m;
            return m;
        }
    }
}
