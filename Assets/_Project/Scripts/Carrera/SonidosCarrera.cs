using UnityEngine;
using Zacakart.Comun;

namespace Zacakart.Carrera
{
    /// <summary>Sonidos de la carrera: pitidos de la cuenta regresiva, vueltas y llegada.</summary>
    public class SonidosCarrera : MonoBehaviour
    {
        ControlCarrera carrera;

        void Start()
        {
            carrera = ControlCarrera.Instancia;
            if (carrera == null) return;
            carrera.AlContar += AlContar;
            carrera.AlNuevaVuelta += AlNuevaVuelta;
            carrera.AlTerminar += AlTerminar;
        }

        void OnDestroy()
        {
            if (carrera == null) return;
            carrera.AlContar -= AlContar;
            carrera.AlNuevaVuelta -= AlNuevaVuelta;
            carrera.AlTerminar -= AlTerminar;
        }

        void AlContar(int n)
        {
            AudioFx.Reproducir(n > 0 ? AudioFx.Beep : AudioFx.BeepYa, Vector3.zero, 0.8f, 1f, false);
        }

        void AlNuevaVuelta(Corredor c, int vuelta)
        {
            if (c.esJugador) AudioFx.Reproducir(AudioFx.Vuelta, Vector3.zero, 0.8f, vuelta == carrera.totalVueltas ? 1.25f : 1f, false);
        }

        void AlTerminar(Corredor c)
        {
            if (c.esJugador) AudioFx.Reproducir(AudioFx.Final, Vector3.zero, 0.9f, 1f, false);
        }
    }
}
