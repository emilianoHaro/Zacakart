using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Zacakart.Carrera;
using Zacakart.Red;
using Zacakart.Vehiculos;

namespace Zacakart.UI
{
    /// <summary>Menú principal: elegir modo, crear sala o unirse con código. Teclado, mando y mouse.</summary>
    public class MenuPrincipal : MonoBehaviour
    {
        public string escenaJuego = "Pista_Centro";

        enum Pantalla { Principal, Modos, Codigo, Dividida, Garaje }
        Pantalla pantalla = Pantalla.Principal;
        readonly MenuLista lista = new MenuLista();
        string codigo = "";
        string estado = "";
        bool ocupado;
        bool online;

        static string[] principal { get { return new[] { "Jugar", "Pantalla dividida (local)", "Garaje", "Mapa: " + ConfigPartida.NombreMapa, "Crear sala (online)", "Unirse con código", "Salir" }; } }
        static string[] modosTxt = BuildModos();
        static readonly string[] divididaTxt = { "2 jugadores", "3 jugadores", "4 jugadores", "Volver" };
        static readonly string[] codigoTxt = { "Entrar a la sala", "Volver" };
        GUIStyle titulo, sub, caja;

        static string[] BuildModos()
        {
            var t = new string[ConfigPartida.Todos.Length + 2];
            for (int i = 0; i < ConfigPartida.Todos.Length; i++) t[i] = ConfigPartida.Nombre(ConfigPartida.Todos[i]);
            t[t.Length - 2] = "Dificultad bots: " + ConfigPartida.NombreDif(ConfigPartida.Dif);
            t[t.Length - 1] = "Volver";
            return t;
        }

        void Awake()
        {
            Time.timeScale = 1f; AudioListener.pause = false; ControlCarrera.Pausado = false;
            Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
        }

        void OnEnable() { if (Keyboard.current != null) Keyboard.current.onTextInput += AlTexto; }
        void OnDisable() { if (Keyboard.current != null) Keyboard.current.onTextInput -= AlTexto; }

        void AlTexto(char c)
        {
            if (pantalla != Pantalla.Codigo || ocupado) return;
            if (char.IsLetterOrDigit(c) && codigo.Length < 8) codigo += char.ToUpperInvariant(c);
        }

        float S { get { return Screen.height / 1080f; } }

        Rect[] Rs(int n)
        {
            float s = S;
            float y = pantalla == Pantalla.Modos ? Screen.height * 0.30f : (pantalla == Pantalla.Garaje ? Screen.height * 0.26f : (pantalla == Pantalla.Principal ? Screen.height * 0.30f : Screen.height * 0.40f));
            return MenuLista.Rects(n, y, 560 * s, 74 * s, 16 * s);
        }

        void Update()
        {
            if (ocupado) return;
            if (pantalla == Pantalla.Codigo)
            {
                var k = Keyboard.current;
                if (k != null && k.backspaceKey.wasPressedThisFrame && codigo.Length > 0) codigo = codigo.Substring(0, codigo.Length - 1);
            }
            int n = pantalla == Pantalla.Principal ? principal.Length : (pantalla == Pantalla.Modos ? modosTxt.Length : (pantalla == Pantalla.Dividida ? divididaTxt.Length : (pantalla == Pantalla.Garaje ? 5 : codigoTxt.Length)));
            bool atras;
            int ok = lista.Actualizar(Rs(n), out atras);
            if (pantalla == Pantalla.Codigo && Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame) atras = false;
            if (pantalla == Pantalla.Principal && lista.sel == 3 && lista.lateral != 0) ConfigPartida.Mapa = ConfigPartida.Mapa + lista.lateral;
            if (pantalla == Pantalla.Garaje && lista.lateral != 0 && lista.sel < 4) CatalogoVehiculos.Cambiar(lista.sel, lista.lateral);
            if (atras && pantalla != Pantalla.Principal) { Ir(Pantalla.Principal); return; }
            if (ok < 0) return;

            switch (pantalla)
            {
                case Pantalla.Principal:
                    if (ok == 0) Ir(Pantalla.Modos);
                    else if (ok == 1) Ir(Pantalla.Dividida);
                    else if (ok == 2) Ir(Pantalla.Garaje);
                    else if (ok == 3) ConfigPartida.Mapa = ConfigPartida.Mapa + 1;
                    else if (ok == 4) { online = true; ConfigPartida.JugadoresLocales = 1; ConfigPartida.Modo = ModoJuego.Carrera; Crear(); }
                    else if (ok == 5) Ir(Pantalla.Codigo);
                    else Salir();
                    break;
                case Pantalla.Garaje:
                    if (ok == 4) Ir(Pantalla.Principal);
                    else if (ok >= 0) CatalogoVehiculos.Cambiar(ok, 1);
                    break;
                case Pantalla.Dividida:
                    if (ok < 3) { ConfigPartida.JugadoresLocales = ok + 2; ConfigPartida.Modo = ModoJuego.Carrera; SceneManager.LoadScene(ConfigPartida.Escena); }
                    else Ir(Pantalla.Principal);
                    break;
                case Pantalla.Modos:
                    if (ok == ConfigPartida.Todos.Length)
                    {
                        ConfigPartida.Dif = (Dificultad)(((int)ConfigPartida.Dif + 1) % 4);
                        modosTxt = BuildModos();
                    }
                    else if (ok > ConfigPartida.Todos.Length) Ir(Pantalla.Principal);
                    else { ConfigPartida.JugadoresLocales = 1; ConfigPartida.Modo = ConfigPartida.Todos[ok]; SceneManager.LoadScene(ConfigPartida.Escena); }
                    break;
                case Pantalla.Codigo:
                    if (ok == 0) Unirse(); else Ir(Pantalla.Principal);
                    break;
            }
        }

        void Ir(Pantalla p) { pantalla = p; lista.sel = 0; estado = ""; }

        void Salir()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        async void Crear()
        {
            ocupado = true; estado = "Creando sala...";
            try
            {
                string c = await ServicioSalas.Crear();
                estado = "Sala creada. Código: " + c;
                await System.Threading.Tasks.Task.Delay(1800);
                SceneManager.LoadScene(ConfigPartida.Escena);
            }
            catch (Exception e) { estado = "No se pudo crear la sala: " + e.Message; Debug.LogWarning(estado); ocupado = false; }
        }

        async void Unirse()
        {
            if (codigo.Length < 4) { estado = "Escribe el código de la sala."; return; }
            ocupado = true; estado = "Uniéndose...";
            try { await ServicioSalas.Unirse(codigo); SceneManager.LoadScene(ConfigPartida.Escena); }
            catch (Exception e) { estado = "No se pudo unir: " + e.Message; Debug.LogWarning(estado); ocupado = false; }
        }

        void DibujarFicha(Vehiculo v, Rect r, float s)
        {
            var prev = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            Color col; ColorUtility.TryParseHtmlString(v.colorHex, out col);
            GUI.color = col; GUI.DrawTexture(new Rect(r.x, r.y, 12 * s, r.height), Texture2D.whiteTexture);
            GUI.color = prev;
            MenuLista.Subtitulo(new Rect(r.x + 24 * s, r.y + 8 * s, r.width * 0.5f, 34 * s), v.nombre + (v.EsModelo ? "  (modelo propio)" : ""), s * 1.3f, Color.white);
            MenuLista.Subtitulo(new Rect(r.x + 24 * s, r.y + 52 * s, r.width * 0.45f, r.height - 60 * s), v.descripcion, s, new Color(1f, 0.95f, 0.7f));
            string[] et = { "Velocidad", "Aceleración", "Manejo", "Agarre" };
            float[] vl = { v.velocidad, v.aceleracion, v.manejo, v.agarre };
            for (int i = 0; i < 4; i++)
            {
                float y = r.y + 14 * s + i * 40 * s, x = r.x + r.width * 0.52f;
                MenuLista.Subtitulo(new Rect(x, y, 130 * s, 30 * s), et[i], s * 0.9f, Color.white);
                GUI.color = new Color(1, 1, 1, 0.2f); GUI.DrawTexture(new Rect(x + 140 * s, y + 8 * s, 250 * s, 14 * s), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.82f, 0.2f); GUI.DrawTexture(new Rect(x + 140 * s, y + 8 * s, 250 * s * Mathf.Clamp01((vl[i] - 0.7f) / 0.6f), 14 * s), Texture2D.whiteTexture);
                GUI.color = prev;
            }
        }

        void OnGUI()
        {
            float s = S;
            if (titulo == null)
            {
                titulo = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                sub = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                caja = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            var prev = GUI.color;
            GUI.color = new Color(0.06f, 0.09f, 0.18f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;

            titulo.fontSize = Mathf.RoundToInt(120 * s);
            titulo.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(5 * s, Screen.height * 0.07f + 6 * s, Screen.width, 150 * s), "ZACAKART", titulo);
            titulo.normal.textColor = new Color(1f, 0.82f, 0.2f);
            GUI.Label(new Rect(0, Screen.height * 0.07f, Screen.width, 150 * s), "ZACAKART", titulo);
            sub.fontSize = Mathf.RoundToInt(26 * s);
            sub.normal.textColor = Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.07f + 140 * s, Screen.width, 40 * s), "Carreras por las calles de Tlaltenango", sub);

            if (pantalla == Pantalla.Principal)
            {
                lista.Dibujar(principal, Rs(principal.Length), s);
            }
            else if (pantalla == Pantalla.Modos)
            {
                var rs = Rs(modosTxt.Length);
                lista.Dibujar(modosTxt, rs, s);
                string d = lista.sel < ConfigPartida.Todos.Length ? ConfigPartida.Descripcion(ConfigPartida.Todos[lista.sel]) : (lista.sel == ConfigPartida.Todos.Length ? "Cambia la dificultad de los bots (Mixta = cada bot tiene la suya)." : "Regresar al menú principal.");
                MenuLista.Subtitulo(new Rect(Screen.width * 0.5f - 460 * s, rs[rs.Length - 1].yMax + 24 * s, 920 * s, 90 * s), d, s, new Color(1f, 0.95f, 0.7f));
            }
            else if (pantalla == Pantalla.Garaje)
            {
                var txt = new string[5];
                for (int i = 0; i < 4; i++) txt[i] = "J" + (i + 1) + ":  ◄  " + CatalogoVehiculos.DeJugador(i).nombre + "  ►";
                txt[4] = "Volver";
                var rs = Rs(5);
                lista.Dibujar(txt, rs, s);
                if (lista.sel < 4) DibujarFicha(CatalogoVehiculos.DeJugador(lista.sel), new Rect(Screen.width * 0.5f - 460 * s, rs[4].yMax + 22 * s, 920 * s, 190 * s), s);
                else MenuLista.Subtitulo(new Rect(Screen.width * 0.5f - 460 * s, rs[4].yMax + 22 * s, 920 * s, 60 * s), "Elige el coche de cada jugador (izquierda / derecha o Enter). J2 a J4 se usan en pantalla dividida.", s, new Color(1f, 0.95f, 0.7f));
            }
            else if (pantalla == Pantalla.Dividida)
            {
                var rs = Rs(divididaTxt.Length);
                lista.Dibujar(divididaTxt, rs, s);
                int pads = Gamepad.all.Count;
                string d = "J1: teclado WASD. " + (pads > 0 ? pads + " control(es) detectado(s): J2.. los usan en orden." : "Sin controles: J2 usa las flechas del teclado.")
                    + " Modo carrera, 3 vueltas; el resto de coches son bots.";
                MenuLista.Subtitulo(new Rect(Screen.width * 0.5f - 460 * s, rs[rs.Length - 1].yMax + 24 * s, 920 * s, 110 * s), d, s, new Color(1f, 0.95f, 0.7f));
            }
            else
            {
                caja.fontSize = Mathf.RoundToInt(56 * s);
                var rc = new Rect(Screen.width * 0.5f - 280 * s, Screen.height * 0.30f, 560 * s, 90 * s);
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(rc, Texture2D.whiteTexture); GUI.color = prev;
                caja.normal.textColor = Color.white;
                GUI.Label(rc, codigo.Length == 0 ? "_ _ _ _ _ _" : codigo + ((int)(Time.unscaledTime * 2f) % 2 == 0 ? "|" : ""), caja);
                MenuLista.Subtitulo(new Rect(0, rc.y - 44 * s, Screen.width, 40 * s), "Escribe el código de la sala (teclado)", s, Color.white);
                var rs = MenuLista.Rects(codigoTxt.Length, rc.yMax + 30 * s, 560 * s, 74 * s, 16 * s);
                lista.Dibujar(codigoTxt, rs, s);
            }

            if (!string.IsNullOrEmpty(estado))
                MenuLista.Subtitulo(new Rect(Screen.width * 0.5f - 460 * s, Screen.height - 130 * s, 920 * s, 80 * s), estado, s, new Color(1f, 0.8f, 0.4f));
            MenuLista.Subtitulo(new Rect(0, Screen.height - 50 * s, Screen.width, 36 * s),
                "Flechas / stick / mouse: elegir   ·   Enter / A / clic: aceptar   ·   Esc / B: volver", s, new Color(1, 1, 1, 0.65f));
        }
    }
}
