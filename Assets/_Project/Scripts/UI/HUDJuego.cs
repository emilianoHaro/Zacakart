using UnityEngine;
using UnityEngine.InputSystem;
using Zacakart.Carrera;
using Zacakart.Carro;
using Zacakart.Pista;
using Zacakart.Poderes;

namespace Zacakart.UI
{
    /// <summary>HUD (IMGUI): velocidad, poderes, posición, vueltas, tiempo, cuenta regresiva, minimapa y resultados.</summary>
    public class HUDJuego : MonoBehaviour
    {
        ControladorCarro carro;
        EfectosCarro efectos;
        InventarioPoderes inventario;
        ControlCarrera carrera;
        readonly MiniMapa mapa = new MiniMapa();

        string aviso = "";
        float tAviso;
        bool ayuda = true;
        float tTerm = -1f;
        string avisoVuelta = ""; float tVuelta;
        GUIStyle estGrande, estMedio, estChico, estCentro, estEnorme, estLista;

        void Start()
        {
            var entrada = FindAnyObjectByType<EntradaJugador>();
            if (entrada == null) return;
            carro = entrada.GetComponent<ControladorCarro>();
            efectos = entrada.GetComponent<EfectosCarro>();
            inventario = entrada.GetComponent<InventarioPoderes>();
            carrera = ControlCarrera.Instancia;
            if (efectos != null) efectos.Mensaje += Avisar;
            if (inventario != null) inventario.Mensaje += Avisar;
            if (carrera != null) carrera.AlNuevaVuelta += AlNuevaVuelta;
        }

        void OnDestroy() { if (carrera != null) carrera.AlNuevaVuelta -= AlNuevaVuelta; }

        void AlNuevaVuelta(Corredor c, int vuelta)
        {
            if (!c.esJugador) return;
            avisoVuelta = vuelta == carrera.totalVueltas ? "¡ÚLTIMA VUELTA!" : "Vuelta " + vuelta;
            tVuelta = Time.time;
        }

        void Avisar(string s) { aviso = s; tAviso = Time.time; }

        void Update()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            if (k != null && k.f1Key.wasPressedThisFrame) ayuda = !ayuda;
            if (!mapa.Listo && Circuito.Instancia != null) mapa.Construir(Circuito.Instancia);
            if (carrera != null && carrera.Estado == EstadoCarrera.Terminada && !ControlCarrera.Pausado)
            {
                if (tTerm < 0f) tTerm = Time.time;
                bool otra = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame);
                if (otra && Time.time - tTerm > 1.5f) carrera.Reiniciar();
            }
        }

        void Estilos(float s)
        {
            if (estGrande == null)
            {
                estGrande = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
                estMedio = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                estChico = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft };
                estCentro = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                estEnorme = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                estLista = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            }
            estGrande.fontSize = Mathf.RoundToInt(54 * s);
            estMedio.fontSize = Mathf.RoundToInt(24 * s);
            estChico.fontSize = Mathf.RoundToInt(17 * s);
            estCentro.fontSize = Mathf.RoundToInt(36 * s);
            estEnorme.fontSize = Mathf.RoundToInt(190 * s);
            estLista.fontSize = Mathf.RoundToInt(30 * s);
        }

        void Relleno(Rect r, Color c)
        {
            var prev = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        void Sombra(Rect r, string t, GUIStyle st, Color c, float s)
        {
            var o = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, c.a * 0.8f);
            GUI.Label(new Rect(r.x + 3 * s, r.y + 3 * s, r.width, r.height), t, st);
            st.normal.textColor = c;
            GUI.Label(r, t, st);
            st.normal.textColor = o;
        }

        void OnGUI()
        {
            if (carro == null) return;
            float s = Screen.height / 1080f;
            Estilos(s);

            // velocidad
            int kmh = Mathf.RoundToInt(Mathf.Abs(carro.VelocidadAdelante) * 3.6f);
            estGrande.normal.textColor = Color.white;
            GUI.Label(new Rect(Screen.width - 360 * s, Screen.height - 130 * s, 330 * s, 90 * s), kmh + " km/h", estGrande);

            // barra de derrape
            if (carro.Derrapando)
            {
                float w = 300 * s, h = 18 * s;
                float x = Screen.width * 0.5f - w * 0.5f, y = Screen.height - 220 * s;
                Relleno(new Rect(x, y, w, h), new Color(0, 0, 0, 0.5f));
                float k = Mathf.Clamp01(carro.CargaDerrape / carro.tiempoMini2);
                Color c = carro.NivelMini == 2 ? new Color(1f, 0.4f, 0.1f) : (carro.NivelMini == 1 ? new Color(1f, 0.85f, 0.2f) : new Color(0.7f, 0.7f, 0.7f));
                Relleno(new Rect(x, y, w * k, h), c);
            }

            // espacios de poderes
            if (inventario != null)
            {
                float w = 170 * s, h = 110 * s, sep = 22 * s;
                float total = InventarioPoderes.Max * w + (InventarioPoderes.Max - 1) * sep;
                float x0 = Screen.width * 0.5f - total * 0.5f;
                float y = Screen.height - 150 * s;
                var lista = inventario.Slots;
                for (int i = 0; i < InventarioPoderes.Max; i++)
                {
                    var r = new Rect(x0 + i * (w + sep), y, w, h);
                    bool lleno = i < lista.Count;
                    bool sel = lleno && i == inventario.Seleccionado;
                    if (sel) Relleno(new Rect(r.x - 6 * s, r.y - 6 * s, r.width + 12 * s, r.height + 12 * s), new Color(1f, 0.95f, 0.3f, 1f));
                    Relleno(r, lleno ? InfoPoderes.Color(lista[i]) * 0.9f : new Color(0.1f, 0.1f, 0.1f, 0.55f));
                    estMedio.normal.textColor = lleno ? Color.white : new Color(1, 1, 1, 0.35f);
                    GUI.Label(r, lleno ? InfoPoderes.Nombre(lista[i]) : "vacío", estMedio);
                }
                estChico.normal.textColor = Color.white;
                estChico.alignment = TextAnchor.UpperCenter;
                GUI.Label(new Rect(x0, y + h + 10 * s, total, 26 * s), "◄ Q / LB      F / Y usar      E / RB ►", estChico);
                estChico.alignment = TextAnchor.UpperLeft;
            }

            // datos de carrera
            if (carrera != null && carrera.Jugador != null)
            {
                var jug = carrera.Jugador;
                if (carrera.UsaVueltas)
                {
                string pos = jug.posicion + "/" + carrera.Total;
                estGrande.alignment = TextAnchor.MiddleRight;
                var rPos = new Rect(Screen.width - 420 * s, 20 * s, 390 * s, 90 * s);
                Sombra(rPos, "P" + pos, estGrande, Color.white, s);
                int vuelta = Mathf.Clamp(jug.vueltasCompletas + 1, 1, carrera.totalVueltas);
                if (jug.termino) vuelta = carrera.totalVueltas;
                estMedio.alignment = TextAnchor.MiddleRight;
                Sombra(new Rect(Screen.width - 420 * s, 105 * s, 390 * s, 40 * s), "Vuelta " + vuelta + "/" + carrera.totalVueltas, estMedio, new Color(1f, 0.95f, 0.5f), s);
                Sombra(new Rect(Screen.width - 420 * s, 142 * s, 390 * s, 40 * s), ControlCarrera.Tiempo(carrera.TiempoCarrera), estMedio, Color.white, s);
                estMedio.alignment = TextAnchor.MiddleCenter;
                }
                else if (ControlModo.Instancia != null) ControlModo.Instancia.DibujarHUD(s);

                // minimapa
                if (mapa.Listo)
                {
                    float alto = 190 * s, ancho = Mathf.Min(alto * mapa.Aspecto, 520 * s);
                    alto = ancho / mapa.Aspecto;
                    mapa.Dibujar(new Rect(24 * s, Screen.height - alto - 24 * s, ancho, alto), carrera, s);
                }

                if (carrera.UsaVueltas)
                {
                // tabla de posiciones lateral
                var clas = carrera.Clasificacion;
                float ty = 210 * s;
                for (int i = 0; i < clas.Count; i++)
                {
                    var c = clas[i];
                    var fila = new Rect(Screen.width - 330 * s, ty + i * 34 * s, 300 * s, 30 * s);
                    Relleno(fila, c.esJugador ? new Color(1f, 0.85f, 0.1f, 0.85f) : new Color(0, 0, 0, 0.45f));
                    Relleno(new Rect(fila.x, fila.y, 8 * s, fila.height), c.color);
                    estChico.normal.textColor = c.esJugador ? Color.black : Color.white;
                    estChico.fontSize = Mathf.RoundToInt(19 * s);
                    GUI.Label(new Rect(fila.x + 16 * s, fila.y + 2 * s, fila.width, fila.height), (i + 1) + ". " + c.nombre, estChico);
                }
                estChico.fontSize = Mathf.RoundToInt(17 * s);
                }

                // cuenta regresiva
                if (carrera.Estado == EstadoCarrera.CuentaRegresiva && carrera.CuentaNumero > 0)
                    Sombra(new Rect(0, Screen.height * 0.18f, Screen.width, 260 * s), carrera.CuentaNumero.ToString(), estEnorme, new Color(1f, 0.9f, 0.3f), s);
                else if (carrera.Estado == EstadoCarrera.EnCurso && carrera.TiempoYa < 1.1f)
                    Sombra(new Rect(0, Screen.height * 0.18f, Screen.width, 260 * s), "¡YA!", estEnorme, new Color(0.4f, 1f, 0.5f, Mathf.Clamp01(1.1f - carrera.TiempoYa)), s);

                // aviso de vuelta
                if (avisoVuelta.Length > 0 && Time.time - tVuelta < 2.2f)
                {
                    float a = Mathf.Clamp01((2.2f - (Time.time - tVuelta)) * 2f);
                    Sombra(new Rect(0, Screen.height * 0.28f, Screen.width, 70 * s), avisoVuelta, estCentro, new Color(1f, 1f, 1f, a), s);
                }

                if (carrera.Estado == EstadoCarrera.Terminada && !ControlCarrera.Pausado)
                {
                    if (carrera.UsaVueltas) Resultados(carrera, s);
                    else if (ControlModo.Instancia != null) ControlModo.Instancia.DibujarResultados(s);
                }
            }

            // aviso
            if (aviso.Length > 0 && Time.time - tAviso < 2.5f)
            {
                float a = Mathf.Clamp01((2.5f - (Time.time - tAviso)) * 2f);
                estCentro.normal.textColor = new Color(1f, 0.95f, 0.4f, a);
                GUI.Label(new Rect(0, 90 * s, Screen.width, 60 * s), aviso, estCentro);
            }

            // estados
            if (efectos != null && efectos.TieneEscudo)
            {
                estMedio.normal.textColor = new Color(0.4f, 0.75f, 1f);
                GUI.Label(new Rect(20 * s, Screen.height - 270 * s, 300 * s, 40 * s), "ESCUDO " + efectos.TiempoEscudo.ToString("0.0") + "s", estMedio);
            }

            // ayuda
            if (ayuda)
            {
                estChico.normal.textColor = new Color(1, 1, 1, 0.9f);
                string txt =
                    "TECLADO: W/S acelerar-frenar · A/D girar · Shift/Espacio derrapar · F usar poder · Q/E cambiar poder · H claxon · R reaparecer · Esc pausa\n" +
                    "CONTROL: RT acelerar · LT frenar · stick izq girar · A derrapar · Y usar poder · LB/RB cambiar · B claxon · Start pausa";
                if (Debug.isDebugBuild) txt += "\nPRUEBA (dar poder): 1 Nitro · 2 Escudo · 3 Aceite · 4 Cohete · 5 Patrulla · 6 Stop";
                txt += "     (F1 oculta esta ayuda)";
                GUI.Label(new Rect(20 * s, 16 * s, 760 * s, 300 * s), txt, estChico);
            }
        }

        void Resultados(ControlCarrera cr, float s)
        {
            float w = 760 * s, h = (110 + cr.Total * 46 + 90) * s;
            var panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            Relleno(panel, new Color(0, 0, 0, 0.78f));
            estCentro.normal.textColor = new Color(1f, 0.9f, 0.3f);
            GUI.Label(new Rect(panel.x, panel.y + 10 * s, w, 70 * s), cr.Jugador.posicion == 1 ? "¡GANASTE!" : "META - Lugar " + cr.Jugador.posicion, estCentro);
            var clas = cr.Clasificacion;
            for (int i = 0; i < clas.Count; i++)
            {
                var c = clas[i];
                var fila = new Rect(panel.x + 30 * s, panel.y + 90 * s + i * 46 * s, w - 60 * s, 40 * s);
                if (c.esJugador) Relleno(fila, new Color(1f, 0.85f, 0.1f, 0.85f));
                Relleno(new Rect(fila.x, fila.y, 10 * s, fila.height), c.color);
                estLista.normal.textColor = c.esJugador ? Color.black : Color.white;
                GUI.Label(new Rect(fila.x + 24 * s, fila.y, 380 * s, fila.height), (i + 1) + ". " + c.nombre, estLista);
                estLista.alignment = TextAnchor.MiddleRight;
                GUI.Label(new Rect(fila.x + 380 * s, fila.y, fila.width - 400 * s, fila.height), c.termino ? ControlCarrera.Tiempo(c.tiempoFinal) : "en pista", estLista);
                estLista.alignment = TextAnchor.MiddleLeft;
            }
            estChico.alignment = TextAnchor.UpperCenter;
            estChico.normal.textColor = Color.white;
            GUI.Label(new Rect(panel.x, panel.yMax - 60 * s, w, 40 * s),
                "Mejor vuelta: " + ControlCarrera.Tiempo(cr.Jugador.mejorVuelta) + "     ·     Enter / A: correr otra vez", estChico);
            estChico.alignment = TextAnchor.UpperLeft;
        }
    }
}
