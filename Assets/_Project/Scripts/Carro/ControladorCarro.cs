using System.Collections.Generic;
using UnityEngine;

namespace Zacakart.Carro
{
    /// <summary>
    /// Coche arcade tipo Mario Kart: acelera, frena/reversa, gira, derrapa con mini-turbo.
    /// Usa un Rigidbody (sin WheelColliders). Pensado para pista plana de calles.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ControladorCarro : MonoBehaviour
    {
        public static readonly List<ControladorCarro> Todos = new List<ControladorCarro>();

        [Header("Velocidad")]
        public float velocidadMax = 22f;        // m/s (~80 km/h)
        public float velocidadReversa = 8f;
        public float aceleracion = 14f;
        public float frenado = 30f;
        public float resistencia = 0.35f;
        [Tooltip("1 = normal. Los bots usan menos para ser más lentos.")]
        public float escalaVelocidad = 1f;

        [Header("Agarre y giro")]
        public float agarre = 9f;
        public float agarreDerrape = 2.2f;
        public float giroMax = 105f;            // grados por segundo
        public float gravedadExtra = 12f;

        [Header("Derrape")]
        public float velMinDerrape = 7f;
        public float tiempoMini1 = 0.45f;
        public float tiempoMini2 = 1.0f;

        [Header("Visual (los asigna la fábrica)")]
        public Transform carroceria;
        public Transform[] pivotesDireccion;
        public Transform[] giroRuedas;
        public float radioRueda = 0.33f;

        public bool EnSuelo { get; private set; }
        public float VelocidadAdelante { get; private set; }
        public bool Derrapando { get; private set; }
        public float CargaDerrape { get; private set; }
        public int NivelMini { get { return CargaDerrape >= tiempoMini2 ? 2 : (CargaDerrape >= tiempoMini1 ? 1 : 0); } }
        public EfectosCarro Efectos { get; private set; }
        public IEntradaCarro Entrada { get; set; }
        /// <summary>La carrera lo activa en la cuenta regresiva: el coche ignora al conductor.</summary>
        public bool Bloqueado { get; set; }
        /// <summary>Si la carrera lo define, el coche reaparece donde diga (en vez de en la salida).</summary>
        public System.Action AlReaparecer;
        public event System.Action<int> MiniTurboLogrado;
        public event System.Action<ControladorCarro, float> Choque; // otro coche, velocidad relativa

        Rigidbody rb;
        float dirDerrape;
        float entradaDir, entradaAcc, entradaFre;
        float giroRueda, dirVisual;
        Vector3 posInicio; Quaternion rotInicio;
        Quaternion rotVisual = Quaternion.identity;

        static readonly Vector3[] puntosSuelo =
        {
            Vector3.zero,
            new Vector3(0.8f, 0f, 1.6f), new Vector3(-0.8f, 0f, 1.6f),
            new Vector3(0.8f, 0f, -1.6f), new Vector3(-0.8f, 0f, -1.6f)
        };

        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            Efectos = GetComponent<EfectosCarro>();
            rb.mass = 1000f;
            rb.linearDamping = 0.02f;
            rb.angularDamping = 3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.centerOfMass = new Vector3(0f, -0.3f, 0f);

            var col = GetComponent<Collider>();
            if (col != null)
            {
                var mat = new PhysicsMaterial("ZkCoche")
                {
                    dynamicFriction = 0f,
                    staticFriction = 0f,
                    bounciness = 0.05f,
                    frictionCombine = PhysicsMaterialCombine.Minimum,
                    bounceCombine = PhysicsMaterialCombine.Minimum
                };
                col.sharedMaterial = mat;
            }
        }

        void Start()
        {
            if (Entrada == null) Entrada = GetComponent<IEntradaCarro>();
            posInicio = transform.position;
            rotInicio = transform.rotation;
        }

        bool DetectarSuelo()
        {
            for (int i = 0; i < puntosSuelo.Length; i++)
            {
                Vector3 o = transform.TransformPoint(puntosSuelo[i]);
                if (Physics.Raycast(o, Vector3.down, out RaycastHit hit, 0.72f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.attachedRigidbody == rb) continue;
                    return true;
                }
            }
            return false;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            EnSuelo = DetectarSuelo();

            Vector3 vel = rb.linearVelocity;
            Vector3 fwd = transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            float vF = Vector3.Dot(vel, fwd);
            float vL = Vector3.Dot(vel, right);
            VelocidadAdelante = vF;

            float acc = 0f, fre = 0f, dir = 0f;
            bool der = false;
            if (Entrada != null && !Efectos.ControlBloqueado && !Bloqueado)
            {
                acc = Mathf.Clamp01(Entrada.Acelerar);
                fre = Mathf.Clamp01(Entrada.Frenar);
                dir = Mathf.Clamp(Entrada.Direccion, -1f, 1f);
                der = Entrada.Derrapar;
            }
            entradaAcc = acc; entradaFre = fre; entradaDir = dir;

            float vMax = velocidadMax * escalaVelocidad * Efectos.MultVelocidadMax;
            float acel = aceleracion * Efectos.MultAceleracion;

            // ---------- longitudinal ----------
            if (EnSuelo)
            {
                float a = 0f;
                if (Efectos.Congelado)
                {
                    a = -Mathf.Clamp(vF / dt, -frenado * 2f, frenado * 2f);
                }
                else
                {
                    if (acc > 0.01f && fre < 0.01f)
                    {
                        if (vF < -0.5f) a = frenado * acc;
                        else a = acel * acc * (1f - Mathf.Pow(Mathf.Clamp01(vF / vMax), 2f));
                    }
                    else if (fre > 0.01f)
                    {
                        if (vF > 0.5f) a = -frenado * fre;
                        else a = -acel * 0.7f * fre * (1f - Mathf.Pow(Mathf.Clamp01(-vF / velocidadReversa), 2f));
                    }
                    else
                    {
                        float resist = -(vF * resistencia + Mathf.Sign(vF) * 0.5f);
                        float tope = Mathf.Abs(vF) / dt;
                        a = Mathf.Clamp(resist, -tope, tope);
                    }
                    if (vF > vMax) a -= (vF - vMax) * 3f;
                }
                rb.AddForce(fwd * a, ForceMode.Acceleration);

                // ---------- agarre lateral ----------
                float g = (Derrapando ? agarreDerrape : agarre) * Efectos.MultAgarre;
                g = Mathf.Min(g, 0.9f / dt);
                rb.AddForce(-right * vL * g, ForceMode.Acceleration);
            }
            rb.AddForce(Vector3.down * gravedadExtra, ForceMode.Acceleration);

            // ---------- derrape ----------
            if (!Derrapando)
            {
                if (der && EnSuelo && vF > velMinDerrape && Mathf.Abs(dir) > 0.2f)
                {
                    Derrapando = true;
                    dirDerrape = Mathf.Sign(dir);
                    CargaDerrape = 0f;
                }
            }
            else
            {
                if (!der || vF < velMinDerrape * 0.6f || !EnSuelo || Efectos.ControlBloqueado)
                {
                    TerminarDerrape(true);
                }
                else
                {
                    CargaDerrape += dt * (1.3f + 0.8f * Mathf.Max(0f, dir * dirDerrape));
                }
            }

            // ---------- giro ----------
            float steer = dir;
            if (Derrapando) steer = dirDerrape * Mathf.Lerp(0.7f, 1.5f, (dir * dirDerrape + 1f) * 0.5f);
            float factorVel = Mathf.Clamp01(Mathf.Abs(vF) / 5f);
            float reduccionAlta = Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(Mathf.Abs(vF) / velocidadMax));
            float signo = vF >= -0.5f ? 1f : -1f;
            float yawGrados = steer * giroMax * factorVel * reduccionAlta * signo * (Derrapando ? 1.3f : 1f);
            if (Efectos.GirandoDescontrolado) yawGrados = Efectos.VelGiroDescontrolado;
            if (Efectos.Congelado) yawGrados = 0f;

            Vector3 av = rb.angularVelocity;
            float objetivo = yawGrados * Mathf.Deg2Rad;
            av.y = Mathf.Lerp(av.y, objetivo, 1f - Mathf.Exp(-10f * dt));
            rb.angularVelocity = av;

            // por si se cae del mapa
            if (transform.position.y < -8f) ReiniciarEnInicio();
        }

        void TerminarDerrape(bool darTurbo)
        {
            if (!Derrapando) return;
            if (darTurbo)
            {
                int n = NivelMini;
                if (n == 1) Efectos.AplicarTurbo(0.8f, 1.25f, 2.2f);
                else if (n == 2) Efectos.AplicarTurbo(1.5f, 1.4f, 2.6f);
                if (n > 0 && MiniTurboLogrado != null) MiniTurboLogrado(n);
            }
            Derrapando = false;
            CargaDerrape = 0f;
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.relativeVelocity.magnitude > 6f) TerminarDerrape(false);
            if (Choque != null && c.rigidbody != null)
            {
                var otro = c.rigidbody.GetComponent<ControladorCarro>();
                if (otro != null) Choque(otro, c.relativeVelocity.magnitude);
            }
        }

        void OnCollisionStay(Collision c)
        {
            // al rozar una pared se pierde un poco de velocidad
            if (c.rigidbody == null)
            {
                var v = rb.linearVelocity;
                v.x *= 0.985f; v.z *= 0.985f;
                rb.linearVelocity = v;
            }
        }

        public void Colocar(Vector3 pos, Quaternion rot)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(pos, rot);
            rb.position = pos; rb.rotation = rot;
            Derrapando = false; CargaDerrape = 0f;
            if (Efectos != null) Efectos.LimpiarTodo();
        }

        public void ReiniciarEnInicio()
        {
            if (AlReaparecer != null) AlReaparecer(); else Colocar(posInicio, rotInicio);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            giroRueda += VelocidadAdelante / Mathf.Max(0.1f, radioRueda) * Mathf.Rad2Deg * dt;
            giroRueda = Mathf.Repeat(giroRueda, 360f);
            if (giroRuedas != null)
                for (int i = 0; i < giroRuedas.Length; i++)
                    if (giroRuedas[i] != null) giroRuedas[i].localRotation = Quaternion.Euler(giroRueda, 0f, 0f);

            dirVisual = Mathf.MoveTowards(dirVisual, entradaDir, 6f * dt);
            if (pivotesDireccion != null)
                for (int i = 0; i < pivotesDireccion.Length; i++)
                    if (pivotesDireccion[i] != null) pivotesDireccion[i].localRotation = Quaternion.Euler(0f, dirVisual * 28f, 0f);

            if (carroceria != null)
            {
                float vel01 = Mathf.Clamp01(Mathf.Abs(VelocidadAdelante) / velocidadMax);
                float roll = dirVisual * vel01 * 5f;
                float pitch = (entradaFre > 0.1f && VelocidadAdelante > 1f ? 2f : 0f) + (entradaAcc > 0.1f ? -1.2f : 0f);
                float yawDerrape = Derrapando ? dirDerrape * 14f : 0f;
                Quaternion objetivo = Quaternion.Euler(pitch, yawDerrape, roll);
                rotVisual = Quaternion.Slerp(rotVisual, objetivo, 1f - Mathf.Exp(-8f * dt));
                carroceria.localRotation = rotVisual;
            }
        }
    }
}
