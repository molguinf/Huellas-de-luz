# Correcciones Bahía — 2026-12-14

Respuesta punto por punto al documento «Correcciones Bahía.docx».

**Estado:** el código compila; Unity recompiló las dos librerías el 14-12 a las 07:18 sin errores. **No se ha probado jugando.** Las zonas Paso, Villa, Puerto y Cabo se reexportaron desde Blender, y Unity las reimporta solo; la escena no se reconstruyó con BahiaBuilder porque el editor estaba abierto.

**Respaldos:**
- `Backups/Bahia_Correcciones_2026-12-14/`: los scripts tocados y `bahia_zonas.py`.
- `Backups/Bahia_Correcciones_2026-12-14/fbx/`: los cuatro FBX anteriores.
- `Backups/Bahia_Flores_Paso_2026-12-13/`: copia de `BahiaAuditoria.cs`.

## Punto por punto

| # | Problema del documento | Corrección | Archivo |
|---|---|---|---|
| 1 | La sensibilidad del ratón no funciona | La cámara normal ya no confunde ratón con mando: si el ratón se mueve, se trata como ratón. La cámara de contemplar ahora aplica la sensibilidad, que antes ignoraba. El deslizador va de 0,2 a 3 y muestra el valor (×1.0). **No encontré una causa única segura:** pruébalo. | `OrbitCameraInput.cs`, `CamaraContemplar.cs`, `UiKit.cs` |
| 2 | Puntos de control con menú y foto | Al interactuar con una Piedra de Luz se abre un menú con todas las piedras despertadas. Cada una tiene una foto del lugar, que se toma una vez y se guarda. Se elige con clic o con las teclas 1–9; Esc cierra. El texto dice «Viajar al Paso», no «Viajar a el Paso». | `ViajeDeLuz.cs`, `PauseMenu.cs` |
| 3 | Al interactuar, salir volando | Tras un choque lateral, la velocidad horizontal ya no puede crecer; además hay un tope duro de 1,5 × la velocidad de carrera. | `PlayerController.cs` |
| 4 | La guía Q de las campanas apunta abajo o al vacío | El grafo de caminos ahora incluye la escala del campanario, las cadenas entre campanas y la rampa del faro en espiral; antes era una línea recta que atravesaba el aire. | `Llamada.cs` |
| 5 | Alba (la jardinera) va lenta | Su guía camina a 6 m/s o más y te espera hasta 22 m. | `MejorasBahia.cs`, `SoulGuide.cs` |
| 6 | Las cámaras de cinemática atraviesan montañas | Cada plano aparta la cámara delante de lo que tape al objetivo. Si el trayecto desde la cámara de juego cruza terreno, la transición funde a negro y corta en vez de deslizarse. El regreso al jugador hace lo mismo. | `CinematicDirector.cs` |
| 7 | Texto descentrado en la lista del Cuaderno | Las etiquetas ocupan todo el botón, alineadas a la izquierda y centradas en vertical, con tamaño automático y recorte. | `PauseMenu.cs` |
| 8 | Banco y roca de musgo en mitad del camino | En el Paso, las rocas de musgo ya no se colocan sobre el camino ni a menos de 0,8 m de él. El banco pasa al borde, paralelo al camino. | `bahia_zonas.py` (Zona_Paso) |
| 9 | Suelo sin terminar | Debajo de cada fila de losas hay ahora un lecho continuo más oscuro, sin huecos entre losas. | `bahia_zonas.py` (`losas`) |
| 10 | Escaleras donde te quedas trabado | El jugador sube solo escalones de hasta 0,55 m al chocar con ellos andando. Esto vale para todas las escaleras y bordillos. | `PlayerController.cs` |
| 11 | Barandillas a la izquierda hacia la Villa | Se ponen pretiles automáticos donde el lado del camino da a una caída de más de 1,6 m. Nunca van en cruces ni en entradas a escaleras o arcos. Afecta a Subida_Villa, Ronda_Sur, Subida_Jardines, Bajada_Puerto, Paso y Cabo; en el Cabo se pusieron 22 tramos. Los pretiles rotos tienen ahora un muñón bajo en vez de un hueco abierto. | `bahia_zonas.py` (`barandilla_vacio`) |
| 12 | Edificios que atraviesan el entorno o se solapan | No se coloca una casa si choca con otra, si invade otro camino o si está en una ladera con más de 3,5 m de desnivel. Las que quedan se apoyan en la esquina más baja del terreno. | `bahia_zonas.py` (Zona_Villa) |
| 13 | La plaza de la Villa no tiene nada debajo | El borde de la plaza tiene un zócalo de piedra hasta el terreno, con remate. Donde la caída supera 2 m hay un murete bajo que impide salir. | `bahia_zonas.py` (Zona_Villa) |
| 14 | Zona con errores: caída infinita | La causa era que una caída rápida (más de 4 m por fotograma) se tomaba por un teletransporte y nunca te devolvía. Ahora solo cuenta como teletransporte uno real. Además: más de 4,5 s en el aire cuenta como perdido; el punto de regreso tiene que estar lejos de los bordes; y si vuelves a caer en el mismo sitio en menos de 12 s, te lleva a otro punto. | `RegresoDeMarea.cs` |
| 15 | La rampa del faro está bloqueada | El puente a la terraza estaba 1,6 m por encima del final de la rampa. Ahora la rampa sube antes y llega llana al puente. Va 0,8 m más afuera para no rozar el vuelo del balcón. El puente tiene pretiles en el lado libre y en el borde exterior. | `bahia_zonas.py` (Zona_Cabo) |

## Además: el agua que vuelve y las flores

**Cuando vuelve el agua:**
- El recorrido del agua por los canales va 2,5 veces más rápido.
- El frente del agua suelta chispas de luz.
- La cámara acompaña el frente mientras recorre la bahía y te devuelve el control al terminar.
- Archivo: `RedDeAgua.cs`.

**Flores:**
- Unas 2.200 matas pequeñas, de 3 a 6 flores cada una, junto a los caminos y alrededor del Árbol del Rocío.
- Cinco tonos apagados: lavanda, rosa ceniza, azul pizarra, ocre y blanco.
- Nunca caen sobre el camino ni junto a objetos interactivos.
- Cuando llega el agua, crecen hasta un 35 % en una ola de 12 s y sus colores se avivan.
- Si cargas la partida con el agua ya de vuelta, salen ya florecidas.
- Archivos: `FloresDeLaBahia.cs` y el shader `Huellas/Flor`.

## Qué revisar al probar

1. **El final de la rampa del faro.** Debe subir sin escalón hasta la terraza.
2. **Las barandillas automáticas.** Comprueba que ninguna tape un paso que haga falta, sobre todo en el Cabo, la bajada al Puerto y la subida a Jardines.
3. **La Villa.** Ahora hay menos casas; comprueba que la calle no quede demasiado vacía.
4. **La sensibilidad del ratón**, en juego y en contemplar.
5. **Caer a propósito** en las zonas de las imágenes 11 y 12: debe devolverte a tierra firme.

## Pendiente o sin hacer

- **Zona_Jardines no se reexportó**, a propósito, para no tocar el mundo de Jardines.
- **Puede hacer falta reconstruir la escena.** Las barandillas, el suelo y las casas están en los FBX. Los colliders usan la misma malla importada, así que deberían actualizarse al reimportar. Si en algún sitio no coinciden con lo que se ve, hay que reconstruir con `BahiaBuilder`.
- **La auditoría no se ha ejecutado.** `BahiaAuditoria` tiene comprobaciones nuevas de obstáculo en el camino y de borde sin protección.
- **No se hizo ningún commit.**

## Segunda ronda (14-12, mañana)

**Estado:** el código de juego compila sin errores. Lo compilé con el compilador de Unity en una carpeta aparte, sin tocar el editor abierto. Las seis zonas se reexportaron. **No se ha probado jugando.**

| Problema | Corrección | Archivo |
|---|---|---|
| El terreno asoma por encima del suelo del camino | Cada esquina de las losas toma lo más alto del terreno en 1,1 m a la redonda (la malla del terreno es una rejilla de 2 m). Un faldón lateral tapa el borde. | `bahia_zonas.py` (`losas`) |
| Barandas del camino a Noa demasiado bajas, desiguales o que faltan | La altura de cada tramo se mide desde el camino, no desde el suelo donde está la baranda, que ya cae hacia el vacío. En `Ronda_Sur` y la subida a la Villa ya no hay tramos rotos al azar. La barandilla automática se pone a partir de 1,2 m de caída (antes, 1,6). | `bahia_zonas.py` (`pretil`, `barandilla_vacio`) |
| Un cubo en cada campana | Era un bloque de piedra de 2,4 m junto a cada campana (una «casa partida»). Se quitó: el Campanario pasa de 2052 a 2032 caras, justo esos cuatro bloques. | `bahia_zonas.py` (`zona_campanario`) |
| Al inicio de la Bahía no aparece qué mundo es | El título del HUD quedaba debajo del fundido negro. Ahora sale la placa «MUNDO 1 · La Bahía del Faro», la misma que en los demás mundos (tipografía Cormorant). | `BahiaSecuencias.cs` |
| La cámara del inicio salta de golpe al farol | El ajuste para no atravesar montañas acercaba la cámara por cualquier obstáculo en el camino. Ahora solo actúa si el obstáculo está a menos de 6 m de la cámara, y nunca por colisionadores invisibles. | `CinematicDirector.cs` |
| Del mundo 4 no se pasa al 5 | Si el final de los Jardines quedaba guardado sin haber hecho el viaje, no había forma de seguir. Ahora, al volver a hablar con Olmo, se lanza el viaje otra vez. Además, un viaje interrumpido ya no deja bloqueado el siguiente. | `A2CorazonDelJardin.cs`, `ViajeEntreMundos.cs` |
| El Reino se presentaba como «MUNDO 6» | Ahora dice «MUNDO 5». | `SesionReino.cs` |
| Mapas (M) distintos y poco claros | Un mapa común con el diseño del Rescoldo: plano carbón, tierra en bandas, caminos ámbar o violeta, lugares con rombo y placa, norte, escala y columna con el nombre del mundo, el objetivo y la leyenda. Lo usan la Bahía, las Ruinas, los Jardines y el Reino. El Rescoldo no cambia. | `UI/PlanoMundoUI.cs` (nuevo), `MapaBahiaUI`, `MapaRuinasUI`, `MapaJardinesUI`, `MapaReinoUI`, `GameHUD.ObjectiveText` |

**Respaldos:**
- `Backups/Mapas_2026-12-14/`: los mapas anteriores.
- `Backups/Bahia_Correcciones_2026-12-14/fbx_v2/`: los FBX antes de esta ronda.
- `Backups/Bahia_Correcciones_2026-12-14/bahia_zonas_antes_barandas.py`.

## Música de los mundos (14-12)

**Canciones:** las de `Assets/05_Audio/Background songs`, por su nombre, todas suaves:

| Mundo | Canción | Cuándo empieza |
|---|---|---|
| La Bahía (mundo 1) | `Mundo1` | Desde «La canción vuelve a oírse en toda la bahía» (acertijo de Noa, bandera `noa.cancion`). Si se carga una partida posterior, desde el principio. |
| El Rescoldo, Las Ruinas, Los Jardines y El Reino | `Mundo2` a `Mundo5` | Desde que se llega. |
| El reencuentro | `Reencuentro` | Empieza cuando aparece la perrita en el horizonte; la de `Mundo5` se apaga con un fundido. |

**Volumen:** 45 % del volumen de música para las canciones de fondo, y como máximo 70 % para el reencuentro. Se ajusta en el recurso `CancionesDelViaje`.

**Cómo está hecho:**
- **Recurso:** `Assets/Resources/Huellas/CancionesDelViaje.asset` referencia los mp3 sin copiarlos.
- **Reproductor:** `Audio/MusicaDelViaje.cs` pone la canción de cada mundo.
- **Director de audio:** `AudioDirector` admite una canción de fondo que los temas de zona no cortan.
- **Reencuentro:** `MusicaReencuentro` usa «Reencuentro».
- **Importación:** las seis canciones pasan a `Streaming`, para no ocupar memoria; antes se descomprimían enteras.

**Respaldos:** `Backups/Musica_2026-12-14/`.
