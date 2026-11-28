#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Zacakart.Vehiculos;

namespace Zacakart.Editor
{
    /// <summary>
    /// Zacakart > Importar vehículos (FBX): por cada modelo en Assets/_Project/Vehiculos/ crea (si no existe) un prefab
    /// en Assets/_Project/Resources/Vehiculos/ con su DatosVehiculo. Los prefabs que ya existen NO se tocan,
    /// así tus ajustes del Inspector se conservan.
    /// </summary>
    public static class ImportadorVehiculos
    {
        const string Origen = "Assets/_Project/Vehiculos";
        const string Destino = "Assets/_Project/Resources/Vehiculos";

        [MenuItem("Zacakart/Importar vehículos (FBX)")]
        public static void Importar()
        {
            if (!AssetDatabase.IsValidFolder(Origen)) { AssetDatabase.CreateFolder("Assets/_Project", "Vehiculos"); }
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources")) AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            if (!AssetDatabase.IsValidFolder(Destino)) AssetDatabase.CreateFolder("Assets/_Project/Resources", "Vehiculos");

            int nuevos = 0, existentes = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Origen }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (modelo == null) continue;
                string nombre = Path.GetFileNameWithoutExtension(ruta);
                string rutaPrefab = Destino + "/" + nombre + ".prefab";
                if (File.Exists(rutaPrefab)) { existentes++; continue; }

                var inst = Object.Instantiate(modelo);
                inst.name = nombre;
                var d = inst.AddComponent<DatosVehiculo>();
                d.nombre = nombre.Replace('_', ' ');
                PrefabUtility.SaveAsPrefabAsset(inst, rutaPrefab);
                Object.DestroyImmediate(inst);
                nuevos++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Zacakart] Vehículos importados: " + nuevos + " nuevos, " + existentes + " ya existían. Ajusta nombre, estadísticas, largo y rotación en cada prefab de " + Destino);
        }
    }
}
#endif
