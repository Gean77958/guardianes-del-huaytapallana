using UnityEngine;

namespace Guardianes.Mecanicas
{
    public enum CategoriaResiduo { Plastico, Vidrio, Metal, Organico }

    /// <summary>
    /// Tipo de residuo (dato editable en Assets/_Proyecto/Datos/Residuos/).
    /// El menú "★ Armar residuos e índice de salud" crea los 6 tipos base y nunca borra un
    /// "dato educativo" ya escrito.
    /// </summary>
    [CreateAssetMenu(menuName = "Guardianes/Tipo de residuo", fileName = "Residuo_Nuevo")]
    public class TipoResiduo : ScriptableObject
    {
        public const string DatoPendiente = "[COMPLETAR CON DATO Y FUENTE DEL GDD]";

        public string nombre;
        public CategoriaResiduo categoria;
        public GameObject prefab;
        [TextArea(3, 8)] public string datoEducativo = DatoPendiente;

        public bool DatoCompleto => !string.IsNullOrWhiteSpace(datoEducativo) && datoEducativo.Trim() != DatoPendiente;
    }

    /// <summary>
    /// Nombres, colores de contenedor y explicación corta de cada categoría.
    /// Colores según la NTP 900.058-2019 (Gestión de residuos – código de colores):
    /// plástico blanco, vidrio plomo, metal amarillo, orgánico marrón.
    /// VERIFICAR estos colores en el texto oficial de la norma antes de la entrega.
    /// </summary>
    public static class Categorias
    {
        public static string Nombre(CategoriaResiduo c)
        {
            switch (c)
            {
                case CategoriaResiduo.Plastico: return "Plástico";
                case CategoriaResiduo.Vidrio: return "Vidrio";
                case CategoriaResiduo.Metal: return "Metal";
                default: return "Orgánico";
            }
        }

        public static string NombreColor(CategoriaResiduo c)
        {
            switch (c)
            {
                case CategoriaResiduo.Plastico: return "blanco";
                case CategoriaResiduo.Vidrio: return "plomo";
                case CategoriaResiduo.Metal: return "amarillo";
                default: return "marrón";
            }
        }

        // Tonos aproximados para el juego; VERIFICAR en la NTP 900.058-2019.
        public static Color ColorContenedor(CategoriaResiduo c)
        {
            switch (c)
            {
                case CategoriaResiduo.Plastico: return new Color(0.93f, 0.93f, 0.91f); // blanco
                case CategoriaResiduo.Vidrio: return new Color(0.48f, 0.50f, 0.52f);   // plomo
                case CategoriaResiduo.Metal: return new Color(0.95f, 0.78f, 0.10f);    // amarillo
                default: return new Color(0.45f, 0.29f, 0.15f);                        // marrón
            }
        }

        /// <summary>Por qué va en ese contenedor (sin cifras: los datos van en "dato educativo").</summary>
        public static string Porque(CategoriaResiduo c)
        {
            switch (c)
            {
                case CategoriaResiduo.Plastico:
                    return "Es un envase de plástico: separado y limpio puede reciclarse; mezclado con otros residuos se pierde.";
                case CategoriaResiduo.Vidrio:
                    return "El vidrio se recicla aparte: mezclado se rompe, ensucia los otros residuos y ya no se aprovecha.";
                case CategoriaResiduo.Metal:
                    return "Es metal: las latas se juntan aparte para poder fundirlas y reciclarlas.";
                default:
                    return "Son restos de comida o de plantas: se descomponen y sirven para compost; mezclados ensucian lo reciclable.";
            }
        }
    }
}
