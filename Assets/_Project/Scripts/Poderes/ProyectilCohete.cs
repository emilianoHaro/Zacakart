using UnityEngine;
using Zacakart.Carro;
using Zacakart.Comun;
using Zacakart.Pista;

namespace Zacakart.Poderes
{
    /// <summary>Cohete que persigue al coche de adelante. Si hay un edificio de por medio, sigue la ruta del circuito.</summary>
    public class ProyectilCohete : MonoBehaviour
    {
        public float velocidad = 42f;
        public float giroGradosPorSeg = 200f;
        public float vidaMax = 7f;
        public float radioImpacto = 2.3f;

        ControladorCarro dueno, objetivo;
        public ControladorCarro Objetivo { get { return objetivo; } }
        float t;

        public void Iniciar(ControladorCarro duenoCohete, ControladorCarro objetivoCohete)
        {
            dueno = duenoCohete; objetivo = objetivoCohete;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (t > vidaMax) { Explotar(); return; }

            Vector3 pos = transform.position;
            Vector3 destino = pos + transform.forward * 20f;

            if (objetivo != null)
            {
                Vector3 aObjetivo = objetivo.transform.position - pos; aObjetivo.y = 0f;
                float dist = aObjetivo.magnitude;
                bool libre = true;
                if (dist > 3f)
                {
                    Vector3 o = pos; o.y = 0.9f;
                    if (Physics.Raycast(o, aObjetivo.normalized, out RaycastHit h, dist - 1.5f, ~0, QueryTriggerInteraction.Ignore))
                        libre = h.collider.GetComponentInParent<ControladorCarro>() != null;
                }
                if (libre) destino = objetivo.transform.position;
                else if (Circuito.Instancia != null) destino = Circuito.Instancia.PuntoAdelante(pos, 2);
            }

            Vector3 deseada = destino - pos; deseada.y = 0f;
            if (deseada.sqrMagnitude > 0.01f)
            {
                Vector3 nuevaDir = Vector3.RotateTowards(transform.forward, deseada.normalized, giroGradosPorSeg * Mathf.Deg2Rad * dt, 0f);
                nuevaDir.y = 0f;
                transform.rotation = Quaternion.LookRotation(nuevaDir);
            }

            float paso = velocidad * dt;
            Vector3 origen = pos; origen.y = 0.9f;
            if (Physics.Raycast(origen, transform.forward, out RaycastHit golpe, paso + 0.4f, ~0, QueryTriggerInteraction.Ignore)
                && golpe.collider.GetComponentInParent<ControladorCarro>() == null)
            {
                Explotar();
                return;
            }
            transform.position = pos + transform.forward * paso;

            // ¿le pegó a algún coche?
            for (int i = 0; i < ControladorCarro.Todos.Count; i++)
            {
                var c = ControladorCarro.Todos[i];
                if (c == null) continue;
                if (c == dueno && t < 0.6f) continue;
                Vector3 d = c.transform.position - transform.position; d.y = 0f;
                if (d.magnitude < radioImpacto)
                {
                    c.Efectos.RecibirGolpe(TipoGolpe.Cohete);
                    Explotar();
                    return;
                }
            }
        }

        void Explotar()
        {
            FabricaPoderes.CrearDestello(transform.position, "#ff7a1a", 5f);
            Destroy(gameObject);
        }
    }
}
