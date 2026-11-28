using UnityEngine;
using Zacakart.Comun;
using Zacakart.Poderes;

namespace Zacakart.Carro
{
    /// <summary>
    /// Arma un coche de prueba con formas simples (cubos y cilindros). Cuando Emiliano tenga sus
    /// modelos, se reemplaza solo la carpeta "Carroceria" y las ruedas; la lógica no cambia.
    /// </summary>
    public static class FabricaCoche
    {
        public static GameObject Crear(string nombre, string hexCarroceria)
        {
            var matCar = Materiales.Obtener("Carro_" + hexCarroceria.TrimStart('#'), hexCarroceria, 0f, 1f, 0.35f);
            var matCristal = Materiales.Obtener("Carro_Cristal", "#1b2a3a", 0f, 1f, 0.8f);
            var matLlanta = Materiales.Obtener("Carro_Llanta", "#1a1a1a");
            var matRin = Materiales.Obtener("Carro_Rin", "#c9c9c9", 0f, 1f, 0.6f);
            var matFaro = Materiales.Obtener("Carro_Faro", "#fff2b0", 1.5f);
            var matLuzTras = Materiales.Obtener("Carro_LuzTrasera", "#ff2a2a", 1.2f);
            var matEscudo = Materiales.Obtener("Carro_Escudo", "#3aa0ff", 0.6f, 0.35f, 0.9f);
            var matLlama = Materiales.Obtener("Carro_Llama", "#ff8a00", 2.5f);

            var raiz = new GameObject(nombre);
            raiz.AddComponent<Rigidbody>();
            var col = raiz.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, -0.1f, 0f);
            col.size = new Vector3(1.8f, 0.8f, 4.1f);

            // ---------- carrocería (visual) ----------
            var cuerpo = new GameObject("Carroceria");
            cuerpo.transform.SetParent(raiz.transform, false);
            Util.Prim(PrimitiveType.Cube, cuerpo.transform, "Base", new Vector3(0f, -0.15f, 0f), new Vector3(1.8f, 0.5f, 4.1f), matCar);
            Util.Prim(PrimitiveType.Cube, cuerpo.transform, "Cabina", new Vector3(0f, 0.28f, -0.25f), new Vector3(1.55f, 0.5f, 2.1f), matCristal);
            Util.Prim(PrimitiveType.Cube, cuerpo.transform, "Techo", new Vector3(0f, 0.55f, -0.25f), new Vector3(1.5f, 0.06f, 1.9f), matCar);
            Util.Prim(PrimitiveType.Cube, cuerpo.transform, "Capo", new Vector3(0f, 0.12f, 1.2f), new Vector3(1.7f, 0.12f, 1.4f), matCar);
            Util.Prim(PrimitiveType.Cube, cuerpo.transform, "Faro_I", new Vector3(-0.6f, -0.05f, 2.06f), new Vector3(0.4f, 0.2f, 0.08f), matFaro);
            Util.Prim(PrimitiveType.Cube, cuerpo.transform, "Faro_D", new Vector3(0.6f, -0.05f, 2.06f), new Vector3(0.4f, 0.2f, 0.08f), matFaro);
            Util.Prim(PrimitiveType.Cube, cuerpo.transform, "Luz_I", new Vector3(-0.6f, -0.05f, -2.06f), new Vector3(0.4f, 0.2f, 0.08f), matLuzTras);
            Util.Prim(PrimitiveType.Cube, cuerpo.transform, "Luz_D", new Vector3(0.6f, -0.05f, -2.06f), new Vector3(0.4f, 0.2f, 0.08f), matLuzTras);

            var escudo = Util.Prim(PrimitiveType.Sphere, cuerpo.transform, "Escudo", Vector3.zero, new Vector3(4.6f, 3.4f, 5.6f), matEscudo);
            escudo.SetActive(false);

            var llamas = new GameObject("Llamas");
            llamas.transform.SetParent(cuerpo.transform, false);
            llamas.transform.localPosition = new Vector3(0f, -0.1f, -2.1f);
            Util.Prim(PrimitiveType.Cube, llamas.transform, "Llama_I", new Vector3(-0.5f, 0f, -0.7f), new Vector3(0.25f, 0.25f, 1.4f), matLlama);
            Util.Prim(PrimitiveType.Cube, llamas.transform, "Llama_D", new Vector3(0.5f, 0f, -0.7f), new Vector3(0.25f, 0.25f, 1.4f), matLlama);
            llamas.SetActive(false);

            // ---------- ruedas ----------
            Vector3[] pos =
            {
                new Vector3(-0.95f, -0.17f, 1.3f), new Vector3(0.95f, -0.17f, 1.3f),
                new Vector3(-0.95f, -0.17f, -1.3f), new Vector3(0.95f, -0.17f, -1.3f)
            };
            string[] nombres = { "Rueda_DI", "Rueda_DD", "Rueda_TI", "Rueda_TD" };
            var pivotes = new Transform[2];
            var giros = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var pivote = new GameObject(nombres[i]);
                pivote.transform.SetParent(raiz.transform, false);
                pivote.transform.localPosition = pos[i];
                var giro = new GameObject("Giro");
                giro.transform.SetParent(pivote.transform, false);
                Util.Prim(PrimitiveType.Cylinder, giro.transform, "Llanta", Vector3.zero, new Vector3(0.66f, 0.14f, 0.66f), matLlanta, false, new Vector3(0f, 0f, 90f));
                Util.Prim(PrimitiveType.Cylinder, giro.transform, "Rin", Vector3.zero, new Vector3(0.4f, 0.16f, 0.4f), matRin, false, new Vector3(0f, 0f, 90f));
                Util.Prim(PrimitiveType.Cube, giro.transform, "Marca", new Vector3(0f, 0.2f, 0f), new Vector3(0.34f, 0.07f, 0.1f), matLlanta);
                giros[i] = giro.transform;
                if (i < 2) pivotes[i] = pivote.transform;
            }

            // ---------- lógica ----------
            var efectos = raiz.AddComponent<EfectosCarro>();
            efectos.visualEscudo = escudo;
            efectos.visualLlamas = llamas;

            var ctrl = raiz.AddComponent<ControladorCarro>();
            ctrl.carroceria = cuerpo.transform;
            ctrl.pivotesDireccion = pivotes;
            ctrl.giroRuedas = giros;

            raiz.AddComponent<InventarioPoderes>();
            raiz.AddComponent<LanzadorPoderes>();
            raiz.AddComponent<SonidosCarro>();
            raiz.AddComponent<EfectosVisuales>().materialParticulas = Materiales.Particulas();
            return raiz;
        }
    }
}
