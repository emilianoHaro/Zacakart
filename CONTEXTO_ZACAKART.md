# CONTEXTO_ZACAKART

Juego de carreras estilo Mario Kart, multijugador, en las calles reales de Tlaltenango, Zacatecas.

## Técnico
- Unity 6000.5.8f1, URP. Repo público `emilianoHaro/Zacakart` en `C:\GitHub\Zacakart`.
- Paquetes: Netcode for GameObjects 2.14.0, Cinemachine 3.1.8, MCP for Unity 10.3.0.
- Código en `Assets/_Project/` (Scripts por carpeta: Carro, Poderes, Pista, Camara, UI, Comun, Editor).
- Pista generada con el menú `Zacakart/Construir pista Centro` (datos OSM en `Datos/calles_centro.txt`, plaza en 0,0, metros).
- Escena: `Escenas/Pista_Centro.unity`. Prefabs: Coche_Jugador y Coche_Bot_* (5 bots: Chuy, Lupita, Beto, Toño, Mari).

## Controles
- Teclado: W/S, A/D, Shift/Espacio derrape, F usar poder, Q/E cambiar poder, H claxon, R reaparecer en la pista, Esc pausa. Teclas 1-6 dan poderes de prueba (solo en editor/dev build), F1 oculta ayuda.
- Control: RT acelera, LT frena, stick izq gira, A derrapa, Y usa poder, LB/RB cambian poder, B claxon, Start pausa.
- Inventario: hasta 3 poderes distintos.

## Poderes (efectos aprobados)
Nitro 3 s, Escudo 6 s, Aceite, Cohete, Patrulla (congela 3 s), Stop (1.5 s), Bache (x0.6 velocidad).

## Reglas de trabajo
- Entrevistar a Emiliano como cliente antes de cada trabajo; un paso por mensaje; español peruano.
- Commits organizados por tema. Binarios (png, fbx, audio) los commitea él (Git LFS).
- No desviar las prioridades de noviembre: Randomgedon, PetCare, Chicago_1940.
- Proyecto completo planeado: diciembre 2026 a febrero 2027.

## Plan de la sesión 2026-11-27/28 (6 puntos pedidos por Emiliano) y progreso
Orden: 1 carrera (cuenta 3-2-1, vueltas, posiciones) · 2 bots con dificultad y poderes · 3 pausa/reinicio/minimapa · 4 sonidos y partículas · 5 plaza e iglesia · 6 base multijugador Relay/Lobby · 7 verificar todo.
- [HECHO] 1 Carrera: `Scripts/Carrera/ControlCarrera.cs` (3 vueltas, meta en Miguel Hidalgo, posiciones, resultados, reaparecer con R).
- [HECHO] 2 Bots: `BotCarrera` (Facil/Medio/Dificil + elástico) y `BotPoderes` (usa poderes según contexto). Parrilla de 6 lugares, jugador sale 4.º.
- [HECHO] 3 HUD con posición/vuelta/tiempo/tabla, `MiniMapa`, `MenuPausa` (Esc/Start), resultados (Enter/A reinicia).
- [HECHO] 4 Sonidos y partículas: `AudioFx` (clips por código), `EfectosVisuales` (humo, chispas por nivel de mini-turbo, fuego, golpes), `SonidosCarrera` (cuenta, vuelta, meta).
- [HECHO] 5 (iglesia y jardín). [HECHO] 6 (base multijugador: Scripts/Red/ServicioSalas.cs, UI/MenuPrincipal.cs, escena Menu; paquete com.unity.services.multiplayer 2.5.0). [HECHO] 7 (verificación). Pendiente futuro: vincular el proyecto a Unity Cloud, probar salas online y sincronizar coches con Netcode (ClientNetworkTransform).

## Notas técnicas útiles
- Para probar en Play desde MCP hay que poner `Application.runInBackground = true` (Unity sin foco se congela). Se resetea al recargar la escena.
- Builder: menú `Zacakart/Construir pista Centro` regenera escena, mallas y prefabs. Commits desde la VM: solo texto (sin LFS); PNG/binarios los sube Emiliano.
- Vueltas ~75 s con bots y poderes golpeando; ajustar `totalVueltas` en el objeto ControlCarrera si se quiere más corto.

## Pendiente a futuro
- Modelos reales de vehículos/personajes (los entrega Emiliano), más pistas (Infonavit, Barrio Alto, Tecnológico, Caxcanex), modos de juego.
- Decidir host de jugador vs servidor dedicado (investigación pendiente).
- Elegir música y dirección de arte.

## Sesión 2026-11-28 (tarde): modos, menús y gráficos [HECHO]
- Menús (`UI/MenuLista.cs`, `MenuPausa.cs`, `MenuPrincipal.cs`): leen teclado, mando (cruceta, stick, A/B) y mouse directo del Input System en Update (sirven con timeScale 0). Pantallas: Principal → Modos → (Código de sala).
- Modos (`Carrera/ConfigPartida.cs` guarda el modo elegido; `Carrera/ControlModo.cs` pone las reglas; `Carro/EntradaCaza.cs` es el conductor de los bots fuera del circuito):
  Carrera, Contrarreloj (sin bots, récord en PlayerPrefs `zk_rec_ctr`), Destructor (100 de vida, daño por choque y poderes, zona segura que se achica), Papa caliente (la papa explota al jugador que la tiene; se pasa chocando), Monedas locas (90 s, las azules valen 5).
  `ControlCarrera.UsaVueltas` separa los modos con vueltas de los demás; `ControladorCarro.Choque` avisa choques entre coches.
- Gráficos (`Editor/ConstructorPistaCentro.Graficos.cs`): texturas procedurales guardadas como .asset de texto en `Assets/_Project/Texturas`, edificios con fachada (ventanas, puertas, rejas; una malla por color), cielo procedural, niebla, sol cálido, post-proceso (ACES, bloom, color, viñeta), MSAA 4x y sombras a 140 m en `Assets/Settings/PC_RPAsset`, árboles en banquetas. Para ver cambios: menú `Zacakart/Construir pista Centro`.
- El constructor ahora deja `Menu` y `Pista_Centro` en Build Settings.
- Pendiente / ideas: modelos reales de coches (FBX de Emiliano), SSAO, minimapa con zona, más pistas (Barrio Alto, Infonavit...), online real (vincular Unity Cloud), sincronizar coches con Netcode, selección de coche y personajes, tienda, música.

## Sesión 2026-11-28 (noche): pantalla dividida, mapas, vehículos y bots [HECHO]
- Bots (3e0f08d): carril propio, esquivan coches, reversa antes de reubicarse, personalidades (Agresivo/Cuidadoso/Astuto/Equilibrado), dificultad ajustable (ConfigPartida.Dificultad, PlayerPrefs zk_dif), poderes según personalidad.
- Pantalla dividida (a501dc4): 2–4 jugadores locales (J1 WASD, luego gamepads, luego flechas). PantallaDividida convierte bots en jugadores; HUDDividido dibuja HUD/minimapa/resultados por viewport.
- Vehículos (00be425): catálogo de 4 variantes + FBX propios. Poner FBX en Assets/_Project/Vehiculos/, menú Zacakart/Importar vehículos (FBX). Especificaciones en LEEME_VEHICULOS.txt. Selección por jugador en PlayerPrefs zk_veh0..3.
- Mapas (436d656): Barrio Alto, Infonavit, Zona del Tecnológico, Caxcanex. Se generan con Zacakart/Mapas/Construir ... (ConstructorPistaCentro.Zonas.cs) desde Datos/calles_*.txt (OSM). Circuito automático (BuscarVuelta); las casas no se colocan sobre la ruta (ReservaCircuito). Probados: bots dan 3 vueltas sin atorarse.
- Suposición: ubicación de Barrio Alto e Infonavit elegida por trazo de calles (OSM no trae colonias); "Caxcanex" = poblado Caxcanes. Coordenadas fáciles de cambiar en ZonaDef.
- Sin probar: gamepads físicos, salas online, ítem "Mapa" del menú, Destructor en mapas nuevos.
- Basura sin commitear: Assets/Screenshots, Carro_19cde6.mat, Cielo.mat, prefabs de coches (solo reordenan IDs), ProjectAuditor.
