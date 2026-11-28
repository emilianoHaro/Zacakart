using UnityEngine;
using Zacakart.Pista;

namespace Zacakart.Carro
{
    /// <summary>
    /// Conductor automático que sigue los puntos del circuito.
    /// Mejoras: carril propio, esquiva coches que van delante, se arrima a los de al lado si es agresivo,
    /// frena antes si es cuidadoso, y si se atora primero da reversa y solo después se reubica.
    /// </summary>
    [RequireComponent(typeof(ControladorCarro))]
    public class EntradaIA : MonoBehaviour, IEntradaCarro
    {
        public float velocidadObjetivoMax = 15f;
        public float velocidadCurva = 7f;
        public float carrilBase;          // metros a la derecha (+) o izquierda (-) de la línea del circuito
        [Range(0f, 1f)] public float agresividad = 0.2f;
        [Range(0f, 1f)] public float cautela = 0.5f;

        public float Acelerar { get; private set; }
        public float Frenar { get; private set; }
        public float Direccion { get; private set; }
        public bool Derrapar { get { return false; } }
        public float Curvatura { get; private set; }   // 0 = recta, 1 = curva cerrada

        ControladorCarro carro;
        int idx = -1;
        float tiempoAtorado, tReversa, dirReversa, desvio;
        int intentosAtorado;

        void Awake() { carro = GetComponent<ControladorCarro>(); }

        void Update()
        {
            var circuito = Circuito.Instancia;
            if (circuito == null || circuito.Cantidad == 0) return;
            float dt = Time.deltaTime;
            if (idx < 0) idx = circuito.MasCercano(transform.position);

            if (tReversa > 0f)
            {
                tReversa -= dt; Acelerar = 0f; Frenar = 1f; Direccion = dirReversa;
                return;
            }

            Vector3 pos = transform.position;
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 objetivo = circuito.Punto(idx);
            Vector3 hacia = objetivo - pos; hacia.y = 0f;
            if (hacia.magnitude < 8f)
            {
                idx = circuito.Siguiente(idx);
                objetivo = circuito.Punto(idx);
                hacia = objetivo - pos; hacia.y = 0f;
            }

            // lado derecho del recorrido en este tramo
            Vector3 tramo = circuito.Punto(idx + 1) - circuito.Punto(idx); tramo.y = 0f;
            Vector3 der = tramo.sqrMagnitude > 0.01f ? new Vector3(tramo.z, 0f, -tramo.x).normalized : transform.right;

            // ---------- otros coches ----------
            float desvioDeseado = carrilBase;
            float factorFreno = 1f;
            for (int i = 0; i < ControladorCarro.Todos.Count; i++)
            {
                var c = ControladorCarro.Todos[i];
                if (c == null || c == carro) continue;
                Vector3 d = c.transform.position - pos; d.y = 0f;
                float m = d.magnitude;
                if (m > 24f || m < 0.1f) continue;
                float adelante = Vector3.Dot(fwd, d / m);
                float lateral = Vector3.Dot(der, d);
                if (adelante < 0.3f)
                {
                    // al lado: el agresivo se arrima para rozar
                    if (agresividad > 0.5f && m < 7f && adelante > -0.5f) desvioDeseado += Mathf.Sign(lateral) * agresividad * 1.6f;
                    continue;
                }
                if (Mathf.Abs(lateral) < 2.7f && m < 10f + cautela * 8f)
                {
                    if (agresividad < 0.65f) desvioDeseado = carrilBase + (lateral >= 0f ? -1f : 1f) * 3.3f;
                    if (m < 6f + cautela * 7f && c.VelocidadAdelante < carro.VelocidadAdelante + 2f)
                        factorFreno = Mathf.Min(factorFreno, 0.5f + 0.35f * (1f - cautela));
                }
            }
            desvio = Mathf.MoveTowards(desvio, Mathf.Clamp(desvioDeseado, -3.6f, 3.6f), 5f * dt);
            objetivo += der * desvio;
            hacia = objetivo - pos; hacia.y = 0f;

            float angulo = Vector3.SignedAngle(transform.forward, hacia, Vector3.up);
            Direccion = Mathf.Clamp(angulo / 25f, -1f, 1f);

            // mira el siguiente tramo para frenar antes de las curvas
            Vector3 actual = circuito.Punto(idx) - pos; actual.y = 0f;
            float curva = Mathf.Abs(Vector3.SignedAngle(actual, tramo, Vector3.up)) / 90f;
            Curvatura = Mathf.Clamp01(Mathf.Max(curva * 1.2f, Mathf.Abs(angulo) / 60f));
            float objetivoVel = Mathf.Lerp(velocidadObjetivoMax, velocidadCurva, Curvatura) * factorFreno;

            float v = carro.VelocidadAdelante;
            Acelerar = v < objetivoVel ? 1f : 0f;
            Frenar = v > objetivoVel + 3f ? 0.6f : 0f;
            if (Mathf.Abs(angulo) > 120f) { Acelerar = 0f; Frenar = 0f; }

            // ---------- atorado: primero reversa, luego reubicar ----------
            bool detenidoPorPoder = carro.Efectos.Congelado || carro.Efectos.GirandoDescontrolado;
            if (carro.Bloqueado || detenidoPorPoder) { tiempoAtorado = 0f; return; }
            if (v > 5f) intentosAtorado = 0;
            if (Mathf.Abs(v) < 1f) tiempoAtorado += dt; else tiempoAtorado = 0f;
            if (tiempoAtorado > 1.3f)
            {
                tiempoAtorado = 0f;
                intentosAtorado++;
                if (intentosAtorado <= 2) { tReversa = 1.0f; dirReversa = angulo >= 0f ? -1f : 1f; }
                else
                {
                    int i = circuito.MasCercano(pos);
                    Vector3 p = circuito.Punto(i); p.y = 0.55f;
                    Vector3 dir = circuito.Punto(i + 1) - circuito.Punto(i); dir.y = 0f;
                    carro.Colocar(p, Quaternion.LookRotation(dir));
                    idx = circuito.Siguiente(i);
                    intentosAtorado = 0;
                }
            }
        }
    }
}
