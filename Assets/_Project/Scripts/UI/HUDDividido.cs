using UnityEngine;
using UnityEngine.InputSystem;
using Zacakart.Carrera;
using Zacakart.Carro;
using Zacakart.Pista;
using Zacakart.Poderes;

namespace Zacakart.UI
{
    /// <summary>HUD de la pantalla dividida: velocidad, poderes, posición y vuelta dentro de cada viewport + minimapa y resultados al centro.</summary>
    public class HUDDividido : MonoBehaviour
    {
        PantallaDividida pd;
        ControlCarrera cr;
        readonly MiniMapa mapa = new MiniMapa();
        string[] aviso = new string[4], avisoVuelta = new string[4];
        float[] tAviso = new float[4], tVuelta = new float[4];
        float tTerm = -1f, tInicio;
        GUIStyle st;

        void Start()
        {
            pd = PantallaDividida.Instancia; cr = ControlCarrera.Instancia;
            tInicio = Time.time;
            if (pd == null) return;
            for (int i = 0; i < pd.Jugadores.Count; i++)
            {
                int n = i;
                var j = pd.Jugadores[i];
                if (j.efectos != null) j.efectos.Mensaje += s => { aviso[n] = s; tAviso[n] = Time.time; };
                if (j.inventario != null) j.inventario.Mensaje += s => { aviso[n] = s; tAviso[n] = Time.time; };
            }
            if (cr != null) cr.AlNuevaVuelta += AlVuelta;
        }

        void OnDestroy() { if (cr != null) cr.AlNuevaVuelta -= AlVuelta; }

        void AlVuelta(Corredor c, int vuelta)
        {
            if (pd == null) return;
            for (int i = 0; i < pd.Jugadores.Count; i++)
                if (pd.Jugadores[i].carro == c.carro)
                {
                    avisoVuelta[i] = vuelta == cr.totalVueltas ? "¡ÚLTIMA VUELTA!" : "Vuelta " + vuelta;
                    tVuelta[i] = Time.time;
                }
        }

        void Update()
        {
            if (!mapa.Listo && Circuito.Instancia != null) mapa.Construir(Circuito.Instancia);
            if (cr != null && cr.Estado == EstadoCarrera.Terminada && !ControlCarrera.Pausado)
            {
                if (tTerm < 0f) tTerm = Time.time;
                bool otra = Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
                foreach (var g in Gamepad.all) if (g.buttonSouth.wasPressedThisFrame) otra = true;
                if (otra && Time.time - tTerm > 1.5f) cr.Reiniciar();
            }
        }

        void Texto(Rect r, string t, int size, TextAnchor a, Color c, bool negrita = true)
        {
            if (st == null) st = new GUIStyle(GUI.skin.label);
            st.fontSize = Mathf.Max(8, size); st.alignment = a; st.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
            st.normal.textColor = new Color(0, 0, 0, c.a * 0.8f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, st);
            st.normal.textColor = c;
            GUI.Label(r, t, st);
        }

        static void Relleno(Rect r, Color c)
        {
            var prev = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        void OnGUI()
        {
            if (pd == null || cr == null) return;
            float W = Screen.width, H = Screen.height;
            int n = pd.Jugadores.Count;

            for (int i = 0; i < n; i++) DibujarJugador(i, pd.Jugadores[i], W, H);

            // líneas divisorias
            Relleno(new Rect(W * 0.5f - 2, 0, 4, H), Color.black);
            if (n >= 3) Relleno(new Rect(0, H * 0.5f - 2, W, 4), Color.black);

            float s = H / 1080f;
            if (n == 3)
            {
                // cuarto cuadrante libre: minimapa y tabla
                var q = new Rect(W * 0.5f + 6, H * 0.5f + 6, W * 0.5f - 12, H * 0.5f - 12);
                Relleno(q, new Color(0.05f, 0.07f, 0.12f, 1f));
                if (mapa.Listo)
                {
                    float alto = q.height * 0.9f, ancho = Mathf.Min(alto * mapa.Aspecto, q.width * 0.55f);
                    alto = ancho / mapa.Aspecto;
                    mapa.Dibujar(new Rect(q.x + 12, q.y + (q.height - alto) * 0.5f, ancho, alto), cr, s);
                }
                var clas = cr.Clasificacion;
                for (int i = 0; i < clas.Count; i++)
                {
                    var fila = new Rect(q.xMax - 250 * s - 10, q.y + 12 + i * 34 * s, 250 * s, 30 * s);
                    Relleno(fila, clas[i].esJugador ? new Color(1f, 0.85f, 0.1f, 0.85f) : new Color(0, 0, 0, 0.5f));
                    Relleno(new Rect(fila.x, fila.y, 8 * s, fila.height), clas[i].color);
                    Texto(new Rect(fila.x + 14 * s, fila.y, fila.width, fila.height), (i + 1) + ". " + clas[i].nombre, Mathf.RoundToInt(20 * s), TextAnchor.MiddleLeft, clas[i].esJugador ? Color.black : Color.white);
                }
            }
            else if (mapa.Listo)
            {
                float alto = 150 * s, ancho = Mathf.Min(alto * mapa.Aspecto, 330 * s);
                alto = ancho / mapa.Aspecto;
                var prev = GUI.color; GUI.color = new Color(1, 1, 1, 0.85f);
                mapa.Dibujar(new Rect(W * 0.5f - ancho * 0.5f, H * 0.5f - alto * 0.5f, ancho, alto), cr, s * 0.8f);
                GUI.color = prev;
            }

            // cuenta regresiva compartida
            int big = Mathf.RoundToInt(190 * s);
            var rc = new Rect(0, H * 0.18f, W, 260 * s);
            if (cr.Estado == EstadoCarrera.CuentaRegresiva && cr.CuentaNumero > 0)
                Texto(rc, cr.CuentaNumero.ToString(), big, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f));
            else if (cr.Estado == EstadoCarrera.EnCurso && cr.TiempoYa < 1.1f)
                Texto(rc, "¡YA!", big, TextAnchor.MiddleCenter, new Color(0.4f, 1f, 0.5f, Mathf.Clamp01(1.1f - cr.TiempoYa)));

            if (cr.Estado == EstadoCarrera.Terminada && !ControlCarrera.Pausado) Resultados(W, H, s);
        }

        void DibujarJugador(int i, JugadorLocal j, float W, float H)
        {
            var vp = j.cam != null ? j.cam.rect : PantallaDividida.Viewport(i, pd.Cantidad);
            var r = new Rect(vp.x * W, (1f - vp.y - vp.height) * H, vp.width * W, vp.height * H);
            float k = Mathf.Min(r.width / 960f, r.height / 540f);
            var cor = cr.Buscar(j.carro);

            // etiqueta del jugador
            Color col = cor != null ? cor.color : Color.white;
            Relleno(new Rect(r.x + 8 * k, r.y + 8 * k, 250 * k, 30 * k), new Color(0, 0, 0, 0.55f));
            Relleno(new Rect(r.x + 8 * k, r.y + 8 * k, 10 * k, 30 * k), col);
            Texto(new Rect(r.x + 24 * k, r.y + 8 * k, 240 * k, 30 * k), "J" + j.numero + " · " + j.entrada.NombreDispositivo, Mathf.RoundToInt(17 * k), TextAnchor.MiddleLeft, Color.white);

            // velocidad
            int kmh = Mathf.RoundToInt(Mathf.Abs(j.carro.VelocidadAdelante) * 3.6f);
            bool izq = i % 2 == 0;
            Texto(new Rect(izq ? r.x + 15 * k : r.xMax - 250 * k, r.yMax - 66 * k, 235 * k, 52 * k), kmh + " km/h", Mathf.RoundToInt(36 * k), izq ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, Color.white);

            // posición, vuelta y tiempo
            if (cor != null)
            {
                Texto(new Rect(r.xMax - 230 * k, r.y + 6 * k, 215 * k, 56 * k), "P" + cor.posicion + "/" + cr.Total, Mathf.RoundToInt(44 * k), TextAnchor.MiddleRight, Color.white);
                int vuelta = Mathf.Clamp(cor.vueltasCompletas + 1, 1, cr.totalVueltas);
                if (cor.termino) vuelta = cr.totalVueltas;
                Texto(new Rect(r.xMax - 230 * k, r.y + 58 * k, 215 * k, 28 * k), "Vuelta " + vuelta + "/" + cr.totalVueltas, Mathf.RoundToInt(20 * k), TextAnchor.MiddleRight, new Color(1f, 0.95f, 0.5f));
                Texto(new Rect(r.xMax - 230 * k, r.y + 84 * k, 215 * k, 28 * k), ControlCarrera.Tiempo(cor.termino ? cor.tiempoFinal : cr.TiempoCarrera), Mathf.RoundToInt(20 * k), TextAnchor.MiddleRight, Color.white);
            }

            // poderes
            if (j.inventario != null)
            {
                float w = 84 * k, h = 38 * k, sep = 8 * k;
                float total = InventarioPoderes.Max * w + (InventarioPoderes.Max - 1) * sep;
                float x0 = r.center.x - total * 0.5f, y = r.yMax - 54 * k;
                var lista = j.inventario.Slots;
                for (int p = 0; p < InventarioPoderes.Max; p++)
                {
                    var rp = new Rect(x0 + p * (w + sep), y, w, h);
                    bool lleno = p < lista.Count;
                    if (lleno && p == j.inventario.Seleccionado) Relleno(new Rect(rp.x - 3 * k, rp.y - 3 * k, rp.width + 6 * k, rp.height + 6 * k), new Color(1f, 0.95f, 0.3f));
                    Relleno(rp, lleno ? InfoPoderes.Color(lista[p]) * 0.9f : new Color(0.1f, 0.1f, 0.1f, 0.55f));
                    Texto(rp, lleno ? InfoPoderes.Nombre(lista[p]) : "—", Mathf.RoundToInt(15 * k), TextAnchor.MiddleCenter, lleno ? Color.white : new Color(1, 1, 1, 0.35f));
                }
            }

            if (j.efectos != null && j.efectos.TieneEscudo)
                Texto(new Rect(r.x + 10 * k, r.y + 44 * k, 220 * k, 26 * k), "ESCUDO " + j.efectos.TiempoEscudo.ToString("0.0") + "s", Mathf.RoundToInt(18 * k), TextAnchor.MiddleLeft, new Color(0.4f, 0.75f, 1f));

            if (!string.IsNullOrEmpty(aviso[i]) && Time.time - tAviso[i] < 2.5f)
                Texto(new Rect(r.x, r.y + 110 * k, r.width, 40 * k), aviso[i], Mathf.RoundToInt(24 * k), TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.4f, Mathf.Clamp01((2.5f - (Time.time - tAviso[i])) * 2f)));
            if (!string.IsNullOrEmpty(avisoVuelta[i]) && Time.time - tVuelta[i] < 2.2f)
                Texto(new Rect(r.x, r.y + r.height * 0.3f, r.width, 50 * k), avisoVuelta[i], Mathf.RoundToInt(34 * k), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, Mathf.Clamp01((2.2f - (Time.time - tVuelta[i])) * 2f)));

            // controles al inicio
            if (Time.time - tInicio < 9f || cr.Estado == EstadoCarrera.CuentaRegresiva)
                Texto(new Rect(r.x, r.yMax - 100 * k, r.width, 30 * k), j.entrada.Ayuda, Mathf.RoundToInt(14 * k), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.9f), false);

            if (cor != null && cor.termino)
            {
                Relleno(new Rect(r.x, r.y + r.height * 0.4f, r.width, 80 * k), new Color(0, 0, 0, 0.6f));
                Texto(new Rect(r.x, r.y + r.height * 0.4f, r.width, 80 * k), cor.posicion == 1 ? "¡GANASTE!" : "META · Lugar " + cor.posicion, Mathf.RoundToInt(40 * k), TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f));
            }
        }

        void Resultados(float W, float H, float s)
        {
            var clas = cr.Clasificacion;
            float w = 760 * s, h = (110 + clas.Count * 46 + 90) * s;
            var panel = new Rect(W * 0.5f - w * 0.5f, H * 0.5f - h * 0.5f, w, h);
            Relleno(panel, new Color(0, 0, 0, 0.82f));
            Texto(new Rect(panel.x, panel.y + 10 * s, w, 70 * s), "RESULTADOS", Mathf.RoundToInt(48 * s), TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f));
            for (int i = 0; i < clas.Count; i++)
            {
                var c = clas[i];
                var fila = new Rect(panel.x + 30 * s, panel.y + 90 * s + i * 46 * s, w - 60 * s, 40 * s);
                if (c.esJugador) Relleno(fila, new Color(1f, 0.85f, 0.1f, 0.85f));
                Relleno(new Rect(fila.x, fila.y, 10 * s, fila.height), c.color);
                var tc = c.esJugador ? Color.black : Color.white;
                Texto(new Rect(fila.x + 24 * s, fila.y, 380 * s, fila.height), (i + 1) + ". " + c.nombre, Mathf.RoundToInt(28 * s), TextAnchor.MiddleLeft, tc);
                Texto(new Rect(fila.x + 380 * s, fila.y, fila.width - 400 * s, fila.height), c.termino ? ControlCarrera.Tiempo(c.tiempoFinal) : "en pista", Mathf.RoundToInt(28 * s), TextAnchor.MiddleRight, tc);
            }
            Texto(new Rect(panel.x, panel.yMax - 60 * s, w, 40 * s), "Enter / A: otra carrera     ·     Esc: pausa", Mathf.RoundToInt(20 * s), TextAnchor.MiddleCenter, Color.white, false);
        }
    }
}
