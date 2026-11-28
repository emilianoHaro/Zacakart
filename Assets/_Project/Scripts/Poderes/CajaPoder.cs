using System.Collections.Generic;
using UnityEngine;
using Zacakart.Comun;

namespace Zacakart.Poderes
{
    /// <summary>
    /// Caja de poder suelta en la pista. Al pasar, da un poder al azar que el coche no tenga todavía.
    /// Si tiene los 3 espacios llenos no se gasta. Reaparece a los pocos segundos.
    /// </summary>
    public class CajaPoder : MonoBehaviour
    {
        public float reaparecer = 5f;
        public Transform visual;

        static readonly TipoPoder[] Todos =
            { TipoPoder.Nitro, TipoPoder.Escudo, TipoPoder.Aceite, TipoPoder.Cohete, TipoPoder.Patrulla, TipoPoder.Stop };

        float tiempoReaparece;
        bool activa = true;
        Collider col;

        void Awake() { col = GetComponent<Collider>(); }

        void Update()
        {
            if (visual != null)
            {
                visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
                var p = visual.localPosition;
                p.y = 1.4f + Mathf.Sin(Time.time * 2.5f) * 0.18f;
                visual.localPosition = p;
            }
            if (!activa && Time.time >= tiempoReaparece) Activar(true);
        }

        void OnTriggerEnter(Collider otro)
        {
            if (!activa) return;
            var rb = otro.attachedRigidbody;
            var inv = rb != null ? rb.GetComponent<InventarioPoderes>() : otro.GetComponentInParent<InventarioPoderes>();
            if (inv == null) return;

            var libres = new List<TipoPoder>();
            foreach (var p in Todos) if (!Contiene(inv, p)) libres.Add(p);
            if (libres.Count == 0 || inv.Slots.Count >= InventarioPoderes.Max) return;

            var elegido = libres[Random.Range(0, libres.Count)];
            if (!inv.Agregar(elegido)) return;
            FabricaPoderes.CrearDestello(transform.position + Vector3.up * 1.4f, "#ffd23f", 3.5f);
            AudioFx.Reproducir(AudioFx.Pickup, transform.position, 0.8f);
            Activar(false);
            tiempoReaparece = Time.time + reaparecer;
        }

        static bool Contiene(InventarioPoderes inv, TipoPoder p)
        {
            foreach (var s in inv.Slots) if (s == p) return true;
            return false;
        }

        void Activar(bool si)
        {
            activa = si;
            if (visual != null) visual.gameObject.SetActive(si);
            if (col != null) col.enabled = si;
        }
    }
}
