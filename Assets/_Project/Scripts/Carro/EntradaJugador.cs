using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zacakart.Carrera;
using Zacakart.Poderes;

namespace Zacakart.Carro
{
    /// <summary>
    /// Teclado + control (Xbox/PlayStation).
    /// Teclado: W/S acelerar-frenar, A/D girar, Shift o Espacio derrapar, F usar poder, Q/E cambiar poder, H claxon, R reiniciar.
    /// Control: RT acelerar, LT frenar, stick izq girar, A derrapar, Y usar poder, LB/RB cambiar poder, B claxon.
    /// Teclas de prueba: 1..6 regalan un poder (Nitro, Escudo, Aceite, Cohete, Patrulla, Stop).
    /// </summary>
    public class EntradaJugador : MonoBehaviour, IEntradaCarro
    {
        public float Acelerar { get; private set; }
        public float Frenar { get; private set; }
        public float Direccion { get; private set; }
        public bool Derrapar { get; private set; }

        public event Action AlUsarPoder, AlPoderAnterior, AlPoderSiguiente, AlClaxon, AlReiniciar;
        public event Action<TipoPoder> AlDarPoderPrueba;

        public float suavizadoTeclado = 7f;
        float dirTeclado;

        void Update()
        {
            if (ControlCarrera.Pausado) return;
            var k = Keyboard.current;
            var g = Gamepad.current;

            float acc = 0f, fre = 0f, dirK = 0f;
            bool der = false;

            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) acc = 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) fre = 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) dirK += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) dirK -= 1f;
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
            }

            Acelerar = acc;
            Frenar = fre;
            Direccion = Mathf.Clamp(dir, -1f, 1f);
            Derrapar = der;
        }
    }
}
