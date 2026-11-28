using UnityEngine;
using Zacakart.Carrera;
using Zacakart.Pista;

namespace Zacakart.UI
{
    /// <summary>Minimapa del circuito (norte arriba): dibuja la vuelta una sola vez en una textura y los coches como puntos.</summary>
    public class MiniMapa
    {
        Texture2D tex;
        Vector2 min, max;
        float escala;
        int ancho, alto;

        public bool Listo { get { return tex != null; } }
        public float Aspecto { get { return alto == 0 ? 1f : (float)ancho / alto; } }

        public void Construir(Circuito c)
        {
            if (c == null || c.Cantidad < 3) return;
            min = new Vector2(float.MaxValue, float.MaxValue); max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < c.Cantidad; i++)
            {
                Vector3 p = c.Punto(i);
                min.x = Mathf.Min(min.x, p.x); min.y = Mathf.Min(min.y, p.z);
                max.x = Mathf.Max(max.x, p.x); max.y = Mathf.Max(max.y, p.z);
            }
            min -= Vector2.one * 14f; max += Vector2.one * 14f;
            Vector2 tam = max - min;
            const float lado = 360f;
            escala = lado / Mathf.Max(tam.x, tam.y);
            ancho = Mathf.Max(32, Mathf.RoundToInt(tam.x * escala));
            alto = Mathf.Max(32, Mathf.RoundToInt(tam.y * escala));
            var px = new Color32[ancho * alto];
            var fondo = new Color32(15, 18, 24, 170);
            for (int i = 0; i < px.Length; i++) px[i] = fondo;

            // borde oscuro y luego línea clara
            for (int pasada = 0; pasada < 2; pasada++)
            {
                int radio = pasada == 0 ? 4 : 2;
                var col = pasada == 0 ? new Color32(0, 0, 0, 230) : new Color32(235, 235, 225, 255);
                for (int i = 0; i < c.Cantidad; i++)
                {
                    Vector3 a = c.Punto(i), b = c.Punto(i + 1);
                    Vector2 pa = Mapear(a), pb = Mapear(b);
                    int pasos = Mathf.CeilToInt(Vector2.Distance(pa, pb)) + 1;
                    for (int s = 0; s <= pasos; s++)
                    {
                        Vector2 q = Vector2.Lerp(pa, pb, s / (float)pasos);
                        Punto(px, Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y), radio, col);
                    }
                }
            }
            // jardín (referencia)
            Vector2 j = Mapear(Vector3.zero);
            Punto(px, Mathf.RoundToInt(j.x), Mathf.RoundToInt(j.y), 5, new Color32(90, 170, 80, 255));

            tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply();
        }

        Vector2 Mapear(Vector3 p) { return new Vector2((p.x - min.x) * escala, (p.z - min.y) * escala); }

        void Punto(Color32[] px, int cx, int cy, int r, Color32 col)
        {
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y > r * r) continue;
                    int X = cx + x, Y = cy + y;
                    if (X < 0 || Y < 0 || X >= ancho || Y >= alto) continue;
                    px[Y * ancho + X] = col;
                }
        }

        public void Dibujar(Rect area, ControlCarrera cr, float s)
        {
            if (tex == null) return;
            var prev = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(area, tex);
            if (cr != null)
            {
                foreach (var c in cr.Corredores)
                {
                    if (c.carro == null || !c.carro.gameObject.activeInHierarchy) continue;
                    Vector2 m = Mapear(c.carro.transform.position);
                    float x = area.x + m.x / ancho * area.width;
                    float y = area.y + (1f - m.y / alto) * area.height;
                    float r = (c.esJugador ? 9f : 6f) * s;
                    if (c.esJugador)
                    {
                        GUI.color = Color.black;
                        GUI.DrawTexture(new Rect(x - r - 2 * s, y - r - 2 * s, (r + 2 * s) * 2, (r + 2 * s) * 2), Texture2D.whiteTexture);
                    }
                    GUI.color = c.esJugador ? new Color(1f, 0.85f, 0.1f) : c.color;
                    GUI.DrawTexture(new Rect(x - r, y - r, r * 2, r * 2), Texture2D.whiteTexture);
                }
            }
            GUI.color = prev;
        }

    }
}
