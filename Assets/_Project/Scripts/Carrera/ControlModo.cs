using System.Collections.Generic;
using UnityEngine;
using Zacakart.Carro;
using Zacakart.Comun;
using Zacakart.Pista;
using Zacakart.Poderes;

namespace Zacakart.Carrera
{
    /// <summary>Estado de un participante en los modos Destructor, Papa caliente y Monedas.</summary>
    public class Part
    {
        public Corredor c;
        public float vida = 100f;
        public int puntos;
        public bool vivo = true;
        public bool fuera;
        public float inmuneHasta, danoHasta, tDecide;
        public int ordenElim = -1;
        public EntradaCaza caza;
        public NivelBot nivel = NivelBot.Medio;
        public float escalaBase = 1f;
        public int idxElegido = -1;
    }

    class Moneda
    {
        public Transform t;
        public Vector3 pos;
        public bool activa = true;
        public float tRea;
        public int valor = 1;
    }

    /// <summary>
    /// Reglas de los modos de juego extra (Contrarreloj, Destructor, Papa caliente, Monedas locas).
    /// La carrera clásica la sigue llevando ControlCarrera; este componente solo la complementa.
    /// </summary>
    public class ControlModo : MonoBehaviour
    {
        public static ControlModo Instancia { get; private set; }
        public ModoJuego Modo { get; private set; }

        public Vector2 centroArena = new Vector2(-4f, -16f);
        public float radioInicial = 190f, radioFinal = 75f, duracionZona = 110f;
        public float duracionMonedas = 90f;
        public float duracionPapa = 16f;
        public int cantidadMonedas = 40;

        public float RadioZona { get; private set; }
        public bool Terminado { get { return terminado; } }

        readonly List<Part> partes = new List<Part>();
        readonly Dictionary<ControladorCarro, Part> mapa = new Dictionary<ControladorCarro, Part>();
        readonly List<Moneda> monedas = new List<Moneda>();
        List<Part> final = new List<Part>();
        bool listo, iniciado, terminado, recordGuardado, recordNuevo;
        float tInicio, tPapa, rondaPapa, recordPrevio;
        int contElim;
        Part holder;
        GameObject bomba; Material matBomba;
        LineRenderer lineaA, lineaB;
        Material matMonedaOro, matMonedaAzul;
        GUIStyle estG, estM, estC, estL;

        void Awake()
        {
            Instancia = this;
            Modo = ConfigPartida.Modo;
            if (Modo == ModoJuego.Contrarreloj)
                foreach (var b in FindObjectsByType<BotCarrera>(FindObjectsSortMode.None)) b.gameObject.SetActive(false);
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        Part JugadorPart { get { for (int i = 0; i < partes.Count; i++) if (partes[i].c.esJugador) return partes[i]; return null; } }

        int Vivos() { int n = 0; for (int i = 0; i < partes.Count; i++) if (partes[i].vivo) n++; return n; }

        // ------------------------------------------------------------------ inicio
        void Inicializar(ControlCarrera cr)
        {
            listo = true;
            recordPrevio = PlayerPrefs.GetFloat("zk_rec_ctr", 0f);
            foreach (var c in cr.Corredores)
            {
                var p = new Part { c = c, escalaBase = c.carro.escalaVelocidad };
                partes.Add(p); mapa[c.carro] = p;
                var bc = c.carro.GetComponent<BotCarrera>();
                if (bc != null) p.nivel = bc.NivelEfectivo;
                if (Modo == ModoJuego.Carrera || Modo == ModoJuego.Contrarreloj) continue;

                var cap = p;
                c.carro.Choque += (otro, v) => AlChoque(cap, otro, v);
                if (c.carro.Efectos != null) c.carro.Efectos.Golpeado += g => AlGolpe(cap, g);
                if (!c.esJugador)
                {
                    var ia = c.carro.GetComponent<EntradaIA>(); if (ia != null) ia.enabled = false;
                    if (bc != null) bc.enabled = false;
                    var ec = c.carro.gameObject.AddComponent<EntradaCaza>();
                    ec.velObjetivo = p.nivel == NivelBot.Facil ? 15f : (p.nivel == NivelBot.Dificil ? 19.5f : 17.5f);
                    c.carro.Entrada = ec;
                    p.caza = ec;
                }
            }
            if (Modo == ModoJuego.Monedas) CrearMonedas();
            if (Modo == ModoJuego.Destructor || Modo == ModoJuego.PapaCaliente) CrearZona();
        }

        void Comenzar()
        {
            iniciado = true; tInicio = Time.time;
            if (Modo == ModoJuego.PapaCaliente)
            {
                rondaPapa = duracionPapa;
                DarPapa(ElegirVivo(null));
                tPapa = rondaPapa;
            }
        }

        Part ElegirVivo(Part menos)
        {
            var l = new List<Part>();
            for (int i = 0; i < partes.Count; i++) if (partes[i].vivo && partes[i] != menos) l.Add(partes[i]);
            if (l.Count == 0) return null;
            return l[Random.Range(0, l.Count)];
        }

        // ------------------------------------------------------------------ bucle
        void Update()
        {
            var cr = ControlCarrera.Instancia; if (cr == null) return;
            if (!listo) { if (cr.Total == 0) return; Inicializar(cr); }
            if (Modo == ModoJuego.Carrera) return;
            if (Modo == ModoJuego.Contrarreloj) { RevisarRecord(cr); return; }
            if (ControlCarrera.Pausado || cr.Estado == EstadoCarrera.CuentaRegresiva) return;
            if (!iniciado && cr.Estado == EstadoCarrera.EnCurso) Comenzar();
            if (!iniciado || terminado) return;

            float dt = Time.deltaTime;
            if (Modo != ModoJuego.Monedas) Zona(dt);
            if (Modo == ModoJuego.PapaCaliente) ActualizarPapa(dt);
            if (Modo == ModoJuego.Monedas) ActualizarMonedas(dt);
            DecidirBots();
            ComprobarFin(cr);
        }

        void RevisarRecord(ControlCarrera cr)
        {
            if (recordGuardado || cr.Estado != EstadoCarrera.Terminada || cr.Jugador == null || !cr.Jugador.termino) return;
            recordGuardado = true;
            float t = cr.Jugador.tiempoFinal;
            if (recordPrevio <= 0f || t < recordPrevio) { PlayerPrefs.SetFloat("zk_rec_ctr", t); PlayerPrefs.Save(); recordNuevo = true; }
        }

        void ComprobarFin(ControlCarrera cr)
        {
            var jug = JugadorPart;
            if (Modo == ModoJuego.Destructor || Modo == ModoJuego.PapaCaliente)
            {
                if (Vivos() <= 1 || (jug != null && !jug.vivo)) Terminar(cr);
            }
            else if (Modo == ModoJuego.Monedas && Time.time - tInicio >= duracionMonedas) Terminar(cr);
        }

        void Terminar(ControlCarrera cr)
        {
            terminado = true;
            final = new List<Part>(partes);
            if (Modo == ModoJuego.Monedas) final.Sort((a, b) => b.puntos.CompareTo(a.puntos));
            else final.Sort((a, b) =>
            {
                if (a.vivo != b.vivo) return a.vivo ? -1 : 1;
                if (a.vivo) return b.vida.CompareTo(a.vida);
                return b.ordenElim.CompareTo(a.ordenElim);
            });
            QuitarBomba();
            for (int i = 0; i < partes.Count; i++) if (partes[i].caza != null) partes[i].caza.tieneDestino = false;
            cr.TerminarModo();
            AudioFx.Reproducir(AudioFx.Final, Vector3.zero, 0.8f, 1f, false);
        }

        // ------------------------------------------------------------------ zona, daño, eliminación
        void CrearZona()
        {
            lineaA = NuevaLinea("ZonaA"); lineaB = NuevaLinea("ZonaB");
            // en los mapas nuevos la arena se centra en el circuito (el Centro conserva sus valores)
            var circ = Circuito.Instancia;
            if (circ != null && circ.Cantidad > 0 && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Pista_Centro")
            {
                Vector2 c = Vector2.zero;
                for (int i = 0; i < circ.Cantidad; i++) { Vector3 q = circ.Punto(i); c += new Vector2(q.x, q.z); }
                c /= circ.Cantidad;
                float r = 0f;
                for (int i = 0; i < circ.Cantidad; i++) { Vector3 q = circ.Punto(i); r = Mathf.Max(r, (new Vector2(q.x, q.z) - c).magnitude); }
                centroArena = c;
                radioInicial = Mathf.Clamp(r * 1.1f, 110f, 280f);
                radioFinal = radioInicial * 0.4f;
            }
            RadioZona = radioInicial;
        }

        LineRenderer NuevaLinea(string nombre)
        {
            var go = new GameObject(nombre); go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.loop = true; l.useWorldSpace = true; l.positionCount = 96; l.widthMultiplier = 1.4f;
            var sh = Shader.Find("Sprites/Default");
            l.sharedMaterial = new Material(sh);
            l.startColor = l.endColor = new Color(1f, 0.25f, 0.2f, 0.9f);
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return l;
        }

        void PonerLinea(LineRenderer l, float y)
        {
            if (l == null) return;
            for (int i = 0; i < l.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / l.positionCount;
                l.SetPosition(i, new Vector3(centroArena.x + Mathf.Cos(a) * RadioZona, y, centroArena.y + Mathf.Sin(a) * RadioZona));
            }
            float pulso = 0.6f + 0.4f * Mathf.Sin(Time.time * 5f);
            l.startColor = l.endColor = new Color(1f, 0.25f, 0.2f, pulso);
        }

        void Zona(float dt)
        {
            float k = Mathf.Clamp01((Time.time - tInicio) / duracionZona);
            RadioZona = Mathf.Lerp(radioInicial, radioFinal, k);
            PonerLinea(lineaA, 0.5f); PonerLinea(lineaB, 7f);
            for (int i = 0; i < partes.Count; i++)
            {
                var p = partes[i]; if (!p.vivo) continue;
                Vector3 pp = p.c.carro.transform.position;
                float d = new Vector2(pp.x - centroArena.x, pp.z - centroArena.y).magnitude;
                p.fuera = d > RadioZona;
                if (p.fuera) Dano(p, 7f * dt, false);
            }
        }

        void Dano(Part p, float cantidad, bool sonido)
        {
            if (!p.vivo || terminado) return;
            p.vida -= cantidad;
            if (sonido) AudioFx.Reproducir(AudioFx.GolpeStop, p.c.carro.transform.position, 0.8f, 1.2f, true);
            if (p.vida <= 0f) { p.vida = 0f; Eliminar(p); }
        }

        void Eliminar(Part p)
        {
            if (!p.vivo) return;
            p.vivo = false; p.ordenElim = contElim++;
            var carro = p.c.carro;
            Explosion(carro.transform.position);
            AudioFx.Reproducir(AudioFx.Explosion, carro.transform.position, 1f, 1f, true);
            if (holder == p) { holder = null; QuitarBomba(); }
            if (p.c.esJugador)
            {
                foreach (var r in carro.GetComponentsInChildren<Renderer>()) r.enabled = false;
                foreach (var col in carro.GetComponentsInChildren<Collider>()) col.enabled = false;
                var rb = carro.GetComponent<Rigidbody>(); if (rb != null) { rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }
                carro.Bloqueado = true;
            }
            else carro.gameObject.SetActive(false);
        }

        void AlChoque(Part p, ControladorCarro otro, float v)
        {
            if (terminado || !iniciado || !p.vivo) return;
            Part q; mapa.TryGetValue(otro, out q);
            if (Modo == ModoJuego.PapaCaliente) { if (q != null && v > 1.5f) IntentarPasar(p, q); return; }
            if (Modo != ModoJuego.Destructor) return;
            if (v < 3.5f || Time.time < p.danoHasta) return;
            p.danoHasta = Time.time + 0.35f;
            if (p.c.carro.Efectos != null && p.c.carro.Efectos.TieneEscudo) return;
            float vp = Mathf.Abs(p.c.carro.VelocidadAdelante), vo = otro != null ? Mathf.Abs(otro.VelocidadAdelante) : 0f;
            float parte = vo / (vp + vo + 1f);
            float dmg = Mathf.Clamp((v - 3f) * 2.4f, 0f, 45f) * Mathf.Lerp(0.35f, 1.35f, parte);
            Dano(p, dmg, true);
        }

        void AlGolpe(Part p, TipoGolpe g)
        {
            if (Modo != ModoJuego.Destructor || terminado || !iniciado) return;
            float d = 6f;
            if (g == TipoGolpe.Cohete) d = 30f; else if (g == TipoGolpe.Patrulla) d = 18f;
            Dano(p, d, false);
        }

        // ------------------------------------------------------------------ papa caliente
        void IntentarPasar(Part a, Part b)
        {
            Part de = holder == a ? a : (holder == b ? b : null);
            if (de == null) return;
            Part a2 = de == a ? b : a;
            if (!a2.vivo || Time.time < a2.inmuneHasta) return;
            DarPapa(a2);
            de.inmuneHasta = Time.time + 1.8f; a2.inmuneHasta = Time.time + 0.2f;
            AudioFx.Reproducir(AudioFx.Stop, a2.c.carro.transform.position, 0.9f, 1f, true);
        }

        void DarPapa(Part p)
        {
            if (holder != null) holder.c.carro.escalaVelocidad = holder.escalaBase;
            holder = p;
            if (p == null) return;
            p.c.carro.escalaVelocidad = p.escalaBase * 1.1f;
            if (bomba == null)
            {
                bomba = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bomba.name = "Papa";
                Destroy(bomba.GetComponent<Collider>());
                bomba.transform.localScale = Vector3.one * 0.95f;
                matBomba = MatLuz(new Color(1f, 0.15f, 0.05f), 2f);
                bomba.GetComponent<Renderer>().sharedMaterial = matBomba;
                bomba.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            bomba.transform.SetParent(p.c.carro.transform, false);
            bomba.transform.localPosition = new Vector3(0f, 2.15f, 0f);
        }

        void QuitarBomba()
        {
            if (holder != null) holder.c.carro.escalaVelocidad = holder.escalaBase;
            if (bomba != null) { Destroy(bomba); bomba = null; }
        }

        void ActualizarPapa(float dt)
        {
            if (holder == null) { DarPapa(ElegirVivo(null)); return; }
            tPapa -= dt;
            if (bomba != null)
            {
                float k = 1f - Mathf.Clamp01(tPapa / rondaPapa);
                float f = Mathf.Lerp(2f, 14f, k);
                float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * f);
                matBomba.SetColor("_EmissionColor", new Color(1f, 0.15f, 0.05f) * (0.6f + 3f * pulso));
                bomba.transform.localScale = Vector3.one * (0.9f + 0.15f * pulso);
            }
            if (tPapa <= 0f)
            {
                var murio = holder;
                Eliminar(murio);
                if (terminado) return;
                rondaPapa = Mathf.Max(8f, rondaPapa - 1.5f);
                tPapa = rondaPapa;
                for (int i = 0; i < partes.Count; i++) partes[i].inmuneHasta = Time.time + 1.2f;
                DarPapa(ElegirVivo(null));
            }
        }

        // ------------------------------------------------------------------ monedas
        static Material MatLuz(Color c, float em)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c * 0.6f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * em);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        void CrearMonedas()
        {
            var padre = new GameObject("Monedas").transform;
            matMonedaOro = MatLuz(new Color(1f, 0.8f, 0.1f), 1.6f);
            matMonedaAzul = MatLuz(new Color(0.2f, 0.85f, 1f), 2.2f);
            for (int i = 0; i < cantidadMonedas; i++)
            {
                var m = new Moneda { valor = i < 4 ? 5 : 1 };
                var raiz = new GameObject("Moneda_" + i).transform; raiz.SetParent(padre, false);
                var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(disco.GetComponent<Collider>());
                disco.transform.SetParent(raiz, false);
                float tam = m.valor == 5 ? 1.7f : 1.15f;
                disco.transform.localScale = new Vector3(tam, 0.06f, tam);
                disco.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var rd = disco.GetComponent<Renderer>();
                rd.sharedMaterial = m.valor == 5 ? matMonedaAzul : matMonedaOro;
                rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m.t = raiz;
                ColocarMoneda(m);
                monedas.Add(m);
            }
        }

        void ColocarMoneda(Moneda m)
        {
            var circ = Circuito.Instancia; if (circ == null || circ.Cantidad == 0) return;
            int idx = Random.Range(0, circ.Cantidad);
            Vector3 a = circ.Punto(idx), b = circ.Punto(circ.Siguiente(idx));
            Vector3 dir = b - a; dir.y = 0f; dir = dir.sqrMagnitude < 0.01f ? Vector3.forward : dir.normalized;
            Vector3 lat = new Vector3(dir.z, 0f, -dir.x) * Random.Range(-3f, 3f);
            m.pos = new Vector3(a.x + lat.x, 1.2f, a.z + lat.z);
            m.t.position = m.pos;
            m.activa = true; m.t.gameObject.SetActive(true);
        }

        void ActualizarMonedas(float dt)
        {
            for (int i = 0; i < monedas.Count; i++)
            {
                var m = monedas[i];
                if (!m.activa) { if (Time.time >= m.tRea) ColocarMoneda(m); continue; }
                m.t.Rotate(Vector3.up, 200f * dt, Space.World);
                m.t.position = m.pos + Vector3.up * (0.15f * Mathf.Sin(Time.time * 3f + i));
                for (int j = 0; j < partes.Count; j++)
                {
                    var p = partes[j]; if (!p.vivo) continue;
                    Vector3 pp = p.c.carro.transform.position;
                    float dx = pp.x - m.pos.x, dz = pp.z - m.pos.z;
                    if (dx * dx + dz * dz < 2.9f * 2.9f && Mathf.Abs(pp.y - m.pos.y) < 3.5f)
                    {
                        p.puntos += m.valor;
                        m.activa = false; m.tRea = Time.time + 10f; m.t.gameObject.SetActive(false);
                        if (p.c.esJugador) AudioFx.Reproducir(AudioFx.Pickup, pp, 0.7f, m.valor == 5 ? 1.3f : 1f, false);
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ bots
        void DecidirBots()
        {
            for (int i = 0; i < partes.Count; i++)
            {
                var p = partes[i];
                if (p.caza == null || !p.vivo) continue;
                if (Time.time < p.tDecide) continue;
                p.tDecide = Time.time + 0.25f + Random.value * 0.1f;
                Vector3 pos = p.c.carro.transform.position;
                p.caza.huir = false; p.caza.tieneDestino = true;
                float vBase = p.nivel == NivelBot.Facil ? 15f : (p.nivel == NivelBot.Dificil ? 19.5f : 17.5f);
                p.caza.velObjetivo = vBase + (holder == p ? 2f : 0f);

                if (Modo != ModoJuego.Monedas && p.fuera) { p.caza.destino = new Vector3(centroArena.x, 0f, centroArena.y); continue; }

                if (Modo == ModoJuego.Destructor)
                {
                    Part t = null;
                    if (p.nivel == NivelBot.Dificil) t = MasDebilCerca(p, pos, 45f);
                    if (t == null) t = Cercano(p, pos, p.nivel == NivelBot.Facil && Random.value < 0.3f);
                    if (t != null) p.caza.destino = t.c.carro.transform.position; else p.caza.tieneDestino = false;
                }
                else if (Modo == ModoJuego.PapaCaliente)
                {
                    if (holder == p)
                    {
                        Part t = Cercano(p, pos, false, true);
                        if (t == null) t = Cercano(p, pos, false);
                        if (t != null) p.caza.destino = t.c.carro.transform.position; else p.caza.tieneDestino = false;
                    }
                    else if (holder != null)
                    {
                        p.caza.destino = holder.c.carro.transform.position; p.caza.huir = true;
                    }
                    else p.caza.tieneDestino = false;
                }
                else if (Modo == ModoJuego.Monedas)
                {
                    int mejor = -1; float mejorPuntaje = float.MaxValue;
                    for (int k = 0; k < monedas.Count; k++)
                    {
                        if (!monedas[k].activa) continue;
                        float d = (monedas[k].pos - pos).magnitude;
                        float puntaje = p.nivel == NivelBot.Dificil ? d / monedas[k].valor : d;
                        if (p.nivel == NivelBot.Facil) puntaje += Random.value * 25f;
                        if (puntaje < mejorPuntaje) { mejorPuntaje = puntaje; mejor = k; }
                    }
                    if (mejor >= 0) p.caza.destino = monedas[mejor].pos; else p.caza.tieneDestino = false;
                }
            }
        }

        Part Cercano(Part de, Vector3 pos, bool aleatorio, bool sinInmunes = false)
        {
            Part mejor = null; float md = float.MaxValue;
            var cands = new List<Part>();
            for (int i = 0; i < partes.Count; i++)
            {
                var q = partes[i];
                if (q == de || !q.vivo) continue;
                if (sinInmunes && Time.time < q.inmuneHasta) continue;
                cands.Add(q);
                float d = (q.c.carro.transform.position - pos).sqrMagnitude;
                if (d < md) { md = d; mejor = q; }
            }
            if (aleatorio && cands.Count > 0) return cands[Random.Range(0, cands.Count)];
            return mejor;
        }

        Part MasDebilCerca(Part de, Vector3 pos, float radio)
        {
            Part mejor = null; float mv = float.MaxValue;
            for (int i = 0; i < partes.Count; i++)
            {
                var q = partes[i];
                if (q == de || !q.vivo) continue;
                if ((q.c.carro.transform.position - pos).magnitude > radio) continue;
                if (q.vida < mv) { mv = q.vida; mejor = q; }
            }
            return mejor;
        }

        // ------------------------------------------------------------------ efectos
        void Explosion(Vector3 pos)
        {
            var go = new GameObject("Explosion"); go.transform.position = pos + Vector3.up * 0.8f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.6f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 13f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.5f, 0.1f), new Color(1f, 0.9f, 0.3f));
            main.gravityModifier = 0.25f; main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.6f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.8f, 0.3f), 0f), new GradientColorKey(new Color(0.25f, 0.2f, 0.2f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f)));
            var rd = go.GetComponent<ParticleSystemRenderer>();
            Material mat = null;
#if UNITY_EDITOR
            mat = Materiales.Particulas();
#endif
            if (mat == null) mat = new Material(Shader.Find("Sprites/Default"));
            rd.sharedMaterial = mat;
            ps.Play();
            Destroy(go, 2.5f);
        }

        // ------------------------------------------------------------------ interfaz
        void Estilos(float s)
        {
            if (estG == null)
            {
                estG = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
                estM = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
                estC = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                estL = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            }
            estG.fontSize = Mathf.RoundToInt(54 * s); estM.fontSize = Mathf.RoundToInt(24 * s);
            estC.fontSize = Mathf.RoundToInt(30 * s); estL.fontSize = Mathf.RoundToInt(19 * s);
        }

        static void Rel(Rect r, Color c) { var p = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = p; }

        static void Sombra(Rect r, string t, GUIStyle st, Color c, float s)
        {
            var o = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, c.a * 0.8f);
            GUI.Label(new Rect(r.x + 3 * s, r.y + 3 * s, r.width, r.height), t, st);
            st.normal.textColor = c; GUI.Label(r, t, st); st.normal.textColor = o;
        }

        void OnGUI()
        {
            var cr = ControlCarrera.Instancia;
            if (cr == null || !listo || ControlCarrera.Pausado || PantallaDividida.Activa) return;
            float s = Screen.height / 1080f;
            Estilos(s);

            string titulo = ConfigPartida.Nombre(Modo).ToUpper();
            if (Modo == ModoJuego.Contrarreloj && recordPrevio > 0f) titulo += "   ·   Récord " + ControlCarrera.Tiempo(recordPrevio);
            estC.fontSize = Mathf.RoundToInt(24 * s);
            Sombra(new Rect(0, 14 * s, Screen.width, 40 * s), titulo, estC, new Color(1f, 0.9f, 0.4f, 0.95f), s);
            estC.fontSize = Mathf.RoundToInt(30 * s);

            if (cr.Estado == EstadoCarrera.CuentaRegresiva)
            {
                estC.fontSize = Mathf.RoundToInt(28 * s);
                Sombra(new Rect(Screen.width * 0.5f - 480 * s, Screen.height * 0.58f, 960 * s, 130 * s), ConfigPartida.Descripcion(Modo), estC, Color.white, s);
                estC.fontSize = Mathf.RoundToInt(30 * s);
            }

            if (Modo == ModoJuego.Destructor || Modo == ModoJuego.PapaCaliente) BarrasSobreCoches(s);
            if (Modo != ModoJuego.Carrera && Modo != ModoJuego.Contrarreloj && iniciado && !terminado)
            {
                var jug = JugadorPart;
                if (Modo != ModoJuego.Monedas && jug != null && jug.fuera)
                    Sombra(new Rect(0, Screen.height * 0.22f, Screen.width, 60 * s), "¡FUERA DE LA ZONA! Regresa al centro", estC, new Color(1f, 0.35f, 0.3f), s);
                if (Modo == ModoJuego.PapaCaliente && holder != null && jug != null && holder == jug)
                    Sombra(new Rect(0, Screen.height * 0.30f, Screen.width, 60 * s), "¡TIENES LA PAPA! Choca a otro coche", estC, new Color(1f, 0.8f, 0.2f), s);
            }
        }

        void BarrasSobreCoches(float s)
        {
            var cam = Camera.main; if (cam == null) return;
            for (int i = 0; i < partes.Count; i++)
            {
                var p = partes[i];
                if (!p.vivo || p.c.esJugador) continue;
                Vector3 w = p.c.carro.transform.position + Vector3.up * 2.9f;
                if ((w - cam.transform.position).magnitude > 75f) continue;
                Vector3 sp = cam.WorldToScreenPoint(w);
                if (sp.z < 0f) continue;
                float x = sp.x, y = Screen.height - sp.y;
                float ancho = 90 * s, alto = 9 * s;
                Rel(new Rect(x - ancho * 0.5f - 2, y - 2, ancho + 4, alto + 4), new Color(0, 0, 0, 0.6f));
                Rel(new Rect(x - ancho * 0.5f, y, ancho * Mathf.Clamp01(p.vida / 100f), alto), Color.Lerp(new Color(0.9f, 0.2f, 0.15f), new Color(0.3f, 0.9f, 0.35f), p.vida / 100f));
                estL.alignment = TextAnchor.MiddleCenter;
                estL.fontSize = Mathf.RoundToInt(16 * s);
                Sombra(new Rect(x - 100 * s, y - 24 * s, 200 * s, 22 * s), (holder == p ? "PAPA! " : "") + p.c.nombre, estL, holder == p ? new Color(1f, 0.4f, 0.2f) : Color.white, s);
                estL.alignment = TextAnchor.MiddleLeft;
            }
        }

        /// <summary>Panel derecho del HUD en los modos que no usan vueltas.</summary>
        public void DibujarHUD(float s)
        {
            if (!listo) return;
            Estilos(s);
            var jug = JugadorPart;
            var cr = ControlCarrera.Instancia;
            Rect r1 = new Rect(Screen.width - 420 * s, 20 * s, 390 * s, 90 * s);
            Rect r2 = new Rect(Screen.width - 420 * s, 105 * s, 390 * s, 40 * s);
            Rect r3 = new Rect(Screen.width - 420 * s, 142 * s, 390 * s, 40 * s);
            float restante = 0f;
            if (iniciado && !terminado) restante = Mathf.Max(0f, duracionMonedas - (Time.time - tInicio));

            if (Modo == ModoJuego.Destructor)
            {
                Sombra(r1, "VIVOS " + Vivos() + "/" + partes.Count, estG, Color.white, s);
                bool fuera = jug != null && jug.fuera;
                Sombra(r2, "Zona segura: " + RadioZona.ToString("0") + " m", estM, fuera ? new Color(1f, 0.4f, 0.35f) : new Color(1f, 0.95f, 0.5f), s);
            }
            else if (Modo == ModoJuego.PapaCaliente)
            {
                Sombra(r1, "VIVOS " + Vivos() + "/" + partes.Count, estG, Color.white, s);
                Sombra(r2, holder != null ? "Papa: " + holder.c.nombre : "Papa: -", estM, new Color(1f, 0.55f, 0.25f), s);
                Sombra(r3, holder != null ? tPapa.ToString("0.0") + " s" : "", estM, Color.white, s);
            }
            else if (Modo == ModoJuego.Monedas)
            {
                Sombra(r1, (jug != null ? jug.puntos : 0) + " monedas", estG, new Color(1f, 0.85f, 0.2f), s);
                int m = Mathf.FloorToInt(restante / 60f);
                Sombra(r2, "Tiempo " + m + ":" + (restante - m * 60f).ToString("00"), estM, Color.white, s);
            }
            if (Modo != ModoJuego.Carrera && Modo != ModoJuego.Contrarreloj) TablaLateral(s);

            // barra de vida propia (arriba al centro)
            if ((Modo == ModoJuego.Destructor || Modo == ModoJuego.PapaCaliente) && jug != null)
            {
                float w = 460 * s, h = 24 * s, x = Screen.width * 0.5f - w * 0.5f, y = 62 * s;
                Rel(new Rect(x - 3, y - 3, w + 6, h + 6), new Color(0, 0, 0, 0.65f));
                Rel(new Rect(x, y, w * Mathf.Clamp01(jug.vida / 100f), h), Color.Lerp(new Color(0.9f, 0.2f, 0.15f), new Color(0.3f, 0.9f, 0.35f), jug.vida / 100f));
                estL.alignment = TextAnchor.MiddleCenter; estL.normal.textColor = Color.white;
                GUI.Label(new Rect(x, y, w, h), "VIDA " + Mathf.CeilToInt(jug.vida), estL);
                estL.alignment = TextAnchor.MiddleLeft;
            }
        }

        void TablaLateral(float s)
        {
            var l = new List<Part>(partes);
            if (Modo == ModoJuego.Monedas) l.Sort((a, b) => b.puntos.CompareTo(a.puntos));
            else l.Sort((a, b) => { if (a.vivo != b.vivo) return a.vivo ? -1 : 1; return b.vida.CompareTo(a.vida); });
            float ty = 210 * s;
            estL.fontSize = Mathf.RoundToInt(19 * s);
            for (int i = 0; i < l.Count; i++)
            {
                var p = l[i];
                var fila = new Rect(Screen.width - 330 * s, ty + i * 34 * s, 300 * s, 30 * s);
                Rel(fila, p.c.esJugador ? new Color(1f, 0.85f, 0.1f, 0.85f) : new Color(0, 0, 0, 0.45f));
                Rel(new Rect(fila.x, fila.y, 8 * s, fila.height), p.c.color);
                estL.normal.textColor = p.c.esJugador ? Color.black : (p.vivo ? Color.white : new Color(1, 1, 1, 0.4f));
                string der = Modo == ModoJuego.Monedas ? p.puntos.ToString() : (p.vivo ? Mathf.CeilToInt(p.vida) + "" : "X");
                GUI.Label(new Rect(fila.x + 16 * s, fila.y, 220 * s, fila.height), p.c.nombre, estL);
                estL.alignment = TextAnchor.MiddleRight;
                GUI.Label(new Rect(fila.x + 150 * s, fila.y, 140 * s, fila.height), der, estL);
                estL.alignment = TextAnchor.MiddleLeft;
            }
        }

        public void DibujarResultados(float s)
        {
            Estilos(s);
            var jug = JugadorPart;
            float w = 760 * s, h = (110 + final.Count * 46 + 90) * s;
            var panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            Rel(panel, new Color(0, 0, 0, 0.8f));
            int lugar = jug != null ? final.IndexOf(jug) + 1 : 0;
            string tit = lugar == 1 ? "¡GANASTE!" : (Modo != ModoJuego.Monedas && jug != null && !jug.vivo ? "ELIMINADO - Lugar " + lugar : "Lugar " + lugar);
            estC.normal.textColor = new Color(1f, 0.9f, 0.3f);
            GUI.Label(new Rect(panel.x, panel.y + 10 * s, w, 70 * s), tit, estC);
            estL.fontSize = Mathf.RoundToInt(28 * s);
            for (int i = 0; i < final.Count; i++)
            {
                var p = final[i];
                var fila = new Rect(panel.x + 30 * s, panel.y + 90 * s + i * 46 * s, w - 60 * s, 40 * s);
                if (p.c.esJugador) Rel(fila, new Color(1f, 0.85f, 0.1f, 0.85f));
                Rel(new Rect(fila.x, fila.y, 10 * s, fila.height), p.c.color);
                estL.normal.textColor = p.c.esJugador ? Color.black : Color.white;
                GUI.Label(new Rect(fila.x + 24 * s, fila.y, 380 * s, fila.height), (i + 1) + ". " + p.c.nombre, estL);
                string der;
                if (Modo == ModoJuego.Monedas) der = p.puntos + " monedas";
                else if (Modo == ModoJuego.Destructor) der = p.vivo ? "en pie · vida " + Mathf.CeilToInt(p.vida) : "destruido";
                else der = p.vivo ? "sobrevivió" : "explotó";
                estL.alignment = TextAnchor.MiddleRight;
                GUI.Label(new Rect(fila.x + 300 * s, fila.y, fila.width - 320 * s, fila.height), der, estL);
                estL.alignment = TextAnchor.MiddleLeft;
            }
            estL.fontSize = Mathf.RoundToInt(19 * s);
            estL.alignment = TextAnchor.MiddleCenter; estL.normal.textColor = Color.white;
            GUI.Label(new Rect(panel.x, panel.yMax - 60 * s, w, 40 * s), "Enter / A: jugar otra vez     ·     Esc / Start: menú", estL);
            estL.alignment = TextAnchor.MiddleLeft;
        }
    }
}
