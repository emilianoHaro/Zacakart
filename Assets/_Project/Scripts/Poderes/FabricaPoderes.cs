using UnityEngine;
using Zacakart.Comun;

namespace Zacakart.Poderes
{
    /// <summary>Crea los objetos de los poderes con formas simples (se cambiarán por modelos propios).</summary>
    public static class FabricaPoderes
    {
        public static GameObject CrearDestello(Vector3 pos, string hex, float radio)
        {
            var mat = Materiales.Obtener("Destello_" + hex.TrimStart('#'), hex, 2.5f);
            var go = Util.Prim(PrimitiveType.Sphere, null, "Destello", pos, Vector3.one * 0.5f, mat);
            var d = go.AddComponent<Destello>();
            d.radioFinal = radio;
            return go;
        }

        public static GameObject CrearCohete(Vector3 pos, Quaternion rot)
        {
            var matCuerpo = Materiales.Obtener("Cohete_Cuerpo", "#e8e8e8", 0f, 1f, 0.5f);
            var matPunta = Materiales.Obtener("Cohete_Punta", "#e8452c", 0.3f);
            var matFuego = Materiales.Obtener("Cohete_Fuego", "#ffb000", 3f);
            var raiz = new GameObject("Cohete");
            raiz.transform.SetPositionAndRotation(pos, rot);
            Util.Prim(PrimitiveType.Capsule, raiz.transform, "Cuerpo", Vector3.zero, new Vector3(0.45f, 0.8f, 0.45f), matCuerpo, false, new Vector3(90f, 0f, 0f));
            Util.Prim(PrimitiveType.Sphere, raiz.transform, "Punta", new Vector3(0f, 0f, 0.75f), new Vector3(0.42f, 0.42f, 0.5f), matPunta);
            Util.Prim(PrimitiveType.Sphere, raiz.transform, "Fuego", new Vector3(0f, 0f, -0.85f), new Vector3(0.35f, 0.35f, 0.7f), matFuego);
            raiz.AddComponent<ProyectilCohete>();
            return raiz;
        }

        public static GameObject CrearPatrulla(Vector3 pos, Quaternion rot, out Renderer rojo, out Renderer azul)
        {
            var matCar = Materiales.Obtener("Patrulla_Cuerpo", "#f2f2f2", 0f, 1f, 0.4f);
            var matNegro = Materiales.Obtener("Patrulla_Negro", "#15151a", 0f, 1f, 0.5f);
            var matAzul = Materiales.Obtener("Patrulla_Franja", "#1d3a8a");
            var matRojo = Materiales.Obtener("Patrulla_LuzRoja", "#ff1a1a", 3f);
            var matLuzAzul = Materiales.Obtener("Patrulla_LuzAzul", "#1a4aff", 3f);
            var matLlanta = Materiales.Obtener("Carro_Llanta", "#1a1a1a");

            var raiz = new GameObject("Patrulla");
            raiz.transform.SetPositionAndRotation(pos, rot);
            Util.Prim(PrimitiveType.Cube, raiz.transform, "Base", new Vector3(0f, 0.15f, 0f), new Vector3(1.85f, 0.55f, 4.2f), matCar);
            Util.Prim(PrimitiveType.Cube, raiz.transform, "Franja", new Vector3(0f, 0.15f, 0f), new Vector3(1.9f, 0.2f, 4.25f), matAzul);
            Util.Prim(PrimitiveType.Cube, raiz.transform, "Cabina", new Vector3(0f, 0.65f, -0.2f), new Vector3(1.5f, 0.5f, 2.0f), matNegro);
            var r = Util.Prim(PrimitiveType.Cube, raiz.transform, "LuzRoja", new Vector3(-0.35f, 1.0f, -0.2f), new Vector3(0.6f, 0.2f, 0.4f), matRojo);
            var a = Util.Prim(PrimitiveType.Cube, raiz.transform, "LuzAzul", new Vector3(0.35f, 1.0f, -0.2f), new Vector3(0.6f, 0.2f, 0.4f), matLuzAzul);
            float[] zs = { 1.3f, -1.3f };
            float[] xs = { -0.95f, 0.95f };
            foreach (var z in zs)
                foreach (var x in xs)
                    Util.Prim(PrimitiveType.Cylinder, raiz.transform, "Rueda", new Vector3(x, -0.17f, z), new Vector3(0.66f, 0.14f, 0.66f), matLlanta, false, new Vector3(0f, 0f, 90f));
            rojo = r.GetComponent<Renderer>();
            azul = a.GetComponent<Renderer>();
            raiz.AddComponent<PatrullaPerseguidora>();
            return raiz;
        }

        public static GameObject CrearMancha(Vector3 pos)
        {
            var mat = Materiales.Obtener("Aceite", "#1b0f2e", 0.15f, 1f, 0.95f);
            var raiz = new GameObject("ManchaAceite");
            raiz.transform.position = pos;
            Util.Prim(PrimitiveType.Cylinder, raiz.transform, "Mancha", Vector3.zero, new Vector3(4.6f, 0.01f, 4.6f), mat);
            var col = raiz.AddComponent<BoxCollider>();
            col.isTrigger = true; col.size = new Vector3(4.2f, 1.5f, 4.2f); col.center = new Vector3(0f, 0.7f, 0f);
            var z = raiz.AddComponent<ZonaGolpe>(); z.tipo = TipoGolpe.Aceite;
            return raiz;
        }

        public static GameObject CrearSenalStop(Vector3 pos, Quaternion rot)
        {
            var matPoste = Materiales.Obtener("Stop_Poste", "#8a8a8a", 0f, 1f, 0.5f);
            var matRojo = Materiales.Obtener("Stop_Rojo", "#c0272d", 0.2f, 1f, 0.4f);
            var matBlanco = Materiales.Obtener("Stop_Blanco", "#ffffff");
            var raiz = new GameObject("SenalStop");
            raiz.transform.SetPositionAndRotation(pos, rot);
            Util.Prim(PrimitiveType.Cylinder, raiz.transform, "Poste", new Vector3(0f, 1.2f, 0f), new Vector3(0.12f, 1.2f, 0.12f), matPoste);
            Util.Prim(PrimitiveType.Cylinder, raiz.transform, "Placa", new Vector3(0f, 2.6f, 0f), new Vector3(1.3f, 0.05f, 1.3f), matRojo, false, new Vector3(90f, 0f, 0f));
            Util.Prim(PrimitiveType.Cube, raiz.transform, "Letra1", new Vector3(0f, 2.6f, -0.04f), new Vector3(0.9f, 0.16f, 0.02f), matBlanco);
            Util.Prim(PrimitiveType.Cube, raiz.transform, "Base", new Vector3(0f, 0.04f, 0f), new Vector3(1.4f, 0.08f, 0.6f), matPoste);
            var col = raiz.AddComponent<BoxCollider>();
            col.isTrigger = true; col.size = new Vector3(7f, 2.5f, 2.5f); col.center = new Vector3(0f, 1.2f, 0f);
            var z = raiz.AddComponent<ZonaGolpe>(); z.tipo = TipoGolpe.Stop;
            return raiz;
        }

        public static GameObject CrearBache(Vector3 pos, Transform padre)
        {
            var matHoyo = Materiales.Obtener("Bache_Hoyo", "#1d1d20");
            var matBorde = Materiales.Obtener("Bache_Borde", "#6a6a6e");
            var raiz = new GameObject("Bache");
            if (padre != null) raiz.transform.SetParent(padre, false);
            raiz.transform.position = pos;
            Util.Prim(PrimitiveType.Cylinder, raiz.transform, "Borde", new Vector3(0f, 0.065f, 0f), new Vector3(2.8f, 0.005f, 2.8f), matBorde);
            Util.Prim(PrimitiveType.Cylinder, raiz.transform, "Hoyo", new Vector3(0f, 0.075f, 0f), new Vector3(2.2f, 0.005f, 2.2f), matHoyo);
            var col = raiz.AddComponent<BoxCollider>();
            col.isTrigger = true; col.size = new Vector3(2.4f, 1.5f, 2.4f); col.center = new Vector3(0f, 0.75f, 0f);
            var z = raiz.AddComponent<ZonaGolpe>(); z.tipo = TipoGolpe.Bache;
            return raiz;
        }

        public static GameObject CrearCajaPoder(Vector3 pos, Transform padre)
        {
            var matCaja = Materiales.Obtener("CajaPoder_Cubo", "#ffb81c", 1.2f, 0.85f, 0.7f);
            var matBorde = Materiales.Obtener("CajaPoder_Borde", "#ffffff", 0.8f);
            var raiz = new GameObject("CajaPoder");
            if (padre != null) raiz.transform.SetParent(padre, false);
            raiz.transform.position = pos;
            var vis = new GameObject("Visual").transform;
            vis.SetParent(raiz.transform, false);
            vis.localPosition = new Vector3(0f, 1.4f, 0f);
            Util.Prim(PrimitiveType.Cube, vis, "Cubo", Vector3.zero, Vector3.one * 1.3f, matCaja, false, new Vector3(0f, 45f, 0f));
            Util.Prim(PrimitiveType.Cube, vis, "Nucleo", Vector3.zero, Vector3.one * 0.7f, matBorde, false, new Vector3(45f, 0f, 45f));
            var col = raiz.AddComponent<BoxCollider>();
            col.isTrigger = true; col.size = new Vector3(2.2f, 2.6f, 2.2f); col.center = new Vector3(0f, 1.4f, 0f);
            var caja = raiz.AddComponent<CajaPoder>();
            caja.visual = vis;
            return raiz;
        }
    }
}
