using System.Collections.Generic;
using UnityEngine;
using Guardianes.Recorrido;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Punto de acopio intermedio: un grupo de contenedores (los mismos cuatro del inicio) que se ve desde el
    /// principio pero está cerrado hasta descubrir su hito. Al descubrirlo se abre: sus contenedores reciben
    /// residuos y cambian los adornos (cinta y bandera roja → bandera verde).
    /// Solo lee <see cref="PuntoInfo.descubierto"/>; no cambia nada del recorrido.
    /// </summary>
    public class EstacionAcopio : MonoBehaviour
    {
        public static readonly List<EstacionAcopio> Todas = new List<EstacionAcopio>();

        [Tooltip("Nombre corto para el HUD, p. ej. «Acopio de la Apacheta».")]
        public string nombre = "Acopio";
        [Tooltip("Hito que hay que descubrir para abrir el acopio. Vacío = abierto desde el inicio.")]
        public PuntoInfo hito;
        [Tooltip("Objetos que solo se ven mientras está cerrado (cinta, bandera roja).")]
        public GameObject[] soloCerrado;
        [Tooltip("Objetos que solo se ven cuando está abierto (bandera verde).")]
        public GameObject[] soloAbierto;

        public bool Activa { get; private set; }
        Contenedor[] contenedores;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => Todas.Clear();

        void Awake()
        {
            contenedores = GetComponentsInChildren<Contenedor>(true);
            Aplicar(hito == null || hito.descubierto, false);
        }

        void OnEnable() { if (!Todas.Contains(this)) Todas.Add(this); }
        void OnDisable() => Todas.Remove(this);

        void Update()
        {
            if (!Activa && hito != null && hito.descubierto) Aplicar(true, true);
        }

        void Aplicar(bool abierta, bool avisar)
        {
            Activa = abierta;
            foreach (var c in contenedores) if (c != null) c.activo = abierta;
            if (soloCerrado != null) foreach (var g in soloCerrado) if (g != null) g.SetActive(!abierta);
            if (soloAbierto != null) foreach (var g in soloAbierto) if (g != null) g.SetActive(abierta);
            if (!avisar) return;
            if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso(nombre + " habilitado: ya puedes dejar aquí tus residuos.", 4f);
            Guardianes.Audio.GestorAudio.Sfx("aviso", 0.7f, 0f);
        }

        /// <summary>Texto para el HUD cuando el jugador intenta usarlo cerrado.</summary>
        public string MotivoCerrado => hito != null && !string.IsNullOrEmpty(hito.titulo)
            ? nombre + " cerrado: descubre «" + hito.titulo + "» para abrirlo"
            : nombre + " cerrado";
    }
}
