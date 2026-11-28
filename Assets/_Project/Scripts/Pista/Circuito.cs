using UnityEngine;

namespace Zacakart.Pista
{
    /// <summary>Lista ordenada de puntos que forman la vuelta. La usan los bots, el cohete y la patrulla.</summary>
    public class Circuito : MonoBehaviour
    {
        public static Circuito Instancia { get; private set; }
        public Transform[] puntos;

        public int Cantidad { get { return puntos == null ? 0 : puntos.Length; } }

        void Awake()
        {
            Instancia = this;
            if (puntos == null || puntos.Length == 0)
            {
                puntos = new Transform[transform.childCount];
                for (int i = 0; i < puntos.Length; i++) puntos[i] = transform.GetChild(i);
            }
        }

        public Vector3 Punto(int i)
        {
            return puntos[((i % puntos.Length) + puntos.Length) % puntos.Length].position;
        }

        public int Siguiente(int i) { return (i + 1) % puntos.Length; }

        public int MasCercano(Vector3 p)
        {
            int mejor = 0;
            float d = float.MaxValue;
            for (int i = 0; i < puntos.Length; i++)
            {
                Vector3 q = puntos[i].position - p; q.y = 0f;
                float m = q.sqrMagnitude;
                if (m < d) { d = m; mejor = i; }
            }
            return mejor;
        }

        public Vector3 PuntoAdelante(Vector3 pos, int pasos)
        {
            return Punto(MasCercano(pos) + pasos);
        }
    }
}
