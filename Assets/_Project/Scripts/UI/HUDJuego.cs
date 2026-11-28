using UnityEngine;
using Zacakart.Carro;
using Zacakart.Poderes;

namespace Zacakart.UI
{
    /// <summary>HUD de prueba (IMGUI): velocidad, 3 espacios de poderes, avisos y ayuda de controles.</summary>
    public class HUDJuego : MonoBehaviour
    {
        ControladorCarro carro;
        EfectosCarro efectos;
        InventarioPoderes inventario;

        string aviso = "";
        float tAviso;
        bool ayuda = true;
        GUIStyle estGrande, estMedio, estChico, estCentro;

        void Start()
        {
            var entrada = FindAnyObjectByType<EntradaJugador>();
            if (entrada == null) return;
            carro = entrada.GetComponent<ControladorCarro>();
            efectos = entrada.GetComponent<EfectosCarro>();
            inventario = entrada.GetComponent<InventarioPoderes>();
            if (efectos != null) efectos.Mensaje += Avisar;
            if (inventario != null) inventario.Mensaje += Avisar;
        }

        void Avisar(string s) { aviso = s; tAviso = Time.time; }

        void Update()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.f1Key.wasPressedThisFrame) ayuda = !ayuda;
        }

        void Estilos(float s)
        {
            if (estGrande == null)
            {
                estGrande = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
                estMedio = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                estChico = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft };
                estCentro = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            estGrande.fontSize = Mathf.RoundToInt(54 * s);
            estMedio.fontSize = Mathf.RoundToInt(24 * s);
            estChico.fontSize = Mathf.RoundToInt(17 * s);
            estCentro.fontSize = Mathf.RoundToInt(36 * s);
        }

        void Relleno(Rect r, Color c)
        {
            var prev = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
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
                GUI.Label(new Rect(20 * s, Screen.height - 80 * s, 300 * s, 40 * s), "ESCUDO " + efectos.TiempoEscudo.ToString("0.0") + "s", estMedio);
            }

            // ayuda
            if (ayuda)
            {
                estChico.normal.textColor = new Color(1, 1, 1, 0.9f);
                GUI.Label(new Rect(20 * s, 16 * s, 700 * s, 300 * s),
                    "TECLADO: W/S acelerar-frenar · A/D girar · Shift/Espacio derrapar · F usar poder · Q/E cambiar poder · H claxon · R reiniciar\n" +
                    "CONTROL: RT acelerar · LT frenar · stick izq girar · A derrapar · Y usar poder · LB/RB cambiar · B claxon\n" +
                    "PRUEBA (dar poder): 1 Nitro · 2 Escudo · 3 Aceite · 4 Cohete · 5 Patrulla · 6 Stop     (F1 oculta esta ayuda)",
                    estChico);
            }
        }
    }
}
