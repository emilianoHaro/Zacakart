using UnityEngine;
using Zacakart.Carro;
using Zacakart.Pista;

namespace Zacakart.Poderes
{
    /// <summary>Patrulla que persigue a un coche y, si lo alcanza, lo detiene unos segundos.</summary>
    public class PatrullaPerseguidora : MonoBehaviour
    {
        public float velocidad = 30f;
        public float giroGradosPorSeg = 150f;
        public float vidaMax = 18f;
        public float radioAlcance = 3.4f;

        ControladorCarro dueno, objetivo;
        public ControladorCarro Objetivo { get { return objetivo; } }
        float t;
        Renderer luzRoja, luzAzul;
        Material matRoja, matAzul;

        public void Iniciar(ControladorCarro duenoPatrulla, ControladorCarro objetivoPatrulla, Renderer rojo, Renderer azul)
        {
            dueno = duenoPatrulla; objetivo = objetivoPatrulla; luzRoja = rojo; luzAzul = azul;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;

            // luces intermitentes
            if (luzRoja != null && luzAzul != null)
            {
                bool a = Mathf.Repeat(t * 6f, 1f) > 0.5f;
                luzRoja.enabled = a;
                luzAzul.enabled = !a;
            }

            if (t > vidaMax || objetivo == null)
            {
                FabricaPoderes.CrearDestello(transform.position + Vector3.up, "#cccccc", 3f);
                Destroy(gameObject);
                return;
            }

            Vector3 pos = transform.position;
            Vector3 aObjetivo = objetivo.transform.position - pos; aObjetivo.y = 0f;
            float dist = aObjetivo.magnitude;

            if (dist < radioAlcance)
            {
                objetivo.Efectos.RecibirGolpe(TipoGolpe.Patrulla);
                FabricaPoderes.CrearDestello(transform.position + Vector3.up, "#4a6aff", 4f);
                Destroy(gameObject);
                return;
            }

            Vector3 destino = objetivo.transform.position;
            bool libre = true;
            if (dist > 4f)
            {
                Vector3 o = pos; o.y = 0.9f;
                if (Physics.Raycast(o, aObjetivo.normalized, out RaycastHit h, dist - 2f, ~0, QueryTriggerInteraction.Ignore))
                    libre = h.collider.GetComponentInParent<ControladorCarro>() != null;
            }
            if (!libre && Circuito.Instancia != null) destino = Circuito.Instancia.PuntoAdelante(pos, 2);

            Vector3 deseada = destino - pos; deseada.y = 0f;
            if (deseada.sqrMagnitude > 0.01f)
            {
                Vector3 nueva = Vector3.RotateTowards(transform.forward, deseada.normalized, giroGradosPorSeg * Mathf.Deg2Rad * dt, 0f);
                nueva.y = 0f;
                transform.rotation = Quaternion.LookRotation(nueva);
            }
            // se acerca más rápido si va lejos, para que de verdad alcance
            float v = velocidad * Mathf.Lerp(1f, 1.3f, Mathf.Clamp01(dist / 60f));
            transform.position = pos + transform.forward * (v * dt);
        }
    }
}
