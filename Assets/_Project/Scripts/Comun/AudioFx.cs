using System;
using UnityEngine;

namespace Zacakart.Comun
{
    /// <summary>
    /// Efectos de sonido de prueba generados por código (se cambian por audios reales cuando existan).
    /// Reproduce con un grupo de fuentes reutilizables.
    /// </summary>
    public class AudioFx : MonoBehaviour
    {
        const int SR = 22050;
        static AudioFx inst;
        AudioSource[] fuentes;
        int sig;

        // ---------- clips (se crean la primera vez que se piden) ----------
        static AudioClip beep, beepYa, pickup, cohete, explosion, nitro, escudo, aceite, bache, sirena, stop, turbo, vuelta, final, derrape, golpeStop;

        public static AudioClip Beep { get { return beep ?? (beep = Nota("zk_beep", 0.2f, 440f, 0.35f)); } }
        public static AudioClip BeepYa { get { return beepYa ?? (beepYa = Nota("zk_beepya", 0.6f, 880f, 0.4f)); } }
        public static AudioClip Pickup { get { return pickup ?? (pickup = Arpegio("zk_pickup", new[] { 660f, 880f, 1320f }, 0.075f, 0.3f)); } }
        public static AudioClip Vuelta { get { return vuelta ?? (vuelta = Arpegio("zk_vuelta", new[] { 523f, 659f, 784f }, 0.11f, 0.3f)); } }
        public static AudioClip Final { get { return final ?? (final = Arpegio("zk_final", new[] { 523f, 659f, 784f, 659f, 784f, 1047f }, 0.14f, 0.32f)); } }
        public static AudioClip Turbo { get { return turbo ?? (turbo = Barrido("zk_turbo", 0.28f, 400f, 1300f, 0.25f, 0.15f)); } }
        public static AudioClip Nitro { get { return nitro ?? (nitro = Barrido("zk_nitro", 0.7f, 180f, 900f, 0.28f, 0.45f)); } }
        public static AudioClip Escudo { get { return escudo ?? (escudo = Barrido("zk_escudo", 0.5f, 700f, 1500f, 0.22f, 0.05f)); } }
        public static AudioClip Cohete { get { return cohete ?? (cohete = Barrido("zk_cohete", 0.6f, 900f, 200f, 0.25f, 0.7f)); } }
        public static AudioClip Explosion { get { return explosion ?? (explosion = Ruido("zk_explosion", 0.9f, 60f, 0.5f, 3f)); } }
        public static AudioClip Aceite { get { return aceite ?? (aceite = Barrido("zk_aceite", 0.4f, 320f, 70f, 0.3f, 0.5f)); } }
        public static AudioClip Bache { get { return bache ?? (bache = Ruido("zk_bache", 0.3f, 80f, 0.5f, 7f)); } }
        public static AudioClip Stop { get { return stop ?? (stop = Arpegio("zk_stop", new[] { 520f, 0f, 520f }, 0.12f, 0.35f)); } }
        public static AudioClip GolpeStop { get { return golpeStop ?? (golpeStop = Ruido("zk_golpestop", 0.45f, 130f, 0.4f, 4f)); } }
        public static AudioClip Sirena { get { return sirena ?? (sirena = CrearSirena()); } }
        public static AudioClip Derrape { get { return derrape ?? (derrape = CrearDerrape()); } }

        // ---------- reproducción ----------
        static AudioFx Obtener()
        {
            if (inst != null) return inst;
            var go = new GameObject("AudioFx");
            inst = go.AddComponent<AudioFx>();
            inst.fuentes = new AudioSource[20];
            for (int i = 0; i < inst.fuentes.Length; i++)
            {
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 6f; a.maxDistance = 70f;
                inst.fuentes[i] = a;
            }
            return inst;
        }

        /// <summary>Suena en un punto del mundo (espacial) o directo al oído (espacial = false).</summary>
        public static void Reproducir(AudioClip clip, Vector3 pos, float volumen = 1f, float tono = 1f, bool espacial = true)
        {
            if (clip == null) return;
            var f = Obtener();
            // las fuentes comparten un solo objeto: para sonido espacial usamos objetos temporales
            if (espacial)
            {
                var go = new GameObject("fx_" + clip.name);
                go.transform.position = pos;
                var a = go.AddComponent<AudioSource>();
                a.clip = clip; a.volume = volumen; a.pitch = tono; a.spatialBlend = 1f;
                a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 6f; a.maxDistance = 70f;
                a.Play();
                Destroy(go, clip.length / Mathf.Max(0.1f, tono) + 0.2f);
            }
            else
            {
                var a = f.fuentes[f.sig = (f.sig + 1) % f.fuentes.Length];
                a.clip = clip; a.volume = volumen; a.pitch = tono; a.spatialBlend = 0f; a.Play();
            }
        }

        // ---------- generadores ----------
        static AudioClip Crear(string nombre, float dur, Func<float, float> f)
        {
            int n = Mathf.Max(1, (int)(SR * dur));
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1f, 1f);
            var c = AudioClip.Create(nombre, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static float Env(float t, float dur, float ataque = 0.01f, float soltar = 0.06f)
        {
            return Mathf.Clamp01(t / ataque) * Mathf.Clamp01((dur - t) / soltar);
        }

        static AudioClip Nota(string n, float dur, float hz, float vol)
        {
            return Crear(n, dur, t => Mathf.Sin(2f * Mathf.PI * hz * t) * vol * Env(t, dur));
        }

        static AudioClip Arpegio(string n, float[] hz, float nota, float vol)
        {
            float dur = nota * hz.Length;
            return Crear(n, dur, t =>
            {
                int k = Mathf.Min(hz.Length - 1, (int)(t / nota));
                float tt = t - k * nota;
                if (hz[k] <= 0f) return 0f;
                return Mathf.Sin(2f * Mathf.PI * hz[k] * tt) * vol * Env(tt, nota, 0.005f, 0.03f);
            });
        }

        static AudioClip Barrido(string n, float dur, float hz0, float hz1, float vol, float ruido)
        {
            var r = new System.Random(n.GetHashCode());
            float fase = 0f; float prev = 0f;
            return Crear(n, dur, t =>
            {
                float k = t / dur;
                float hz = Mathf.Lerp(hz0, hz1, k);
                fase += 2f * Mathf.PI * hz / SR;
                float rr = (float)(r.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, rr, 0.35f);
                return (Mathf.Sin(fase) * (1f - ruido) + prev * ruido) * vol * Env(t, dur, 0.01f, 0.1f);
            });
        }

        static AudioClip Ruido(string n, float dur, float hzBajo, float vol, float caida)
        {
            var r = new System.Random(n.GetHashCode());
            float prev = 0f;
            return Crear(n, dur, t =>
            {
                float rr = (float)(r.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, rr, 0.18f);
                float e = Mathf.Exp(-t * caida);
                return (prev * 0.8f + Mathf.Sin(2f * Mathf.PI * hzBajo * t) * 0.6f) * vol * e * Mathf.Clamp01(t / 0.004f);
            });
        }

        static AudioClip CrearSirena()
        {
            float fase = 0f;
            return Crear("zk_sirena", 1.6f, t =>
            {
                float k = Mathf.Repeat(t / 0.8f, 1f);
                float hz = Mathf.Lerp(650f, 950f, k < 0.5f ? k * 2f : (1f - k) * 2f);
                fase += 2f * Mathf.PI * hz / SR;
                return Mathf.Sin(fase) * 0.25f * Env(t, 1.6f, 0.02f, 0.05f);
            });
        }

        static AudioClip CrearDerrape()
        {
            var r = new System.Random(77);
            float a = 0f, b = 0f;
            var clip = Crear("zk_derrape", 0.6f, t =>
            {
                float rr = (float)(r.NextDouble() * 2.0 - 1.0);
                a = Mathf.Lerp(a, rr, 0.22f); b = Mathf.Lerp(b, a, 0.5f);
                return b * 0.6f * (0.75f + 0.25f * Mathf.Sin(t * 70f));
            });
            return clip;
        }
    }
}
