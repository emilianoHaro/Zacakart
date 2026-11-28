using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
    /// Zacakart ▸ Mapas ▸ ...: arma las pistas de las otras zonas de Tlaltenango con las calles reales de OpenStreetMap
    /// (Assets/_Project/Datos/calles_*.txt). El circuito se busca solo: es el ciclo de calles más largo (hasta ~1.8 km)
    /// con las curvas más suaves. Reutiliza todo lo del Centro (texturas, casas, faroles, poderes, coches, HUD).
    /// </summary>
    public static partial class ConstructorPistaCentro
    {
        class ZonaDef
        {
            public string id, nombre, archivo;
            public float limite = 340f;
            public string[] paleta;
            public float[] alturas;
            public float prob = 1f;                 // probabilidad de que haya casa en cada lote
            public float anchoMin = 7.5f, anchoMax = 12f, profMin = 8f, profMax = 12f;
            public int semilla;
        }

        static readonly ZonaDef[] Zonas =
        {
            new ZonaDef
            {
                id = "BarrioAlto", nombre = "Barrio Alto", archivo = "calles_barrio_alto", semilla = 2101,
                paleta = new[] { "#e6c88a", "#d98b5f", "#c96b5b", "#8fb59b", "#e8a9b8", "#7fa6c9", "#e3d36b", "#d9d2c0" },
                alturas = new[] { 4.5f, 4.5f, 6.5f, 6.5f, 8.5f }, prob = 0.95f
            },
            new ZonaDef
            {
                id = "Infonavit", nombre = "Infonavit", archivo = "calles_infonavit", semilla = 2102,
                paleta = new[] { "#e8dcc2", "#e8dcc2", "#d8c9a6", "#c9d6c2", "#e8dcc2", "#d9c7b0" },
                alturas = new[] { 4.5f, 4.5f, 4.5f, 6.5f }, prob = 1f, anchoMin = 6.5f, anchoMax = 7.6f, profMin = 9f, profMax = 10f
            },
            new ZonaDef
            {
                id = "Tecnologico", nombre = "Zona del Tecnológico", archivo = "calles_tecnologico", semilla = 2103,
                paleta = new[] { "#d9d2c0", "#c8d3dc", "#e3e0d2", "#b9c6b0", "#e6c88a" },
                alturas = new[] { 4.5f, 6.5f, 8.5f, 11f, 11f }, prob = 0.8f, anchoMin = 9f, anchoMax = 16f, profMin = 10f, profMax = 16f
            },
            new ZonaDef
            {
                id = "Caxcanex", nombre = "Caxcanex", archivo = "calles_caxcanex", semilla = 2104, limite = 650f,
                paleta = new[] { "#d9b88a", "#c99a6a", "#b98560", "#e0cfa8", "#a9b58a", "#d8c3a0" },
                alturas = new[] { 4.5f, 4.5f, 4.5f, 6.5f }, prob = 0.45f, anchoMin = 8f, anchoMax = 13f
            },
        };

        [MenuItem("Zacakart/Mapas/Construir Barrio Alto")] static void MBarrioAlto() { ConstruirZona(Zonas[0]); }
        [MenuItem("Zacakart/Mapas/Construir Infonavit")] static void MInfonavit() { ConstruirZona(Zonas[1]); }
        [MenuItem("Zacakart/Mapas/Construir Zona del Tecnológico")] static void MTecnologico() { ConstruirZona(Zonas[2]); }
        [MenuItem("Zacakart/Mapas/Construir Caxcanex")] static void MCaxcanex() { ConstruirZona(Zonas[3]); }
        [MenuItem("Zacakart/Mapas/Construir todas las zonas nuevas")]
        static void MTodas() { foreach (var z in Zonas) ConstruirZona(z); }

        static void ConstruirZona(ZonaDef z)
        {
            huellaIglesia = null;                 // sin parroquia en estas zonas
            Limite = z.limite;
            var calles = Leer("Assets/_Project/Datos/" + z.archivo + ".txt");
            var segs = new List<Seg>();
            for (int i = 0; i < calles.Count; i++)
                for (int j = 0; j < calles[i].pts.Length - 1; j++)
                    segs.Add(new Seg { a = calles[i].pts[j], b = calles[i].pts[j + 1], medio = calles[i].Medio, calle = i });

            Carpeta("Assets/_Project/Escenas"); Carpeta("Assets/_Project/Mallas"); Carpeta("Assets/_Project/Prefabs");
            string rutaEscena = "Assets/_Project/Escenas/Pista_" + z.id + ".unity";

            var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var raiz = new GameObject("Pista_" + z.id).transform;

            // ---------- materiales ----------
            var matSuelo = Materiales.Obtener("Pista_Suelo", "#bfae85");
            var matAsfalto = Materiales.Obtener("Pista_Asfalto", "#4a4a50", 0f, 1f, 0.1f);
            var matBanqueta = Materiales.Obtener("Pista_Banqueta", "#b9b3a3");
            var matLinea = Materiales.Obtener("Pista_Linea", "#e9e6d8");
            var matPasto = Materiales.Obtener("Pista_Pasto", "#5b9a4a");
            var matCamino = Materiales.Obtener("Pista_CaminoPlaza", "#d8cfb6");
            var matCornisa = Materiales.Obtener("Pista_Cornisa", "#6b5a4a");
            var matCasas = new Material[z.paleta.Length];
            for (int i = 0; i < z.paleta.Length; i++) matCasas[i] = Materiales.Obtener("Casa_" + z.id + "_" + i, z.paleta[i]);
            AplicarTexturas(matSuelo, matAsfalto, matBanqueta, matPasto, matCamino, matCasas, z.paleta);

            // ---------- suelo ----------
            var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suelo.name = "Suelo"; suelo.transform.SetParent(raiz, false);
            float lado = (z.limite * 2f + 120f) / 10f;
            suelo.transform.localScale = new Vector3(lado, 1f, lado);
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
            Objeto(raiz, "Calles", mCalle.Crear("Zk_" + z.id + "_Calles"), matAsfalto);
            Objeto(raiz, "Banquetas", mBanq.Crear("Zk_" + z.id + "_Banquetas"), matBanqueta);
            Objeto(raiz, "RayasCentrales", mLinea.Crear("Zk_" + z.id + "_Rayas"), matLinea);

            // ---------- circuito automático ----------
            var vuelta = BuscarVuelta(calles);
            if (vuelta == null) { Debug.LogError("[Zacakart] " + z.nombre + ": no se encontró un ciclo de calles para el circuito."); return; }
            var ruta = Suavizar(vuelta.ToArray(), 1);
            var puntos = Remuestrear(ruta, 6f);
            ReservaCircuito = puntos;

            // ---------- edificios ----------
            var contCasas = new GameObject("Edificios").transform; contCasas.SetParent(raiz, false);
            var cajas = new List<Caja>();
            var rnd = new System.Random(z.semilla);
            var listaCasas = new List<DatosCasa>();
            int nCasas = 0;
            var sinZona = new[] { new Vector2(1e6f, 1e6f), new Vector2(1e6f + 1f, 1e6f), new Vector2(1e6f, 1e6f + 1f) };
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
                        float ancho = z.anchoMin + (float)rnd.NextDouble() * (z.anchoMax - z.anchoMin);
                        if (pos + ancho > len + 3f) break;
                        for (int l = -1; l <= 1; l += 2)
                        {
                            if (rnd.NextDouble() > z.prob) continue;
                            float prof = z.profMin + (float)rnd.NextDouble() * (z.profMax - z.profMin);
                            var caja = new Caja
                            {
                                ax = dir, az = n * l,
                                hx = ancho * 0.5f - 0.15f, hz = prof * 0.5f,
                                c = a + dir * (pos + ancho * 0.5f) + n * l * (hw + Banqueta + 0.4f + prof * 0.5f)
                            };
                            if (!Valida(caja, segs, sinZona, cajas)) continue;
                            cajas.Add(caja);
                            listaCasas.Add(new DatosCasa { caja = caja, alto = z.alturas[rnd.Next(z.alturas.Length)], mat = rnd.Next(matCasas.Length), n = nCasas++ });
                        }
                        pos += ancho + 0.3f + (float)rnd.NextDouble() * 0.9f;
                    }
                }
            }
            ConstruirCasas(contCasas, listaCasas, matCasas, matCornisa);

            // ---------- muros del límite ----------
            float Lm = z.limite;
            var limites = new GameObject("Limites").transform; limites.SetParent(raiz, false);
            MuroInvisible(limites, new Vector2(0, Lm), Lm * 2f + 10f, 2f, 12f, 0f, "Norte");
            MuroInvisible(limites, new Vector2(0, -Lm), Lm * 2f + 10f, 2f, 12f, 0f, "Sur");
            MuroInvisible(limites, new Vector2(Lm, 0), Lm * 2f + 10f, 2f, 12f, 90f, "Este");
            MuroInvisible(limites, new Vector2(-Lm, 0), Lm * 2f + 10f, 2f, 12f, 90f, "Oeste");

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
            objCircuito.AddComponent<Circuito>().puntos = tr;

            var detalles = new GameObject("Detalles").transform; detalles.SetParent(raiz, false);
            CrearFarolasCalle(detalles, puntos);
            CrearBanderines(detalles, puntos);
            CrearArbolitosCalle(detalles, puntos);

            int inicio = BuscarRectaMeta(puntos);

            // ---------- baches y cajas de poder ----------
            var obst = new GameObject("Obstaculos").transform; obst.SetParent(raiz, false);
            float[] fracs = { 0.12f, 0.27f, 0.48f, 0.62f, 0.84f, 0.96f };
            for (int i = 0; i < fracs.Length; i++)
            {
                int idx = (inicio + Mathf.RoundToInt(fracs[i] * puntos.Count)) % puntos.Count;
                Vector2 d = (puntos[(idx + 1) % puntos.Count] - puntos[idx]).normalized;
                Vector2 lat = new Vector2(d.y, -d.x) * (i % 2 == 0 ? 1.6f : -1.6f);
                FabricaPoderes.CrearBache(V3(puntos[idx] + lat, 0f), obst);
            }
            var contCajas = new GameObject("CajasPoder").transform; contCajas.SetParent(raiz, false);
            float[] fracsCajas = { 0.06f, 0.19f, 0.36f, 0.42f, 0.55f, 0.69f, 0.78f, 0.90f };
            for (int i = 0; i < fracsCajas.Length; i++)
            {
                int idx = (inicio + Mathf.RoundToInt(fracsCajas[i] * puntos.Count)) % puntos.Count;
                Vector2 d = (puntos[(idx + 1) % puntos.Count] - puntos[idx]).normalized;
                Vector2 lat = new Vector2(d.y, -d.x);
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
                Util.Prim(PrimitiveType.Cube, meta, "Cuadro_" + i, new Vector3(-3.85f + i * 0.7f, 0.07f, 0f), new Vector3(0.7f, 0.02f, 1.2f), (i % 2 == 0) ? matBlanco : matNegro);
            Util.Prim(PrimitiveType.Cylinder, meta, "Poste_I", new Vector3(-4.6f, 2.5f, 0f), new Vector3(0.3f, 2.5f, 0.3f), matNegro);
            Util.Prim(PrimitiveType.Cylinder, meta, "Poste_D", new Vector3(4.6f, 2.5f, 0f), new Vector3(0.3f, 2.5f, 0.3f), matNegro);
            for (int i = 0; i < 12; i++)
                Util.Prim(PrimitiveType.Cube, meta, "Banderin_" + i, new Vector3(-4.4f + i * 0.8f, 5.2f, 0f), new Vector3(0.8f, 0.8f, 0.2f), (i % 2 == 0) ? matBlanco : matNegro);

            // ---------- coches ----------
            var prefabJugador = GuardarPrefab("Coche_Jugador", "#d8402a", true);
            string[] nombresBots = { "Chuy", "Lupita", "Beto", "Toño", "Mari" };
            string[] coloresBots = { "#2a6fd8", "#e8b21f", "#2f9e5b", "#8a4fd0", "#ef7fb0" };
            NivelBot[] nivelesBots = { NivelBot.Facil, NivelBot.Facil, NivelBot.Medio, NivelBot.Medio, NivelBot.Dificil };
            var cochesRaiz = new GameObject("Coches").transform; cochesRaiz.SetParent(raiz, false);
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

            // ---------- cámara, luz, HUD ----------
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

            EditorSceneManager.SaveScene(escena, rutaEscena);
            ActualizarBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            float largo = 0f; for (int i = 0; i < puntos.Count; i++) largo += (puntos[(i + 1) % puntos.Count] - puntos[i]).magnitude;
            ReservaCircuito = null;
            Debug.Log("[Zacakart] Pista " + z.nombre + " construida: " + calles.Count + " calles, " + nCasas + " edificios, vuelta de " + Mathf.RoundToInt(largo) + " m (" + puntos.Count + " puntos).");
        }

        static void ActualizarBuildSettings()
        {
            var lista = new List<EditorBuildSettingsScene>();
            string[] orden = { "Menu", "Pista_Centro", "Pista_BarrioAlto", "Pista_Infonavit", "Pista_Tecnologico", "Pista_Caxcanex" };
            foreach (var n in orden)
            {
                string ruta = "Assets/_Project/Escenas/" + n + ".unity";
                if (System.IO.File.Exists(ruta)) lista.Add(new EditorBuildSettingsScene(ruta, true));
            }
            EditorBuildSettings.scenes = lista.ToArray();
        }

        // =====================================================================
        // Circuito automático
        // =====================================================================
        /// <summary>Busca el ciclo simple de calles con longitud entre 700 y 1800 m con las curvas más suaves (hasta ~1500 m).</summary>
        static List<Vector2> BuscarVuelta(List<Calle> calles)
        {
            var idx = new Dictionary<long, int>();
            var pts = new List<Vector2>();
            var adj = new List<List<KeyValuePair<int, float>>>();
            System.Func<Vector2, int> nodo = p =>
            {
                long k = ((long)Mathf.RoundToInt(p.x) + 100000) * 1000003L + (Mathf.RoundToInt(p.y) + 100000);
                int v;
                if (!idx.TryGetValue(k, out v)) { v = pts.Count; idx[k] = v; pts.Add(p); adj.Add(new List<KeyValuePair<int, float>>()); }
                return v;
            };
            foreach (var c in calles)
            {
                int prev = -1;
                foreach (var p in c.pts)
                {
                    int n = nodo(p);
                    if (prev >= 0 && prev != n)
                    {
                        bool ya = false; foreach (var e in adj[prev]) if (e.Key == n) { ya = true; break; }
                        if (!ya) { float d = (pts[n] - pts[prev]).magnitude; adj[prev].Add(new KeyValuePair<int, float>(n, d)); adj[n].Add(new KeyValuePair<int, float>(prev, d)); }
                    }
                    prev = n;
                }
            }

            const float LMIN = 700f, LMAX = 1800f;
            List<int> mejor = null; float mejorScore = -1f;
            var camino = new List<int>(); var visto = new bool[pts.Count];
            int iter = 0, inicio = 0;

            System.Func<int, int, int, float> ang = (a, b, c2) =>
            {
                Vector2 v1 = pts[b] - pts[a], v2 = pts[c2] - pts[b];
                return Vector2.Angle(v1, v2);
            };

            System.Action<int, float> dfs = null;
            dfs = (u, largo) =>
            {
                if (++iter > 2500000) return;
                foreach (var e in adj[u])
                {
                    int v = e.Key;
                    if (camino.Count >= 2 && v == camino[camino.Count - 2]) continue;
                    if (v == inicio && camino.Count >= 3)
                    {
                        float L = largo + e.Value;
                        if (L >= LMIN && L <= LMAX)
                        {
                            int agudas = 0;
                            for (int i = 1; i < camino.Count - 1; i++) if (ang(camino[i - 1], camino[i], camino[i + 1]) > 100f) agudas++;
                            if (ang(camino[camino.Count - 2], u, inicio) > 100f) agudas++;
                            if (ang(u, inicio, camino[1]) > 100f) agudas++;
                            float score = Mathf.Min(L, 1500f) - agudas * 120f;
                            if (score > mejorScore) { mejorScore = score; mejor = new List<int>(camino); }
                        }
                        continue;
                    }
                    if (visto[v] || largo + e.Value > LMAX) continue;
                    visto[v] = true; camino.Add(v);
                    dfs(v, largo + e.Value);
                    camino.RemoveAt(camino.Count - 1); visto[v] = false;
                }
            };

            var orden = new List<int>();
            for (int i = 0; i < pts.Count; i++) orden.Add(i);
            orden.Sort((x, y) => adj[y].Count.CompareTo(adj[x].Count));
            foreach (int s in orden)
            {
                if (adj[s].Count < 3 || iter > 2500000) break;
                inicio = s;
                System.Array.Clear(visto, 0, visto.Length);
                visto[s] = true; camino.Clear(); camino.Add(s);
                dfs(s, 0f);
            }
            if (mejor == null) return null;
            var res = new List<Vector2>();
            foreach (int i in mejor) res.Add(pts[i]);
            return res;
        }

        /// <summary>Índice donde poner la meta: el tramo más recto de la vuelta (ventana de ~150 m).</summary>
        static int BuscarRectaMeta(List<Vector2> p)
        {
            int n = p.Count, ventana = Mathf.Min(25, n / 3);
            int mejor = 0; float mejorSuma = float.MaxValue;
            for (int s = 0; s < n; s++)
            {
                float suma = 0f;
                for (int k = 0; k < ventana; k++)
                {
                    Vector2 a = p[(s + k) % n], b = p[(s + k + 1) % n], c = p[(s + k + 2) % n];
                    suma += Vector2.Angle(b - a, c - b);
                }
                if (suma < mejorSuma) { mejorSuma = suma; mejor = s; }
            }
            return (mejor + 8) % n;
        }
    }
}
