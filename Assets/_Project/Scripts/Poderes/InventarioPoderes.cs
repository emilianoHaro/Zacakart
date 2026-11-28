using System;
using System.Collections.Generic;
using UnityEngine;
using Zacakart.Carrera;
using Zacakart.Carro;

namespace Zacakart.Poderes
{
    /// <summary>
    /// Guarda hasta 3 poderes distintos (como Blur). Q/E (o LB/RB) cambian el poder elegido; F (o Y) lo usa.
    /// </summary>
    public class InventarioPoderes : MonoBehaviour
    {
        public const int Max = 3;

        readonly List<TipoPoder> slots = new List<TipoPoder>();
        int seleccionado;
        LanzadorPoderes lanzador;

        public IReadOnlyList<TipoPoder> Slots { get { return slots; } }
        public int Seleccionado { get { return seleccionado; } }
        public event Action Cambio;
        public event Action<string> Mensaje;

        void Awake() { lanzador = GetComponent<LanzadorPoderes>(); }

        void Start()
        {
            var entrada = GetComponent<EntradaJugador>();
            if (entrada != null)
            {
                entrada.AlUsarPoder += UsarSeleccionado;
                entrada.AlPoderAnterior += Anterior;
                entrada.AlPoderSiguiente += Siguiente;
                entrada.AlDarPoderPrueba += p => { if (Debug.isDebugBuild) Agregar(p); };
                entrada.AlClaxon += () => { var s = GetComponent<SonidosCarro>(); if (s != null) s.Tocar(); };
                entrada.AlReiniciar += () => { var c = GetComponent<ControladorCarro>(); if (c != null) c.ReiniciarEnInicio(); };
            }
        }

        public bool Agregar(TipoPoder p)
        {
            if (slots.Contains(p)) { Mensaje?.Invoke("Ya tienes " + InfoPoderes.Nombre(p)); return false; }
            if (slots.Count >= Max) { Mensaje?.Invoke("Tus 3 espacios están llenos"); return false; }
            slots.Add(p);
            if (slots.Count == 1) seleccionado = 0;
            Cambio?.Invoke();
            return true;
        }

        public void Siguiente()
        {
            if (slots.Count == 0) return;
            seleccionado = (seleccionado + 1) % slots.Count;
            Cambio?.Invoke();
        }

        public void Anterior()
        {
            if (slots.Count == 0) return;
            seleccionado = (seleccionado - 1 + slots.Count) % slots.Count;
            Cambio?.Invoke();
        }

        public void UsarSeleccionado()
        {
            var cr = ControlCarrera.Instancia;
            if (cr != null && !cr.PuedeActuar) return;
            if (slots.Count == 0) { Mensaje?.Invoke("No tienes poderes"); return; }
            var p = slots[seleccionado];
            slots.RemoveAt(seleccionado);
            seleccionado = Mathf.Clamp(seleccionado, 0, Mathf.Max(0, slots.Count - 1));
            lanzador.Ejecutar(p);
            Cambio?.Invoke();
        }

        public void Vaciar() { slots.Clear(); seleccionado = 0; Cambio?.Invoke(); }
    }
}
