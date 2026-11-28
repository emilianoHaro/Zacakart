using UnityEngine;
using Zacakart.Carro;
using Zacakart.Comun;

namespace Zacakart.Poderes
{
    /// <summary>Ejecuta el poder elegido: lo aplica al propio coche o lanza el objeto al camino.</summary>
    public class LanzadorPoderes : MonoBehaviour
    {
        [Tooltip("Los bots de prueba disparan a cualquier coche, no solo a los de adelante.")]
        public bool objetivoCualquiera = false;

        ControladorCarro yo;
        EfectosCarro efectos;

        void Awake()
        {
            yo = GetComponent<ControladorCarro>();
            efectos = GetComponent<EfectosCarro>();
        }

        public void Ejecutar(TipoPoder p)
        {
            Vector3 fwd = Util.Plano(transform.forward);
            Sonar(p);
            switch (p)
            {
                case TipoPoder.Nitro:
                    efectos.AplicarNitro();
                    break;

                case TipoPoder.Escudo:
                    efectos.AplicarEscudo();
                    break;

                case TipoPoder.Aceite:
                {
                    Vector3 pos = transform.position - fwd * 4.2f; pos.y = 0.06f;
                    var go = FabricaPoderes.CrearMancha(pos);
                    go.GetComponent<ZonaGolpe>().Configurar(TipoGolpe.Aceite, gameObject, 28f, false);
                    break;
                }

                case TipoPoder.Stop:
                {
                    Vector3 pos = transform.position - fwd * 4.8f; pos.y = 0f;
                    var go = FabricaPoderes.CrearSenalStop(pos, Quaternion.LookRotation(fwd));
                    go.GetComponent<ZonaGolpe>().Configurar(TipoGolpe.Stop, gameObject, 28f, true);
                    break;
                }

                case TipoPoder.Cohete:
                {
                    var objetivo = BuscarObjetivo(false);
                    Vector3 pos = transform.position + fwd * 2.8f; pos.y = 0.9f;
                    var go = FabricaPoderes.CrearCohete(pos, Quaternion.LookRotation(fwd));
                    go.GetComponent<ProyectilCohete>().Iniciar(yo, objetivo);
                    break;
                }

                case TipoPoder.Patrulla:
                {
                    var objetivo = BuscarObjetivo(true);
                    Vector3 pos = transform.position - fwd * 6f; pos.y = 0.55f;
                    Renderer rojo, azul;
                    var go = FabricaPoderes.CrearPatrulla(pos, Quaternion.LookRotation(fwd), out rojo, out azul);
                    go.GetComponent<PatrullaPerseguidora>().Iniciar(yo, objetivo, rojo, azul);
                    break;
                }
            }
        }

        void Sonar(TipoPoder p)
        {
            Vector3 pos = transform.position;
            switch (p)
            {
                case TipoPoder.Escudo: AudioFx.Reproducir(AudioFx.Escudo, pos, 0.8f); break;
                case TipoPoder.Cohete: AudioFx.Reproducir(AudioFx.Cohete, pos, 0.9f); break;
                case TipoPoder.Patrulla: AudioFx.Reproducir(AudioFx.Sirena, pos, 0.55f); break;
                case TipoPoder.Aceite: AudioFx.Reproducir(AudioFx.Aceite, pos, 0.5f, 1.3f); break;
                case TipoPoder.Stop: AudioFx.Reproducir(AudioFx.Stop, pos, 0.8f); break;
            }
        }

        /// <summary>El coche más cercano que va adelante (o cualquiera si no hay adelante / es bot).</summary>
        ControladorCarro BuscarObjetivo(bool aceptarCualquieraSiNoHayAdelante)
        {
            ControladorCarro mejorAdelante = null, mejorCualquiera = null;
            float dA = float.MaxValue, dC = float.MaxValue;
            Vector3 fwd = Util.Plano(transform.forward);
            for (int i = 0; i < ControladorCarro.Todos.Count; i++)
            {
                var c = ControladorCarro.Todos[i];
                if (c == null || c == yo) continue;
                Vector3 d = c.transform.position - transform.position; d.y = 0f;
                float m = d.magnitude;
                if (m < dC) { dC = m; mejorCualquiera = c; }
                if (Vector3.Dot(fwd, d.normalized) > 0.2f && m < dA) { dA = m; mejorAdelante = c; }
            }
            if (objetivoCualquiera) return mejorCualquiera;
            if (mejorAdelante != null) return mejorAdelante;
            return aceptarCualquieraSiNoHayAdelante ? mejorCualquiera : null;
        }
    }
}
