using UnityEngine;

namespace Zacakart.Poderes
{
    /// <summary>
    /// Para el coche "dummy" de pruebas: cada cierto tiempo se da un poder y lo usa,
    /// así puedes ver cómo reacciona tu coche (y probar tus propios poderes sobre él).
    /// </summary>
    [RequireComponent(typeof(InventarioPoderes))]
    public class BotPoderes : MonoBehaviour
    {
        public float intervaloMin = 9f;
        public float intervaloMax = 15f;
        public TipoPoder[] posibles = { TipoPoder.Cohete, TipoPoder.Aceite, TipoPoder.Stop, TipoPoder.Patrulla, TipoPoder.Nitro, TipoPoder.Escudo };

        InventarioPoderes inv;
        float siguiente;

        void Start()
        {
            inv = GetComponent<InventarioPoderes>();
            var l = GetComponent<LanzadorPoderes>();
            if (l != null) l.objetivoCualquiera = true;
            siguiente = Time.time + Random.Range(intervaloMin, intervaloMax);
        }

        void Update()
        {
            if (Time.time < siguiente) return;
            siguiente = Time.time + Random.Range(intervaloMin, intervaloMax);
            inv.Vaciar();
            inv.Agregar(posibles[Random.Range(0, posibles.Length)]);
            inv.UsarSeleccionado();
        }
    }
}
