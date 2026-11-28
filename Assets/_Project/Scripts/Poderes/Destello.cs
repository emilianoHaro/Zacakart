using UnityEngine;

namespace Zacakart.Poderes
{
    /// <summary>Efecto visual corto: una esfera que crece y desaparece.</summary>
    public class Destello : MonoBehaviour
    {
        public float duracion = 0.4f;
        public float radioFinal = 4f;
        float t;

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duracion);
            transform.localScale = Vector3.one * Mathf.Lerp(0.5f, radioFinal, 1f - (1f - k) * (1f - k));
            if (t >= duracion) Destroy(gameObject);
        }
    }
}
