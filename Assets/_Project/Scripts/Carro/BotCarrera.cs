using UnityEngine;
using Zacakart.Carrera;

namespace Zacakart.Carro
{
    public enum NivelBot { Facil, Medio, Dificil }

    /// <summary>
    /// Dificultad de un bot de carrera: velocidad máxima y un pequeño "elástico" que ayuda al que va atrás
    /// y frena un poco al que va muy adelante del jugador, para que las carreras estén cerradas.
    /// </summary>
    [RequireComponent(typeof(EntradaIA), typeof(ControladorCarro))]
    public class BotCarrera : MonoBehaviour
    {
        public NivelBot nivel = NivelBot.Medio;
        [Range(0f, 0.15f)] public float fuerzaElastico = 0.08f;

        EntradaIA ia;
        ControladorCarro carro;
        float velIA, escala;
        Corredor yo;

        void Awake()
        {
            ia = GetComponent<EntradaIA>();
            carro = GetComponent<ControladorCarro>();
            switch (nivel)
            {
                case NivelBot.Facil: velIA = 16.5f; escala = 0.78f; break;
                case NivelBot.Dificil: velIA = 20.5f; escala = 0.96f; break;
                default: velIA = 18.5f; escala = 0.88f; break;
            }
            ia.velocidadObjetivoMax = velIA;
            carro.escalaVelocidad = escala;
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
