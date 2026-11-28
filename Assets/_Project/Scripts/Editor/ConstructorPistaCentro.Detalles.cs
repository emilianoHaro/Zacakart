using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Zacakart.Comun;

namespace Zacakart.EditorTools
{
    /// <summary>
    /// Detalles del Centro: la parroquia (sobre la huella real de OpenStreetMap, al sur del jardín),
    /// bancas, faroles y flores del jardín, faroles en las calles y banderines de papel picado.
    /// </summary>
    public static partial class ConstructorPistaCentro
    {
        // Huella de la parroquia (OSM way 701689005) en el marco local del juego, corrida 8 m al sur
        // para dejar banqueta entre la fachada y la calle Madero.
        static readonly Vector2[] HuellaIglesiaBase =
        {
            new Vector2(-34.4f, -52.9f), new Vector2(-39.6f, -73.6f), new Vector2(-6.1f, -82.3f), new Vector2(-8.6f, -90.4f),
            new Vector2(3.4f, -93.7f), new Vector2(25.1f, -100.2f), new Vector2(30.9f, -64.3f), new Vector2(2.6f, -57.5f),
            new Vector2(-1.8f, -63.0f), new Vector2(-19.8f, -57.8f), new Vector2(-20.1f, -51.8f), new Vector2(-30.3f, -50.2f)
        };
        const float DesplazIglesia = -8f;
        static Vector2[] huellaIglesia;

        static void PrepararIglesia()
        {
            huellaIglesia = new Vector2[HuellaIglesiaBase.Length];
            for (int i = 0; i < huellaIglesia.Length; i++) huellaIglesia[i] = HuellaIglesiaBase[i] + new Vector2(0f, DesplazIglesia);
            if (AreaFirmada(huellaIglesia) < 0f) System.Array.Reverse(huellaIglesia); // antihorario visto desde arriba
        }

        static bool DentroReserva(Vector2 p)
        {
            if (huellaIglesia == null) return false;
            if (EnPoligono(p, huellaIglesia)) return true;
            for (int i = 0; i < huellaIglesia.Length; i++)
                if (DistSeg(p, huellaIglesia[i], huellaIglesia[(i + 1) % huellaIglesia.Length]) < 3.5f) return true;
            return false;
        }

        static float AreaFirmada(Vector2[] p)
        {
            float a = 0f;
            for (int i = 0; i < p.Length; i++) { var q = p[(i + 1) % p.Length]; a += p[i].x * q.y - q.x * p[i].y; }
            return a * 0.5f;
        }

        // ---------- malla con normales controladas ----------
        class MallaN
        {
            public List<Vector3> v = new List<Vector3>();
            public List<int> t = new List<int>();
            public void TriHacia(Vector3 a, Vector3 b, Vector3 c, Vector3 afuera)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), afuera) < 0f) { var x = b; b = c; c = x; }
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }
            public Mesh Crear(string nombre)
            {
                var m = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
                string ruta = "Assets/_Project/Mallas/" + nombre + ".asset";
                var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
                if (previa != null) { previa.Clear(); EditorUtility.CopySerialized(m, previa); return previa; }
                AssetDatabase.CreateAsset(m, ruta);
                return m;
            }
        }

        static List<int> Triangular(Vector2[] p)
        {
            var idx = new List<int>(); for (int i = 0; i < p.Length; i++) idx.Add(i);
            var res = new List<int>();
            int guard = 0;
            while (idx.Count > 3 && guard++ < 2000)
            {
                bool cortado = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int a = idx[(i + idx.Count - 1) % idx.Count], b = idx[i], c = idx[(i + 1) % idx.Count];
                    Vector2 A = p[a], B = p[b], C = p[c];
                    if ((B.x - A.x) * (C.y - B.y) - (B.y - A.y) * (C.x - B.x) <= 0f) continue;
                    bool ok = true;
                    for (int k = 0; k < idx.Count; k++)
                    {
                        int q = idx[k]; if (q == a || q == b || q == c) continue;
                        if (EnTriangulo(p[q], A, B, C)) { ok = false; break; }
                    }
                    if (!ok) continue;
                    res.Add(a); res.Add(b); res.Add(c); idx.RemoveAt(i); cortado = true; break;
                }
                if (!cortado) break;
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }

        static bool EnTriangulo(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cruz(p, a, b), d2 = Cruz(p, b, c), d3 = Cruz(p, c, a);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f, pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }
        static float Cruz(Vector2 p, Vector2 a, Vector2 b) { return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y); }

        /// <summary>Prisma con la forma del polígono (paredes + techo plano).</summary>
        static Mesh Prisma(Vector2[] poly, float y0, float y1, string nombre)
        {
            var m = new MallaN();
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                Vector2 d = (b - a).normalized; Vector3 n = new Vector3(d.y, 0f, -d.x);
                Vector3 a0 = V3(a, y0), a1 = V3(a, y1), b0 = V3(b, y0), b1 = V3(b, y1);
                m.TriHacia(a0, a1, b1, n); m.TriHacia(a0, b1, b0, n);
            }
            var tri = Triangular(poly);
            for (int i = 0; i + 2 < tri.Count; i += 3)
                m.TriHacia(V3(poly[tri[i]], y1), V3(poly[tri[i + 1]], y1), V3(poly[tri[i + 2]], y1), Vector3.up);
            return m.Crear(nombre);
        }

        /// <summary>Pirámide de base cuadrada rotada 'rotY' grados.</summary>
        static Mesh Piramide(float lado, float alto, string nombre)
        {
            var m = new MallaN();
            float h = lado * 0.5f;
            Vector3[] b = { new Vector3(-h, 0, -h), new Vector3(h, 0, -h), new Vector3(h, 0, h), new Vector3(-h, 0, h) };
            Vector3 ap = new Vector3(0, alto, 0);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = b[i], q = b[(i + 1) % 4];
                Vector3 centroCara = (p + q + ap) / 3f;
                m.TriHacia(p, q, ap, new Vector3(centroCara.x, 0f, centroCara.z));
            }
            m.TriHacia(b[0], b[1], b[2], Vector3.down); m.TriHacia(b[0], b[2], b[3], Vector3.down);
            return m.Crear(nombre);
        }

        // =====================================================================
        static void CrearDetalles(Transform raiz, Vector2 centroPlaza, Vector2[] plazaInterior, List<Vector2> ruta)
        {
            var detalles = new GameObject("Detalles").transform; detalles.SetParent(raiz, false);
            CrearIglesia(detalles);
            CrearMobiliarioJardin(detalles, centroPlaza, plazaInterior);
            CrearFarolasCalle(detalles, ruta);
            CrearBanderines(detalles, ruta);
            CrearArbolitosCalle(detalles, ruta);
        }

        // ---------- parroquia ----------
        static void CrearIglesia(Transform padre)
        {
            var matMuro = Materiales.Obtener("Iglesia_Muro", "#dccaa2");
            var matBorde = Materiales.Obtener("Iglesia_Borde", "#a77d57");
            var matTecho = Materiales.Obtener("Iglesia_Techo", "#9b4a33");
            var matCupula = Materiales.Obtener("Iglesia_Cupula", "#6f9a93", 0f, 1f, 0.35f);
            var matOscuro = Materiales.Obtener("Iglesia_Oscuro", "#2a2430");
            var matReloj = Materiales.Obtener("Iglesia_Reloj", "#f2efe4");
            var matCruz = Materiales.Obtener("Iglesia_Cruz", "#c9a24a", 0.2f, 1f, 0.6f);
            var matVitral = Materiales.Obtener("Iglesia_Vitral", "#3f6fb5", 0.5f, 1f, 0.7f);

            var ig = new GameObject("Parroquia").transform; ig.SetParent(padre, false);
            const float altoNave = 11f;

            var cuerpo = Objeto(ig, "Nave", Prisma(huellaIglesia, 0f, altoNave, "Zk_IglesiaNave"), matMuro);
            cuerpo.AddComponent<MeshCollider>();
            Objeto(ig, "Cornisa", Prisma(huellaIglesia, altoNave, altoNave + 0.7f, "Zk_IglesiaCornisa"), matBorde);

            // fachada: cuerda entre el primer vértice (esquina noroeste) y el décimo (esquina noreste de la fachada)
            Vector2 fa = HuellaIglesiaBase[0] + new Vector2(0f, DesplazIglesia);
            Vector2 fb = HuellaIglesiaBase[10] + new Vector2(0f, DesplazIglesia);
            Vector2 dir = (fb - fa).normalized; Vector2 nrm = new Vector2(-dir.y, dir.x); // hacia el norte (el jardín)
            float ancho = (fb - fa).magnitude;
            Vector2 mid = (fa + fb) * 0.5f;
            Quaternion rotFrente = Quaternion.LookRotation(new Vector3(nrm.x, 0f, nrm.y), Vector3.up);

            // torres en los dos extremos de la fachada
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector2 p = mid + dir * (lado * (ancho * 0.5f - 2.9f)) - nrm * 2.9f;
                var torre = new GameObject(lado < 0 ? "Torre_Oeste" : "Torre_Este").transform;
                torre.SetParent(ig, false); torre.position = V3(p, 0f); torre.rotation = rotFrente;
                Util.Prim(PrimitiveType.Cube, torre, "Cuerpo", new Vector3(0f, 8.5f, 0f), new Vector3(5.4f, 17f, 5.4f), matMuro, true);
                Util.Prim(PrimitiveType.Cube, torre, "Cornisa1", new Vector3(0f, 17.2f, 0f), new Vector3(6f, 0.5f, 6f), matBorde);
                Util.Prim(PrimitiveType.Cube, torre, "Campanario", new Vector3(0f, 20f, 0f), new Vector3(4.4f, 5.1f, 4.4f), matMuro, true);
                for (int k = 0; k < 4; k++)
                {
                    var arco = Util.Prim(PrimitiveType.Cube, torre, "Arco_" + k, Vector3.zero, new Vector3(1.7f, 3.2f, 0.25f), matOscuro);
                    arco.transform.localRotation = Quaternion.Euler(0f, k * 90f, 0f);
                    arco.transform.localPosition = arco.transform.localRotation * new Vector3(0f, 20f, 2.2f);
                }
                Util.Prim(PrimitiveType.Cube, torre, "Cornisa2", new Vector3(0f, 22.7f, 0f), new Vector3(5.2f, 0.5f, 5.2f), matBorde);
                var techo = Objeto(torre, "Aguja", Piramide(5.0f, 5.5f, "Zk_IglesiaAguja"), matTecho);
                techo.transform.localPosition = new Vector3(0f, 22.95f, 0f);
                Util.Prim(PrimitiveType.Cylinder, torre, "CruzPalo", new Vector3(0f, 29.0f, 0f), new Vector3(0.15f, 0.9f, 0.15f), matCruz);
                Util.Prim(PrimitiveType.Cube, torre, "CruzBrazo", new Vector3(0f, 29.3f, 0f), new Vector3(1.0f, 0.15f, 0.15f), matCruz);
                // reloj en la cara de la fachada
                Util.Prim(PrimitiveType.Cylinder, torre, "Reloj", new Vector3(0f, 13.5f, 2.72f), new Vector3(1.8f, 0.05f, 1.8f), matReloj, false, new Vector3(90f, 0f, 0f));
            }

            // portada entre torres: frontón, puerta, arco y escalones
            var portada = new GameObject("Portada").transform; portada.SetParent(ig, false);
            portada.position = V3(mid - nrm * 0.1f, 0f); portada.rotation = rotFrente;
            float anchoPortada = Mathf.Max(4f, ancho - 11.4f);
            Util.Prim(PrimitiveType.Cube, portada, "Frontis", new Vector3(0f, 7.5f, 0.5f), new Vector3(anchoPortada + 0.6f, 15f, 1.0f), matMuro, false);
            Util.Prim(PrimitiveType.Cube, portada, "Cornisa", new Vector3(0f, 15.2f, 0.5f), new Vector3(anchoPortada + 1.4f, 0.5f, 1.4f), matBorde);
            var fronton = Objeto(portada, "Fronton", Piramide(anchoPortada + 0.6f, 2.6f, "Zk_IglesiaFronton"), matBorde);
            fronton.transform.localPosition = new Vector3(0f, 15.45f, 0.5f); fronton.transform.localScale = new Vector3(1f, 1f, 0.12f);
            Util.Prim(PrimitiveType.Cube, portada, "Puerta", new Vector3(0f, 2.4f, 1.05f), new Vector3(2.8f, 4.8f, 0.2f), matOscuro);
            Util.Prim(PrimitiveType.Cylinder, portada, "ArcoPuerta", new Vector3(0f, 4.8f, 1.05f), new Vector3(2.8f, 0.1f, 2.8f), matOscuro, false, new Vector3(90f, 0f, 0f));
            Util.Prim(PrimitiveType.Cylinder, portada, "Rosetón", new Vector3(0f, 9.5f, 1.05f), new Vector3(2.4f, 0.1f, 2.4f), matVitral, false, new Vector3(90f, 0f, 0f));
            Util.Prim(PrimitiveType.Cube, portada, "Escalon1", new Vector3(0f, 0.2f, 1.9f), new Vector3(anchoPortada + 1f, 0.4f, 1.6f), matBorde, false);
            Util.Prim(PrimitiveType.Cube, portada, "Escalon2", new Vector3(0f, 0.1f, 2.6f), new Vector3(anchoPortada + 2f, 0.2f, 1.6f), matBorde, false);
            Util.Prim(PrimitiveType.Cube, portada, "CruzFrontonV", new Vector3(0f, 17.9f, 0.5f), new Vector3(0.18f, 1.4f, 0.18f), matCruz);
            Util.Prim(PrimitiveType.Cube, portada, "CruzFrontonH", new Vector3(0f, 18.1f, 0.5f), new Vector3(0.8f, 0.16f, 0.16f), matCruz);

            // cúpula sobre el crucero (centro de la nave)
            Vector2 cc = Centroide(huellaIglesia) + new Vector2(0f, 4f);
            var cup = new GameObject("Cupula").transform; cup.SetParent(ig, false); cup.position = V3(cc, altoNave + 0.7f);
            Util.Prim(PrimitiveType.Cylinder, cup, "Tambor", new Vector3(0f, 1.6f, 0f), new Vector3(8.4f, 1.6f, 8.4f), matMuro);
            for (int k = 0; k < 8; k++)
            {
                float ang = k * 45f * Mathf.Deg2Rad;
                var v = Util.Prim(PrimitiveType.Cube, cup, "VentanaTambor_" + k, new Vector3(Mathf.Sin(ang) * 4.22f, 1.7f, Mathf.Cos(ang) * 4.22f), new Vector3(0.9f, 1.6f, 0.2f), matVitral);
                v.transform.localRotation = Quaternion.Euler(0f, k * 45f, 0f);
            }
            Util.Prim(PrimitiveType.Sphere, cup, "Domo", new Vector3(0f, 3.2f, 0f), new Vector3(8.6f, 6.4f, 8.6f), matCupula);
            Util.Prim(PrimitiveType.Cylinder, cup, "Linterna", new Vector3(0f, 6.7f, 0f), new Vector3(1.6f, 0.9f, 1.6f), matMuro);
            Util.Prim(PrimitiveType.Sphere, cup, "Remate", new Vector3(0f, 7.8f, 0f), new Vector3(1.5f, 1.5f, 1.5f), matCupula);
            Util.Prim(PrimitiveType.Cube, cup, "CruzV", new Vector3(0f, 9.0f, 0f), new Vector3(0.16f, 1.6f, 0.16f), matCruz);
            Util.Prim(PrimitiveType.Cube, cup, "CruzH", new Vector3(0f, 9.4f, 0f), new Vector3(0.9f, 0.16f, 0.16f), matCruz);

            // ventanas laterales con vitral a lo largo de las paredes largas
            int nv = 0;
            for (int i = 0; i < huellaIglesia.Length; i++)
            {
                Vector2 a = huellaIglesia[i], b = huellaIglesia[(i + 1) % huellaIglesia.Length];
                float largo = (b - a).magnitude; if (largo < 12f) continue;
                Vector2 d = (b - a) / largo; Vector2 n = new Vector2(d.y, -d.x);
                if (Mathf.Abs(Vector2.Dot(d, dir)) > 0.95f && Vector2.Dot(n, nrm) > 0.9f) continue; // la fachada ya tiene portada
                int cuantas = Mathf.FloorToInt((largo - 4f) / 5f);
                for (int k = 0; k < cuantas; k++)
                {
                    Vector2 p = a + d * (2.5f + k * 5f + 1.25f) + n * 0.12f;
                    var ven = Util.Prim(PrimitiveType.Cube, ig, "Vitral_" + nv++, V3(p, 6.2f), new Vector3(1.3f, 3.6f, 0.2f), matVitral);
                    ven.transform.rotation = Quaternion.LookRotation(new Vector3(n.x, 0f, n.y));
                }
            }
        }

        // ---------- jardín ----------
        static void CrearMobiliarioJardin(Transform padre, Vector2 centro, Vector2[] plaza)
        {
            var jd = new GameObject("MobiliarioJardin").transform; jd.SetParent(padre, false);
            var matBanca = Materiales.Obtener("Banca_Madera", "#7a4e2d");
            var matMetal = Materiales.Obtener("Banca_Metal", "#2b2b30", 0f, 1f, 0.5f);
            var matFarol = Materiales.Obtener("Farol_Poste", "#26262b", 0f, 1f, 0.5f);
            var matLuz = Materiales.Obtener("Farol_Luz", "#fff1b8", 2.2f);
            var matMaceta = Materiales.Obtener("Maceta", "#a45a3a");
            string[] flores = { "#e63946", "#f4d35e", "#ee6c9a", "#ff8c42", "#9b5de5" };
            var matsF = new Material[flores.Length];
            for (int i = 0; i < flores.Length; i++) matsF[i] = Materiales.Obtener("Flor_" + i, flores[i], 0.2f);
            var matTierra = Materiales.Obtener("Jardinera", "#5a3b25");

            // bancas a los lados de los dos caminos que cruzan el jardín
            int nb = 0;
            for (int i = 0; i < 2; i++)
            {
                Vector2 m1 = (plaza[i] + plaza[(i + 1) % 4]) * 0.5f;
                Vector2 m2 = (plaza[(i + 2) % 4] + plaza[(i + 3) % 4]) * 0.5f;
                Vector2 d = (m2 - m1).normalized; Vector2 n = new Vector2(d.y, -d.x);
                float largo = (m2 - m1).magnitude;
                for (float t = 14f; t < largo * 0.5f - 6f; t += 11f)
                    for (int s = -1; s <= 1; s += 2)
                        for (int lado = -1; lado <= 1; lado += 2)
                        {
                            Vector2 p = centro + d * (t * s) + n * (lado * 2.6f);
                            if (!EnPoligono(p, plaza)) continue;
                            var b = new GameObject("Banca_" + nb++).transform; b.SetParent(jd, false);
                            b.position = V3(p, 0f); b.rotation = Quaternion.LookRotation(new Vector3(-n.x * lado, 0f, -n.y * lado));
                            Util.Prim(PrimitiveType.Cube, b, "Asiento", new Vector3(0f, 0.5f, 0f), new Vector3(2.0f, 0.1f, 0.6f), matBanca);
                            Util.Prim(PrimitiveType.Cube, b, "Respaldo", new Vector3(0f, 0.9f, -0.28f), new Vector3(2.0f, 0.45f, 0.08f), matBanca);
                            Util.Prim(PrimitiveType.Cube, b, "PataI", new Vector3(-0.85f, 0.25f, 0f), new Vector3(0.1f, 0.5f, 0.55f), matMetal);
                            Util.Prim(PrimitiveType.Cube, b, "PataD", new Vector3(0.85f, 0.25f, 0f), new Vector3(0.1f, 0.5f, 0.55f), matMetal);
                        }
            }

            // faroles de jardín en las esquinas del camino y alrededor del kiosco
            for (int k = 0; k < 8; k++)
            {
                float ang = k * 45f * Mathf.Deg2Rad;
                Vector2 p = centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 9.6f;
                Farol(jd, p, matFarol, matLuz, 3.6f);
            }

            // anillo de flores alrededor del kiosco
            var anillo = new GameObject("Flores").transform; anillo.SetParent(jd, false);
            Util.Prim(PrimitiveType.Cylinder, anillo, "Jardinera", V3(centro, 0.12f), new Vector3(15.4f, 0.1f, 15.4f), matTierra);
            var rnd = new System.Random(55);
            for (int i = 0; i < 70; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = 5.6f + (float)rnd.NextDouble() * 1.9f;
                Vector2 p = centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                float s = 0.3f + (float)rnd.NextDouble() * 0.25f;
                Util.Prim(PrimitiveType.Sphere, anillo, "Flor_" + i, V3(p, 0.3f), new Vector3(s, s, s), matsF[rnd.Next(matsF.Length)]);
            }

            // macetas con flores en las esquinas del jardín
            for (int i = 0; i < plaza.Length; i++)
            {
                Vector2 p = Vector2.Lerp(plaza[i], centro, 0.12f);
                Util.Prim(PrimitiveType.Cylinder, jd, "Maceta_" + i, V3(p, 0.5f), new Vector3(1.4f, 0.5f, 1.4f), matMaceta);
                Util.Prim(PrimitiveType.Sphere, jd, "MacetaFlor_" + i, V3(p, 1.15f), new Vector3(1.3f, 0.9f, 1.3f), matsF[i % matsF.Length]);
            }
        }

        static void Farol(Transform padre, Vector2 p, Material poste, Material luz, float alto)
        {
            var f = new GameObject("Farol").transform; f.SetParent(padre, false); f.position = V3(p, 0f);
            Util.Prim(PrimitiveType.Cylinder, f, "Poste", new Vector3(0f, alto * 0.5f, 0f), new Vector3(0.14f, alto * 0.5f, 0.14f), poste);
            Util.Prim(PrimitiveType.Cylinder, f, "Base", new Vector3(0f, 0.2f, 0f), new Vector3(0.4f, 0.2f, 0.4f), poste);
            Util.Prim(PrimitiveType.Sphere, f, "Foco", new Vector3(0f, alto + 0.15f, 0f), new Vector3(0.5f, 0.5f, 0.5f), luz);
        }

        // ---------- calles ----------
        static void CrearFarolasCalle(Transform padre, List<Vector2> ruta)
        {
            var cont = new GameObject("FarolasCalle").transform; cont.SetParent(padre, false);
            var matPoste = Materiales.Obtener("Farol_Poste", "#26262b", 0f, 1f, 0.5f);
            var matLuz = Materiales.Obtener("Farol_Luz", "#fff1b8", 2.2f);
            float acum = 0f, sig = 20f; int n = 0, lado = 1;
            for (int i = 0; i < ruta.Count; i++)
            {
                Vector2 a = ruta[i], b = ruta[(i + 1) % ruta.Count];
                float seg = (b - a).magnitude;
                while (acum + seg >= sig)
                {
                    float t = (sig - acum) / Mathf.Max(seg, 0.001f);
                    Vector2 p = Vector2.Lerp(a, b, t);
                    Vector2 d = (b - a).normalized; Vector2 nn = new Vector2(d.y, -d.x);
                    Vector2 q = p + nn * lado * 5.7f; // en la banqueta
                    if (!DentroReserva(q)) { Farol(cont, q, matPoste, matLuz, 5.2f); n++; }
                    lado = -lado; sig += 32f;
                }
                acum += seg;
            }
        }

        static void CrearBanderines(Transform padre, List<Vector2> ruta)
        {
            var cont = new GameObject("PapelPicado").transform; cont.SetParent(padre, false);
            var matHilo = Materiales.Obtener("Hilo_Banderin", "#d9d4c5");
            string[] cols = { "#e63946", "#f4d35e", "#2a9d8f", "#ee6c9a", "#ff8c42", "#4ea8de", "#9b5de5" };
            var mats = new Material[cols.Length];
            for (int i = 0; i < cols.Length; i++) mats[i] = Materiales.Obtener("Banderin_" + i, cols[i], 0.15f);
            float[] fracs = { 0.02f, 0.14f, 0.33f, 0.50f, 0.68f, 0.86f };
            for (int s = 0; s < fracs.Length; s++)
            {
                int idx = Mathf.RoundToInt(fracs[s] * ruta.Count) % ruta.Count;
                Vector2 a = ruta[idx], b = ruta[(idx + 1) % ruta.Count];
                Vector2 d = (b - a).normalized; Vector2 nn = new Vector2(d.y, -d.x);
                Vector2 pI = a + nn * 6.4f, pD = a - nn * 6.4f;
                if (DentroReserva(pI) || DentroReserva(pD)) continue;
                var cadena = new GameObject("Cadena_" + s).transform; cadena.SetParent(cont, false);
                const float h = 8.2f;
                Util.Prim(PrimitiveType.Cylinder, cadena, "PosteI", V3(pI, h * 0.5f), new Vector3(0.14f, h * 0.5f, 0.14f), matHilo);
                Util.Prim(PrimitiveType.Cylinder, cadena, "PosteD", V3(pD, h * 0.5f), new Vector3(0.14f, h * 0.5f, 0.14f), matHilo);
                int cuantos = 16;
                for (int k = 0; k < cuantos; k++)
                {
                    float t = (k + 0.5f) / cuantos;
                    Vector2 p = Vector2.Lerp(pI, pD, t);
                    float caida = Mathf.Sin(t * Mathf.PI) * 0.9f;
                    var f = Util.Prim(PrimitiveType.Cube, cadena, "Banderin_" + k, V3(p, h - 0.2f - caida), new Vector3(0.62f, 0.5f, 0.02f), mats[(k + s) % mats.Length]);
                    f.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
                    f.transform.Rotate(0f, 0f, (k % 2 == 0 ? 8f : -8f));
                }
                for (int k = 0; k < cuantos + 1; k++)
                {
                    float t = k / (float)cuantos;
                    Vector2 p = Vector2.Lerp(pI, pD, t);
                    float caida = Mathf.Sin(t * Mathf.PI) * 0.9f;
                    Util.Prim(PrimitiveType.Sphere, cadena, "Hilo_" + k, V3(p, h - caida), new Vector3(0.1f, 0.1f, 0.1f), matHilo);
                }
            }
        }
    }
}
