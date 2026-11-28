using UnityEngine;

namespace Zacakart.Vehiculos
{
    /// <summary>
    /// Se pone en la raíz de un prefab dentro de Assets/_Project/Resources/Vehiculos/.
    /// El menú "Zacakart/Importar vehículos (FBX)" lo crea solo a partir de cada FBX de Assets/_Project/Vehiculos/.
    /// Todo se puede editar en el Inspector: el catálogo y el garaje lo leen tal cual.
    /// </summary>
    public class DatosVehiculo : MonoBehaviour
    {
        public string nombre = "Vehículo";
        [TextArea] public string descripcion = "";
        [Tooltip("Color con el que sale en el minimapa")]
        public Color colorMapa = new Color(0.8f, 0.8f, 0.8f);

        [Header("Estadísticas (1 = igual al coche base)")]
        [Range(0.7f, 1.3f)] public float velocidad = 1f;
        [Range(0.7f, 1.3f)] public float aceleracion = 1f;
        [Range(0.7f, 1.3f)] public float manejo = 1f;
        [Range(0.7f, 1.3f)] public float agarre = 1f;

        [Header("Ajuste del modelo")]
        [Tooltip("Largo final del coche en metros (el modelo se escala solo a este largo)")]
        public float largo = 4.1f;
        [Tooltip("Giro extra en Y si el frente del modelo no mira a +Z (prueba 90, 180 o 270)")]
        public float rotacionY = 0f;
        [Tooltip("Sube o baja el modelo (metros) si las llantas flotan o se hunden")]
        public float alturaExtra = 0f;
    }
}
