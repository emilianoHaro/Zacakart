using UnityEngine;
using Zacakart.Carrera;
using Zacakart.Carro;

namespace Zacakart.Poderes
{
    /// <summary>
    /// Decide cuándo un bot usa sus poderes según su personalidad:
    /// Cohete/Patrulla con un rival al frente y alineado, Aceite/Stop con un rival pegado atrás, Escudo cuando viene un
    /// cohete o una patrulla hacia él (o si tiene los espacios llenos) y Nitro en las rectas.
    /// El agresivo usa todo rápido, el cuidadoso guarda y reacciona, el astuto espera el mejor momento.
    /// </summary>
    [RequireComponent(typeof(InventarioPoderes))]
    public class BotPoderes : MonoBehaviour
    {
        public bool modoPrueba = false;
        public float intervaloMin = 9f;
        public float intervaloMax = 15f;

        InventarioPoderes inv;
        ControladorCarro carro;
        EntradaIA ia;
        BotCarrera bot;
        float siguienteDecision, siguienteRegalo, siguienteAmenaza;
        bool amenazado;

        void Start()
        {
            inv = GetComponent<InventarioPoderes>();
            carro = GetComponent<ControladorCarro>();
            ia = GetComponent<EntradaIA>();
            bot = GetComponent<BotCarrera>();
            siguienteDecision = Time.time + Random.Range(2f, 5f);
            siguienteRegalo = Time.time + Random.Range(intervaloMin, intervaloMax);
        }

        Personalidad Pers { get { return bot != null ? bot.PersonalidadEfectiva : Personalidad.Equilibrado; } }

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

            if (Time.time >= siguienteAmenaza) { siguienteAmenaza = Time.time + 0.3f; amenazado = HayAmenaza(); }
            if (Time.time < siguienteDecision || inv.Slots.Count == 0) return;
            siguienteDecision = Time.time + (Pers == Personalidad.Agresivo ? 0.4f : 0.7f);

            for (int i = 0; i < inv.Slots.Count; i++)
            {
                if (!Conviene(inv.Slots[i])) continue;
                int guard = 0;
                while (inv.Seleccionado != i && guard++ < 4) inv.Siguiente();
                inv.UsarSeleccionado();
                siguienteDecision = Time.time + Random.Range(1.2f, 3.2f);
                return;
            }
        }

        bool Conviene(TipoPoder p)
        {
            var pers = Pers;
            bool lleno = inv.Slots.Count >= InventarioPoderes.Max;
            switch (p)
            {
                case TipoPoder.Nitro:
                    {
                        bool recta = ia == null || ia.Curvatura < 0.25f;
                        float prob = pers == Personalidad.Astuto ? 0.9f : (pers == Personalidad.Cuidadoso ? 0.3f : 0.55f);
                        return (recta && carro.VelocidadAdelante > 10f && Random.value < prob) || (lleno && recta);
                    }
                case TipoPoder.Escudo:
                    return amenazado || (lleno && Random.value < 0.5f) || (pers == Personalidad.Cuidadoso && HayCocheCerca(0.2f, 25f, false) && Random.value < 0.3f);
                case TipoPoder.Cohete:
                    {
                        float min = pers == Personalidad.Astuto ? 0.9f : (pers == Personalidad.Agresivo ? 0.55f : 0.75f);
                        return HayCocheAlineado(min, 14f, 60f) || (lleno && HayCocheAlineado(0.5f, 8f, 70f));
                    }
                case TipoPoder.Patrulla:
                    return HayCocheCerca(0.2f, 90f, true) || lleno;
                case TipoPoder.Aceite:
                case TipoPoder.Stop:
                    {
                        float dist = pers == Personalidad.Agresivo ? 30f : 22f;
                        return HayCocheAtras(dist) || (lleno && HayCocheAtras(40f));
                    }
            }
            return false;
        }

        // un cohete o una patrulla enemigos que me persiguen y están cerca
        bool HayAmenaza()
        {
            foreach (var r in FindObjectsByType<ProyectilCohete>(FindObjectsSortMode.None))
                if (r.Objetivo == carro && (r.transform.position - transform.position).sqrMagnitude < 28f * 28f) return true;
            foreach (var pt in FindObjectsByType<PatrullaPerseguidora>(FindObjectsSortMode.None))
                if (pt.Objetivo == carro && (pt.transform.position - transform.position).sqrMagnitude < 24f * 24f) return true;
            return false;
        }

        bool HayCocheAlineado(float umbral, float distMin, float distMax)
        {
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            for (int i = 0; i < ControladorCarro.Todos.Count; i++)
            {
                var c = ControladorCarro.Todos[i];
                if (c == null || c.gameObject == gameObject) continue;
                Vector3 d = c.transform.position - transform.position; d.y = 0f;
                float m = d.magnitude;
                if (m < distMin || m > distMax) continue;
                if (Vector3.Dot(fwd, d / m) > umbral) return true;
            }
            return false;
        }

        bool HayCocheAtras(float distMax)
        {
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            for (int i = 0; i < ControladorCarro.Todos.Count; i++)
            {
                var c = ControladorCarro.Todos[i];
                if (c == null || c.gameObject == gameObject) continue;
                Vector3 d = c.transform.position - transform.position; d.y = 0f;
                float m = d.magnitude;
                if (m < 4f || m > distMax) continue;
                if (Vector3.Dot(fwd, d / m) < -0.6f) return true;
            }
            return false;
        }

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
                if (adelante ? dot > umbral : dot > umbral) return true;
            }
            return false;
        }
    }
}
