using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zacakart.Carrera;
using Zacakart.Poderes;

namespace Zacakart.Carro
{
    public enum EsquemaEntrada { Legado, Wasd, Flechas, Control }

    /// <summary>
    /// Entrada de un jugador humano. En una sola pantalla usa teclado + cualquier control (Legado).
    /// En pantalla dividida cada jugador tiene su propio dispositivo: teclado WASD, teclado con flechas o un control.
    /// WASD: W/S acelerar-frenar, A/D girar, Shift/Espacio derrapar, F poder, Q/E cambiar, H claxon, R reaparecer.
    /// Flechas: flechas, Ctrl derecho derrapar, Enter poder, "," "." cambiar, "/" claxon, Retroceso reaparecer.
    /// Control: RT acelerar, LT frenar, stick izq girar, A derrapar, Y poder, LB/RB cambiar, B claxon, X reaparecer.
    /// </summary>
    public class EntradaJugador : MonoBehaviour, IEntradaCarro
    {
        public float Acelerar { get; private set; }
        public float Frenar { get; private set; }
        public float Direccion { get; private set; }
        public bool Derrapar { get; private set; }

        public event Action AlUsarPoder, AlPoderAnterior, AlPoderSiguiente, AlClaxon, AlReiniciar;
        public event Action<TipoPoder> AlDarPoderPrueba;

        public EsquemaEntrada esquema = EsquemaEntrada.Legado;
        public int indiceControl;          // posición en Gamepad.all cuando esquema == Control
        public float suavizadoTeclado = 7f;
        float dirTeclado;

        public string NombreDispositivo
        {
            get
            {
                switch (esquema)
                {
                    case EsquemaEntrada.Wasd: return "Teclado WASD";
                    case EsquemaEntrada.Flechas: return "Teclado flechas";
                    case EsquemaEntrada.Control: return Gamepad.all.Count > indiceControl ? "Control " + (indiceControl + 1) : "Sin control";
                    default: return "Teclado / control";
                }
            }
        }

        public string Ayuda
        {
            get
            {
                switch (esquema)
                {
                    case EsquemaEntrada.Wasd: return "W/S acelerar-frenar · A/D girar · Shift derrapar · F poder · Q/E cambiar";
                    case EsquemaEntrada.Flechas: return "Flechas mover · Ctrl der. derrapar · Enter poder · , . cambiar";
                    case EsquemaEntrada.Control: return "RT acelerar · LT frenar · stick girar · A derrapar · Y poder · LB/RB cambiar";
                    default: return "";
                }
            }
        }

        void Update()
        {
            if (ControlCarrera.Pausado) return;
            bool legado = esquema == EsquemaEntrada.Legado;
            var k = esquema == EsquemaEntrada.Control ? null : Keyboard.current;
            Gamepad g = null;
            if (legado) g = Gamepad.current;
            else if (esquema == EsquemaEntrada.Control && indiceControl < Gamepad.all.Count) g = Gamepad.all[indiceControl];

            float acc = 0f, fre = 0f, dirK = 0f;
            bool der = false;

            if (k != null)
            {
                bool wasd = esquema != EsquemaEntrada.Flechas;
                bool flechas = esquema != EsquemaEntrada.Wasd;
                if ((wasd && k.wKey.isPressed) || (flechas && k.upArrowKey.isPressed)) acc = 1f;
                if ((wasd && k.sKey.isPressed) || (flechas && k.downArrowKey.isPressed)) fre = 1f;
                if ((wasd && k.dKey.isPressed) || (flechas && k.rightArrowKey.isPressed)) dirK += 1f;
                if ((wasd && k.aKey.isPressed) || (flechas && k.leftArrowKey.isPressed)) dirK -= 1f;

                if (esquema == EsquemaEntrada.Flechas)
                {
                    if (k.rightCtrlKey.isPressed) der = true;
                    if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) AlUsarPoder?.Invoke();
                    if (k.commaKey.wasPressedThisFrame) AlPoderAnterior?.Invoke();
                    if (k.periodKey.wasPressedThisFrame) AlPoderSiguiente?.Invoke();
                    if (k.slashKey.wasPressedThisFrame) AlClaxon?.Invoke();
                    if (k.backspaceKey.wasPressedThisFrame) AlReiniciar?.Invoke();
                }
                else
                {
                    if (k.leftShiftKey.isPressed || k.spaceKey.isPressed) der = true;
                    if (k.fKey.wasPressedThisFrame) AlUsarPoder?.Invoke();
                    if (k.qKey.wasPressedThisFrame) AlPoderAnterior?.Invoke();
                    if (k.eKey.wasPressedThisFrame) AlPoderSiguiente?.Invoke();
                    if (k.hKey.wasPressedThisFrame) AlClaxon?.Invoke();
                    if (k.rKey.wasPressedThisFrame) AlReiniciar?.Invoke();

                    if (k.digit1Key.wasPressedThisFrame) AlDarPoderPrueba?.Invoke(TipoPoder.Nitro);
                    if (k.digit2Key.wasPressedThisFrame) AlDarPoderPrueba?.Invoke(TipoPoder.Escudo);
                    if (k.digit3Key.wasPressedThisFrame) AlDarPoderPrueba?.Invoke(TipoPoder.Aceite);
                    if (k.digit4Key.wasPressedThisFrame) AlDarPoderPrueba?.Invoke(TipoPoder.Cohete);
                    if (k.digit5Key.wasPressedThisFrame) AlDarPoderPrueba?.Invoke(TipoPoder.Patrulla);
                    if (k.digit6Key.wasPressedThisFrame) AlDarPoderPrueba?.Invoke(TipoPoder.Stop);
                }
            }

            // el teclado gira de forma suave, no de golpe
            dirTeclado = Mathf.MoveTowards(dirTeclado, dirK, suavizadoTeclado * Time.deltaTime);
            float dir = dirTeclado;

            if (g != null)
            {
                acc = Mathf.Max(acc, g.rightTrigger.ReadValue());
                fre = Mathf.Max(fre, g.leftTrigger.ReadValue());
                float s = g.leftStick.x.ReadValue();
                if (Mathf.Abs(s) > 0.12f && Mathf.Abs(s) > Mathf.Abs(dir)) dir = s;
                if (g.buttonSouth.isPressed) der = true;          // A
                if (g.buttonNorth.wasPressedThisFrame) AlUsarPoder?.Invoke();       // Y
                if (g.leftShoulder.wasPressedThisFrame) AlPoderAnterior?.Invoke();  // LB
                if (g.rightShoulder.wasPressedThisFrame) AlPoderSiguiente?.Invoke();// RB
                if (g.buttonEast.wasPressedThisFrame) AlClaxon?.Invoke();           // B
                if (!legado && g.buttonWest.wasPressedThisFrame) AlReiniciar?.Invoke(); // X
            }

            Acelerar = acc;
            Frenar = fre;
            Direccion = Mathf.Clamp(dir, -1f, 1f);
            Derrapar = der;
        }
    }
}
