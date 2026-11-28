using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Zacakart.Camara;
using Zacakart.Carro;
using Zacakart.Poderes;
using Zacakart.UI;

namespace Zacakart.Carrera
{
    /// <summary>Un jugador de la pantalla dividida.</summary>
    public class JugadorLocal
    {
        public int numero;                 // 1..4
        public ControladorCarro carro;
        public EntradaJugador entrada;
        public EfectosCarro efectos;
        public InventarioPoderes inventario;
        public Camera cam;
    }

    /// <summary>
    /// Modo local de 2 a 4 jugadores. Se activa solo cuando el menú pidió más de un jugador:
    /// convierte bots en jugadores (J1 = coche rojo), les asigna dispositivo y crea una cámara con viewport para cada uno.
    /// 2 jugadores: izquierda/derecha. 3-4: cuadrantes.
    /// </summary>
    public class PantallaDividida : MonoBehaviour
    {
        public static PantallaDividida Instancia { get; private set; }
        public static bool Activa { get { return Instancia != null; } }

        public readonly List<JugadorLocal> Jugadores = new List<JugadorLocal>();
        public int Cantidad { get; private set; }

        /// <summary>La llama ControlCarrera al empezar (antes que los demás Start) si el menú pidió 2-4 jugadores.</summary>
        public static void CrearSiHaceFalta()
        {
            if (ConfigPartida.JugadoresLocales < 2 || Activa) return;
            new GameObject("PantallaDividida").AddComponent<PantallaDividida>();
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Awake()
        {
            var p1 = FindAnyObjectByType<EntradaJugador>();
            if (p1 == null) { Destroy(gameObject); return; }
            Instancia = this;
            Cantidad = Mathf.Clamp(ConfigPartida.JugadoresLocales, 2, 4);
            ConfigPartida.Modo = ModoJuego.Carrera;

            // coches que serán jugadores: el rojo + bots cercanos a su fila de salida
            var coches = new List<ControladorCarro> { p1.GetComponent<ControladorCarro>() };
            string[] prefijos = { "Beto", "To", "Mari", "Lupita", "Chuy" };
            foreach (var pre in prefijos)
            {
                if (coches.Count >= Cantidad) break;
                foreach (var c in ControladorCarro.Todos)
                    if (c != null && c.name.StartsWith(pre) && !coches.Contains(c) && c.GetComponent<EntradaJugador>() == null) { coches.Add(c); break; }
            }

            var pads = Gamepad.all;
            int padIdx = 0; bool flechasUsadas = false;
            for (int i = 0; i < coches.Count; i++)
            {
                var c = coches[i];
                var ej = c.GetComponent<EntradaJugador>();
                if (ej == null)
                {
                    var bp = c.GetComponent<BotCarrera>(); if (bp != null) DestroyImmediate(bp);
                    var bpo = c.GetComponent<BotPoderes>(); if (bpo != null) DestroyImmediate(bpo);
                    var ia = c.GetComponent<EntradaIA>(); if (ia != null) DestroyImmediate(ia);
                    ej = c.gameObject.AddComponent<EntradaJugador>();
                }
                if (i == 0) ej.esquema = EsquemaEntrada.Wasd;
                else if (padIdx < pads.Count) { ej.esquema = EsquemaEntrada.Control; ej.indiceControl = padIdx++; }
                else if (!flechasUsadas) { ej.esquema = EsquemaEntrada.Flechas; flechasUsadas = true; }
                else { ej.esquema = EsquemaEntrada.Control; ej.indiceControl = 99; }
                c.Entrada = ej;
                c.name = "Jugador " + (i + 1);
                Jugadores.Add(new JugadorLocal
                {
                    numero = i + 1, carro = c, entrada = ej,
                    efectos = c.GetComponent<EfectosCarro>(), inventario = c.GetComponent<InventarioPoderes>()
                });
            }
            Cantidad = Jugadores.Count;

            CrearCamaras();
            var hud = FindAnyObjectByType<HUDJuego>();
            if (hud != null) hud.enabled = false;
            new GameObject("HUDDividido").AddComponent<HUDDividido>();
        }

        public static Rect Viewport(int indice, int cantidad)
        {
            if (cantidad == 2) return new Rect(indice * 0.5f, 0f, 0.5f, 1f);
            // cuadrantes (J1 arriba-izq, J2 arriba-der, J3 abajo-izq, J4 abajo-der)
            float x = (indice % 2) * 0.5f;
            float y = indice < 2 ? 0.5f : 0f;
            return new Rect(x, y, 0.5f, 0.5f);
        }

        void CrearCamaras()
        {
            var main = Camera.main;
            if (main == null) return;
            var dataMain = main.GetUniversalAdditionalCameraData();

            // fondo negro para cuadrantes vacíos
            var fondo = new GameObject("Camara_Fondo").AddComponent<Camera>();
            fondo.clearFlags = CameraClearFlags.SolidColor; fondo.backgroundColor = Color.black;
            fondo.cullingMask = 0; fondo.depth = main.depth - 10f;
            fondo.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            fondo.transform.SetParent(transform, false);

            for (int i = 0; i < Jugadores.Count; i++)
            {
                var j = Jugadores[i];
                Camera cam;
                CamaraSeguimiento seg;
                if (i == 0)
                {
                    cam = main;
                    seg = main.GetComponent<CamaraSeguimiento>();
                    if (seg != null) seg.Seguir(j.carro.transform);
                }
                else
                {
                    var go = new GameObject("Camara_J" + (i + 1));
                    go.transform.SetParent(transform, false);
                    cam = go.AddComponent<Camera>();
                    cam.CopyFrom(main);
                    cam.depth = main.depth;
                    var d = cam.GetUniversalAdditionalCameraData();
                    d.renderPostProcessing = dataMain.renderPostProcessing;
                    d.antialiasing = dataMain.antialiasing;
                    d.renderShadows = dataMain.renderShadows;
                    seg = go.AddComponent<CamaraSeguimiento>();
                    seg.Seguir(j.carro.transform);
                }
                if (seg != null && Cantidad == 2) seg.fovBase = 70f;
                cam.rect = Viewport(i, Cantidad);
                j.cam = cam;
            }
        }
    }
}
