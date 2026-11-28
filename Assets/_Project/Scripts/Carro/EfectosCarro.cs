using System;
using UnityEngine;
using Zacakart.Poderes;

namespace Zacakart.Carro
{
    /// <summary>
    /// Estado del coche frente a los poderes: turbo, escudo, giro descontrolado, congelado, lento.
    /// Todos los números se pueden cambiar en el Inspector.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class EfectosCarro : MonoBehaviour
    {
        [Header("Nitro")]
        public float nitroDuracion = 3f;
        public float nitroMultVelocidad = 1.5f;
        public float nitroMultAceleracion = 2.4f;

        [Header("Escudo")]
        public float escudoDuracion = 6f;

        [Header("Cohete")]
        public float coheteGiroDuracion = 1.5f;
        public float coheteGiroVelocidad = 540f;
        public float coheteFactorVelocidad = 0.35f;

        [Header("Aceite")]
        public float aceiteDuracion = 2f;
        public float aceiteGiroDuracion = 1.3f;
        public float aceiteGiroVelocidad = 380f;
        public float aceiteAgarre = 0.12f;

        [Header("Patrulla y Stop")]
        public float patrullaDetenidoSegundos = 3f;
        public float stopDetenidoSegundos = 1.5f;

        [Header("Bache")]
        public float bacheFactorVelocidad = 0.6f;   // pierde 40%
        public float bacheSalto = 4.5f;

        [Header("Visuales (los asigna la fábrica)")]
        public GameObject visualEscudo;
        public GameObject visualLlamas;

        public float MultVelocidadMax { get; private set; } = 1f;
        public float MultAceleracion { get; private set; } = 1f;
        public float MultAgarre { get; private set; } = 1f;
        public bool ControlBloqueado { get; private set; }
        public bool Congelado { get; private set; }
        public bool GirandoDescontrolado { get; private set; }
        public float VelGiroDescontrolado { get; private set; }
        public bool TieneEscudo { get { return tEscudo > 0f; } }
        public bool EnNitro { get { return tTurbo > 0f; } }
        public float TiempoEscudo { get { return tEscudo; } }

        public event Action<string> Mensaje;
        public event Action<TipoGolpe> Golpeado;

        float tTurbo, multTurbo = 1f, accTurbo = 1f;
        float tEscudo;
        float tGiro, velGiro;
        float tCongelado;
        float tLento, multLento = 1f;
        float tResbala;
        Rigidbody rb;

        void Awake() { rb = GetComponent<Rigidbody>(); }

        void Update()
        {
            float dt = Time.deltaTime;
            tTurbo = Mathf.Max(0f, tTurbo - dt);
            tEscudo = Mathf.Max(0f, tEscudo - dt);
            tGiro = Mathf.Max(0f, tGiro - dt);
            tCongelado = Mathf.Max(0f, tCongelado - dt);
            tLento = Mathf.Max(0f, tLento - dt);
            tResbala = Mathf.Max(0f, tResbala - dt);

            MultVelocidadMax = (tTurbo > 0f ? multTurbo : 1f) * (tLento > 0f ? multLento : 1f);
            MultAceleracion = (tTurbo > 0f ? accTurbo : 1f) * (tLento > 0f ? 0.6f : 1f);
            MultAgarre = tResbala > 0f ? aceiteAgarre : 1f;
            GirandoDescontrolado = tGiro > 0f;
            VelGiroDescontrolado = velGiro;
            Congelado = tCongelado > 0f;
            ControlBloqueado = GirandoDescontrolado || Congelado;

            if (visualEscudo != null)
            {
                bool on = tEscudo > 0f && (tEscudo > 1.5f || Mathf.Repeat(Time.time * 6f, 1f) > 0.35f);
                if (visualEscudo.activeSelf != on) visualEscudo.SetActive(on);
            }
            if (visualLlamas != null)
            {
                bool on = tTurbo > 0f;
                if (visualLlamas.activeSelf != on) visualLlamas.SetActive(on);
                if (on)
                {
                    float s = 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 25f, 0.3f);
                    visualLlamas.transform.localScale = new Vector3(1f, 1f, s);
                }
            }
        }

        // ---------- poderes propios ----------
        public void AplicarTurbo(float duracion, float multVel, float multAcc)
        {
            tTurbo = Mathf.Max(tTurbo, duracion);
            multTurbo = Mathf.Max(multTurbo * (tTurbo > duracion ? 1f : 0f), multVel);
            accTurbo = Mathf.Max(accTurbo * (tTurbo > duracion ? 1f : 0f), multAcc);
        }

        public void AplicarNitro()
        {
            tTurbo = nitroDuracion;
            multTurbo = nitroMultVelocidad;
            accTurbo = nitroMultAceleracion;
        }

        public void AplicarEscudo()
        {
            tEscudo = escudoDuracion;
            Mensaje?.Invoke("¡Escudo activado!");
        }

        // ---------- golpes de otros ----------
        /// <summary>Devuelve true si el golpe tuvo efecto, false si lo absorbió el escudo.</summary>
        public bool RecibirGolpe(TipoGolpe tipo)
        {
            switch (tipo)
            {
                case TipoGolpe.Cohete:
                case TipoGolpe.Aceite:
                case TipoGolpe.Patrulla:
                    if (tEscudo > 0f)
                    {
                        tEscudo = 0f;
                        Mensaje?.Invoke("¡Tu escudo se rompió!");
                        Golpeado?.Invoke(tipo);
                        return false;
                    }
                    break;
            }

            switch (tipo)
            {
                case TipoGolpe.Cohete:
                    tGiro = coheteGiroDuracion;
                    velGiro = coheteGiroVelocidad * Signo();
                    rb.linearVelocity *= coheteFactorVelocidad;
                    Mensaje?.Invoke("¡Te pegó un cohete!");
                    break;
                case TipoGolpe.Aceite:
                    tResbala = aceiteDuracion;
                    tGiro = aceiteGiroDuracion;
                    velGiro = aceiteGiroVelocidad * Signo();
                    rb.linearVelocity *= 0.85f;
                    Mensaje?.Invoke("¡Pisaste aceite!");
                    break;
                case TipoGolpe.Patrulla:
                    tCongelado = patrullaDetenidoSegundos;
                    Mensaje?.Invoke("¡Te detuvo la patrulla!");
                    break;
                case TipoGolpe.Stop:
                    if (tEscudo > 0f)
                    {
                        tLento = 1.2f; multLento = 0.5f;
                        rb.linearVelocity *= 0.5f;
                        Mensaje?.Invoke("¡Stop! El escudo te salvó a medias");
                    }
                    else
                    {
                        tCongelado = stopDetenidoSegundos;
                        Mensaje?.Invoke("¡Te paró la señal de stop!");
                    }
                    break;
                case TipoGolpe.Bache:
                    rb.linearVelocity *= bacheFactorVelocidad;
                    var v = rb.linearVelocity; v.y = bacheSalto; rb.linearVelocity = v;
                    tLento = 0.6f; multLento = 0.8f;
                    Mensaje?.Invoke("¡Bache!");
                    break;
            }
            Golpeado?.Invoke(tipo);
            return true;
        }

        float Signo() { return UnityEngine.Random.value < 0.5f ? -1f : 1f; }

        public void LimpiarTodo()
        {
            tTurbo = tEscudo = tGiro = tCongelado = tLento = tResbala = 0f;
        }
    }
}
