using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Zacakart.Comun
{
    /// <summary>
    /// Fábrica de materiales URP/Lit. En el editor los guarda como assets en
    /// Assets/_Project/Materiales/Auto (para que escenas y prefabs los conserven).
    /// En una build los crea al vuelo.
    /// </summary>
    public static class Materiales
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static Material Obtener(string nombre, string hex, float emision = 0f, float alfa = 1f, float brillo = 0.15f)
        {
#if UNITY_EDITOR
            return ObtenerAsset(nombre, hex, emision, alfa, brillo);
#else
            if (cache.TryGetValue(nombre, out var m) && m != null) return m;
            m = Crear(nombre, hex, emision, alfa, brillo);
            cache[nombre] = m;
            return m;
#endif
        }

        static Material Crear(string nombre, string hex, float emision, float alfa, float brillo)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh) { name = nombre };
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            c.a = alfa;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brillo);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (emision > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b, 1f) * emision);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (alfa < 0.99f)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            return m;
        }

        /// <summary>Material base para partículas (URP Particles/Unlit, transparente). En el editor se guarda como asset.</summary>
        public static Material Particulas()
        {
#if UNITY_EDITOR
            const string ruta = "Assets/_Project/Materiales/Auto/Particulas_Base.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return null;
            AsegurarCarpeta("Assets/_Project");
            AsegurarCarpeta("Assets/_Project/Materiales");
            AsegurarCarpeta("Assets/_Project/Materiales/Auto");
            m = new Material(sh) { name = "Particulas_Base" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, ruta);
            return m;
#else
            return null;
#endif
        }

#if UNITY_EDITOR
        static Material ObtenerAsset(string nombre, string hex, float emision, float alfa, float brillo)
        {
            if (cache.TryGetValue(nombre, out var enCache) && enCache != null) return enCache;
            const string carpeta = "Assets/_Project/Materiales/Auto";
            string ruta = carpeta + "/" + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                AsegurarCarpeta("Assets/_Project");
                AsegurarCarpeta("Assets/_Project/Materiales");
                AsegurarCarpeta(carpeta);
                m = Crear(nombre, hex, emision, alfa, brillo);
                AssetDatabase.CreateAsset(m, ruta);
            }
            cache[nombre] = m;
            return m;
        }

        static void AsegurarCarpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            int i = ruta.LastIndexOf('/');
            AssetDatabase.CreateFolder(ruta.Substring(0, i), ruta.Substring(i + 1));
        }
#endif
    }
}
