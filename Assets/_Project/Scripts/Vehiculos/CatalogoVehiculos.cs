using System.Collections.Generic;
using UnityEngine;

namespace Zacakart.Vehiculos
{
    /// <summary>Un coche elegible en el garaje: variante del coche de cubos (color + estadísticas) o un modelo FBX propio.</summary>
    public class Vehiculo
    {
        public string id, nombre, descripcion, colorHex = "#d8402a";
        public float velocidad = 1f, aceleracion = 1f, manejo = 1f, agarre = 1f;
        public GameObject modelo;            // null = coche procedural
        public float largo = 4.1f, rotacionY, alturaExtra;
        public bool EsModelo { get { return modelo != null; } }
    }

    /// <summary>
    /// Lista de vehículos del juego: 4 variantes de fábrica + todos los prefabs con DatosVehiculo en Resources/Vehiculos.
    /// La elección de cada jugador local (1 a 4) se guarda en PlayerPrefs.
    /// </summary>
    public static class CatalogoVehiculos
    {
        static List<Vehiculo> lista;
        static readonly string[] porDefecto = { "clasico", "agil", "tanque", "relampago" };

        public static IReadOnlyList<Vehiculo> Lista { get { if (lista == null) Construir(); return lista; } }

        static void Construir()
        {
            lista = new List<Vehiculo>
            {
                new Vehiculo { id = "clasico", nombre = "Clásico", colorHex = "#d8402a", descripcion = "Equilibrado en todo. El coche de siempre." },
                new Vehiculo { id = "relampago", nombre = "Relámpago", colorHex = "#f2c21b", velocidad = 1.10f, aceleracion = 0.95f, manejo = 0.90f, agarre = 0.95f, descripcion = "El más veloz, pero cuesta controlarlo en las curvas." },
                new Vehiculo { id = "agil", nombre = "Ágil", colorHex = "#2a6fd8", velocidad = 0.94f, aceleracion = 1.12f, manejo = 1.15f, agarre = 1f, descripcion = "Arranca rápido y gira muy bien. Ideal para el centro." },
                new Vehiculo { id = "tanque", nombre = "Tanque", colorHex = "#2f9e5b", velocidad = 0.96f, aceleracion = 0.92f, manejo = 0.95f, agarre = 1.3f, descripcion = "Muy estable: casi no se desliza al derrapar." },
            };
            foreach (var go in Resources.LoadAll<GameObject>("Vehiculos"))
            {
                var d = go.GetComponent<DatosVehiculo>();
                if (d == null) continue;
                lista.Add(new Vehiculo
                {
                    id = "m_" + go.name, nombre = d.nombre, descripcion = d.descripcion,
                    colorHex = "#" + ColorUtility.ToHtmlStringRGB(d.colorMapa),
                    velocidad = d.velocidad, aceleracion = d.aceleracion, manejo = d.manejo, agarre = d.agarre,
                    modelo = go, largo = d.largo, rotacionY = d.rotacionY, alturaExtra = d.alturaExtra
                });
            }
        }

        public static Vehiculo Buscar(string id)
        {
            var l = Lista;
            for (int i = 0; i < l.Count; i++) if (l[i].id == id) return l[i];
            return null;
        }

        public static int Indice(Vehiculo v)
        {
            var l = Lista;
            for (int i = 0; i < l.Count; i++) if (l[i] == v) return i;
            return 0;
        }

        /// <summary>Vehículo elegido por el jugador local 'slot' (0..3).</summary>
        public static Vehiculo DeJugador(int slot)
        {
            slot = Mathf.Clamp(slot, 0, 3);
            string id = PlayerPrefs.GetString("zk_veh" + slot, porDefecto[slot]);
            return Buscar(id) ?? Lista[0];
        }

        public static void Cambiar(int slot, int dir)
        {
            var l = Lista;
            int i = (Indice(DeJugador(slot)) + dir + l.Count) % l.Count;
            PlayerPrefs.SetString("zk_veh" + Mathf.Clamp(slot, 0, 3), l[i].id);
        }
    }
}
