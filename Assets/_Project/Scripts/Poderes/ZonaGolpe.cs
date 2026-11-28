using UnityEngine;
using Zacakart.Carro;

namespace Zacakart.Poderes
{
    /// <summary>
    /// Zona fija que golpea al coche que la pisa: mancha de aceite, señal de stop o bache de la pista.
    /// </summary>
    public class ZonaGolpe : MonoBehaviour
    {
        public TipoGolpe tipo = TipoGolpe.Bache;
        public float inmuneDueno = 1.0f;

        GameObject dueno;
        float t0, vida;
        bool consumir;

        public void Configurar(TipoGolpe t, GameObject duenoDelPoder, float vidaSegundos, bool consumirAlGolpear)
        {
            tipo = t; dueno = duenoDelPoder; vida = vidaSegundos; consumir = consumirAlGolpear; t0 = Time.time;
        }

        void Update()
        {
            if (vida > 0f && Time.time - t0 > vida) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider c)
        {
            var ef = c.GetComponentInParent<EfectosCarro>();
            if (ef == null) return;
            if (dueno != null && ef.gameObject == dueno && Time.time - t0 < inmuneDueno) return;
            ef.RecibirGolpe(tipo);
            if (consumir)
            {
                FabricaPoderes.CrearDestello(transform.position + Vector3.up * 0.5f, "#ffffff", 2.5f);
                Destroy(gameObject);
            }
        }
    }
}
