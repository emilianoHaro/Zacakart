using UnityEngine;
using UnityEngine.InputSystem;

namespace Zacakart.UI
{
    /// <summary>
    /// Lista de opciones de menú que se maneja con teclado (flechas/WASD/Enter/Esc), mando (cruceta, stick, A/B)
    /// y mouse (hover + clic). Lee el Input System directo en Update (funciona con Time.timeScale = 0).
    /// Los rectángulos van en píxeles de pantalla con origen arriba-izquierda (igual que IMGUI).
    /// </summary>
    public class MenuLista
    {
        public int sel;
        /// <summary>-1 / +1 si en este cuadro pulsó izquierda / derecha (teclado, cruceta, stick); 0 si no.</summary>
        public int lateral;
        bool stickIzq, stickDer;
        bool stickArriba, stickAbajo;
        Vector2 mouseAnterior;
        static GUIStyle estTexto, estSub;

        public static Rect[] Rects(int n, float yIni, float w, float h, float sep)
        {
            var r = new Rect[n];
            float x = Screen.width * 0.5f - w * 0.5f;
            for (int i = 0; i < n; i++) r[i] = new Rect(x, yIni + i * (h + sep), w, h);
            return r;
        }

        /// <summary>Procesa la entrada. Devuelve el índice activado (o -1). 'atras' es true si pidió volver.</summary>
        public int Actualizar(Rect[] rs, out bool atras)
        {
            atras = false;
            lateral = 0;
            int n = rs.Length; if (n == 0) return -1;
            if (sel < 0 || sel >= n) sel = 0;
            int activado = -1;

            var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current;
            if (k != null)
            {
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) sel = (sel + n - 1) % n;
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) sel = (sel + 1) % n;
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) lateral = -1;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) lateral = 1;
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) activado = sel;
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) atras = true;
            }
            if (g != null)
            {
                if (g.dpad.up.wasPressedThisFrame) sel = (sel + n - 1) % n;
                if (g.dpad.down.wasPressedThisFrame) sel = (sel + 1) % n;
                float sy = g.leftStick.ReadValue().y;
                bool arr = sy > 0.6f, aba = sy < -0.6f;
                if (arr && !stickArriba) sel = (sel + n - 1) % n;
                if (aba && !stickAbajo) sel = (sel + 1) % n;
                stickArriba = arr; stickAbajo = aba;
                if (g.dpad.left.wasPressedThisFrame) lateral = -1;
                if (g.dpad.right.wasPressedThisFrame) lateral = 1;
                float sx = g.leftStick.ReadValue().x;
                bool izq = sx < -0.6f, der = sx > 0.6f;
                if (izq && !stickIzq) lateral = -1;
                if (der && !stickDer) lateral = 1;
                stickIzq = izq; stickDer = der;
                if (g.buttonSouth.wasPressedThisFrame) activado = sel;
                if (g.buttonEast.wasPressedThisFrame) atras = true;
            }
            if (m != null)
            {
                Vector2 p = m.position.ReadValue();
                Vector2 gui = new Vector2(p.x, Screen.height - p.y);
                bool movio = (gui - mouseAnterior).sqrMagnitude > 0.5f;
                mouseAnterior = gui;
                for (int i = 0; i < n; i++)
                {
                    if (!rs[i].Contains(gui)) continue;
                    if (movio) sel = i;
                    if (m.leftButton.wasPressedThisFrame) { sel = i; activado = i; }
                }
            }
            return activado;
        }

        static void Estilos(float s)
        {
            if (estTexto == null)
            {
                estTexto = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                estSub = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }
            estTexto.fontSize = Mathf.RoundToInt(32 * s);
            estSub.fontSize = Mathf.RoundToInt(18 * s);
        }

        static void Relleno(Rect r, Color c)
        {
            var prev = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        public void Dibujar(string[] textos, Rect[] rs, float s)
        {
            Estilos(s);
            for (int i = 0; i < rs.Length && i < textos.Length; i++)
            {
                bool es = i == sel;
                var r = rs[i];
                if (es)
                {
                    Relleno(new Rect(r.x - 6 * s, r.y - 6 * s, r.width + 12 * s, r.height + 12 * s), new Color(1f, 0.9f, 0.3f, 1f));
                    Relleno(r, new Color(1f, 0.78f, 0.15f, 1f));
                    estTexto.normal.textColor = new Color(0.1f, 0.08f, 0.02f);
                    GUI.Label(new Rect(r.x + 14 * s, r.y, 50 * s, r.height), ">", estTexto);
                }
                else
                {
                    Relleno(r, new Color(0.08f, 0.1f, 0.18f, 0.88f));
                    estTexto.normal.textColor = Color.white;
                }
                GUI.Label(r, textos[i], estTexto);
            }
        }

        public static void Subtitulo(Rect r, string texto, float s, Color c)
        {
            Estilos(s);
            estSub.normal.textColor = c;
            GUI.Label(r, texto, estSub);
        }
    }
}
