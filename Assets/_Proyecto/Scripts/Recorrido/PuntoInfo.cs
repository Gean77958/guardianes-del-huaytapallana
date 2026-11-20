using UnityEngine;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Hito del recorrido. Cuando el Guardián se acerca muestra una tarjeta corta con un dato verificado
    /// (cifra grande + una línea + fuente) y el hito se apaga.
    /// </summary>
    public class PuntoInfo : MonoBehaviour
    {
        public string titulo;
        public string cifra;
        [TextArea] public string texto;
        public string fuente;
        public Color color = new Color(1f, 0.8f, 0.2f);
        public float radio = 9f;
        public Transform marcador;
        public Material materialVisto;
        public bool descubierto;

        Vector3 base0;

        bool iniciado;
        void Start() { if (!iniciado && marcador != null) base0 = marcador.localPosition; iniciado = true; }

        /// <summary>Lo deja descubierto sin tarjeta ni sonido (partida guardada).</summary>
        public void MarcarDescubierto()
        {
            if (!iniciado) Start();
            descubierto = true;
            if (marcador != null)
            {
                marcador.localPosition = base0 - Vector3.up * 0.6f;
                if (materialVisto != null) foreach (var r in marcador.GetComponentsInChildren<Renderer>()) r.sharedMaterial = materialVisto;
            }
        }

        void Update()
        {
            if (marcador != null)
            {
                marcador.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
                if (!descubierto) marcador.localPosition = base0 + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.25f;
            }
            var j = RecorridoHUD.Jugador;
            if (!descubierto && j != null && (j.position - transform.position).sqrMagnitude < radio * radio)
            {
                descubierto = true;
                if (marcador != null)
                {
                    marcador.localPosition = base0 - Vector3.up * 0.6f;
                    if (materialVisto != null) foreach (var r in marcador.GetComponentsInChildren<Renderer>()) r.sharedMaterial = materialVisto;
                }
                if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.Descubrir(this);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = color;
            Gizmos.DrawWireSphere(transform.position, radio);
        }
    }
}
