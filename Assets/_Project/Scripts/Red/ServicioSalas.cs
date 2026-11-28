using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Zacakart.Red
{
    /// <summary>
    /// Salas por código con Relay (Unity Multiplayer Services). Requiere que el proyecto esté
    /// vinculado a un proyecto de Unity Cloud (Edit > Project Settings > Services).
    /// Base: crea/une sala y deja a Netcode conectado; la sincronización de los coches queda para la siguiente fase.
    /// </summary>
    public static class ServicioSalas
    {
        public const int MaxJugadores = 6;
        public static ISession Sesion { get; private set; }
        public static string Codigo { get { return Sesion != null ? Sesion.Code : ""; } }
        public static bool EnSala { get { return Sesion != null; } }

        static async Task Iniciar()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public static async Task<string> Crear()
        {
            await Iniciar();
            var opciones = new SessionOptions { MaxPlayers = MaxJugadores }.WithRelayNetwork();
            Sesion = await MultiplayerService.Instance.CreateSessionAsync(opciones);
            return Sesion.Code;
        }

        public static async Task Unirse(string codigo)
        {
            await Iniciar();
            Sesion = await MultiplayerService.Instance.JoinSessionByCodeAsync(codigo.Trim().ToUpperInvariant());
        }

        public static async Task Salir()
        {
            if (Sesion == null) return;
            try { await Sesion.LeaveAsync(); } catch (Exception e) { Debug.LogWarning("Salir de sala: " + e.Message); }
            Sesion = null;
        }
    }
}
