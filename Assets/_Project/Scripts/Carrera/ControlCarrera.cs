using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zacakart.Carro;
using Zacakart.Pista;

namespace Zacakart.Carrera
{
    public enum EstadoCarrera { CuentaRegresiva, EnCurso, Terminada }

    /// <summary>Datos de un coche dentro de la carrera (jugador o bot).</summary>
    public class Corredor
    {
        public string nombre;
        public bool esJugador;
        public ControladorCarro carro;
        public Color color = Color.white;

        public int abs;              // índice acumulado de circuito, relativo a la meta (puede ser negativo en la parrilla)
        public float frac;
        public float Progreso { get { return abs + frac; } }
        public int vueltasCompletas; // 0 antes de cruzar la meta
        public bool termino;
        public float tiempoFinal;
        public int posicion;
        public float inicioVuelta;
        public float mejorVuelta = float.MaxValue;
        public float ultimaVuelta;
    }

    /// <summary>
    /// Controla la carrera: cuenta regresiva 3-2-1, vueltas, posiciones y resultados.
    /// Mide el avance de cada coche sobre los puntos del circuito.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class ControlCarrera : MonoBehaviour
    {
        public static ControlCarrera Instancia { get; private set; }
        public static bool Pausado;

        public int totalVueltas = 3;
        public int indiceMeta;           // índice del circuito donde está la meta (lo asigna el constructor)
        public float esperaInicial = 1.5f;
        public float segundosCuenta = 3f;

        public EstadoCarrera Estado { get; private set; }
        public IReadOnlyList<Corredor> Corredores { get { return corredores; } }
        public Corredor Jugador { get; private set; }
        public int CuentaNumero { get; private set; }     // 3,2,1 ... 0 = ¡YA!
        public float TiempoCarrera { get { return Estado == EstadoCarrera.CuentaRegresiva ? 0f : (finJugador > 0f ? finJugador : Time.time - t0); } }
        public float TiempoYa { get { return Time.time - tYa; } }
        public bool UsaVueltas { get { var m = ConfigPartida.Modo; return m == ModoJuego.Carrera || m == ModoJuego.Contrarreloj; } }
        public bool PuedeActuar { get { return Estado != EstadoCarrera.CuentaRegresiva; } }

        public event Action<int> AlContar;                // 3,2,1,0
        public event Action<Corredor, int> AlNuevaVuelta; // corredor, vuelta que empieza
        public event Action<Corredor> AlTerminar;

        readonly List<Corredor> corredores = new List<Corredor>();
        readonly List<Corredor> orden = new List<Corredor>();
        readonly List<Corredor> humanos = new List<Corredor>();
        float tCuenta, t0, tYa, finJugador;
        int ultimoNumero = -1;
        Circuito circuito;

        void Awake()
        {
            Instancia = this;
            Pausado = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Start()
        {
            circuito = Circuito.Instancia;
            PantallaDividida.CrearSiHaceFalta();
            Zacakart.Vehiculos.AplicadorVehiculos.AplicarATodos();
            foreach (var c in ControladorCarro.Todos)
            {
                if (c == null) continue;
                var cor = new Corredor { carro = c, nombre = c.name, esJugador = c.GetComponent<EntradaJugador>() != null };
                if (cor.esJugador)
                {
                    if (PantallaDividida.Activa) humanos.Add(cor); else cor.nombre = "Tú";
                    if (!PantallaDividida.Activa || Jugador == null || c.name == "Jugador 1") Jugador = cor;
                }
                var b = c.carroceria != null ? c.carroceria.Find("Base") : null;
                if (b != null)
                {
                    var r = b.GetComponent<Renderer>();
                    if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor")) cor.color = r.sharedMaterial.GetColor("_BaseColor");
                }
                SincronizarGlobal(cor);
                c.Bloqueado = true;
                var cc = c; var co = cor;
                c.AlReaparecer = () => Reaparecer(co);
                corredores.Add(cor);
                orden.Add(cor);
            }
            Estado = EstadoCarrera.CuentaRegresiva;
            tCuenta = Time.time + esperaInicial + segundosCuenta;
            CuentaNumero = -1;
        }

        int N { get { return circuito == null ? 0 : circuito.Cantidad; } }

        int PuntoLocal(int abs) { int n = N; return (((indiceMeta + abs) % n) + n) % n; }

        void SincronizarGlobal(Corredor c)
        {
            int n = N; if (n == 0) return;
            int cercano = circuito.MasCercano(c.carro.transform.position);
            int rel = (((cercano - indiceMeta) % n) + n) % n;
            if (rel >= n / 2) rel -= n;
            c.abs = rel; c.frac = 0f;
        }

        void Update()
        {
            if (circuito == null || N == 0) return;
            float t = Time.time;

            if (Estado == EstadoCarrera.CuentaRegresiva)
            {
                float resta = tCuenta - t;
                if (resta <= 0f)
                {
                    Estado = EstadoCarrera.EnCurso;
                    t0 = t; tYa = t;
                    foreach (var c in corredores) { c.carro.Bloqueado = false; c.inicioVuelta = t; }
                    CuentaNumero = 0;
                    if (AlContar != null) AlContar(0);
                }
                else
                {
                    int tope = Mathf.CeilToInt(segundosCuenta);
                    int n = resta > segundosCuenta ? int.MaxValue : Mathf.CeilToInt(resta);
                    if (n != ultimoNumero)
                    {
                        ultimoNumero = n;
                        if (n >= 1 && n <= tope) { CuentaNumero = n; if (AlContar != null) AlContar(n); }
                    }
                }
            }

            for (int i = 0; i < corredores.Count; i++) Medir(corredores[i], t);
            Ordenar();

            bool fin = Jugador != null && Jugador.termino;
            float tFin = fin ? Jugador.tiempoFinal : 0f;
            if (PantallaDividida.Activa && humanos.Count > 0)
            {
                fin = true;
                for (int h = 0; h < humanos.Count; h++) { if (!humanos[h].termino) fin = false; else tFin = Mathf.Max(tFin, humanos[h].tiempoFinal); }
            }
            if (Estado == EstadoCarrera.EnCurso && fin)
            {
                Estado = EstadoCarrera.Terminada;
                finJugador = tFin;
            }
        }

        void Medir(Corredor c, float t)
        {
            if (c.carro == null) return;
            Vector3 pos = c.carro.transform.position;
            int mejor = c.abs; float dMejor = float.MaxValue;
            for (int off = -4; off <= 20; off++)
            {
                Vector3 p = circuito.Punto(PuntoLocal(c.abs + off));
                float dx = p.x - pos.x, dz = p.z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < dMejor) { dMejor = d; mejor = c.abs + off; }
            }
            if (dMejor > 40f * 40f)
            {
                // se perdió (teletransporte o caída): busca en todo el circuito
                SincronizarGlobal(c);
                mejor = c.abs; Vector3 p0 = circuito.Punto(PuntoLocal(mejor));
                dMejor = (p0.x - pos.x) * (p0.x - pos.x) + (p0.z - pos.z) * (p0.z - pos.z);
            }
            c.abs = mejor;
            Vector3 a = circuito.Punto(PuntoLocal(mejor - 1)), b = circuito.Punto(PuntoLocal(mejor)), d2 = circuito.Punto(PuntoLocal(mejor + 1));
            Vector3 dir = d2 - a; dir.y = 0f;
            float largo = Mathf.Max(0.1f, (d2 - b).magnitude);
            float along = dir.sqrMagnitude > 0.001f ? Vector3.Dot(new Vector3(pos.x - b.x, 0f, pos.z - b.z), dir.normalized) : 0f;
            c.frac = Mathf.Clamp(along / largo, -0.5f, 0.5f);

            if (Estado == EstadoCarrera.CuentaRegresiva || c.termino || !UsaVueltas) return;

            int vueltas = Mathf.FloorToInt(c.Progreso / N);
            if (vueltas < 0) vueltas = 0;
            if (vueltas > c.vueltasCompletas)
            {
                c.vueltasCompletas = vueltas;
                float dur = t - c.inicioVuelta;
                c.ultimaVuelta = dur; if (dur < c.mejorVuelta) c.mejorVuelta = dur;
                c.inicioVuelta = t;
                if (vueltas >= totalVueltas)
                {
                    c.termino = true;
                    c.tiempoFinal = t - t0;
                    PonerPiloto(c);
                    if (AlTerminar != null) AlTerminar(c);
                }
                else if (AlNuevaVuelta != null) AlNuevaVuelta(c, vueltas + 1);
            }
            else if (vueltas < c.vueltasCompletas)
            {
                c.vueltasCompletas = vueltas; // retrocedió (reapareció antes de la meta)
            }
        }

        void PonerPiloto(Corredor c)
        {
            if (c.carro.GetComponent<EntradaIA>() != null && !c.esJugador) return;
            var ia = c.carro.GetComponent<EntradaIA>();
            if (ia == null) ia = c.carro.gameObject.AddComponent<EntradaIA>();
            ia.velocidadObjetivoMax = 17f;
            var ej = c.carro.GetComponent<EntradaJugador>();
            if (ej != null) ej.enabled = false;
            c.carro.Entrada = ia;
        }

        void Ordenar()
        {
            orden.Sort((x, y) =>
            {
                if (x.termino && y.termino) return x.tiempoFinal.CompareTo(y.tiempoFinal);
                if (x.termino) return -1;
                if (y.termino) return 1;
                return y.Progreso.CompareTo(x.Progreso);
            });
            for (int i = 0; i < orden.Count; i++) orden[i].posicion = i + 1;
        }

        /// <summary>Lo usan los modos sin vueltas (Destructor, Papa caliente, Monedas) para cerrar la partida.</summary>
        public void TerminarModo() { if (Estado != EstadoCarrera.Terminada) { Estado = EstadoCarrera.Terminada; finJugador = Mathf.Max(0.01f, Time.time - t0); } }

        public IReadOnlyList<Corredor> Clasificacion { get { return orden; } }
        public int Total { get { return corredores.Count; } }

        public Corredor Buscar(ControladorCarro c)
        {
            for (int i = 0; i < corredores.Count; i++) if (corredores[i].carro == c) return corredores[i];
            return null;
        }

        /// <summary>Pone al coche sobre el circuito, mirando hacia adelante, en el punto donde iba.</summary>
        void Reaparecer(Corredor c)
        {
            if (circuito == null || N == 0) return;
            int i = PuntoLocal(c.abs);
            Vector3 p = circuito.Punto(i); p.y = 0.55f;
            Vector3 d = circuito.Punto(i + 1) - circuito.Punto(i); d.y = 0f;
            c.carro.Colocar(p, Quaternion.LookRotation(d));
        }

        public void Reiniciar()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Pausado = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static string Tiempo(float s)
        {
            if (s <= 0f || s >= 99999f) return "--:--.-";
            int m = Mathf.FloorToInt(s / 60f);
            return m + ":" + (s - m * 60f).ToString("00.0");
        }
    }
}
