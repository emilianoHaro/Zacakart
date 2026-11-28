using UnityEngine;

namespace Zacakart.Poderes
{
    /// <summary>Poderes que se pueden guardar y usar (hasta 3 distintos).</summary>
    public enum TipoPoder { Nitro, Escudo, Aceite, Cohete, Patrulla, Stop }

    /// <summary>Tipos de golpe que puede recibir un coche (incluye el bache fijo de la pista).</summary>
    public enum TipoGolpe { Cohete, Aceite, Patrulla, Stop, Bache }

    public static class InfoPoderes
    {
        public static string Nombre(TipoPoder p)
        {
            switch (p)
            {
                case TipoPoder.Nitro: return "Nitro";
                case TipoPoder.Escudo: return "Escudo";
                case TipoPoder.Aceite: return "Aceite";
                case TipoPoder.Cohete: return "Cohete";
                case TipoPoder.Patrulla: return "Patrulla";
                case TipoPoder.Stop: return "Stop";
            }
            return p.ToString();
        }

        public static Color Color(TipoPoder p)
        {
            string hex;
            switch (p)
            {
                case TipoPoder.Nitro: hex = "#ff8a00"; break;
                case TipoPoder.Escudo: hex = "#3aa0ff"; break;
                case TipoPoder.Aceite: hex = "#7b4cc0"; break;
                case TipoPoder.Cohete: hex = "#e8452c"; break;
                case TipoPoder.Patrulla: hex = "#2a4ac0"; break;
                default: hex = "#c0272d"; break;
            }
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
