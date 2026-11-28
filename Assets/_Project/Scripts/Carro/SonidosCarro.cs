using UnityEngine;

namespace Zacakart.Carro
{
    /// <summary>Sonidos de prueba generados por código (motor y claxon). Se cambian por audios reales después.</summary>
    [RequireComponent(typeof(ControladorCarro))]
    public class SonidosCarro : MonoBehaviour
    {
        public bool esJugador = true;
        public float volumenMotor = 0.18f;

        static AudioClip clipMotor, clipClaxon;
        AudioSource motor, claxon;
        ControladorCarro carro;

        void Awake()
        {
            carro = GetComponent<ControladorCarro>();
            if (clipMotor == null) clipMotor = CrearMotor();
            if (clipClaxon == null) clipClaxon = CrearClaxon();

            motor = gameObject.AddComponent<AudioSource>();
            motor.clip = clipMotor; motor.loop = true; motor.playOnAwake = false;
            motor.volume = volumenMotor;
            motor.spatialBlend = esJugador ? 0f : 1f;
            motor.maxDistance = 60f; motor.rolloffMode = AudioRolloffMode.Linear;
            motor.Play();

            claxon = gameObject.AddComponent<AudioSource>();
            claxon.clip = clipClaxon; claxon.loop = false; claxon.playOnAwake = false;
            claxon.volume = 0.5f;
            claxon.spatialBlend = esJugador ? 0f : 1f;
            claxon.maxDistance = 80f; claxon.rolloffMode = AudioRolloffMode.Linear;
        }

        void Update()
        {
            float v01 = Mathf.Clamp01(Mathf.Abs(carro.VelocidadAdelante) / carro.velocidadMax);
            float extra = carro.Efectos != null && carro.Efectos.EnNitro ? 0.35f : 0f;
            motor.pitch = 0.7f + v01 * 1.7f + extra;
        }

        public void Tocar() { if (claxon != null) claxon.Play(); }

        static AudioClip CrearMotor()
        {
            const int sr = 22050;
            int n = sr / 5; // 0.2 s = ciclos completos de 55/110/165 Hz
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                d[i] = (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f
                      + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.3f
                      + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.15f) * 0.6f;
            }
            var c = AudioClip.Create("zk_motor", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioClip CrearClaxon()
        {
            const int sr = 22050;
            int n = (int)(sr * 0.4f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Clamp01(t * 40f) * Mathf.Clamp01((0.4f - t) * 20f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * 392f * t) + Mathf.Sin(2f * Mathf.PI * 494f * t)) * 0.3f * env;
            }
            var c = AudioClip.Create("zk_claxon", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
