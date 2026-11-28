using UnityEngine;

namespace Zacakart.Comun
{
    public static class Util
    {
        /// <summary>Crea una primitiva como hija de 'padre'. Sin collider salvo que se pida.</summary>
        public static GameObject Prim(PrimitiveType tipo, Transform padre, string nombre, Vector3 pos, Vector3 escala,
            Material mat, bool conCollider = false, Vector3? rotEuler = null)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            if (rotEuler.HasValue) go.transform.localEulerAngles = rotEuler.Value;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!conCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) { c.enabled = false; Quitar(c); }
            }
            return go;
        }

        public static void Quitar(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        public static Vector3 Plano(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized;
        }
    }
}
