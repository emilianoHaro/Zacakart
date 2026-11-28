using UnityEngine;
using Zacakart.Comun;
using Zacakart.Poderes;

namespace Zacakart.Carro
{
    /// <summary>
    /// Partículas y sonidos de un coche: humo y chispas del derrape, fuego del turbo y golpes de poderes.
    /// Todo con sistemas de partículas creados por código (se pueden cambiar por prefabs propios).
    /// </summary>
    [RequireComponent(typeof(ControladorCarro))]
    public class EfectosVisuales : MonoBehaviour
    {
        public Material materialParticulas;

        ControladorCarro carro;
        EfectosCarro efectos;
        ParticleSystem humoI, humoD, chispasI, chispasD, fuego, golpe;
        AudioSource derrape;
        bool turboAntes;
        static Texture2D suave;

        void Awake()
        {
            carro = GetComponent<ControladorCarro>();
            efectos = GetComponent<EfectosCarro>();
        }

        void Start()
        {
            var mat = CrearMaterial();
            humoI = Sistema("HumoI", new Vector3(-0.95f, -0.3f, -1.3f), mat);
            humoD = Sistema("HumoD", new Vector3(0.95f, -0.3f, -1.3f), mat);
            ConfigurarHumo(humoI); ConfigurarHumo(humoD);
            chispasI = Sistema("ChispasI", new Vector3(-0.95f, -0.25f, -1.3f), mat);
            chispasD = Sistema("ChispasD", new Vector3(0.95f, -0.25f, -1.3f), mat);
            ConfigurarChispas(chispasI); ConfigurarChispas(chispasD);
            fuego = Sistema("Fuego", new Vector3(0f, -0.1f, -2.2f), mat);
            ConfigurarFuego(fuego);
            golpe = Sistema("Golpe", new Vector3(0f, 0.6f, 0f), mat);
            ConfigurarGolpe(golpe);

            derrape = gameObject.AddComponent<AudioSource>();
            derrape.clip = AudioFx.Derrape; derrape.loop = true; derrape.volume = 0f; derrape.playOnAwake = false;
            derrape.spatialBlend = GetComponent<EntradaJugador>() != null ? 0f : 1f;
            derrape.minDistance = 6f; derrape.maxDistance = 60f; derrape.rolloffMode = AudioRolloffMode.Linear;
            derrape.Play();

            if (efectos != null) efectos.Golpeado += AlGolpe;
            carro.MiniTurboLogrado += AlMiniTurbo;
        }

        void OnDestroy()
        {
            if (efectos != null) efectos.Golpeado -= AlGolpe;
            if (carro != null) carro.MiniTurboLogrado -= AlMiniTurbo;
        }

        Material CrearMaterial()
        {
            Material baseMat = materialParticulas;
            if (baseMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                baseMat = new Material(sh);
            }
            var m = new Material(baseMat);
            if (suave == null) suave = TexturaSuave();
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", suave);
            m.mainTexture = suave;
            return m;
        }

        static Texture2D TexturaSuave()
        {
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a * (3f - 2f * a);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        ParticleSystem Sistema(string nombre, Vector3 pos, Material mat)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = true;
            var em = ps.emission; em.enabled = true; em.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        static void Desvanecer(ParticleSystem ps, float aInicial)
        {
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(aInicial, 0.12f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
        }

        void ConfigurarHumo(ParticleSystem ps)
        {
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            m.startColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            m.gravityModifier = -0.05f; m.maxParticles = 120;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.8f)));
            Desvanecer(ps, 0.55f);
        }

        void ConfigurarChispas(ParticleSystem ps)
        {
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
            m.gravityModifier = 1.2f; m.maxParticles = 150;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.1f;
            sh.rotation = new Vector3(-90f, 180f, 0f);
            Desvanecer(ps, 1f);
        }

        void ConfigurarFuego(ParticleSystem ps)
        {
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f, 1f), new Color(1f, 0.9f, 0.3f, 1f));
            m.maxParticles = 100;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.25f;
            sh.rotation = new Vector3(0f, 180f, 0f);
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));
            Desvanecer(ps, 0.9f);
        }

        void ConfigurarGolpe(ParticleSystem ps)
        {
            var m = ps.main;
            m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            m.gravityModifier = 0.4f; m.maxParticles = 200;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f;
            Desvanecer(ps, 1f);
        }

        void Emitir(ParticleSystem ps, int n, Color c)
        {
            var p = new ParticleSystem.EmitParams { startColor = c };
            ps.Emit(p, n);
        }

        void AlGolpe(TipoGolpe t)
        {
            Vector3 pos = transform.position;
            switch (t)
            {
                case TipoGolpe.Cohete:
                    Emitir(golpe, 26, new Color(1f, 0.6f, 0.15f, 1f));
                    Emitir(golpe, 18, new Color(0.25f, 0.25f, 0.25f, 1f));
                    AudioFx.Reproducir(AudioFx.Explosion, pos, 1f);
                    break;
                case TipoGolpe.Aceite:
                    Emitir(golpe, 20, new Color(0.25f, 0.12f, 0.4f, 1f));
                    AudioFx.Reproducir(AudioFx.Aceite, pos, 0.9f);
                    break;
                case TipoGolpe.Patrulla:
                    Emitir(golpe, 14, new Color(0.3f, 0.45f, 1f, 1f));
                    Emitir(golpe, 14, new Color(1f, 0.25f, 0.25f, 1f));
                    AudioFx.Reproducir(AudioFx.Sirena, pos, 0.7f);
                    break;
                case TipoGolpe.Stop:
                    Emitir(golpe, 16, new Color(0.9f, 0.2f, 0.2f, 1f));
                    AudioFx.Reproducir(AudioFx.GolpeStop, pos, 0.9f);
                    break;
                case TipoGolpe.Bache:
                    Emitir(golpe, 14, new Color(0.55f, 0.45f, 0.33f, 1f));
                    AudioFx.Reproducir(AudioFx.Bache, pos, 0.9f);
                    break;
            }
        }

        void AlMiniTurbo(int nivel)
        {
            Emitir(golpe, 14, nivel == 2 ? new Color(1f, 0.5f, 0.1f, 1f) : new Color(1f, 0.9f, 0.3f, 1f));
            AudioFx.Reproducir(AudioFx.Turbo, transform.position, 0.8f, nivel == 2 ? 1.25f : 1f);
        }

        void Update()
        {
            if (carro == null || humoI == null) return;
            bool suelo = carro.EnSuelo;
            bool der = carro.Derrapando && suelo;
            float v = Mathf.Abs(carro.VelocidadAdelante);

            SetRate(humoI, der ? 38f : 0f); SetRate(humoD, der ? 38f : 0f);
            // humo ligero también al arrancar o al frenar fuerte
            if (!der && suelo && v > 4f && carro.Efectos != null && carro.Efectos.Congelado) { SetRate(humoI, 18f); SetRate(humoD, 18f); }

            int nivel = carro.NivelMini;
            bool chispas = der && nivel > 0;
            Color cc = nivel >= 2 ? new Color(1f, 0.45f, 0.1f, 1f) : new Color(1f, 0.92f, 0.3f, 1f);
            var mi = chispasI.main; mi.startColor = cc;
            var md = chispasD.main; md.startColor = cc;
            SetRate(chispasI, chispas ? 70f : 0f); SetRate(chispasD, chispas ? 70f : 0f);

            bool turbo = efectos != null && (efectos.EnNitro || efectos.MultVelocidadMax > 1.12f);
            SetRate(fuego, turbo ? 70f : 0f);
            if (turbo && !turboAntes && efectos.EnNitro) AudioFx.Reproducir(AudioFx.Nitro, transform.position, 0.9f);
            turboAntes = turbo;

            if (derrape != null)
            {
                float objetivo = der ? Mathf.Clamp01(v / 18f) * 0.35f : 0f;
                derrape.volume = Mathf.MoveTowards(derrape.volume, objetivo, 2.5f * Time.deltaTime);
                derrape.pitch = 0.9f + Mathf.Clamp01(v / 22f) * 0.3f;
            }
        }

        static void SetRate(ParticleSystem ps, float rate)
        {
            var e = ps.emission; e.rateOverTime = rate;
        }
    }
}
