using UnityEngine;

namespace Zacakart.Carro
{
    /// <summary>
    /// Conductor para los modos sin circuito (Destructor, Papa caliente, Monedas): va hacia un destino (o huye de él),
    /// esquiva paredes con rayos y se mete en reversa si se atora.
    /// </summary>
    [RequireComponent(typeof(ControladorCarro))]
    public class EntradaCaza : MonoBehaviour, IEntradaCarro
    {
        public bool tieneDestino;
        public Vector3 destino;
        public bool huir;
        public float velObjetivo = 17f;

        public float Acelerar { get; private set; }
        public float Frenar { get; private set; }
        public float Direccion { get; private set; }
        public bool Derrapar { get { return false; } }

        ControladorCarro carro;
        float tAtorado, tReversa, dirReversa = 1f;

        void Awake() { carro = GetComponent<ControladorCarro>(); }

        bool Obstaculo(Vector3 origen, Vector3 dir, float largo)
        {
            RaycastHit h;
            if (!Physics.Raycast(origen, dir, out h, largo, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (h.rigidbody != null) return false;                   // otros coches no cuentan (se les puede chocar)
            if (h.collider.transform.IsChildOf(transform)) return false;
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (carro.Bloqueado || !tieneDestino) { Acelerar = 0f; Frenar = carro.Bloqueado ? 0f : 0.3f; Direccion = 0f; return; }

            if (tReversa > 0f)
            {
                tReversa -= dt; Acelerar = 0f; Frenar = 1f; Direccion = dirReversa;
                return;
            }

            Vector3 pos = transform.position, fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 hacia = destino - pos; hacia.y = 0f;
            if (huir) hacia = -hacia;
            Vector3 deseada = hacia.sqrMagnitude < 0.01f ? fwd : hacia.normalized;

            Vector3 o = pos + Vector3.up * 0.7f;
            if (Obstaculo(o, fwd, 9f))
            {
                bool izq = Obstaculo(o, Quaternion.Euler(0f, -40f, 0f) * fwd, 9f);
                bool der = Obstaculo(o, Quaternion.Euler(0f, 40f, 0f) * fwd, 9f);
                if (!izq && der) deseada = Quaternion.Euler(0f, -60f, 0f) * fwd;
                else if (izq && !der) deseada = Quaternion.Euler(0f, 60f, 0f) * fwd;
                else if (!izq && !der) deseada = Quaternion.Euler(0f, Vector3.SignedAngle(fwd, deseada, Vector3.up) >= 0f ? 60f : -60f, 0f) * fwd;
            }

            float ang = Vector3.SignedAngle(fwd, deseada, Vector3.up);
            Direccion = Mathf.Clamp(ang / 30f, -1f, 1f);
            float v = carro.VelocidadAdelante;
            float obj = velObjetivo;
            if (Mathf.Abs(ang) > 75f) obj = 9f;
            Acelerar = v < obj ? 1f : 0f;
            Frenar = v > obj + 4f ? 0.6f : 0f;

            bool detenido = carro.Efectos != null && (carro.Efectos.Congelado || carro.Efectos.GirandoDescontrolado);
            if (Mathf.Abs(v) < 1.2f && !detenido) tAtorado += dt; else tAtorado = 0f;
            if (tAtorado > 0.8f)
            {
                tAtorado = 0f; tReversa = 1.1f;
                dirReversa = Random.value < 0.5f ? -1f : 1f;
            }
        }
    }
}
