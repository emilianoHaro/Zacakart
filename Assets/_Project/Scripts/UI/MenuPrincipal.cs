using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Zacakart.Red;

namespace Zacakart.UI
{
    /// <summary>Menú principal: un jugador, crear sala y unirse con código (IMGUI).</summary>
    public class MenuPrincipal : MonoBehaviour
    {
        public string escenaJuego = "Pista_Centro";
        string codigo = "";
        string estado = "";
        bool ocupado;
        bool pidiendoCodigo;

        void Awake() { Time.timeScale = 1f; AudioListener.pause = false; }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame && !ocupado && !pidiendoCodigo) Jugar();
        }

        void Jugar() { SceneManager.LoadScene(escenaJuego); }

        async void Crear()
        {
            ocupado = true; estado = "Creando sala...";
            try
            {
                string c = await ServicioSalas.Crear();
                estado = "Sala creada. Código: " + c + " (compártelo)";
                await System.Threading.Tasks.Task.Delay(1500);
                SceneManager.LoadScene(escenaJuego);
            }
            catch (Exception e) { estado = "No se pudo crear la sala: " + e.Message; Debug.LogWarning(estado); ocupado = false; }
        }

        async void Unirse()
        {
            if (codigo.Length < 4) { estado = "Escribe el código de la sala."; return; }
            ocupado = true; estado = "Uniéndose...";
            try
            {
                await ServicioSalas.Unirse(codigo);
                SceneManager.LoadScene(escenaJuego);
            }
            catch (Exception e) { estado = "No se pudo unir: " + e.Message; Debug.LogWarning(estado); ocupado = false; }
        }

        void OnGUI()
        {
            float s = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            var t = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            t.normal.textColor = new Color(1f, 0.82f, 0.2f);
            GUI.Label(new Rect(0, h * 0.12f, w, 90), "ZACAKART", t);
            var sub = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            sub.normal.textColor = Color.white;
            GUI.Label(new Rect(0, h * 0.12f + 80, w, 30), "Carreras por las calles de Tlaltenango", sub);

            var b = new GUIStyle(GUI.skin.button) { fontSize = 24 };
            float bx = w * 0.5f - 160, by = h * 0.40f;
            GUI.enabled = !ocupado;
            if (GUI.Button(new Rect(bx, by, 320, 56), "Un jugador")) Jugar();
            if (GUI.Button(new Rect(bx, by + 68, 320, 56), "Crear sala")) Crear();
            if (!pidiendoCodigo) { if (GUI.Button(new Rect(bx, by + 136, 320, 56), "Unirse con código")) pidiendoCodigo = true; }
            else
            {
                var f = new GUIStyle(GUI.skin.textField) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
                codigo = GUI.TextField(new Rect(bx, by + 136, 200, 56), codigo, 8, f).ToUpperInvariant();
                if (GUI.Button(new Rect(bx + 208, by + 136, 112, 56), "Entrar")) Unirse();
            }
            GUI.enabled = true;
            if (GUI.Button(new Rect(bx, by + 204, 320, 44), "Salir")) { Application.Quit(); }
            if (!string.IsNullOrEmpty(estado))
            {
                var e = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                e.normal.textColor = Color.white;
                GUI.Label(new Rect(w * 0.5f - 300, by + 260, 600, 60), estado, e);
            }
        }
    }
}
