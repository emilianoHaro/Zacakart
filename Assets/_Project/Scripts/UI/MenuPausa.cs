using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Zacakart.Carrera;

namespace Zacakart.UI
{
    /// <summary>Menú de pausa (Esc o Start): continuar, reiniciar o salir. Teclado, mando y mouse.</summary>
    public class MenuPausa : MonoBehaviour
    {
        public string escenaMenu = "Menu";

        bool abierto;
        readonly MenuLista lista = new MenuLista();
        static readonly string[] opciones = { "Continuar", "Reiniciar", "Salir al menú" };
        GUIStyle titulo;

        Rect[] Rs()
        {
            float s = Screen.height / 1080f;
            return MenuLista.Rects(opciones.Length, Screen.height * 0.36f, 520 * s, 76 * s, 22 * s);
        }

        void Update()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            var cr = ControlCarrera.Instancia;
            bool alterna = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
            if (!abierto)
            {
                if (alterna && cr != null) Poner(true);
                return;
            }
            bool atras;
            int ok = lista.Actualizar(Rs(), out atras);
            if (atras && !alterna) { Poner(false); return; }
            if (alterna) { Poner(false); return; }
            if (ok >= 0) Elegir(ok);
        }

        void Poner(bool si)
        {
            abierto = si; lista.sel = 0;
            ControlCarrera.Pausado = si;
            Time.timeScale = si ? 0f : 1f;
            AudioListener.pause = si;
            Cursor.visible = si;
            Cursor.lockState = CursorLockMode.None;
        }

        void Elegir(int i)
        {
            if (i == 0) Poner(false);
            else if (i == 1) { var cr = ControlCarrera.Instancia; if (cr != null) cr.Reiniciar(); }
            else
            {
                Time.timeScale = 1f; AudioListener.pause = false; ControlCarrera.Pausado = false;
                if (Application.CanStreamedLevelBeLoaded(escenaMenu)) SceneManager.LoadScene(escenaMenu);
                else
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
            }
        }

        void OnDestroy() { if (abierto) { Time.timeScale = 1f; AudioListener.pause = false; ControlCarrera.Pausado = false; } }

        void OnGUI()
        {
            if (!abierto) return;
            float s = Screen.height / 1080f;
            if (titulo == null) titulo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            titulo.fontSize = Mathf.RoundToInt(80 * s);
            var prev = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.7f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;
            titulo.normal.textColor = Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.16f, Screen.width, 120 * s), "PAUSA", titulo);
            var rs = Rs();
            lista.Dibujar(opciones, rs, s);
            MenuLista.Subtitulo(new Rect(0, rs[rs.Length - 1].yMax + 30 * s, Screen.width, 40 * s),
                "Flechas / stick / mouse: elegir   ·   Enter / A / clic: aceptar   ·   Esc / Start: continuar", s, new Color(1, 1, 1, 0.8f));
        }
    }
}
