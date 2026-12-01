using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Recorrido;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// «La puna vuelve a respirar» (prototipo, solo en Carlos_ArtTest).
    /// Escucha <see cref="SectoresZona.OnSectorCompleto"/> y, cuando un sector se restaura, la vegetación de ESE sector
    /// recupera un tono algo más verde y vivo. El cambio avanza como una onda desde el Guardián: cada planta empieza
    /// según su distancia y tarda <see cref="duracion"/> s, de modo que todo el sector termina en unos 3 s.
    ///
    /// · Qué plantas: MeshRenderers cuyo objeto empieza por «Ichu», «Quenua» (ejemplares de la misión), «Decor_Pajonal»,
    ///   «Decor_Arbolito» o «Decor_Cojin» (flora decorativa de la escena de prueba) y las copas que
    ///   MovimientoVegetacionPuna separa en Play («Copa_N/Malla»). Cada una va al sector de su hito más cercano, con la
    ///   misma regla que SectoresZona (<see cref="SectoresZona.SectorEn"/>). La flora decorativa solo cambia de color:
    ///   sigue sin contar para las misiones. El ichu en trozos («_ichu…», 82 m de lado) no entra: cruza varios sectores.
    /// · Color: MaterialPropertyBlock sobre _BaseColor (URP/Lit, verificado en los materiales), por ranura de material
    ///   y partiendo del color de cada material: el dorado del ichu se vuelve oliva, no un verde único. Los materiales
    ///   compartidos no se tocan y la corteza se queda igual.
    /// · Solo se busca la vegetación una vez, al completarse el sector (no en cada frame).
    /// · No toca el índice de salud, la recompensa ni la lógica de los sectores; el aviso y el sonido de SectoresZona
    ///   se mantienen. Cada sector se restaura una sola vez.
    /// </summary>
    public class RestauracionSector : MonoBehaviour
    {
        public const string Escena = "Carlos_ArtTest";

        [Tooltip("Multiplica el color de cada material: menos rojo y azul, algo más de verde (pajonal y follaje sanos).")]
        public Color matizSano = new Color(0.84f, 1.08f, 0.82f, 1f);
        [Tooltip("Segundos que tarda cada planta en cambiar.")]
        public float duracion = 1.6f;
        [Tooltip("Velocidad (m/s) con que la onda de recuperación se aleja del Guardián.")]
        public float velocidadOnda = 70f;
        [Tooltip("Retraso máximo de la onda: las plantas más lejanas empiezan como mucho a este tiempo.")]
        public float retrasoMax = 1.4f;
        [Tooltip("Espera antes del aviso propio, para no tapar el aviso de «¡Sector restaurado!» (dura 6 s).")]
        public float esperaAviso = 6.5f;

        static readonly int IdColor = Shader.PropertyToID("_BaseColor");
        static readonly string[] Prefijos = { "Ichu", "Quenua", "Decor_Pajonal", "Decor_Arbolito", "Decor_Cojin" };

        /// Una ranura de material de un renderer: su color original, el color sano y cuándo empieza a cambiar.
        struct Ranura { public Renderer r; public int indice; public Color desde, hasta; public float retraso; }

        readonly HashSet<Sector> restaurados = new HashSet<Sector>();
        SectoresZona sectores;
        MaterialPropertyBlock bloque;

        // ------------------------------------------------------------------ arranque (solo Carlos_ArtTest)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Agregar(); }
            Agregar();
        }
        static bool registrado;

        static void Agregar()
        {
            if (SceneManager.GetActiveScene().name != Escena) return;
            var z = SectoresZona.Instancia;
            if (z == null || z.GetComponent<RestauracionSector>() != null) return;
            z.gameObject.AddComponent<RestauracionSector>();
        }

        void Start()
        {
            sectores = GetComponent<SectoresZona>();
            if (sectores == null || sectores.sectores == null || sectores.sectores.Length == 0) { enabled = false; return; }
            bloque = new MaterialPropertyBlock();
            sectores.OnSectorCompleto += AlCompletar;
        }

        void OnDestroy()
        {
            if (sectores != null) sectores.OnSectorCompleto -= AlCompletar;
        }

        void AlCompletar(Sector s)
        {
            if (s == null || !restaurados.Add(s)) return;   // cada sector se restaura una sola vez
            var lista = Recolectar(s, Origen(s));
            if (lista.Count > 0) StartCoroutine(Transicion(lista));
            StartCoroutine(Aviso(s));
        }

        /// La onda nace donde está el Guardián (que acaba de completar el sector); si no hay, en el centro de sus hitos.
        Vector3 Origen(Sector s)
        {
            if (RecorridoHUD.Jugador != null) return RecorridoHUD.Jugador.position;
            Vector3 suma = Vector3.zero; int n = 0;
            foreach (var h in s.hitos) if (h != null) { suma += h.transform.position; n++; }
            return n > 0 ? suma / n : transform.position;
        }

        static bool EsVegetacion(MeshRenderer mr)
        {
            string n = mr.name;
            if (n == "Malla" && mr.transform.parent != null && mr.transform.parent.name.StartsWith("Copa_")) return true;
            foreach (var p in Prefijos) if (n.StartsWith(p)) return true;
            return false;
        }

        /// Vegetación del sector, buscada una sola vez al completarlo. Se busca aquí y no al empezar porque
        /// MovimientoVegetacionPuna separa en Play la copa de cada queñual en un renderer propio; el original
        /// «Quenua» se queda solo con el tronco.
        List<Ranura> Recolectar(Sector s, Vector3 origen)
        {
            var lista = new List<Ranura>();
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!EsVegetacion(mr)) continue;
                var centro = mr.bounds.center;
                if (sectores.SectorEn(centro) != s) continue;   // solo este sector
                var d = centro - origen; d.y = 0f;
                float retraso = Mathf.Min(d.magnitude / Mathf.Max(1f, velocidadOnda), retrasoMax);
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty(IdColor) || m.name.Contains("Corteza")) continue;   // el tronco no cambia
                    var c = m.GetColor(IdColor);
                    lista.Add(new Ranura { r = mr, indice = i, desde = c, hasta = Sano(c), retraso = retraso });
                }
            }
            return lista;
        }

        Color Sano(Color c) => new Color(Mathf.Clamp01(c.r * matizSano.r), Mathf.Clamp01(c.g * matizSano.g), Mathf.Clamp01(c.b * matizSano.b), c.a);

        IEnumerator Transicion(List<Ranura> lista)
        {
            float d = Mathf.Max(0.1f, duracion), fin = retrasoMax + d;
            for (float t = 0f; t < fin; t += Time.deltaTime)
            {
                Aplicar(lista, t, d);
                yield return null;
            }
            Aplicar(lista, float.MaxValue, d);   // queda fijo en el tono sano; no se vuelve a recorrer
        }

        void Aplicar(List<Ranura> lista, float t, float d)
        {
            foreach (var x in lista)
            {
                if (x.r == null) continue;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - x.retraso) / d));
                x.r.GetPropertyBlock(bloque, x.indice);   // conserva lo que otro sistema haya puesto en esa ranura
                bloque.SetColor(IdColor, Color.Lerp(x.desde, x.hasta, k));
                x.r.SetPropertyBlock(bloque, x.indice);
            }
        }

        IEnumerator Aviso(Sector s)
        {
            yield return new WaitForSeconds(esperaAviso);
            if (RecorridoHUD.Instancia != null)
                RecorridoHUD.Instancia.MostrarAviso("Mira alrededor: sin basura, el pajonal del sector " + s.nombre + " ya se ve más vivo.", 4f);
        }
    }
}
