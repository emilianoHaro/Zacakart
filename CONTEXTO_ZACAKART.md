# CONTEXTO_ZACAKART

Juego de carreras estilo Mario Kart, multijugador, en las calles reales de Tlaltenango, Zacatecas.

## Técnico
- Unity 6000.5.8f1, URP. Repo público `emilianoHaro/Zacakart` en `C:\GitHub\Zacakart`.
- Paquetes: Netcode for GameObjects 2.14.0, Cinemachine 3.1.8, MCP for Unity 10.3.0.
- Código en `Assets/_Project/` (Scripts por carpeta: Carro, Poderes, Pista, Camara, UI, Comun, Editor).
- Pista generada con el menú `Zacakart/Construir pista Centro` (datos OSM en `Datos/calles_centro.txt`, plaza en 0,0, metros).
- Escena: `Escenas/Pista_Centro.unity`. Prefabs: Coche_Jugador, Coche_Dummy.

## Controles
- Teclado: W/S, A/D, Shift/Espacio derrape, F usar poder, Q/E cambiar poder, H claxon, R reiniciar. Teclas 1-6 dan poderes de prueba, F1 oculta ayuda.
- Control: RT acelera, LT frena, stick izq gira, A derrapa, Y usa poder, LB/RB cambian poder, B claxon.
- Inventario: hasta 3 poderes distintos.

## Poderes (efectos aprobados)
Nitro 3 s, Escudo 6 s, Aceite, Cohete, Patrulla (congela 3 s), Stop (1.5 s), Bache (x0.6 velocidad).

## Reglas de trabajo
- Entrevistar a Emiliano como cliente antes de cada trabajo; un paso por mensaje; español peruano.
- Commits organizados por tema. Binarios (png, fbx, audio) los commitea él (Git LFS).
- No desviar las prioridades de noviembre: Randomgedon, PetCare, Chicago_1940.
- Proyecto completo planeado: diciembre 2026 a febrero 2027.

## Pendiente
- Item boxes y recogida de poderes, vueltas/meta, modelos reales, detalles (iglesia).
- Relay/Lobby y decidir host de jugador vs servidor dedicado.
- Elegir las 3 zonas/pistas, música y dirección de arte.
