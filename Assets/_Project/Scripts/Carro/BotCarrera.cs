using UnityEngine;
using Zacakart.Carrera;

namespace Zacakart.Carro
{
    public enum NivelBot { Facil, Medio, Dificil }
    public enum Personalidad { Auto, Equilibrado, Agresivo, Cuidadoso, Astuto }

    /// <summary>
    /// Dificultad y personalidad de un bot de carrera. La dificultad (elegida en el menú o propia del bot) fija la
    /// velocidad; el "elástico" ayuda al que va atrás y frena un poco al que va muy adelante del jugador.
    /// </summary>
    [RequireComponent(typeof(EntradaIA), typeof(ControladorCarro))]
    public class BotCarrera : MonoBehaviour
    {
        public NivelBot nivel = NivelBot.Medio;
        public Personalidad personalidad = Personalidad.Auto;
        [Range(0f, 0.15f)] public float fuerzaElastico = 0.08f;

        public NivelBot NivelEfectivo { get; private set; }
        public Personalidad PersonalidadEfectiva { get; private set; }

        EntradaIA ia;
        ControladorCarro carro;
        float velIA, escala;
        Corredor yo;

        void Awake()
        {
            ia = GetComponent<EntradaIA>();
            carro = GetComponent<ControladorCarro>();
            NivelEfectivo = ConfigPartida.NivelPara(nivel);
            PersonalidadEfectiva = personalidad != Personalidad.Auto ? personalidad : PorNombre(name);
            switch (NivelEfectivo)
            {
                case NivelBot.Facil: velIA = 16.5f; escala = 0.78f; break;
                case NivelBot.Dificil: velIA = 20.5f; escala = 0.96f; break;
                default: velIA = 18.5f; escala = 0.88f; break;
            }
            ia.velocidadObjetivoMax = velIA;
            carro.escalaVelocidad = escala;

            var rnd = new System.Random(name.GetHashCode());
            ia.carrilBase = ((float)rnd.NextDouble() - 0.5f) * 3f;
            switch (PersonalidadEfectiva)
            {
                case Personalidad.Agresivo: ia.agresividad = 0.85f; ia.cautela = 0.15f; break;
                case Personalidad.Cuidadoso: ia.agresividad = 0f; ia.cautela = 0.95f; break;
                case Personalidad.Astuto: ia.agresividad = 0.35f; ia.cautela = 0.6f; break;
                default: ia.agresividad = 0.25f; ia.cautela = 0.5f; break;
            }
        }

        static Personalidad PorNombre(string n)
        {
            if (n.Contains("Beto") || n.Contains("Mari")) return Personalidad.Agresivo;
            if (n.Contains("Lupita")) return Personalidad.Cuidadoso;
            if (n.Contains("Toño") || n.Contains("Toño")) return Personalidad.Astuto;
            return Personalidad.Equilibrado;
        }

        void Update()
        {
            var cr = ControlCarrera.Instancia;
            if (cr == null || cr.Jugador == null) return;
            if (yo == null) yo = cr.Buscar(carro);
            if (yo == null || yo.termino) return;
            // diferencia en pasos de circuito (≈6 m cada uno): positivo = voy adelante del jugador
            float dif = yo.Progreso - cr.Jugador.Progreso;
            float k = Mathf.Clamp(-dif / 15f, -1f, 1f) * fuerzaElastico;
            carro.escalaVelocidad = escala * (1f + k);
            ia.velocidadObjetivoMax = velIA * (1f + k);
        }
    }
}
