namespace Zacakart.Carro
{
    /// <summary>Lo que el coche necesita saber del "conductor" (jugador, bot o red).</summary>
    public interface IEntradaCarro
    {
        float Acelerar { get; }   // 0..1
        float Frenar { get; }     // 0..1
        float Direccion { get; }  // -1 (izq) .. 1 (der)
        bool Derrapar { get; }
    }
}
