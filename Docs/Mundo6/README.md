# Mundo 6 — El Reino de los Perritos

Escena: `Assets/00_Scenes/Mundo6_ReinoDeLosPerritos.unity`, generada por `ReinoBuilder` (Huellas de Luz → Mundo 6 → Construir).
Geografía compartida entre editor y juego: `Assets/01_Scripts/Reino/MundoReino.cs`. Inventario de objetos: [INVENTARIO_TECNICO.md](INVENTARIO_TECNICO.md).

## Zonas

| Zona | z | Qué hay |
|---|---|---|
| Z1 El Gran Puente de la Luz | −50…256 | Balcón de llegada y puente de 250 m sobre el mar de nubes; tres luces (A0) y el portal. |
| Z2 Las Praderas Eternas | 256…470 | Colinas suaves, arroyos que caen a las nubes, perritos jugando. |
| Z3 El Valle de los Encuentros | 470…660 | Cascadas, río de luz, templete, miradores y el puente incompleto del norte (A1). |
| Z4 El Jardín del Recuerdo | 660…808 | Isla del árbol monumental, lago y tres flores antiguas (A2). |
| Z5 El Prado del Reencuentro | 808…1090 | Prado abierto hacia el horizonte: el reencuentro y el final. |

## Acertijos

- **A0 · Las luces del camino** (`A0LucesDelCamino`): encender tres luces a lo largo del Gran Puente; cada una enciende su tramo de farolas y su constelación; al final se abre el portal.
- **A1 · El puente de las estrellas** (`A1PuenteDeLasEstrellas`): completar el puente incompleto del valle.
- **A2 · El jardín del amor** (`A2JardinDelAmor`): las tres flores antiguas alrededor del árbol del recuerdo.
- **Reencuentro** (`ReencuentroFinal`, `PoseReencuentro`, `MusicaReencuentro`, `NombreEnElReencuentro`): único momento en que se usan los nombres de la protagonista y del perrito.

## Sistemas

- Sesión, HUD, guía, mapa y cuaderno propios del mundo (`SesionReino`, `HudReino`, `GuiaReino`, `MapaReinoUI`), vestidos como la Bahía con `UI/InterfazMundo` y con la ayuda progresiva común (`UI/AyudaProgresivaMundo`).
- Cámara de eventos: `EncuadreReino`, subclase vacía del encuadre común `Camera/EncuadreCinematico`.
- Progreso: `ProgresoReino` (`reino_estado_v1.json`); banderas en `ContenidoReino`. La partida común solo recibe `viaje.llegada.reino` / `viaje.fin.reino` (ver `Viaje/Mundos.cs`).
- Presentación al llegar (`Viaje/PresentacionMundo`) con el Guardián de la Bahía y su frase: «Ya no quedan escalones. Este último camino lo conoces mejor que yo.»
- Ambiente: `AtmosferaReino` (niebla por zona), shaders `ReinoCielo`, `ReinoNube`, `ReinoAgua`.

## Pruebas automáticas

`Reino/Juego/Pruebas/ReinoAutotest.cs` (argumento `-reino-autotest`). Capturas de la construcción en [capturas/](capturas/).

## Estado

- Construido y compilado; capturas de revisión en `capturas/`.
- **Sin probar jugando de principio a fin**: el recorrido completo queda para la prueba de la usuaria.
