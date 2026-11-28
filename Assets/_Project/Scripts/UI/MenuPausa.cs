using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Zacakart.Carrera;

namespace Zacakart.UI
{
    /// <summary>Menú de pausa (Esc o Start del control): continuar, reiniciar la carrera o salir.</summary>
    public class MenuPausa : MonoBehaviour
    {
        public string escenaMenu = "Menu";

        bool abierto;
        int sel;
        GUIStyle titulo, boton, chico;
        static readonly string[] opciones = { "Continuar", "Reiniciar carrera", "Salir al menú" };

        void Update()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            var cr = ControlCarrera.Instancia;
            bool alterna = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
            if (alterna && cr != null) Poner(!abierto);
            if (!abierto) return;

            bool arriba = (k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)) || (g != null && g.dpad.up.wasPressedThisFrame);
            bool abajo = (k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame)) || (g != null && g.dpad.down.wasPressedThisFrame);
            bool ok = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame);
            if (arriba) sel = (sel + opciones.Length - 1) % opciones.Length;
            if (abajo) sel = (sel + 1) % opciones.Length;
            if (ok) Elegir(sel);
        }

        void Poner(bool si)
        {
            abierto = si; sel = 0;
            ControlCarrera.Pausado = si;
            Time.timeScale = si ? 0f : 1f;
            AudioListener.pause = si;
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
            if (titulo == null)
            {
                titulo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                boton = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
                chico = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            }
            titulo.fontSize = Mathf.RoundToInt(64 * s); boton.fontSize = Mathf.RoundToInt(34 * s); chico.fontSize = Mathf.RoundToInt(20 * s);
            var prev = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.65f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            titulo.normal.textColor = Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 90 * s), "PAUSA", titulo);
            float w = 460 * s, h = 70 * s, x = Screen.width * 0.5f - w * 0.5f, y = Screen.height * 0.34f;
            for (int i = 0; i < opciones.Length; i++)
            {
                var r = new Rect(x, y + i * (h + 18 * s), w, h);
                GUI.color = i == sel ? new Color(1f, 0.9f, 0.3f) : Color.white;
                if (GUI.Button(r, opciones[i], boton)) { sel = i; Elegir(i); }
                if (r.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseMove) sel = i;
            }
            GUI.color = prev;
            chico.normal.textColor = new Color(1, 1, 1, 0.8f);
            GUI.Label(new Rect(0, y + 3 * (h + 18 * s) + 20 * s, Screen.width, 40 * s), "↑↓ elegir · Enter / A aceptar · Esc / Start continuar", chico);
        }
    }
}
