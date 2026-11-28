namespace Zacakart.Carrera
{
    public enum ModoJuego { Carrera, Contrarreloj, Destructor, PapaCaliente, Monedas }

    /// <summary>Modo elegido en el menú (se conserva al cambiar de escena).</summary>
    public static class ConfigPartida
    {
        public static ModoJuego Modo = ModoJuego.Carrera;

        public static readonly ModoJuego[] Todos = { ModoJuego.Carrera, ModoJuego.Contrarreloj, ModoJuego.Destructor, ModoJuego.PapaCaliente, ModoJuego.Monedas };

        public static string Nombre(ModoJuego m)
        {
            switch (m)
            {
                case ModoJuego.Carrera: return "Carrera";
                case ModoJuego.Contrarreloj: return "Contrarreloj";
                case ModoJuego.Destructor: return "Destructor";
                case ModoJuego.PapaCaliente: return "Papa caliente";
                default: return "Monedas locas";
            }
        }

        public static string Descripcion(ModoJuego m)
        {
            switch (m)
            {
                case ModoJuego.Carrera: return "3 vueltas por el centro con 5 rivales y poderes. ¡Llega primero!";
                case ModoJuego.Contrarreloj: return "Tú solo contra el reloj. 3 vueltas, rompe tu récord.";
                case ModoJuego.Destructor: return "Derby: choca y usa poderes. Todos tienen 100 de vida y la zona segura se achica. ¡Sé el último en pie!";
                case ModoJuego.PapaCaliente: return "Quien tiene la papa explota en segundos. Pásala chocando a otro coche y sobrevive.";
                default: return "90 segundos para juntar más monedas que los demás. Las azules valen 5.";
            }
        }
    }
}
