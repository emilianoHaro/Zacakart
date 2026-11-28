using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Zacakart.Camara;
using Zacakart.Carrera;
using Zacakart.Carro;
using Zacakart.Comun;
using Zacakart.Pista;
using Zacakart.Poderes;
using Zacakart.UI;

namespace Zacakart.EditorTools
{
    /// <summary>
    /// Menú Zacakart ▸ Construir pista Centro.
    /// Lee las calles reales (OpenStreetMap) de Assets/_Project/Datos/calles_centro.txt y arma la escena
    /// Pista_Centro: calles, banquetas, plaza con kiosco, edificios de caja, muros, circuito, baches,
    /// coche del jugador y coche dummy. Se puede volver a ejecutar para reconstruirla.
    /// </summary>
    public static partial class ConstructorPistaCentro
    {
        const string RutaDatos = "Assets/_Project/Datos/calles_centro.txt";
        const string RutaEscena = "Assets/_Project/Escenas/Pista_Centro.unity";
        const float Banqueta = 2.2f;
        static float Limite = 340f;

        class Calle { public string nombre; public char tipo; public Vector2[] pts; public float Medio { get { return Ancho(tipo) * 0.5f; } } }
        struct Seg { public Vector2 a, b; public float medio; public int calle; }
        struct Caja { public Vector2 c, ax, az; public float hx, hz; }

        static float Ancho(char t)
        {
            switch (t) { case 'p': return 10f; case 's': return 10f; case 't': return 9f; default: return 8f; }
        }

        // Bloque de la plaza (vértices en los cruces de las 4 calles), sentido horario
        static readonly Vector2[] Bloque = { new Vector2(-41, 31), new Vector2(47, 6), new Vector2(34, -60), new Vector2(-57, -43) };
        // Vuelta del circuito (centro de calle), sentido horario
        static readonly Vector2[] Vuelta =
        {
            new Vector2(-41, 31), new Vector2(47, 6), new Vector2(59, 44), new Vector2(149, 13),
            new Vector2(212, -7), new Vector2(205, -40), new Vector2(197, -69), new Vector2(129, -54),
            new Vector2(88, -46), new Vector2(38, -36), new Vector2(34, -60), new Vector2(-57, -43),
            new Vector2(-114, -34), new Vector2(-112, 10), new Vector2(-109, 48)
        };

        [MenuItem("Zacakart/Construir pista Centro")]
        public static void Construir()
        {
            Limite = 340f; ReservaCircuito = null;
            var calles = Leer();
            var segs = new List<Seg>();
            for (int i = 0; i < calles.Count; i++)
                for (int j = 0; j < calles[i].pts.Length - 1; j++)
                    segs.Add(new Seg { a = calles[i].pts[j], b = calles[i].pts[j + 1], medio = calles[i].Medio, calle = i });

            Carpeta("Assets/_Project/Escenas"); Carpeta("Assets/_Project/Mallas"); Carpeta("Assets/_Project/Prefabs");

            var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var raiz = new GameObject("Pista_Centro").transform;

            // ---------- materiales ----------
            var matSuelo = Materiales.Obtener("Pista_Suelo", "#bfae85");
            var matAsfalto = Materiales.Obtener("Pista_Asfalto", "#4a4a50", 0f, 1f, 0.1f);
            var matBanqueta = Materiales.Obtener("Pista_Banqueta", "#b9b3a3");
            var matLinea = Materiales.Obtener("Pista_Linea", "#e9e6d8");
            var matPasto = Materiales.Obtener("Pista_Pasto", "#5b9a4a");
            var matCamino = Materiales.Obtener("Pista_CaminoPlaza", "#d8cfb6");
            var matKiosco = Materiales.Obtener("Pista_Kiosco", "#e9dcc0");
            var matTecho = Materiales.Obtener("Pista_KioscoTecho", "#b5533c");
            var matTronco = Materiales.Obtener("Pista_Tronco", "#6b4a2b");
            var matCopa = Materiales.Obtener("Pista_Copa", "#3f7a3a");
            var matCornisa = Materiales.Obtener("Pista_Cornisa", "#6b5a4a");
            string[] coloresCasas = { "#e6c88a", "#d98b5f", "#c96b5b", "#8fb59b", "#e8a9b8", "#7fa6c9", "#e3d36b", "#d9d2c0" };
            var matCasas = new Material[coloresCasas.Length];
            for (int i = 0; i < coloresCasas.Length; i++) matCasas[i] = Materiales.Obtener("Casa_" + i, coloresCasas[i]);

            AplicarTexturas(matSuelo, matAsfalto, matBanqueta, matPasto, matCamino, matCasas, coloresCasas);

            // ---------- suelo ----------
            var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suelo.name = "Suelo"; suelo.transform.SetParent(raiz, false);
            suelo.transform.localScale = new Vector3(80f, 1f, 80f);
            suelo.GetComponent<Renderer>().sharedMaterial = matSuelo;

            // ---------- calles y banquetas ----------
            var mCalle = new MallaB { uv = 1f / 6f }; var mBanq = new MallaB { uv = 1f / 3f }; var mLinea = new MallaB();
            for (int ci = 0; ci < calles.Count; ci++)
            {
                var c = calles[ci]; float hw = c.Medio;
                for (int i = 0; i < c.pts.Length - 1; i++)
                {
                    Tira(mCalle, c.pts[i], c.pts[i + 1], -hw, hw, 0.04f);
                    Tira(mBanq, c.pts[i], c.pts[i + 1], -hw - Banqueta, -hw, 0.02f);
                    Tira(mBanq, c.pts[i], c.pts[i + 1], hw, hw + Banqueta, 0.02f);
                }
                for (int i = 0; i < c.pts.Length; i++)
                {
                    Disco(mCalle, c.pts[i], hw, 0.04f);
                    Disco(mBanq, c.pts[i], hw + Banqueta, 0.02f);
                }
                Rayas(mLinea, c, ci, calles, segs);
            }
            Objeto(raiz, "Calles", mCalle.Crear("Zk_Calles"), matAsfalto);
            Objeto(raiz, "Banquetas", mBanq.Crear("Zk_Banquetas"), matBanqueta);
            Objeto(raiz, "RayasCentrales", mLinea.Crear("Zk_Rayas"), matLinea);

            // ---------- plaza (Jardín Hidalgo) ----------
            var plaza = InsetConvexo(Bloque, 6.4f);
            var zonaPlaza = InsetConvexo(Bloque, 6.0f);
            var contPlaza = new GameObject("Jardin_Hidalgo").transform; contPlaza.SetParent(raiz, false);
            var mPasto = new MallaB { uv = 1f / 8f };
            Vector2 centro = Centroide(plaza);
            for (int i = 0; i < plaza.Length; i++)
                mPasto.Tri(V3(centro, 0.08f), V3(plaza[i], 0.08f), V3(plaza[(i + 1) % plaza.Length], 0.08f));
            Objeto(contPlaza, "Pasto", mPasto.Crear("Zk_Pasto"), matPasto);

            var mCaminos = new MallaB { uv = 1f / 3f };
            for (int i = 0; i < 2; i++)
            {
                Vector2 m1 = (plaza[i] + plaza[(i + 1) % 4]) * 0.5f;
                Vector2 m2 = (plaza[(i + 2) % 4] + plaza[(i + 3) % 4]) * 0.5f;
                Tira(mCaminos, m1, m2, -1.6f, 1.6f, 0.1f);
            }
            Disco(mCaminos, centro, 7.5f, 0.1f);
            Objeto(contPlaza, "Caminos", mCaminos.Crear("Zk_CaminosPlaza"), matCamino);

            // kiosco
            var kiosco = new GameObject("Kiosco").transform; kiosco.SetParent(contPlaza, false);
            kiosco.localPosition = V3(centro, 0f);
            Util.Prim(PrimitiveType.Cylinder, kiosco, "Base", new Vector3(0, 0.3f, 0), new Vector3(9f, 0.2f, 9f), matKiosco, true);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * Mathf.PI * 2f / 6f;
                Util.Prim(PrimitiveType.Cylinder, kiosco, "Columna_" + i, new Vector3(Mathf.Cos(ang) * 3.7f, 2.0f, Mathf.Sin(ang) * 3.7f), new Vector3(0.5f, 1.6f, 0.5f), matKiosco, true);
            }
            Util.Prim(PrimitiveType.Sphere, kiosco, "Techo", new Vector3(0, 3.9f, 0), new Vector3(9.4f, 2.4f, 9.4f), matTecho);

            // árboles
            var rndArb = new System.Random(7);
            var zonaArboles = InsetConvexo(Bloque, 10f);
            int arboles = 0, intentos = 0;
            while (arboles < 16 && intentos++ < 400)
            {
                var p = new Vector2((float)(rndArb.NextDouble() * 120 - 60), (float)(rndArb.NextDouble() * 100 - 55));
                if (!EnPoligono(p, zonaArboles)) continue;
                if ((p - centro).magnitude < 9f) continue;
                var a = new Vector2(1, 0);
                bool sobreCamino = false;
                for (int i = 0; i < 2; i++)
                {
                    Vector2 m1 = (plaza[i] + plaza[(i + 1) % 4]) * 0.5f, m2 = (plaza[(i + 2) % 4] + plaza[(i + 3) % 4]) * 0.5f;
                    if (DistSeg(p, m1, m2) < 3f) sobreCamino = true;
                }
                if (sobreCamino) continue;
                var arbol = new GameObject("Arbol_" + arboles).transform; arbol.SetParent(contPlaza, false);
                arbol.localPosition = V3(p, 0f);
                Util.Prim(PrimitiveType.Cylinder, arbol, "Tronco", new Vector3(0, 1.3f, 0), new Vector3(0.45f, 1.3f, 0.45f), matTronco, false);
                Util.Prim(PrimitiveType.Sphere, arbol, "Copa", new Vector3(0, 3.9f, 0), new Vector3(4.2f, 3.6f, 4.2f), matCopa, false);
                Util.Prim(PrimitiveType.Sphere, arbol, "Copa2", new Vector3(1.2f, 3.3f, 0.7f), new Vector3(3f, 2.6f, 3f), Materiales.Obtener("Pista_Copa2", "#4e8f43"), false);
                Util.Prim(PrimitiveType.Sphere, arbol, "Copa3", new Vector3(-1.1f, 4.5f, -0.6f), new Vector3(2.8f, 2.4f, 2.8f), Materiales.Obtener("Pista_Copa3", "#356b33"), false);
                arboles++;
            }

            // muros invisibles del jardín (el coche no entra al pasto)
            var murosPlaza = new GameObject("Muros_Jardin").transform; murosPlaza.SetParent(raiz, false);
            for (int i = 0; i < plaza.Length; i++)
            {
                Vector2 a = plaza[i], b = plaza[(i + 1) % plaza.Length];
                MuroInvisible(murosPlaza, (a + b) * 0.5f, (b - a).magnitude, 1.2f, 3f, Mathf.Atan2(-(b - a).y, (b - a).x) * Mathf.Rad2Deg, "Muro_Jardin_" + i);
            }

            PrepararIglesia();

            // ---------- edificios de caja ----------
            var contCasas = new GameObject("Edificios").transform; contCasas.SetParent(raiz, false);
            var cajas = new List<Caja>();
            var rnd = new System.Random(1940);
            float[] alturas = { 4.5f, 4.5f, 4.5f, 6.5f, 6.5f, 6.5f, 8.5f, 8.5f, 11f };
            int nCasas = 0;
            var listaCasas = new List<DatosCasa>();
            foreach (var c in calles)
            {
                float hw = c.Medio;
                for (int s = 0; s < c.pts.Length - 1; s++)
                {
                    Vector2 a = c.pts[s], b = c.pts[s + 1];
                    float len = (b - a).magnitude; if (len < 6f) continue;
                    Vector2 dir = (b - a) / len; Vector2 n = new Vector2(dir.y, -dir.x);
                    float pos = (float)rnd.NextDouble() * 3f;
                    while (pos < len - 3f)
                    {
                        float ancho = 7.5f + (float)rnd.NextDouble() * 4.5f;
                        if (pos + ancho > len + 3f) break;
                        for (int lado = -1; lado <= 1; lado += 2)
                        {
                            float prof = 8f + (float)rnd.NextDouble() * 4f;
                            var caja = new Caja
                            {
                                ax = dir, az = n * lado,
                                hx = ancho * 0.5f - 0.15f, hz = prof * 0.5f,
                                c = a + dir * (pos + ancho * 0.5f) + n * lado * (hw + Banqueta + 0.4f + prof * 0.5f)
                            };
                            if (!Valida(caja, segs, zonaPlaza, cajas)) continue;
                            cajas.Add(caja);
                            float alto = alturas[rnd.Next(alturas.Length)];
                            listaCasas.Add(new DatosCasa { caja = caja, alto = alto, mat = rnd.Next(matCasas.Length), n = nCasas++ });
                        }
                        pos += ancho + 0.3f + (float)rnd.NextDouble() * 0.9f;
                    }
                }
            }

            ConstruirCasas(contCasas, listaCasas, matCasas, matCornisa);

            // ---------- muros del límite del mapa ----------
            var limites = new GameObject("Limites").transform; limites.SetParent(raiz, false);
            MuroInvisible(limites, new Vector2(0, Limite), Limite * 2f + 10f, 2f, 12f, 0f, "Norte");
            MuroInvisible(limites, new Vector2(0, -Limite), Limite * 2f + 10f, 2f, 12f, 0f, "Sur");
            MuroInvisible(limites, new Vector2(Limite, 0), Limite * 2f + 10f, 2f, 12f, 90f, "Este");
            MuroInvisible(limites, new Vector2(-Limite, 0), Limite * 2f + 10f, 2f, 12f, 90f, "Oeste");

            // ---------- circuito (waypoints) ----------
            var ruta = Suavizar(Vuelta, 2);
            var puntos = Remuestrear(ruta, 6f);
            var objCircuito = new GameObject("Circuito");
            objCircuito.transform.SetParent(raiz, false);
            var tr = new Transform[puntos.Count];
            for (int i = 0; i < puntos.Count; i++)
            {
                var p = new GameObject("P_" + i.ToString("000")).transform;
                p.SetParent(objCircuito.transform, false);
                p.position = V3(puntos[i], 0f);
                tr[i] = p;
            }
            var circ = objCircuito.AddComponent<Circuito>();
            circ.puntos = tr;

            CrearDetalles(raiz, centro, plaza, puntos);

            // la meta va sobre Miguel Hidalgo, en una recta larga
            int inicio = IndiceMasCercano(puntos, new Vector2(105, -49));

            // ---------- baches fijos ----------
            var obst = new GameObject("Obstaculos").transform; obst.SetParent(raiz, false);
            float[] fracs = { 0.12f, 0.27f, 0.48f, 0.62f, 0.84f, 0.96f };
            for (int i = 0; i < fracs.Length; i++)
            {
                int idx = (inicio + Mathf.RoundToInt(fracs[i] * puntos.Count)) % puntos.Count;
                Vector2 dir = (puntos[(idx + 1) % puntos.Count] - puntos[idx]).normalized;
                Vector2 lat = new Vector2(dir.y, -dir.x) * (i % 2 == 0 ? 1.6f : -1.6f);
                FabricaPoderes.CrearBache(V3(puntos[idx] + lat, 0f), obst);
            }

            // ---------- cajas de poder ----------
            var contCajas = new GameObject("CajasPoder").transform; contCajas.SetParent(raiz, false);
            float[] fracsCajas = { 0.06f, 0.19f, 0.36f, 0.42f, 0.55f, 0.69f, 0.78f, 0.90f };
            for (int i = 0; i < fracsCajas.Length; i++)
            {
                int idx = (inicio + Mathf.RoundToInt(fracsCajas[i] * puntos.Count)) % puntos.Count;
                Vector2 dir = (puntos[(idx + 1) % puntos.Count] - puntos[idx]).normalized;
                Vector2 lat = new Vector2(dir.y, -dir.x);
                for (int k = -1; k <= 1; k++)
                    FabricaPoderes.CrearCajaPoder(V3(puntos[idx] + lat * (k * 2.6f), 0.05f), contCajas);
            }

            // ---------- salida / meta ----------
            Vector2 dirIni = (puntos[(inicio + 1) % puntos.Count] - puntos[inicio]).normalized;
            var meta = new GameObject("Meta").transform; meta.SetParent(raiz, false);
            meta.position = V3(puntos[inicio], 0f);
            meta.rotation = Quaternion.LookRotation(new Vector3(dirIni.x, 0, dirIni.y));
            var matBlanco = Materiales.Obtener("Meta_Blanco", "#f5f5f5");
            var matNegro = Materiales.Obtener("Meta_Negro", "#161616");
            for (int i = 0; i < 12; i++)
            {
                float x = -3.85f + i * 0.7f;
                Util.Prim(PrimitiveType.Cube, meta, "Cuadro_" + i, new Vector3(x, 0.07f, 0f), new Vector3(0.7f, 0.02f, 1.2f), (i % 2 == 0) ? matBlanco : matNegro);
            }
            Util.Prim(PrimitiveType.Cylinder, meta, "Poste_I", new Vector3(-4.6f, 2.5f, 0f), new Vector3(0.3f, 2.5f, 0.3f), matNegro);
            Util.Prim(PrimitiveType.Cylinder, meta, "Poste_D", new Vector3(4.6f, 2.5f, 0f), new Vector3(0.3f, 2.5f, 0.3f), matNegro);
            for (int i = 0; i < 12; i++)
            {
                float x = -4.4f + i * 0.8f;
                Util.Prim(PrimitiveType.Cube, meta, "Banderin_" + i, new Vector3(x, 5.2f, 0f), new Vector3(0.8f, 0.8f, 0.2f), (i % 2 == 0) ? matBlanco : matNegro);
            }

            // ---------- coches ----------
            AssetDatabase.DeleteAsset("Assets/_Project/Prefabs/Coche_Dummy.prefab");
            var prefabJugador = GuardarPrefab("Coche_Jugador", "#d8402a", true);
            string[] nombresBots = { "Chuy", "Lupita", "Beto", "Toño", "Mari" };
            string[] coloresBots = { "#2a6fd8", "#e8b21f", "#2f9e5b", "#8a4fd0", "#ef7fb0" };
            NivelBot[] nivelesBots = { NivelBot.Facil, NivelBot.Facil, NivelBot.Medio, NivelBot.Medio, NivelBot.Dificil };

            var cochesRaiz = new GameObject("Coches").transform; cochesRaiz.SetParent(raiz, false);
            // parrilla de 6 lugares (2 columnas) detrás de la meta; el jugador sale en el 4.º lugar
            int[] lugarBot = { 0, 1, 2, 4, 5 };
            GameObject jugador = null;
            for (int k = 0; k < 6; k++)
            {
                Vector2 dirG;
                Vector2 pG = PuntoAtras(puntos, inicio, 6f + (k / 2) * 8f, out dirG);
                Vector2 lat = new Vector2(dirG.y, -dirG.x) * ((k % 2 == 0) ? -2.3f : 2.3f);
                Quaternion rotG = Quaternion.LookRotation(new Vector3(dirG.x, 0, dirG.y));
                Vector3 posG = V3(pG + lat, 0.55f);
                if (k == 3)
                {
                    jugador = (GameObject)PrefabUtility.InstantiatePrefab(prefabJugador, cochesRaiz);
                    jugador.name = "Coche_Jugador";
                    jugador.transform.SetPositionAndRotation(posG, rotG);
                }
                else
                {
                    int b = System.Array.IndexOf(lugarBot, k);
                    var pf = GuardarPrefab("Coche_Bot_" + nombresBots[b], coloresBots[b], false);
                    var bot = (GameObject)PrefabUtility.InstantiatePrefab(pf, cochesRaiz);
                    bot.name = nombresBots[b];
                    bot.transform.SetPositionAndRotation(posG, rotG);
                    bot.GetComponent<BotCarrera>().nivel = nivelesBots[b];
                }
            }

            // ---------- cámara, luz y HUD ----------
            var cam = Camera.main;
            if (cam != null)
            {
                var cs = cam.gameObject.GetComponent<CamaraSeguimiento>();
                if (cs == null) cs = cam.gameObject.AddComponent<CamaraSeguimiento>();
                cs.objetivo = jugador.transform;
                cam.transform.position = jugador.transform.position - jugador.transform.forward * 8f + Vector3.up * 3.5f;
                cam.transform.rotation = Quaternion.LookRotation(jugador.transform.forward);
                cam.farClipPlane = 600f;
            }
            var luz = Object.FindAnyObjectByType<Light>();
            ConfigurarAmbiente(raiz, luz, cam);
            var ctrl = new GameObject("ControlCarrera").AddComponent<ControlCarrera>();
            ctrl.indiceMeta = inicio;
            ctrl.totalVueltas = 3;
            new GameObject("ControlModo").AddComponent<ControlModo>();
            new GameObject("SonidosCarrera").AddComponent<SonidosCarrera>();
            new GameObject("HUD").AddComponent<HUDJuego>();
            new GameObject("MenuPausa").AddComponent<MenuPausa>();

            // ---------- guardar ----------
            EditorSceneManager.SaveScene(escena, RutaEscena);
            const string rutaMenu = "Assets/_Project/Escenas/Menu.unity";
            var escenasBuild = new List<EditorBuildSettingsScene>();
            if (System.IO.File.Exists(rutaMenu)) escenasBuild.Add(new EditorBuildSettingsScene(rutaMenu, true));
            escenasBuild.Add(new EditorBuildSettingsScene(RutaEscena, true));
            EditorBuildSettings.scenes = escenasBuild.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Zacakart] Pista Centro construida: " + calles.Count + " calles, " + nCasas + " edificios, " + puntos.Count + " puntos de circuito.");
        }

        // =====================================================================
        // Datos
        // =====================================================================
        static List<Calle> Leer(string ruta = RutaDatos)
        {
            var lista = new List<Calle>();
            foreach (var linea in File.ReadAllLines(ruta))
            {
                if (string.IsNullOrWhiteSpace(linea) || linea.StartsWith("#")) continue;
                var partes = linea.Split('|');
                if (partes.Length < 3) continue;
                var nums = partes[2].Split(',');
                if (nums.Length < 4 || nums.Length % 2 != 0) continue;
                var pts = new Vector2[nums.Length / 2];
                for (int i = 0; i < pts.Length; i++)
                    pts[i] = new Vector2(float.Parse(nums[i * 2], CultureInfo.InvariantCulture), float.Parse(nums[i * 2 + 1], CultureInfo.InvariantCulture));
                lista.Add(new Calle { nombre = partes[0], tipo = partes[1][0], pts = pts });
            }
            return lista;
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            int i = ruta.LastIndexOf('/');
            AssetDatabase.CreateFolder(ruta.Substring(0, i), ruta.Substring(i + 1));
        }

        // =====================================================================
        // Geometría
        // =====================================================================
        class MallaB
        {
            public List<Vector3> v = new List<Vector3>();
            public List<int> t = new List<int>();
            public float uv = 0.25f; // escala del UV mundial (1/metros por repetición)
            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Cross(b - a, c - a).y < 0f) { var x = b; b = c; c = x; }
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }
            public Mesh Crear(string nombre)
            {
                var m = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v); m.SetTriangles(t, 0);
                var uvs = new List<Vector2>(v.Count);
                for (int i = 0; i < v.Count; i++) uvs.Add(new Vector2(v[i].x * uv, v[i].z * uv));
                m.SetUVs(0, uvs);
                m.RecalculateNormals(); m.RecalculateBounds();
                string ruta = "Assets/_Project/Mallas/" + nombre + ".asset";
                var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
                if (previa != null) { previa.Clear(); EditorUtility.CopySerialized(m, previa); return previa; }
                AssetDatabase.CreateAsset(m, ruta);
                return m;
            }
        }

        static Vector3 V3(Vector2 p, float y) { return new Vector3(p.x, y, p.y); }

        static void Tira(MallaB mb, Vector2 p0, Vector2 p1, float o1, float o2, float y)
        {
            Vector2 d = (p1 - p0); if (d.sqrMagnitude < 1e-6f) return; d.Normalize();
            Vector2 r = new Vector2(d.y, -d.x);
            Vector3 a0 = V3(p0 + r * o1, y), b0 = V3(p0 + r * o2, y), a1 = V3(p1 + r * o1, y), b1 = V3(p1 + r * o2, y);
            mb.Tri(a0, a1, b0);
            mb.Tri(b0, a1, b1);
        }

        static void Disco(MallaB mb, Vector2 c, float radio, float y)
        {
            const int n = 20;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                mb.Tri(V3(c, y), V3(c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radio, y), V3(c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radio, y));
            }
        }

        static void Rayas(MallaB mb, Calle c, int idxCalle, List<Calle> todas, List<Seg> segs)
        {
            const float raya = 2.5f, hueco = 3.5f;
            float recorrido = 0f;
            for (int s = 0; s < c.pts.Length - 1; s++)
            {
                Vector2 a = c.pts[s], b = c.pts[s + 1];
                float len = (b - a).magnitude; if (len < 0.1f) continue;
                Vector2 dir = (b - a) / len;
                float t = 0f;
                while (t < len)
                {
                    float fase = Mathf.Repeat(recorrido + t, raya + hueco);
                    float restoRaya = fase < raya ? raya - fase : 0f;
                    if (restoRaya > 0f)
                    {
                        float fin = Mathf.Min(len, t + restoRaya);
                        Vector2 m = a + dir * ((t + fin) * 0.5f);
                        if (!CercaDeOtraCalle(m, idxCalle, segs))
                            Tira(mb, a + dir * t, a + dir * fin, -0.1f, 0.1f, 0.05f);
                        t = fin;
                    }
                    else t += (raya + hueco) - fase;
                }
                recorrido += len;
            }
        }

        static bool CercaDeOtraCalle(Vector2 p, int calleActual, List<Seg> segs)
        {
            for (int i = 0; i < segs.Count; i++)
            {
                if (segs[i].calle == calleActual) continue;
                if (DistSeg(p, segs[i].a, segs[i].b) < segs[i].medio + 1.2f) return true;
            }
            return false;
        }

        static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float l2 = ab.sqrMagnitude;
            if (l2 < 1e-6f) return (p - a).magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
            return (p - (a + ab * t)).magnitude;
        }

        static bool EnPoligono(Vector2 p, Vector2[] poly)
        {
            bool dentro = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                    dentro = !dentro;
            }
            return dentro;
        }

        static Vector2 Centroide(Vector2[] poly)
        {
            Vector2 s = Vector2.zero; foreach (var p in poly) s += p; return s / poly.Length;
        }

        /// <summary>Encoge un polígono convexo en sentido horario una distancia d.</summary>
        static Vector2[] InsetConvexo(Vector2[] p, float d)
        {
            int n = p.Length;
            var q = new Vector2[n]; var dirs = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = (p[(i + 1) % n] - p[i]).normalized;
                dirs[i] = dir;
                q[i] = p[i] + new Vector2(dir.y, -dir.x) * d;
            }
            var res = new Vector2[n];
            for (int j = 0; j < n; j++)
            {
                int i0 = (j - 1 + n) % n;
                Vector2 q1 = q[i0], d1 = dirs[i0], q2 = q[j], d2 = dirs[j];
                float den = d1.x * d2.y - d1.y * d2.x;
                Vector2 w = q2 - q1;
                float t = (w.x * d2.y - w.y * d2.x) / den;
                res[j] = q1 + d1 * t;
            }
            return res;
        }

        // ---------- cajas (edificios) ----------
        static Vector2[] Esquinas(Caja c)
        {
            return new[]
            {
                c.c + c.ax * c.hx + c.az * c.hz, c.c + c.ax * c.hx - c.az * c.hz,
                c.c - c.ax * c.hx + c.az * c.hz, c.c - c.ax * c.hx - c.az * c.hz
            };
        }

        static bool Solapan(Caja a, Caja b, float margen)
        {
            Vector2[] ejes = { a.ax, a.az, b.ax, b.az };
            foreach (var e in ejes)
            {
                float ra = a.hx * Mathf.Abs(Vector2.Dot(e, a.ax)) + a.hz * Mathf.Abs(Vector2.Dot(e, a.az));
                float rb = b.hx * Mathf.Abs(Vector2.Dot(e, b.ax)) + b.hz * Mathf.Abs(Vector2.Dot(e, b.az));
                if (Mathf.Abs(Vector2.Dot(b.c - a.c, e)) > ra + rb + margen) return false;
            }
            return true;
        }

        static List<Vector2> ReservaCircuito;

        static bool Valida(Caja caja, List<Seg> segs, Vector2[] zonaPlaza, List<Caja> existentes)
        {
            var pts = new List<Vector2>(Esquinas(caja)) { caja.c };
            foreach (var p in pts)
            {
                if (Mathf.Abs(p.x) > Limite - 4f || Mathf.Abs(p.y) > Limite - 4f) return false;
                if (EnPoligono(p, zonaPlaza)) return false;
                if (DentroReserva(p)) return false;
                for (int i = 0; i < segs.Count; i++)
                    if (DistSeg(p, segs[i].a, segs[i].b) < segs[i].medio + Banqueta - 0.2f) return false;
            }
            if (ReservaCircuito != null)
                for (int i = 0; i < ReservaCircuito.Count; i++)
                {
                    Vector2 d = ReservaCircuito[i] - caja.c;
                    if (d.sqrMagnitude > 900f) continue;
                    if (Mathf.Abs(Vector2.Dot(d, caja.ax)) < caja.hx + 3f && Mathf.Abs(Vector2.Dot(d, caja.az)) < caja.hz + 3f) return false;
                }
            for (int i = 0; i < existentes.Count; i++)
                if ((existentes[i].c - caja.c).sqrMagnitude < 400f && Solapan(existentes[i], caja, 0.25f)) return false;
            return true;
        }

        static void Casa(Transform padre, Caja c, float alto, Material mat, Material matCornisa, int n)
        {
            float rotY = Mathf.Atan2(-c.ax.y, c.ax.x) * Mathf.Rad2Deg;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Casa_" + n;
            go.transform.SetParent(padre, false);
            go.transform.position = new Vector3(c.c.x, alto * 0.5f, c.c.y);
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = new Vector3(c.hx * 2f, alto, c.hz * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "Cornisa";
            cap.transform.SetParent(go.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.5f + 0.15f / alto, 0f);
            cap.transform.localScale = new Vector3(1f + 0.3f / (c.hx * 2f), 0.3f / alto, 1f + 0.3f / (c.hz * 2f));
            cap.GetComponent<Renderer>().sharedMaterial = matCornisa;
            Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        static void MuroInvisible(Transform padre, Vector2 centro, float largo, float grosor, float alto, float rotY, string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = new Vector3(centro.x, alto * 0.5f, centro.y);
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(largo, alto, grosor);
        }

        static GameObject Objeto(Transform padre, string nombre, Mesh malla, Material mat)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        // ---------- ruta del circuito ----------
        static List<Vector2> Suavizar(Vector2[] cerrada, int pasadas)
        {
            var p = new List<Vector2>(cerrada);
            for (int k = 0; k < pasadas; k++)
            {
                var nueva = new List<Vector2>();
                for (int i = 0; i < p.Count; i++)
                {
                    Vector2 a = p[i], b = p[(i + 1) % p.Count];
                    nueva.Add(a * 0.75f + b * 0.25f);
                    nueva.Add(a * 0.25f + b * 0.75f);
                }
                p = nueva;
            }
            return p;
        }

        static List<Vector2> Remuestrear(List<Vector2> cerrada, float paso)
        {
            var res = new List<Vector2>();
            float acum = 0f;
            res.Add(cerrada[0]);
            for (int i = 0; i < cerrada.Count; i++)
            {
                Vector2 a = cerrada[i], b = cerrada[(i + 1) % cerrada.Count];
                float len = (b - a).magnitude;
                float t = paso - acum;
                while (t <= len)
                {
                    res.Add(a + (b - a) * (t / len));
                    t += paso;
                }
                acum = len - (t - paso);
            }
            if ((res[res.Count - 1] - res[0]).magnitude < paso * 0.5f) res.RemoveAt(res.Count - 1);
            return res;
        }

        static int IndiceMasCercano(List<Vector2> pts, Vector2 p)
        {
            int mejor = 0; float d = float.MaxValue;
            for (int i = 0; i < pts.Count; i++)
            {
                float m = (pts[i] - p).sqrMagnitude;
                if (m < d) { d = m; mejor = i; }
            }
            return mejor;
        }

        // ---------- prefabs de coche ----------
        /// <summary>Punto de la ruta que queda 'metros' detrás del índice dado, y la dirección de avance ahí.</summary>
        static Vector2 PuntoAtras(List<Vector2> pts, int idx, float metros, out Vector2 dir)
        {
            int n = pts.Count;
            Vector2 cur = pts[idx];
            float resta = metros;
            int i = idx;
            while (resta > 0f)
            {
                int ant = (i - 1 + n) % n;
                float seg = (cur - pts[ant]).magnitude;
                if (seg >= resta) { cur = Vector2.Lerp(cur, pts[ant], resta / Mathf.Max(seg, 0.001f)); resta = 0f; }
                else { resta -= seg; cur = pts[ant]; i = ant; }
            }
            dir = (pts[(i + 1) % n] - pts[i]).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = (pts[(i + 2) % n] - pts[i]).normalized;
            return cur;
        }

        static GameObject GuardarPrefab(string nombre, string hex, bool jugador)
        {
            var go = FabricaCoche.Crear(nombre, hex);
            var sonidos = go.GetComponent<SonidosCarro>();
            if (jugador)
            {
                go.AddComponent<EntradaJugador>();
                sonidos.esJugador = true;
            }
            else
            {
                var ia = go.AddComponent<EntradaIA>();
                ia.velocidadObjetivoMax = 15f;
                go.AddComponent<BotPoderes>();
                go.AddComponent<BotCarrera>();
                go.GetComponent<ControladorCarro>().escalaVelocidad = 0.8f;
                sonidos.esJugador = false;
            }
            string ruta = "Assets/_Project/Prefabs/" + nombre + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, ruta);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
