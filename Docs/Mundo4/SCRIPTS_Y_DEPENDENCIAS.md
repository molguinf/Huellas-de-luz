# Mundo 4 — Scripts, recursos y dependencias

## Principio

Todo el Mundo 4 es **nuevo y propio** (`namespace HuellasDeLuz.Jardines` y `HuellasDeLuz.EditorTools.Jardines`). Reutiliza
la **arquitectura** del Mundo 3 copiando y adaptando sus clases (no hereda de ellas ni las modifica). No se ha tocado
ningún archivo de la Bahía, El Rescoldo ni Las Ruinas, ni el menú, ni sistemas globales, ni el guardado compartido.
Comprobación por SHA-256 contra la copia de `Backups/Jardines_Inicio_2026-12-13/` (ver PRUEBAS.md).

## Juego (`Assets/01_Scripts/Jardines/`)

| Archivo | Qué hace |
|---|---|
| `MundoJardines.cs` | Geografía compartida por el constructor y el juego: cotas, posiciones clave, relieve (`Natural`, `Altura`), senderos |
| `AtmosferaJardines.cs` | Aire por zonas (niebla, ambiente, sol), viento, reacción de flores, frente de vida del Corazón (`radioVida`, `corazonDespierto`) |
| `Juego/InstaladorJardines.cs` | Al cargar la escena crea `Jardines_Juego` (progreso, interfaz, sesión). La escena no lleva lógica guardada |
| `Juego/ProgresoJardines.cs` | Guardado propio (ver GUARDADO_Y_PROGRESION.md) |
| `Juego/SesionJardines.cs` | Bucle de juego: E/Q/M/Tab/Esc, bloqueos, puntos seguros, zonas, conversaciones, encuadres, compuertas de la guía, regreso del agua |
| `Juego/HudJardines.cs` | Interfaz con la estética de la Bahía (`EstiloHuellas`): objetivo y zona, indicación, avisos, conversaciones, Cuaderno con mapa, pausa y opciones |
| `Juego/MapaJardinesUI.cs` | Mapa progresivo: zonas, senderos conocidos, pasos cerrados, Árbol, Poza, protagonista y destino |
| `Juego/ContenidoJardines.cs` | Banderas, notas del Cuaderno (Pistas, Recuerdos, Personas), zonas y conexiones |
| `Juego/AcertijoJardines.cs` | Base de los acertijos + utilidades (búsqueda en escena, materiales propios, animaciones) |
| `Juego/A0SenderoDeLuz.cs`, `A1AguaQueVuelve.cs`, `A2CorazonDelJardin.cs` | Los tres acertijos y sus conversaciones |
| `Juego/InteractuableJardines.cs`, `AccionJardines.cs` | Interacción con E |
| `Juego/EncuadreJardines.cs` | Cámara de Cinemachine para encuadres |
| `Juego/GuiaJardines.cs` | Estela de Q por los senderos de `MundoJardines` (grafo + Dijkstra) con compuertas |
| `Juego/RegresoJardines.cs` | Regreso a suelo firme tras una caída o al hundirse en la Poza |
| `Juego/SonidosJardines.cs` | Efectos sintetizados (brote, crecer, lirio, agua, semilla, despertar, estela) |
| `Juego/AmbienteSonoroJardines.cs` | Ambiente sintetizado: agua 3D en cascadas y arroyos, viento, pájaros |
| `Juego/Pruebas/JardinesAutotest.cs` | Prueba de juego automática (solo editor, solo con `-jardines-autotest`) |

## Constructor (`Assets/01_Scripts/Editor/Jardines/`)

| Archivo | Qué hace |
|---|---|
| `JardinesBuilder.cs` | Menú **Huellas de Luz → Mundo 4 → Construir**: genera la escena completa, materiales, perfil de volumen, inventario |
| `JardinesMalla.cs`, `JardinesObra.cs` | Acumulador de mallas (tubos, tornos, bolas, láminas) y organización por zonas/grupos, guardado de mallas como sub-assets |
| `JardinesTerreno.cs` | Terreno por bloques de 40 m, colores de suelo, sombra de copas horneada en vértices |
| `JardinesFlora.cs` | ~600 árboles (gigantes, medianos, de flor, del valle) y sotobosque |
| `JardinesAgua.cs` | Arroyos, cascadas, pozas y toda el agua de A1 |
| `JardinesAmbiente.cs` | Rayos de sol, capas de niebla, partículas (polen, motas, hojas), espuma, entorno lejano |
| `JardinesAcertijos.cs` | Objetos de A0, A1, A2, puente de tronco, arco natural, barreras |
| `JardinesPersonajes.cs` | Las cinco figuras de almas |
| `JardinesCapturas.cs`, `JardinesPlano.cs` | Capturas de revisión y plano de relieve |
| `JardinesPruebaJuego.cs` | Lanzador de la prueba de juego por línea de comandos |

## Shaders (`Assets/03_Materials/Jardines/Shaders/`)

`Huellas/Jardines/{Suelo, Corteza, Follaje, Agua, Velo, Cielo, Luz, Halo, Alma}` + `JardinesComun.hlsl`,
`JardinesPlanta.hlsl`. URP, sin texturas: color en vértice, luz de sol horneada en el alfa, niebla y frente de vida propios.

## Recursos generados

- Escena `Assets/00_Scenes/Mundo4_JardinesDeLasAlmas.unity`
- Mallas `Assets/04_Models/Jardines/<Zona>_Mallas.asset` (Z0–Z4)
- Materiales `Assets/03_Materials/Jardines/M_Jardines_*.mat`
- Perfil de volumen `Assets/Settings/Jardines_VolumeProfile.asset`

No hay prefabs: como en el Mundo 3, la escena se genera entera por código y los objetos se encuentran por nombre.

## Dependencias con el resto del proyecto (solo lectura/uso)

| Usa | Para |
|---|---|
| `HuellasDeLuz.Player.PlayerController` | protagonista (Teleport, InputEnabled, Guiada, IsGrounded, Resbalando) |
| `HuellasDeLuz.CameraSystem.OrbitCameraInput`, `CursorLock` | cámara y cursor (la sesión desactiva `CursorLock` en memoria, no en disco) |
| `PersonajeSetup.PrefabPath` (editor) | modelo de la protagonista al construir la escena |
| `HuellasDeLuz.UI.EstiloHuellas`, `UiKit.OptionsPanel`, `GameSettings` | estética de la interfaz, panel de opciones, volúmenes |
| `HuellasDeLuz.Audio.AudioDirector.Sfx` | efectos comunes (voz, pista, error, checkpoint, hojas) |
| Cinemachine 3, Input System, URP 17.5 | paquetes ya instalados |

Ningún archivo compartido se ha modificado.
