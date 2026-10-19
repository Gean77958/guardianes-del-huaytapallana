using System.Collections.Generic;
using UnityEngine;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Causa → consecuencia: según el índice de salud, el agua de la laguna pasa de turbia/verdosa a
    /// clara y el bofedal de pardo a verde. Busca los objetos por nombre al empezar y los tiñe con
    /// MaterialPropertyBlock: los materiales de Jhovani (Laguna_Agua) no se modifican.
    /// </summary>
    public class EfectoBofedal : MonoBehaviour
    {
        [Header("Objetos (se buscan por nombre)")]
        public string raizPuna = "=== PUNA (generado) ===";
        public string nombreLaguna = "Laguna";
        public string nombreBofedal = "Bofedal_Champas";

        [Header("Agua: índice 0 → 100")]
        public Color aguaTurbia = new Color(0.24f, 0.27f, 0.13f);
        public Color aguaClara = new Color(0.06f, 0.30f, 0.42f);
        [Range(0f, 1f)] public float lisuraTurbia = 0.55f;
        [Range(0f, 1f)] public float lisuraClara = 0.93f;

        [Header("Bofedal: índice 0 → 100")]
        public Color bofedalPardo = new Color(0.40f, 0.31f, 0.18f);
        public Color bofedalVerde = new Color(0.20f, 0.44f, 0.15f);

        [Tooltip("Rapidez de la transición (fracción del rango por segundo).")]
        public float velocidad = 0.25f;

        static readonly int IdColor = Shader.PropertyToID("_BaseColor");
        static readonly int IdLisura = Shader.PropertyToID("_Smoothness");

        readonly List<Renderer> agua = new List<Renderer>();
        readonly List<Renderer> bofedal = new List<Renderer>();
        MaterialPropertyBlock bloque;
        float mostrado = -1f;

        void Start()
        {
            bloque = new MaterialPropertyBlock();
            Recolectar(BuscarLaguna(), agua, nombreLaguna);
            Recolectar(BuscarBofedal(), bofedal, nombreBofedal);
            if (IndiceSalud.Instancia != null) Aplicar(mostrado = IndiceSalud.Instancia.Normalizado);
        }

        Transform BuscarLaguna()
        {
            var puna = GameObject.Find(raizPuna);
            var t = puna != null ? puna.transform.Find(nombreLaguna) : null;
            if (t == null) { var go = GameObject.Find(nombreLaguna); t = go != null ? go.transform : null; }
            return t;
        }

        Transform BuscarBofedal()
        {
            var t = transform.parent != null ? transform.parent.Find(nombreBofedal) : null;
            if (t == null) { var go = GameObject.Find(nombreBofedal); t = go != null ? go.transform : null; }
            return t;
        }

        static void Recolectar(Transform t, List<Renderer> lista, string nombre)
        {
            if (t == null) { Debug.LogWarning("[EfectoBofedal] No se encontró '" + nombre + "' en la escena."); return; }
            lista.AddRange(t.GetComponentsInChildren<Renderer>());
        }

        void Update()
        {
            var indice = IndiceSalud.Instancia;
            if (indice == null) return;
            float objetivo = indice.Normalizado;
            if (Mathf.Approximately(mostrado, objetivo)) return;
            mostrado = mostrado < 0f ? objetivo : Mathf.MoveTowards(mostrado, objetivo, velocidad * Time.deltaTime);
            Aplicar(mostrado);
        }

        void Aplicar(float t)
        {
            foreach (var r in agua) Pintar(r, Color.Lerp(aguaTurbia, aguaClara, t), Mathf.Lerp(lisuraTurbia, lisuraClara, t), true);
            foreach (var r in bofedal) Pintar(r, Color.Lerp(bofedalPardo, bofedalVerde, t), 0f, false);
        }

        void Pintar(Renderer r, Color c, float lisura, bool conLisura)
        {
            if (r == null) return;
            r.GetPropertyBlock(bloque);
            bloque.SetColor(IdColor, c);
            if (conLisura) bloque.SetFloat(IdLisura, lisura);
            r.SetPropertyBlock(bloque);
        }

        void OnDisable()
        {
            // deja los objetos como estaban
            foreach (var r in agua) if (r != null) r.SetPropertyBlock(null);
            foreach (var r in bofedal) if (r != null) r.SetPropertyBlock(null);
            mostrado = -1f;
        }
    }
}
