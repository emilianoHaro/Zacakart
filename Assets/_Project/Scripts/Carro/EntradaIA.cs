using UnityEngine;
using Zacakart.Pista;

namespace Zacakart.Carro
{
    /// <summary>Conductor automático que sigue los puntos del circuito. Sirve para el coche dummy y, luego, para los bots.</summary>
    [RequireComponent(typeof(ControladorCarro))]
    public class EntradaIA : MonoBehaviour, IEntradaCarro
    {
        public float velocidadObjetivoMax = 15f;
        public float velocidadCurva = 7f;

        public float Acelerar { get; private set; }
        public float Frenar { get; private set; }
        public float Direccion { get; private set; }
        public bool Derrapar { get { return false; } }

        ControladorCarro carro;
        int idx = -1;
        float tiempoAtorado;

        void Awake() { carro = GetComponent<ControladorCarro>(); }

        void Update()
        {
            var circuito = Circuito.Instancia;
            if (circuito == null || circuito.Cantidad == 0) return;
            if (idx < 0) idx = circuito.MasCercano(transform.position);

            Vector3 pos = transform.position;
            Vector3 objetivo = circuito.Punto(idx);
            Vector3 hacia = objetivo - pos; hacia.y = 0f;
            if (hacia.magnitude < 8f)
            {
                idx = circuito.Siguiente(idx);
                objetivo = circuito.Punto(idx);
                hacia = objetivo - pos; hacia.y = 0f;
            }

            float angulo = Vector3.SignedAngle(transform.forward, hacia, Vector3.up);
            Direccion = Mathf.Clamp(angulo / 25f, -1f, 1f);

            // mira el siguiente tramo para frenar antes de las curvas
            Vector3 siguiente = circuito.Punto(idx + 1) - circuito.Punto(idx); siguiente.y = 0f;
            Vector3 actual = circuito.Punto(idx) - pos; actual.y = 0f;
            float curva = Mathf.Abs(Vector3.SignedAngle(actual, siguiente, Vector3.up)) / 90f;
            float objetivoVel = Mathf.Lerp(velocidadObjetivoMax, velocidadCurva, Mathf.Clamp01(Mathf.Max(curva * 1.2f, Mathf.Abs(angulo) / 60f)));

            float v = carro.VelocidadAdelante;
            Acelerar = v < objetivoVel ? 1f : 0f;
            Frenar = v > objetivoVel + 3f ? 0.6f : 0f;
            if (Mathf.Abs(angulo) > 120f) { Acelerar = 0f; Frenar = 0f; }

            // si se atora (pared o choque) lo regresamos al circuito
            bool detenidoPorPoder = carro.Efectos.Congelado || carro.Efectos.GirandoDescontrolado;
            if (Mathf.Abs(v) < 1f && !detenidoPorPoder) tiempoAtorado += Time.deltaTime; else tiempoAtorado = 0f;
            if (tiempoAtorado > 2.5f)
            {
                int i = circuito.MasCercano(pos);
                Vector3 p = circuito.Punto(i); p.y = 0.55f;
                Vector3 dir = circuito.Punto(i + 1) - circuito.Punto(i); dir.y = 0f;
                carro.Colocar(p, Quaternion.LookRotation(dir));
                idx = circuito.Siguiente(i);
                tiempoAtorado = 0f;
            }
        }
    }
}
