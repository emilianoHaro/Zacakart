using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zacakart.Comun;

namespace Zacakart.EditorTools
{
    /// <summary>
    /// Calidad visual del Centro: texturas procedurales (asfalto, banqueta, pasto, fachadas con ventanas y puertas),
    /// edificios con fachada real (mallas combinadas con UV), cielo, niebla, luz, post-proceso y ajustes de URP.
    /// </summary>
    public static partial class ConstructorPistaCentro
    {
        // =====================================================================
        // Texturas procedurales (se guardan como .asset de texto: se pueden versionar sin Git LFS)
        // =====================================================================
        static float[] Ruido(int tam, int celdas, int semilla)
        {
            var rnd = new System.Random(semilla);
            var rejilla = new float[celdas * celdas];
            for (int i = 0; i < rejilla.Length; i++) rejilla[i] = (float)rnd.NextDouble();
            var r = new float[tam * tam];
            for (int y = 0; y < tam; y++)
                for (int x = 0; x < tam; x++)
                {
                    float fx = (float)x / tam * celdas, fy = (float)y / tam * celdas;
                    int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                    float tx = fx - x0, ty = fy - y0;
                    tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
                    int x1 = (x0 + 1) % celdas, y1 = (y0 + 1) % celdas; x0 %= celdas; y0 %= celdas;
                    float a = Mathf.Lerp(rejilla[y0 * celdas + x0], rejilla[y0 * celdas + x1], tx);
                    float b = Mathf.Lerp(rejilla[y1 * celdas + x0], rejilla[y1 * celdas + x1], tx);
                    r[y * tam + x] = Mathf.Lerp(a, b, ty);
                }
            return r;
        }

        static Texture2D GuardarTex(Color32[] px, int w, int h, string nombre, FilterMode filtro = FilterMode.Trilinear)
        {
            Carpeta("Assets/_Project/Texturas");
            string ruta = "Assets/_Project/Texturas/" + nombre + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            if (t == null)
            {
                t = new Texture2D(w, h, TextureFormat.RGBA32, true, false);
                AssetDatabase.CreateAsset(t, ruta);
            }
            else if (t.width != w || t.height != h) t.Reinitialize(w, h);
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Repeat; t.filterMode = filtro; t.anisoLevel = 8;
            t.Apply(true, false);
            EditorUtility.SetDirty(t);
            return t;
        }

        static Color32 Gris(float v, float azul = 1f)
        {
            v = Mathf.Clamp01(v);
            return new Color32((byte)(v * 255), (byte)(v * 255), (byte)(Mathf.Clamp01(v * azul) * 255), 255);
        }

        static Texture2D TexAsfalto()
        {
            const int N = 256;
            var a = Ruido(N, 8, 11); var b = Ruido(N, 32, 12); var c = Ruido(N, 64, 13);
            var rnd = new System.Random(5);
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++)
            {
                float v = 0.62f + 0.14f * a[i] + 0.08f * b[i] + 0.05f * c[i];
                if (rnd.NextDouble() < 0.07) v += ((float)rnd.NextDouble() - 0.5f) * 0.28f; // granitos
                px[i] = Gris(v, 1.03f);
            }
            // grietas finas
            for (int k = 0; k < 6; k++)
            {
                float x = (float)rnd.NextDouble() * N, y = (float)rnd.NextDouble() * N, ang = (float)rnd.NextDouble() * 6.28f;
                for (int s = 0; s < 70; s++)
                {
                    ang += ((float)rnd.NextDouble() - 0.5f) * 0.6f;
                    x += Mathf.Cos(ang) * 1.6f; y += Mathf.Sin(ang) * 1.6f;
                    int xi = ((int)x % N + N) % N, yi = ((int)y % N + N) % N;
                    px[yi * N + xi] = Gris(0.38f);
                }
            }
            return GuardarTex(px, N, N, "Tex_Asfalto");
        }

        static Texture2D TexBanqueta()
        {
            const int N = 256; const int T = 4;
            var a = Ruido(N, 16, 21); var b = Ruido(N, 64, 22);
            var rnd = new System.Random(8);
            var tono = new float[T * T];
            for (int i = 0; i < tono.Length; i++) tono[i] = ((float)rnd.NextDouble() - 0.5f) * 0.12f;
            var px = new Color32[N * N];
            int cel = N / T;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int tx = x / cel, ty = y / cel; int lx = x % cel, ly = y % cel;
                    float v = 0.84f + tono[ty * T + tx] + 0.07f * a[y * N + x] + 0.05f * b[y * N + x];
                    if (lx < 2 || ly < 2) v = 0.52f + 0.05f * b[y * N + x];
                    else if (lx < 4 || ly < 4) v += 0.05f;
                    px[y * N + x] = Gris(v, 0.98f);
                }
            return GuardarTex(px, N, N, "Tex_Banqueta");
        }

        static Texture2D TexPasto()
        {
            const int N = 256;
            var a = Ruido(N, 8, 31); var b = Ruido(N, 32, 32); var c = Ruido(N, 128, 33);
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++)
            {
                float v = 0.66f + 0.18f * a[i] + 0.10f * b[i] + 0.10f * c[i];
                px[i] = new Color32((byte)(Mathf.Clamp01(v * 0.97f) * 255), (byte)(Mathf.Clamp01(v) * 255), (byte)(Mathf.Clamp01(v * 0.9f) * 255), 255);
            }
            return GuardarTex(px, N, N, "Tex_Pasto");
        }

        static Texture2D TexSuelo()
        {
            const int N = 256;
            var a = Ruido(N, 4, 41); var b = Ruido(N, 16, 42); var c = Ruido(N, 64, 43);
            var rnd = new System.Random(9);
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++)
            {
                float v = 0.70f + 0.14f * a[i] + 0.10f * b[i] + 0.06f * c[i];
                if (rnd.NextDouble() < 0.02) v -= 0.18f; // piedritas
                px[i] = new Color32((byte)(Mathf.Clamp01(v) * 255), (byte)(Mathf.Clamp01(v * 0.97f) * 255), (byte)(Mathf.Clamp01(v * 0.92f) * 255), 255);
            }
            return GuardarTex(px, N, N, "Tex_Suelo");
        }

        // ---------- atlas de fachadas: 2x2 celdas de 256 px (cada una 4 m x 3 m) ----------
        static void Rel(Color32[] px, int N, int ox, int oy, int x0, int y0, int x1, int y1, Color32 col)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(256, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(256, x1); x++)
                    px[(oy + y) * N + (ox + x)] = col;
        }

        static Texture2D TexFachada()
        {
            const int N = 512, C = 256;
            var px = new Color32[N * N];
            var ru = Ruido(N, 32, 51); var ru2 = Ruido(N, 128, 52);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float v = 0.90f + 0.04f * ru[y * N + x] + 0.03f * ru2[y * N + x] - 0.03f * ((float)(y % C) / C < 0.35f ? (0.35f - (float)(y % C) / C) * 1.5f : 0f);
                    px[y * N + x] = Gris(v, 0.99f);
                }
            var marco = new Color32(60, 48, 40, 255);
            var piedra = new Color32(236, 232, 222, 255);
            var oscuro = new Color32(54, 50, 56, 255);
            var madera = new Color32(92, 58, 34, 255);
            var madera2 = new Color32(74, 46, 26, 255);
            var zocalo = new Color32(176, 170, 160, 255);

            // celda 0 (0,0): ventana de planta alta
            int ox = 0, oy = 0;
            Rel(px, N, ox, oy, 0, 0, C, 20, zocalo);
            Rel(px, N, ox, oy, 74, 88, 182, 104, piedra);                    // repisa
            Rel(px, N, ox, oy, 82, 104, 174, 230, marco);                    // marco
            for (int y = 110; y < 224; y++)
                for (int x = 88; x < 168; x++)
                {
                    float k = (y - 110) / 114f;
                    px[(oy + y) * N + ox + x] = new Color32((byte)(70 + 90 * k), (byte)(95 + 85 * k), (byte)(125 + 70 * k), 255);
                }
            Rel(px, N, ox, oy, 125, 110, 131, 224, marco);                   // parteluz
            Rel(px, N, ox, oy, 88, 164, 168, 169, marco);
            Rel(px, N, ox, oy, 78, 230, 178, 240, piedra);                   // dintel

            // celda 1 (1,0): puerta de entrada
            ox = C; oy = 0;
            Rel(px, N, ox, oy, 0, 0, C, 20, zocalo);
            Rel(px, N, ox, oy, 82, 0, 176, 214, piedra);                     // jamba
            Rel(px, N, ox, oy, 90, 0, 168, 206, madera);
            Rel(px, N, ox, oy, 98, 12, 128, 96, madera2); Rel(px, N, ox, oy, 130, 12, 160, 96, madera2);
            Rel(px, N, ox, oy, 98, 106, 128, 196, madera2); Rel(px, N, ox, oy, 130, 106, 160, 196, madera2);
            Rel(px, N, ox, oy, 150, 100, 156, 108, new Color32(214, 176, 70, 255)); // manija
            Rel(px, N, ox, oy, 78, 214, 180, 226, piedra);

            // celda 2 (0,1): ventanal con reja
            ox = 0; oy = C;
            Rel(px, N, ox, oy, 0, 0, C, 20, zocalo);
            Rel(px, N, ox, oy, 40, 54, 216, 70, piedra);
            Rel(px, N, ox, oy, 46, 70, 210, 206, marco);
            for (int y = 76; y < 200; y++)
                for (int x = 52; x < 204; x++)
                {
                    float k = (y - 76) / 124f;
                    px[(oy + y) * N + ox + x] = new Color32((byte)(60 + 80 * k), (byte)(86 + 80 * k), (byte)(112 + 66 * k), 255);
                }
            for (int bx = 58; bx < 204; bx += 14) Rel(px, N, ox, oy, bx, 76, bx + 4, 200, oscuro);   // barrotes
            Rel(px, N, ox, oy, 52, 128, 204, 132, oscuro);
            Rel(px, N, ox, oy, 42, 206, 214, 216, piedra);

            // celda 3 (1,1): muro liso con respiradero
            ox = C; oy = C;
            Rel(px, N, ox, oy, 0, 0, C, 20, zocalo);
            Rel(px, N, ox, oy, 190, 200, 226, 214, oscuro);

            return GuardarTex(px, N, N, "Tex_Fachada");
        }

        static void ConTextura(Material m, Texture2D t, Color color, float tiling = 1f)
        {
            if (m == null) return;
            m.SetTexture("_BaseMap", t);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", t);
            m.SetColor("_BaseColor", color);
            m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            EditorUtility.SetDirty(m);
        }

        static void AplicarTexturas(Material suelo, Material asfalto, Material banqueta, Material pasto, Material camino, Material[] casas, string[] coloresCasas)
        {
            ConTextura(suelo, TexSuelo(), HexColor("#c7b58c"), 160f);
            ConTextura(asfalto, TexAsfalto(), HexColor("#5a5a62"));
            ConTextura(banqueta, TexBanqueta(), HexColor("#cfc9b8"));
            ConTextura(pasto, TexPasto(), HexColor("#62ab4e"));
            ConTextura(camino, TexBanqueta(), HexColor("#e6dcc2"));
            var fachada = TexFachada();
            for (int i = 0; i < casas.Length; i++) ConTextura(casas[i], fachada, HexColor(coloresCasas[i]));
            AssetDatabase.SaveAssets();
        }

        static Color HexColor(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        // =====================================================================
        // Edificios con fachada (una malla por color de pared)
        // =====================================================================
        class DatosCasa { public Caja caja; public float alto; public int mat; public int n; }

        class MallaMulti
        {
            public List<Vector3> v = new List<Vector3>();
            public List<Vector2> uv = new List<Vector2>();
            public List<int> t0 = new List<int>(), t1 = new List<int>();

            public void Quad(List<int> t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3, Vector3 afuera)
            {
                int i = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
                uv.Add(u0); uv.Add(u1); uv.Add(u2); uv.Add(u3);
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), afuera) > 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
                else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
            }

            public Mesh Crear(string nombre)
            {
                var m = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v); m.SetUVs(0, uv);
                m.subMeshCount = 2;
                m.SetTriangles(t0, 0); m.SetTriangles(t1, 1);
                m.RecalculateNormals(); m.RecalculateBounds();
                string ruta = "Assets/_Project/Mallas/" + nombre + ".asset";
                var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
                if (previa != null) { previa.Clear(); EditorUtility.CopySerialized(m, previa); return previa; }
                AssetDatabase.CreateAsset(m, ruta);
                return m;
            }
        }

        static void CeldaUV(int celda, out Vector2 uMin, out Vector2 uMax)
        {
            int cx = celda % 2, cy = celda / 2;
            const float e = 0.004f;
            uMin = new Vector2(cx * 0.5f + e, cy * 0.5f + e);
            uMax = new Vector2(cx * 0.5f + 0.5f - e, cy * 0.5f + 0.5f - e);
        }

        static void CasaMalla(MallaMulti m, Caja c, float alto)
        {
            Vector3 ax = new Vector3(c.ax.x, 0f, c.ax.y), az = new Vector3(c.az.x, 0f, c.az.y);
            Vector3 C = new Vector3(c.c.x, 0f, c.c.y);
            int pisos = Mathf.Max(1, Mathf.RoundToInt(alto / 3f));
            float hp = alto / pisos;
            Vector3[] normales = { -az, az, ax, -ax };
            float[] largos = { c.hx * 2f, c.hx * 2f, c.hz * 2f, c.hz * 2f };
            float[] dist = { c.hz, c.hz, c.hx, c.hx };
            for (int s = 0; s < 4; s++)
            {
                Vector3 N = normales[s]; float L = largos[s];
                Vector3 R = Vector3.Cross(N, Vector3.up).normalized;
                Vector3 M = C + N * dist[s];
                int cols = Mathf.Max(1, Mathf.RoundToInt(L / 4f));
                float cw = L / cols;
                int puerta = cols / 2;
                for (int p = 0; p < pisos; p++)
                    for (int k = 0; k < cols; k++)
                    {
                        Vector3 b0 = M - R * (L * 0.5f) + R * (k * cw) + Vector3.up * (p * hp);
                        Vector3 b1 = b0 + R * cw, t0 = b0 + Vector3.up * hp, t1 = b1 + Vector3.up * hp;
                        int celda;
                        if (s == 0) celda = p == 0 ? (k == puerta ? 1 : 2) : 0;
                        else celda = p == 0 ? 3 : (((k + p + s) % 3 == 0) ? 3 : 0);
                        Vector2 a, b; CeldaUV(celda, out a, out b);
                        m.Quad(m.t0, b0, b1, t1, t0, new Vector2(a.x, a.y), new Vector2(b.x, a.y), new Vector2(b.x, b.y), new Vector2(a.x, b.y), N);
                    }
            }
            // cornisa / parapeto (submalla 1)
            float e = 0.14f, ya = alto, yb = alto + 0.32f;
            Vector3 H = ax * (c.hx + e), D = az * (c.hz + e);
            Vector3[] esq = { C - H - D, C + H - D, C + H + D, C - H + D };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p0 = esq[i], p1 = esq[(i + 1) % 4];
                Vector3 N = Vector3.Cross(p1 - p0, Vector3.up).normalized;
                if (Vector3.Dot(N, (p0 + p1) * 0.5f - C) < 0f) N = -N;
                m.Quad(m.t1, p0 + Vector3.up * ya, p1 + Vector3.up * ya, p1 + Vector3.up * yb, p0 + Vector3.up * yb, Vector2.zero, Vector2.right, Vector2.one, Vector2.up, N);
            }
            m.Quad(m.t1, esq[0] + Vector3.up * yb, esq[1] + Vector3.up * yb, esq[2] + Vector3.up * yb, esq[3] + Vector3.up * yb, Vector2.zero, Vector2.right, Vector2.one, Vector2.up, Vector3.up);
        }

        static void ConstruirCasas(Transform padre, List<DatosCasa> lista, Material[] mats, Material matTecho)
        {
            var mallas = new MallaMulti[mats.Length];
            for (int i = 0; i < mallas.Length; i++) mallas[i] = new MallaMulti();
            var colis = new GameObject("Colisiones").transform; colis.SetParent(padre, false);
            foreach (var d in lista)
            {
                CasaMalla(mallas[d.mat], d.caja, d.alto);
                var go = new GameObject("Casa_" + d.n);
                go.transform.SetParent(colis, false);
                go.transform.position = new Vector3(d.caja.c.x, d.alto * 0.5f, d.caja.c.y);
                go.transform.rotation = Quaternion.LookRotation(new Vector3(d.caja.az.x, 0f, d.caja.az.y), Vector3.up);
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(d.caja.hx * 2f, d.alto, d.caja.hz * 2f);
            }
            for (int i = 0; i < mallas.Length; i++)
            {
                if (mallas[i].v.Count == 0) continue;
                var go = new GameObject("Fachadas_" + i);
                go.transform.SetParent(padre, false);
                go.AddComponent<MeshFilter>().sharedMesh = mallas[i].Crear("Zk_Fachadas_" + i);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { mats[i], matTecho };
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            }
        }

        // =====================================================================
        // Ambiente: cielo, niebla, luz, post-proceso y URP
        // =====================================================================
        static void ConfigurarAmbiente(Transform raiz, Light luz, Camera cam)
        {
            // URP: antialiasing y sombras más nítidas
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.msaaSampleCount = 4;
                urp.shadowDistance = 140f;
                urp.mainLightShadowmapResolution = 4096;
                urp.shadowCascadeCount = 4;
                EditorUtility.SetDirty(urp);
            }

            // cielo procedural
            Carpeta("Assets/_Project/Materiales"); Carpeta("Assets/_Project/Materiales/Auto");
            const string rutaCielo = "Assets/_Project/Materiales/Auto/Cielo.mat";
            var cielo = AssetDatabase.LoadAssetAtPath<Material>(rutaCielo);
            if (cielo == null)
            {
                cielo = new Material(Shader.Find("Skybox/Procedural")) { name = "Cielo" };
                AssetDatabase.CreateAsset(cielo, rutaCielo);
            }
            cielo.SetFloat("_SunSize", 0.05f);
            cielo.SetFloat("_SunSizeConvergence", 6f);
            cielo.SetFloat("_AtmosphereThickness", 1.0f);
            cielo.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f));
            cielo.SetColor("_GroundColor", new Color(0.66f, 0.66f, 0.62f));
            cielo.SetFloat("_Exposure", 1.3f);
            EditorUtility.SetDirty(cielo);
            RenderSettings.skybox = cielo;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.86f, 0.94f);
            RenderSettings.fogStartDistance = 170f;
            RenderSettings.fogEndDistance = 520f;

            // sol
            if (luz != null)
            {
                luz.type = LightType.Directional;
                luz.color = new Color(1f, 0.95f, 0.84f);
                luz.intensity = 1.35f;
                luz.transform.rotation = Quaternion.Euler(47f, -38f, 0f);
                luz.shadows = LightShadows.Soft;
                luz.shadowStrength = 0.88f;
                luz.shadowBias = 0.05f; luz.shadowNormalBias = 0.4f;
                RenderSettings.sun = luz;
            }

            // cámara
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.allowHDR = true;
                var d = cam.GetUniversalAdditionalCameraData();
                d.renderPostProcessing = true;
                d.antialiasing = AntialiasingMode.None; // MSAA 4x ya lo resuelve
                d.renderShadows = true;
            }

            // post-proceso global
            Carpeta("Assets/_Project/Ajustes");
            const string rutaPerfil = "Assets/_Project/Ajustes/PerfilVisual.asset";
            AssetDatabase.DeleteAsset(rutaPerfil);
            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, rutaPerfil);
            var tm = perfil.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var bl = perfil.Add<Bloom>(true); bl.threshold.Override(0.95f); bl.intensity.Override(0.32f); bl.scatter.Override(0.68f);
            var ca = perfil.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.1f); ca.contrast.Override(14f); ca.saturation.Override(14f);
            var vg = perfil.Add<Vignette>(true); vg.intensity.Override(0.2f); vg.smoothness.Override(0.45f);
            var wb = perfil.Add<WhiteBalance>(true); wb.temperature.Override(6f);
            EditorUtility.SetDirty(perfil);
            var go = new GameObject("Efectos visuales"); go.transform.SetParent(raiz, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 1; vol.sharedProfile = perfil;
            DynamicGI.UpdateEnvironment();
        }

        // =====================================================================
        // Arbolitos en las banquetas
        // =====================================================================
        static void CrearArbolitosCalle(Transform padre, List<Vector2> ruta)
        {
            var cont = new GameObject("ArbolesCalle").transform; cont.SetParent(padre, false);
            var matTronco = Materiales.Obtener("Pista_Tronco", "#6b4a2b");
            var mats = new[] { Materiales.Obtener("Pista_Copa", "#3f7a3a"), Materiales.Obtener("Pista_Copa2", "#4e8f43"), Materiales.Obtener("Pista_Copa3", "#356b33") };
            var rnd = new System.Random(77);
            float acum = 0f, sig = 33f; int lado = -1;
            for (int i = 0; i < ruta.Count; i++)
            {
                Vector2 a = ruta[i], b = ruta[(i + 1) % ruta.Count];
                float seg = (b - a).magnitude;
                while (acum + seg >= sig)
                {
                    float t = (sig - acum) / Mathf.Max(seg, 0.001f);
                    Vector2 p = Vector2.Lerp(a, b, t);
                    Vector2 d = (b - a).normalized; Vector2 nn = new Vector2(d.y, -d.x);
                    Vector2 q = p + nn * lado * 5.0f;
                    if (!DentroReserva(q))
                    {
                        var arbol = new GameObject("Arbolito").transform; arbol.SetParent(cont, false); arbol.position = V3(q, 0f);
                        float k = 0.85f + (float)rnd.NextDouble() * 0.5f;
                        Util.Prim(PrimitiveType.Cylinder, arbol, "Tronco", new Vector3(0, 1.1f * k, 0), new Vector3(0.28f, 1.1f * k, 0.28f), matTronco);
                        Util.Prim(PrimitiveType.Sphere, arbol, "Copa", new Vector3(0, 3.1f * k, 0), new Vector3(2.6f * k, 2.4f * k, 2.6f * k), mats[rnd.Next(mats.Length)]);
                        Util.Prim(PrimitiveType.Sphere, arbol, "Copa2", new Vector3(0.5f * k, 2.6f * k, 0.3f * k), new Vector3(1.8f * k, 1.6f * k, 1.8f * k), mats[rnd.Next(mats.Length)]);
                    }
                    lado = -lado; sig += 38f;
                }
                acum += seg;
            }
        }
    }
}
