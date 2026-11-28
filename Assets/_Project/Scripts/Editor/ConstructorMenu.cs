using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Zacakart.UI;

namespace Zacakart.EditorTools
{
    public static class ConstructorMenu
    {
        const string RutaMenu = "Assets/_Project/Escenas/Menu.unity";
        const string RutaJuego = "Assets/_Project/Escenas/Pista_Centro.unity";

        [MenuItem("Zacakart/Construir menú principal")]
        public static void Construir()
        {
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            var c = cam.GetComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.10f, 0.14f, 0.24f);
            new GameObject("MenuPrincipal").AddComponent<MenuPrincipal>();
            EditorSceneManager.SaveScene(escena, RutaMenu);
            var lista = EditorBuildSettings.scenes.Where(s => s.path != RutaMenu && s.path != RutaJuego).ToList();
            lista.Insert(0, new EditorBuildSettingsScene(RutaMenu, true));
            lista.Insert(1, new EditorBuildSettingsScene(RutaJuego, true));
            EditorBuildSettings.scenes = lista.ToArray();
            Debug.Log("Menú principal creado y escenas agregadas al Build Settings.");
        }
    }
}
