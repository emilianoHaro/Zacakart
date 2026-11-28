namespace Zacakart.Carrera
{
    public enum ModoJuego { Carrera, Contrarreloj, Destructor, PapaCaliente, Monedas }

    public enum Dificultad { Mixta, Facil, Medio, Dificil }

    /// <summary>Modo elegido en el menú (se conserva al cambiar de escena).</summary>
    public static class ConfigPartida
    {
        public static ModoJuego Modo = ModoJuego.Carrera;

        /// <summary>Jugadores en la misma pantalla (1 = normal, 2-4 = pantalla dividida).</summary>
        public static int JugadoresLocales = 1;

        public static readonly string[] MapasNombre = { "Centro", "Barrio Alto", "Infonavit", "Zona del Tecnológico", "Caxcanex" };
        public static readonly string[] MapasEscena = { "Pista_Centro", "Pista_BarrioAlto", "Pista_Infonavit", "Pista_Tecnologico", "Pista_Caxcanex" };
        static int mapa = UnityEngine.Mathf.Clamp(UnityEngine.PlayerPrefs.GetInt("zk_mapa", 0), 0, 4);
        public static int Mapa
        {
            get { return mapa; }
            set { mapa = ((value % MapasEscena.Length) + MapasEscena.Length) % MapasEscena.Length; UnityEngine.PlayerPrefs.SetInt("zk_mapa", mapa); }
        }
        public static string NombreMapa { get { return MapasNombre[mapa]; } }
        public static string Escena { get { return MapasEscena[mapa]; } }

        static Dificultad dif = (Dificultad)UnityEngine.PlayerPrefs.GetInt("zk_dif", 0);
        public static Dificultad Dif
        {
            get { return dif; }
            set { dif = value; UnityEngine.PlayerPrefs.SetInt("zk_dif", (int)value); }
        }

        public static string NombreDif(Dificultad d)
        {
            switch (d) { case Dificultad.Facil: return "Fácil"; case Dificultad.Medio: return "Medio"; case Dificultad.Dificil: return "Difícil"; default: return "Mixta"; }
        }

        /// <summary>Nivel real de un bot: el global elegido en el menú, o el propio del bot si es Mixta.</summary>
        public static Zacakart.Carro.NivelBot NivelPara(Zacakart.Carro.NivelBot propio)
        {
            switch (dif)
            {
                case Dificultad.Facil: return Zacakart.Carro.NivelBot.Facil;
                case Dificultad.Medio: return Zacakart.Carro.NivelBot.Medio;
                case Dificultad.Dificil: return Zacakart.Carro.NivelBot.Dificil;
                default: return propio;
            }
        }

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
