using System;
using System.IO;
using UnityEngine;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Indicadores de la partida para el GDD y la presentación: residuos recogidos, depositados bien
    /// y mal, % de acierto, errores por categoría, tiempo e índice inicial/final.
    /// Se ven en el HUD con Tab y, al salir de Play, se guardan en un JSON en
    /// <c>Application.persistentDataPath/KPIs/</c> y en la consola.
    /// </summary>
    public class KPIsPartida : MonoBehaviour
    {
        public static KPIsPartida Instancia { get; private set; }

        public bool guardarAlSalir = true;

        public int Recogidos { get; private set; }
        public int Bien { get; private set; }
        public int Mal { get; private set; }
        public int Depositados => Bien + Mal;
        /// <summary>0–100. Es 0 mientras no se haya depositado nada.</summary>
        public float PorcentajeAcierto => Depositados == 0 ? 0f : 100f * Bien / Depositados;
        public float Tiempo => Time.time - inicio;
        public int TotalResiduos { get; private set; }
        public float IndiceInicial { get; private set; }

        // errores por categoría correcta: índice = (int)CategoriaResiduo
        readonly int[] errores = new int[4];
        public int Errores(CategoriaResiduo c) => errores[(int)c];

        float inicio;

        void Awake()
        {
            if (Instancia != null && Instancia != this) { enabled = false; return; }
            Instancia = this;
        }

        void Start()
        {
            inicio = Time.time;
            TotalResiduos = Residuo.Activos.Count;
            IndiceInicial = IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor : 0f;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        public void RegistrarRecogido(TipoResiduo tipo) => Recogidos++;

        public void RegistrarDeposito(TipoResiduo tipo, bool correcto)
        {
            if (correcto) Bien++;
            else
            {
                Mal++;
                if (tipo != null) errores[(int)tipo.categoria]++;
            }
        }

        public static string FormatoTiempo(float seg)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seg));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        [Serializable]
        struct Registro
        {
            public string fecha, escena, tiempo;
            public float segundos;
            public int residuosEnMapa, recogidos, depositadosBien, depositadosMal;
            public float porcentajeAcierto, indiceInicial, indiceFinal;
            public int erroresPlastico, erroresVidrio, erroresMetal, erroresOrganico;
        }

        void OnApplicationQuit()
        {
            if (!guardarAlSalir || Instancia != this) return;
            var r = new Registro
            {
                fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                escena = gameObject.scene.name,
                segundos = Mathf.Round(Tiempo),
                tiempo = FormatoTiempo(Tiempo),
                residuosEnMapa = TotalResiduos,
                recogidos = Recogidos,
                depositadosBien = Bien,
                depositadosMal = Mal,
                porcentajeAcierto = Mathf.Round(PorcentajeAcierto * 10f) / 10f,
                indiceInicial = IndiceInicial,
                indiceFinal = IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor : 0f,
                erroresPlastico = errores[0], erroresVidrio = errores[1], erroresMetal = errores[2], erroresOrganico = errores[3],
            };
            string json = JsonUtility.ToJson(r, true);
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "KPIs");
                Directory.CreateDirectory(dir);
                string ruta = Path.Combine(dir, "kpis_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json");
                File.WriteAllText(ruta, json);
                Debug.Log("[KPIs] Partida guardada en " + ruta + "\n" + json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KPIs] No se pudo guardar el archivo (" + e.Message + ").\n" + json);
            }
        }
    }
}
