using System.Collections.Generic;
using UnityEngine;
using Zacakart.Carro;
using Zacakart.Comun;

namespace Zacakart.Vehiculos
{
    /// <summary>
    /// Al empezar la carrera aplica a cada jugador el vehículo que eligió en el garaje:
    /// estadísticas, color o modelo FBX (el modelo reemplaza a los cubos y se escala solo al largo indicado).
    /// Si hay modelos propios, los bots también los usan (solo visual) para que la parrilla se vea variada.
    /// </summary>
    public static class AplicadorVehiculos
    {
        public static void AplicarATodos()
        {
            var modelos = new List<Vehiculo>();
            foreach (var v in CatalogoVehiculos.Lista) if (v.EsModelo) modelos.Add(v);
            int bot = 0;
            foreach (var c in new List<ControladorCarro>(ControladorCarro.Todos))
            {
                if (c == null || c.carroceria == null) continue;
                if (c.GetComponent<EntradaJugador>() != null)
                {
                    int slot = 0;
                    if (c.name.StartsWith("Jugador ")) { int.TryParse(c.name.Substring(8), out slot); slot = Mathf.Max(0, slot - 1); }
                    Aplicar(c, CatalogoVehiculos.DeJugador(slot), true);
                }
                else if (modelos.Count > 0)
                {
                    Aplicar(c, modelos[bot % modelos.Count], false);
                    bot++;
                }
            }
        }

        public static void Aplicar(ControladorCarro c, Vehiculo v, bool conEstadisticas)
        {
            if (conEstadisticas)
            {
                c.velocidadMax *= v.velocidad;
                c.aceleracion *= v.aceleracion;
                c.giroMax *= v.manejo;
                c.agarre *= v.agarre;
            }
            var cuerpo = c.carroceria;

            // color de la carrocería de cubos (también alimenta el color del minimapa)
            if (conEstadisticas || v.EsModelo)
            {
                var mat = Materiales.Obtener("Carro_" + v.colorHex.TrimStart('#'), v.colorHex, 0f, 1f, 0.35f);
                foreach (var n in new[] { "Base", "Capo", "Techo" })
                {
                    var t = cuerpo.Find(n);
                    if (t == null) continue;
                    var r = t.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial = mat;
                }
            }
            if (!v.EsModelo) return;

            // ocultar cubos y ruedas de prueba (el escudo y las llamas se quedan)
            foreach (Transform hijo in cuerpo)
            {
                if (hijo.name == "Escudo" || hijo.name == "Llamas") continue;
                foreach (var r in hijo.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            if (c.giroRuedas != null)
                foreach (var g in c.giroRuedas) if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.enabled = false;

            var go = Object.Instantiate(v.modelo, cuerpo);
            go.name = "Modelo_" + v.nombre;
            go.SetActive(true);
            foreach (var d in go.GetComponentsInChildren<DatosVehiculo>()) Object.Destroy(d);
            foreach (var col in go.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>()) Object.Destroy(rb);
            foreach (var a in go.GetComponentsInChildren<AudioListener>()) Object.Destroy(a);
            foreach (var cam in go.GetComponentsInChildren<Camera>()) Object.Destroy(cam);
            foreach (var l in go.GetComponentsInChildren<Light>()) Object.Destroy(l);

            var t2 = go.transform;
            t2.localPosition = Vector3.zero; t2.localScale = Vector3.one;
            t2.localRotation = Quaternion.Euler(0f, v.rotacionY, 0f);
            Bounds b;
            if (!Medir(t2, cuerpo, out b)) return;
            if (b.size.x > b.size.z * 1.2f)               // el largo quedó en X: lo giramos para que mire a +Z
            {
                t2.localRotation = Quaternion.Euler(0f, v.rotacionY + 90f, 0f);
                Medir(t2, cuerpo, out b);
            }
            float s = v.largo / Mathf.Max(0.01f, b.size.z);
            t2.localScale = Vector3.one * s;
            if (!Medir(t2, cuerpo, out b)) return;
            // centrado en XZ y con las llantas apoyadas donde estaban las del coche de prueba (suelo = -0.5)
            t2.localPosition += new Vector3(-b.center.x, -0.5f + v.alturaExtra - b.min.y, -b.center.z);
        }

        static bool Medir(Transform raiz, Transform referencia, out Bounds b)
        {
            b = new Bounds(); bool ini = false;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>())
            {
                Bounds lb;
                var mf = r.GetComponent<MeshFilter>();
                var sk = r as SkinnedMeshRenderer;
                if (mf != null && mf.sharedMesh != null) lb = mf.sharedMesh.bounds;
                else if (sk != null) lb = sk.localBounds;
                else continue;
                Matrix4x4 m = r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = referencia.InverseTransformPoint(m.MultiplyPoint3x4(corner));
                    if (!ini) { b = new Bounds(p, Vector3.zero); ini = true; } else b.Encapsulate(p);
                }
            }
            return ini;
        }
    }
}
