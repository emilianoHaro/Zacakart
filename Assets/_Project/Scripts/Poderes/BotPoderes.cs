using UnityEngine;
using Zacakart.Carrera;
using Zacakart.Carro;

namespace Zacakart.Poderes
{
    /// <summary>
    /// Decide cuándo un bot usa los poderes que recoge de las cajas:
    /// cohete y patrulla si hay alguien adelante, aceite y stop si hay alguien atrás, nitro y escudo al azar.
    /// Con modoPrueba el bot se regala poderes solo (útil para probar reacciones).
    /// </summary>
    [RequireComponent(typeof(InventarioPoderes))]
    public class BotPoderes : MonoBehaviour
    {
        public bool modoPrueba = false;
        public float intervaloMin = 9f;
        public float intervaloMax = 15f;

        InventarioPoderes inv;
        float siguienteDecision;
        float siguienteRegalo;

        void Start()
        {
            inv = GetComponent<InventarioPoderes>();
            siguienteDecision = Time.time + Random.Range(2f, 5f);
            siguienteRegalo = Time.time + Random.Range(intervaloMin, intervaloMax);
        }

        void Update()
        {
            var cr = ControlCarrera.Instancia;
            if (cr != null && !cr.PuedeActuar) return;

            if (modoPrueba && Time.time >= siguienteRegalo)
            {
                siguienteRegalo = Time.time + Random.Range(intervaloMin, intervaloMax);
                inv.Vaciar();
                var todos = (TipoPoder[])System.Enum.GetValues(typeof(TipoPoder));
                inv.Agregar(todos[Random.Range(0, todos.Length)]);
                inv.UsarSeleccionado();
                return;
            }

            if (Time.time < siguienteDecision || inv.Slots.Count == 0) return;
            siguienteDecision = Time.time + 0.7f;

            for (int i = 0; i < inv.Slots.Count; i++)
            {
                if (!Conviene(inv.Slots[i])) continue;
                int guard = 0;
                while (inv.Seleccionado != i && guard++ < 4) inv.Siguiente();
                inv.UsarSeleccionado();
                siguienteDecision = Time.time + Random.Range(1.5f, 4f);
                return;
            }
        }

        bool Conviene(TipoPoder p)
        {
            switch (p)
            {
                case TipoPoder.Nitro: return Random.value < 0.35f;
                case TipoPoder.Escudo: return inv.Slots.Count >= 3 || Random.value < 0.12f || HayCocheCerca(0.2f, 55f, false);
                case TipoPoder.Cohete: return HayCocheCerca(0.5f, 55f, true);
                case TipoPoder.Patrulla: return HayCocheCerca(0.4f, 80f, true);
                case TipoPoder.Aceite: return HayCocheCerca(-0.4f, 28f, false);
                case TipoPoder.Stop: return HayCocheCerca(-0.4f, 28f, false);
            }
            return false;
        }

        // adelante = true: busca un coche delante (dot > umbral); si no, uno detrás (dot < umbral)
        bool HayCocheCerca(float umbral, float distMax, bool adelante)
        {
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            for (int i = 0; i < ControladorCarro.Todos.Count; i++)
            {
                var c = ControladorCarro.Todos[i];
                if (c == null || c.gameObject == gameObject) continue;
                Vector3 d = c.transform.position - transform.position; d.y = 0f;
                float m = d.magnitude;
                if (m > distMax || m < 3f) continue;
                float dot = Vector3.Dot(fwd, d / m);
                if (adelante ? dot > umbral : (umbral > 0f ? dot > umbral : dot < umbral)) return true;
            }
            return false;
        }
    }
}
