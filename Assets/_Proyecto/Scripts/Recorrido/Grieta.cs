using UnityEngine;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Grieta del glaciar. Si el Guardián pisa dentro de la caja, "cae" y vuelve al último hito descubierto
    /// (o al inicio) con un aviso. No usa físicas: compara la posición del Guardián con la caja local.
    /// </summary>
    public class Grieta : MonoBehaviour
    {
        public Vector3 medioTamano = new Vector3(1.2f, 3f, 8f);
        float espera;

        void Update()
        {
            var j = RecorridoHUD.Jugador;
            if (j == null || Time.time < espera) return;
            var l = transform.InverseTransformPoint(j.position);
            if (Mathf.Abs(l.x) > medioTamano.x || Mathf.Abs(l.z) > medioTamano.z || Mathf.Abs(l.y) > medioTamano.y) return;
            espera = Time.time + 1.5f;
            Guardianes.Audio.GestorAudio.Sfx("grieta_caida", 0.9f, 0f);
            Vector3 destino;
            if (RecorridoHUD.UltimoPunto != null) destino = RecorridoHUD.UltimoPunto.position + RecorridoHUD.UltimoPunto.forward * -2.5f + Vector3.right * 1.5f;
            else { var ini = GameObject.Find("Inicio_Jugador"); destino = ini != null ? ini.transform.position : j.position - j.forward * 6f; }
            var t = Terrain.activeTerrain;
            if (t != null) destino.y = t.SampleHeight(destino) + t.transform.position.y + 0.3f;
            var cc = j.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            j.position = destino;
            if (cc != null) cc.enabled = true;
            if (RecorridoHUD.Instancia != null)
                RecorridoHUD.Instancia.MostrarAviso("¡Caíste en una grieta! En el glaciar hay que seguir los banderines.", 4f);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.4f, 1f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, medioTamano * 2f);
        }
    }
}
