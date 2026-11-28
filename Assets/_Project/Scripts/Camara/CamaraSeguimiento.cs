using UnityEngine;
using Zacakart.Carro;
using Zacakart.Poderes;

namespace Zacakart.Camara
{
    /// <summary>Cámara en tercera persona detrás del coche: se aleja con la velocidad y el nitro, y tiembla con los golpes.</summary>
    [RequireComponent(typeof(Camera))]
    public class CamaraSeguimiento : MonoBehaviour
    {
        public Transform objetivo;
        public float distancia = 7.5f;
        public float altura = 3.2f;
        public float suavizadoPosicion = 8f;
        public float suavizadoGiro = 5f;
        public float fovBase = 62f;

        Camera cam;
        ControladorCarro carro;
        EfectosCarro efectos;
        Vector3 dirSuave;
        float tiempoSacudida, fuerzaSacudida;
        bool iniciada;

        void Awake() { cam = GetComponent<Camera>(); }

        public void Seguir(Transform nuevo)
        {
            objetivo = nuevo;
            carro = nuevo != null ? nuevo.GetComponent<ControladorCarro>() : null;
            efectos = nuevo != null ? nuevo.GetComponent<EfectosCarro>() : null;
            if (efectos != null) efectos.Golpeado += AlGolpe;
            iniciada = false;
        }

        void Start()
        {
            if (objetivo != null && carro == null) Seguir(objetivo);
        }

        void AlGolpe(TipoGolpe t)
        {
            fuerzaSacudida = t == TipoGolpe.Bache ? 0.25f : 0.6f;
            tiempoSacudida = 0.45f;
        }

        void LateUpdate()
        {
            if (objetivo == null) return;
            float dt = Time.deltaTime;

            Vector3 fwd = objetivo.forward; fwd.y = 0f; fwd.Normalize();
            if (!iniciada || dirSuave == Vector3.zero) dirSuave = fwd;
            dirSuave = Vector3.Slerp(dirSuave, fwd, 1f - Mathf.Exp(-suavizadoGiro * dt)).normalized;

            float vel = carro != null ? carro.VelocidadAdelante : 0f;
            float v01 = carro != null ? Mathf.Clamp01(Mathf.Abs(vel) / carro.velocidadMax) : 0f;
            bool nitro = efectos != null && efectos.EnNitro;

            float dist = distancia + v01 * 1.5f + (nitro ? 1.8f : 0f);
            Vector3 centro = objetivo.position + Vector3.up * 1.2f;
            Vector3 deseada = objetivo.position - dirSuave * dist + Vector3.up * altura;

            // no atravesar edificios
            if (Physics.Linecast(centro, deseada, out RaycastHit h, ~0, QueryTriggerInteraction.Ignore)
                && h.collider.GetComponentInParent<ControladorCarro>() == null)
            {
                deseada = h.point + h.normal * 0.4f;
            }

            transform.position = iniciada
                ? Vector3.Lerp(transform.position, deseada, 1f - Mathf.Exp(-suavizadoPosicion * dt))
                : deseada;

            Vector3 mirar = objetivo.position + Vector3.up * 1.0f + dirSuave * 3f;
            transform.rotation = Quaternion.LookRotation(mirar - transform.position);

            // sacudida
            if (tiempoSacudida > 0f)
            {
                tiempoSacudida -= dt;
                float k = Mathf.Clamp01(tiempoSacudida / 0.45f) * fuerzaSacudida;
                transform.position += new Vector3(
                    (Mathf.PerlinNoise(Time.time * 40f, 0f) - 0.5f) * k,
                    (Mathf.PerlinNoise(0f, Time.time * 40f) - 0.5f) * k, 0f);
            }

            float fovObj = fovBase + 12f * v01 + (nitro ? 12f : 0f);
            cam.fieldOfView = iniciada ? Mathf.Lerp(cam.fieldOfView, fovObj, 1f - Mathf.Exp(-4f * dt)) : fovObj;
            iniciada = true;
        }
    }
}
