# Continuidad del pulido de Bahía

Documento corto para retomar el trabajo en otra conversación sin releer la anterior.
Leer esto, `git status` y solo los archivos citados.

## Encargo

Pulido integral del Mundo 1 (Bahía) sin cambiar su estética aprobada: mapa y rutas, acertijo de Noa
(campanas y cuerdas), cámaras de las campanas, quitar asientos de contemplación, terreno y colisiones,
canales de agua, descenso al puerto (secuencia memorable), interfaz y textos, progresión y checkpoints.
Objetivo final: partida automática continua desde el despertar hasta el faro, sin fallos.

## Restricciones vigentes

- No tocar El Rescoldo, el prefab de la protagonista, su controlador ni sus animaciones compartidas, ni el menú.
- `PlayerController.cs` ya tenía un cambio sin commit (aterrizaje en el mismo fotograma) antes de 2026-11-29: no es nuestro, no revertir.
- Sin commits, merges, cambios de rama ni operaciones destructivas de Git. No cerrar el Editor de la usuaria.
- No sobrescribir respaldos. Respaldo nuevo de esta sesión: `Backups/Bahia_Pulido_2026-11-29/`.
- Música: solo fragmentos del tema del vínculo; el tema completo se reserva para el reencuentro final.

## Herramientas

- Partida: `bash Tools/unity_batch.sh Logs/X.log -executeMethod HuellasDeLuz.EditorTools.BahiaTests.RunPlaythrough -bahiatest -report Docs/Revisiones/Bahia/Pulido_Partida/informe.txt [-rapido] [-desde N]`
  (etapas 0..8: Orilla, Marisma, Villa, Jardines, Campanario, Reloj, Puerto, Galerías, Faro).
- Sonda de alturas (nueva): `-executeMethod HuellasDeLuz.EditorTools.BahiaAuditoria.Sonda -box x0,z0,x1,z1 -paso 0.5 -quit`; resultado en el log tras «BAHIA sonda».
- Fotos: `BahiaAuditoria.Fotos -shot nombre:x,y,z:x,y,z`. Auditoría física: `BahiaAuditoria.Batch -out carpeta`.
- Un solo modelo de zona en Blender: script que importa `Tools/Blender/Orilla/bahia_zonas.py` y llama `L.limpiar(); zona_paso()`
  (`blender -b --factory-startup --python ...`, Blender 4.3).

## Registro

### 2026-11-29 — Atasco entre Tadeo y el rellano de la Marisma
- Causa real (no del bot): el camino del Paso llegaba 1,2 m por debajo de la losa del rellano (60,2 m), contra una cara
  vertical; y el poste oscuro de la esquina quedaba 1,1 m fuera de la losa, flotando sobre el camino.
- Corrección en el origen: `bahia_zonas.py` → `escalera_rellano()` (peldaños de 0,22 m × 0,32 m, 3,4 m de ancho, de piedra)
  y postes recolocados sobre la losa, flanqueando la escalera como un portal (en la salida, dentro de la losa).
  Reexportado solo `Assets/04_Models/Orilla/Zona_Paso.fbx` (misma ruta y .meta). Sonda: rampa continua 56,5 → 60,2 m.
- `BahiaAuditoria.cs`: añadida `Sonda()`.

### 2026-11-29 — Partida 3 (desde el despertar, `-rapido`)
- Informe guardado en `Docs/Revisiones/Bahia/Pulido_Partida/informe_partida3.txt`. Log `Logs/Bahia_Partida_3.log`.
- Correcto: Orilla, Marisma (rellano con escalera ya transitable), Villa, Jardines (todas las soluciones falsas rechazadas,
  camino largo correcto), Campanario (4 campanas, cuerdas, melodía errónea rechazada, canción completa), Reloj,
  Puerto hasta la reja (descenso automático 17,6 s con control devuelto, mural, carta, barca, marea).
- Rendimiento: media 57,5 FPS, 1 % peor 32,7 FPS (640×480).
- Único fallo: «Cruzar la puerta». Era de la prueba: el descenso arranca solo al cruzar la Puerta del Viento y se lleva a la
  protagonista antes de que el bot «llegue» al punto. Corregido en `BahiaAutotest.Partida.cs`: ahora anda hacia la puerta y
  exige que el descenso empiece solo (comprobación más estricta, sin teletransporte ni tolerancias).
- Villa (285.7, 87.6, 286.4) → mesa: sonda = terreno liso y continuo, sin obstáculo. Parón puntual tras la escena del
  carillón, el bot siguió. Sin defecto de geometría; a observar en partidas manuales.
- Los ecos peregrinos de la Marisma no tienen colisión (descartados como causa de las alarmas «rápido»).
- Nota de herramienta: `unity_batch.sh` con rutas relativas en `-logFile`/`-report` hizo que Unity se cerrara al arrancar;
  usar rutas absolutas.
- Causa real de los cierres al arrancar: Codex ejecuta Unity en batch sobre el mismo proyecto (El Rescoldo). Dos instancias
  no pueden abrirlo a la vez. Antes de lanzar, comprobar `tasklist | grep -i unity.exe` y esperar; no cerrar sus procesos.
- `BahiaAutotest.cs`: el aviso «rápido» ahora anota posición previa, dt, fotograma, suelo y guiada.

### 2026-11-30 — Partida 4 (`-desde 6`), informe en `Pulido_Partida/informe_partida4.txt`
- Puerto completo (descenso arranca solo al cruzar la puerta, 17,5 s, control devuelto), Galerías completas, llegada al Cabo.
- Faro: rampa, terraza, tres espejos, rito correcto y rechazos correctos. Rendimiento 56,5 FPS media, 38,0 FPS 1 % peor.
- Fallo real: la escalera ceremonial apuntaba al borde interior de la rampa (142 m) y cruzaba el exterior 4 m por debajo;
  arriba se chocaba con la panza de la rampa (el bot solo siguió porque la niebla lo devolvió a un punto seguro sobre la
  rampa). Corregido en `bahia_zonas.py` (`zona_cabo`): termina en r = 34,4 m a la altura de la rampa, 110 peldaños.
  Reexportado solo `Zona_Cabo.fbx` (respaldo del anterior en `Backups/Bahia_Pulido_2026-11-29/`). Sonda: unión continua 141,5 m.
- Fallo del bot: «Al cuarto espejo» chocaba con un pináculo del balcón (r = 19,5, 0,8 m de radio) en diagonal. `IrTerraza`
  rodea ahora hasta el ángulo del destino por r = 21 y entra en radial.

### 2026-11-30 — Partida 5 (`-desde 8`)
- La escalera nueva funciona (el bot pisa la rampa a 141,2 m). Su «fallo» era del destino de la prueba: `Rampa_Inicio`
  (r = 30) queda dentro del muro inclinado de la torre (~152 m). La prueba sube ahora hasta r = 33,5 sobre la rampa.
- «brasero» sin foco: lo provocó la entrada radial del bot (se paraba junto al espejo del mismo ángulo). La entrada radial
  queda solo para el cuarto espejo (`IrTerraza(..., radial: true)`).
- Avisos «rápido»: velocidad media normal (≈8,5 m/s), pero hay fotogramas sueltos de 0,5–0,7 m en suelo llano. Hipótesis:
  `PlayerController` copia `controller.velocity` tras chocar de lado y amplifica correcciones de la cápsula. Es el controlador
  compartido: NO modificar sin autorización. El aviso registra ahora `vel cc` para confirmarlo.

### 2026-11-30 — Partida 6 (`-desde 8`)
- Escalera nueva: el bot pisa la rampa. Fallo real siguiente: la abertura del pretil de la rampa medía 18 m (escalera 7,2 m):
  a los lados se caía. `bahia_hitos.py`: abertura `3 <= i < 6` (≈9,5 m, centrada en la escalera). Antes de exportar se
  comprobó que el script sin cambios genera la misma geometría que el FBX instalado (29 940 vértices, mismos límites).
  Reexportado solo `Bahia_Hitos.fbx` (respaldo en `Backups/Bahia_Pulido_2026-11-29/`).
- Prueba: puntos de la rampa a r + 3 (centro de lo transitable; al pie la falda de la torre cubre r - 1 .. r + 1).
- Avisos «rápido»: `vel cc` ≈ 7 m/s (normal) con saltos de 0,7 m entre muestras → no es el controlador. La medición pasa a
  `LateUpdate` del autotest. Descartado: `LimiteDeVista` (solo en El Rescoldo), teletransportes ocultos (no hay).

### 2026-11-30 — Partida 7 (`-desde 8`)
- Avisos «rápido» resueltos: medidos en `LateUpdate` solo quedan teletransportes legítimos (inicio de etapa, regresos).
  Eran un artefacto de la medición; no hay tirones reales y `PlayerController` queda descartado.
- Fallo real: la escalera (7,2 m) llegaba casi en radial a una abertura de pretil de ≈9,5 m (tramos de 3,2 m, no se puede
  afinar más): al oeste de la llegada quedaba una franja sin pretil ni suelo y, al girar hacia la subida, se caía.
  `zona_cabo`: escalera de 10,4 m (postes a ±5,5 m) que termina en r = 33 (2 m dentro de la rampa). Reexportado `Zona_Cabo.fbx`.

### 2026-11-30 — Partida 8 (`-desde 8`)
- La escalera ancha empeoró la llegada: la rampa sube un 26 % con la espiral y una escalera recta (peldaños horizontales)
  quedaba 1-2 m por debajo del borde en el lado de subida, con hueco al lado. Solución en `zona_cabo`: la escalera acaba en
  r = 38 y `rellano_rampa()` (nuevo) tiende un rellano reglado de 3 m: horizontal en el último peldaño y, en el borde
  (r = 34,9), a la altura de la rampa en cada ángulo, con el ancho exacto de la abertura del pretil (tramos 3..5).
  Costados con paños verticales. Reexportado `Zona_Cabo.fbx` (2758 caras).

### 2026-11-30 — Partida 9 (`-desde 8`)
- Llegada escalera → rampa correcta (sonda continua 141,4 → 142,4 m); sube la espiral hasta 200 m.
- Fallo real: el arbotante de 210° bajaba sobre la rampa a ~200 m (tubo de ~4 m, holgura < 1 m en la mitad exterior).
  `bahia_hitos.py`: `invade_rampa()` corta un arbotante donde entraría en el paso de la rampa (suelo + 2,6 m). Recortados
  solo los tramos finales junto a la torre: arbotante 2 (3 de 14 puntos), 3 (2) y 4 (1). Reexportado `Bahia_Hitos.fbx`
  (7422 caras). PENDIENTE: que la usuaria revise la silueta del faro al jugar.

### 2026-11-30 — Partida 10 (`-desde 8`): Faro «RESULTADO: todo correcto»
- Rampa, terraza, cuatro espejos, rito (rechaza errores), faro encendido, almas, Guardián, Escalera y final; caminos de la
  Llamada entre todos los hitos. Informe en `Pulido_Partida/informe_faro_ok.txt`. 54,0 FPS media, 29,3 FPS 1 % peor.
- Nueva comprobación de guardado y carga: `BahiaAutotest.Guardado.cs` (`Recargar()`, tras el Reloj en la partida continua):
  lee el guardado automático, carga desde disco, recarga la escena y comprueba banderas, marea, checkpoint y objetivo.

### 2026-11-30 — Partida continua 1 (desde 0, sin `-rapido`), informe `Pulido_Partida/informe_final_1.txt`
- Orilla → Reloj correctos. Guardado y carga correctos (38/38 banderas, marea, checkpoint, objetivo).
- Problema real: tras dar cuerda al reloj (Villa) se retomaba en la Piedra del Campanario, lejos; el bot cayó al volver en
  línea recta. `RelojCerradura.cs`: al dar cuerda activa la Piedra de la Villa (`Checkpoint.Activate()`) y luego la bandera.
  Prueba: exige retomar en «villa» y vuelve a la Puerta siguiendo `Llamada.Camino()`.
- Protección: protagonista y compartidos 170/170 idénticos al respaldo. Rescoldo: 15 archivos cambiados por Codex
  (29-11 23:21-23:23); ninguno editado en este pulido.

### 2026-11-30 — Partida continua 2 (desde 0, sin `-rapido`), informe `Pulido_Partida/informe_final_2.txt`
- Correcto hasta la terraza del Faro: Orilla, Marisma, Villa, Jardines, Campanario, Reloj, Guardado (retoma en «villa»,
  la Llamada indica la Puerta), Puerto, Galerías, escalera nueva, rampa completa y tres espejos. 58,3 FPS media, 46,2 1 % peor.
- Bloqueo: al encender el tercer brasero en orden equivocado, `Pulsar` quedó esperando a que se cerrara un diálogo
  (`hud.IsDialogueOpen`) hasta el tiempo máximo. El rito no abre diálogos: origen desconocido.
- `Pulsar` ahora corta a los 40 s y describe el diálogo (textos visibles, interactor, escena en curso, nº de HUD).

- Faro solo sin `-rapido`: «todo correcto» → el bloqueo del diálogo está ligado a la recarga de escena. Suscripciones a
  `GameState.FlagSet` revisadas: todas se liberan en `OnDestroy`/`OnDisable`; no hay objetos `DontDestroyOnLoad` salvo el autotest.
- Prueba: inicio de la etapa Reloj (`-desde 5`) corregido a lo alto de la escala de Noa (antes junto a Eloy, incoherente).
- `-desde 5 -rapido`: recarga correcta (31 banderas, marea, «villa», objetivo); fallo del bot en «Vuelta del muelle»
  (daba la cabeza del muelle por alcanzada 2 m antes y giraba en diagonal, se salía por el costado; la niebla lo devolvió).
  Ahora sube por el muelle hasta el puerto con tolerancia 0,8 m y después gira.

- Vuelta desde la barca: las piedras-plataforma bajan con la marea; la escala de la dársena solo sirve con nivel < −2.
  La prueba vuelve por las piedras si la marea sigue alta y, si baja, espera y sube por la escala (no hay bloqueo).
- `-desde 5 -rapido` con recarga: Reloj → Guardado → Puerto → Galerías → Faro, «RESULTADO: todo correcto»
  (`Pulido_Partida/informe_recarga_ok.txt`, 56,6 FPS media). El diálogo bloqueado no se reprodujo.

### 2026-11-30 — Partida continua 3 (desde 0, sin `-rapido`), informe `Pulido_Partida/informe_final_3.txt`
- Fallo del bot en el Campanario: tras la canción iba a Noa en línea recta y empujaba `Pie_Partitura` (3,6 m, entre las
  cuerdas y Noa). Ahora la rodea por el este. Antes pasaba por la posición en que acababa de tocar.
- Observación para la usuaria: en los peñascos de las campanas el bot cae 3 veces (la niebla lo devuelve) y el último salto
  a cada campana siempre necesita un reintento, en todas las partidas. Valorar la dificultad al jugar.

- `-desde 4 -rapido`: Campanario (con el rodeo), Reloj y Guardado correctos. Defecto real (anterior al pulido): la escala
  de la barca se creaba en `BahiaMapa.Barca` (y = 0) con la barca 8 m más abajo, y viajaba siempre 8 m por encima de la
  cubierta: nunca se podía usar y, con marea baja, había que esperar a la siguiente marea alta para salir de la barca.
  `EscalaBarca.cs` se coloca sobre la cubierta en `Start`; `BahiaBuilder.Mundo.cs` la crea ya ahí.

## Estado

- Última acción: la usuaria pidió parar las pruebas (2026-11-30). Se detuvo la prueba `-desde 5 -rapido`
  (`Logs/Bahia_Escala.log`) a medio arrancar: la corrección de la escala está SIN VALIDAR.
- Siguiente acción (cuando la usuaria lo autorice): `-desde 5 -rapido` para validar la escala; después, partida continua
  desde 0 sin `-rapido`.
- Siguiente acción: leer el informe. Si sale «todo correcto», informe final. Si aparece «Un diálogo no se cierra», su texto
  indica el origen.
- Siguiente acción: leer el informe; si todo correcto, comprobar la protección de El Rescoldo (SHA-256) y redactar el informe final.
- Siguiente acción: si el Faro pasa, partida continua final desde 0 sin `-rapido` (esperando a que Codex libere Unity).
- Pendiente: alarma «rápido: 30–50 m/s» con mando en reposo (Marisma, Jardines); revisar si es un salto visible de posición.

## 2026-12-07 — Correcciones de la partida real en el Puerto y las Galerías

Se revisaron las cuatro capturas y los comentarios de `capturas_problemas.docx`. Se intervino la escena existente, su constructor y los modelos locales del recorrido. El respaldo de los archivos anteriores a esta intervención está en `Backups/Bahia_Jugabilidad_2026-12-07/`.

- **Mural del puerto.** El frente original estaba a más de dos metros sobre la altura de referencia del suelo y quedaba junto al talud. Varias piezas eran caras delgadas y el punto de lectura y el destino de Q no coincidían. El tríptico queda en la plaza, sobre un basamento y orientado hacia ella, con el punto de lectura en `(384, 4.2, 196)`. Las teselas muestran el lucero y la barca alta junto a la argolla, la cadena tensa con la marea baja y la gente entrando por la reja. Las tres líneas de nivel y los relieves continúan explicando el mecanismo original.
- **Descenso.** El camino tallado ya existía, pero las losas dispersas seguían la rejilla de terreno y el tramo junto a la dársena se confundía con los desniveles y las nubes. El recorrido conserva su eje y ahora tiene pavimento continuo, bordes claros, hitos bajos de cantería y un acceso desde la vuelta por detrás de la dársena. La unión final enlaza con el suelo de la bóveda antes de que termine la loseta exterior.
- **Entrada.** La reja se mantiene en `(630, -14, 257)`. La rampa y la embocadura anteriores se montaban sobre el comienzo de la cueva; su interior tenía poca luz y la guía terminaba en la reja. El portal ganó jambas, una ojiva y un alojamiento para el rastrillo. Dentro se ven los hitos de piedra y la luz que lleva hacia la sala del ascua. Suena el hierro desde el portal, y el mar de nubes se corta detrás del arco para respetar la bóveda.
- **Marea y recuperación.** `reja.abierta` registra que el peso de la barca ya accionó el mecanismo, y se conserva en los guardados. `AccesoGalerias` mueve la reja con el nivel actual y consulta la posición para elegir entre esperar junto a las losas, recorrer la bajamar, cruzar el portal o buscar el ascua. Al amarrar se registra la Piedra del Puerto. Si la subida alcanza a la protagonista, el retorno busca terreno seguro y explica dónde esperar. Tras la reja rige el refugio de la bóveda; la Piedra de las Galerías sigue guardando el avance más adentro.
- **Medallón y ayuda.** Q lleva al frente del mural, al eco y al embarque según el objetivo. Con la barca amarrada indica dónde esperar y, en bajamar, sigue la vuelta de la dársena y las losas hasta el portal. Desde dentro señala el nicho de Ilen. Las pistas progresivas se actualizan con el objetivo y el anuncio de zona requiere haber resuelto la reja.

### Recorrido

Tras poner en marcha el reloj, toma la Puerta del Viento al puerto. Lee el mural y escucha el eco del muelle. Embarca y amarra la barca cuando la marea esté alta. Vuelve al muelle y, si ya baja, usa la escala de la barca. Rodea la dársena por tierra y espera junto a las primeras losas. Cuando se descubran, síguelas hasta la ojiva, cruza la reja y baja por la bóveda hasta el ascua de Ilen. Si sube la marea antes de cruzar, busca otra vez el inicio de las losas y espera el siguiente ciclo.

### Verificación

- Se compilaron con Roslyn los ensamblados de juego y de editor usando las referencias del proyecto Unity 6000.5.5f1.
- Los FBX se reimportaron en Blender para revisar las caras del mural, la línea de visión desde la plaza, el pavimento y el suelo y gálibo de la embocadura, incluyendo las mallas del terreno de Bahía.
- La prueba de Galerías ahora camina sin saltos automáticos y, en `-desde 7 -rapido`, fuerza una crecida y comprueba el retorno a tierra, el objetivo y el destino de Q. El intento de ejecutarla terminó antes de cargar la escena por falta de licencia del Editor (código 198 en modo batch). Quedan pendientes Play Mode, el encuadre real de Cinemachine, el aspecto y el audio en Unity, y la partida completa de principio a fin.

## 2026-12-08 — Campanario, ciclo del Puerto y fondo de las Galerías

- **Campanas de Noa.** Los marcos estaban desplazados unos metros y giraban al azar. Los cuatro pórticos quedan sobre el centro de las campanas, orientados hacia el último peñasco de acceso y con el dintel y el herraje ajustados a cada tamaño. Se conserva la semilla de los peñascos, sus saltos y las cuatro cuerdas.
- **Puerto.** La marea pasa de 80 a 20 segundos de reposo en las fases media y alta, de 22 a 12 segundos de transición y mantiene 47 segundos de bajamar. Con la barca amarrada, el reloj de la bajamar se detiene mientras se pisa la calzada y deja al menos 12 segundos antes de que comience a subir al salir de ella. La Puerta del Viento se abre al arrancar el reloj, con hojas articuladas, banderines y una bruma baja sobre la dársena que se disipa.
- **Ramal de Bruma.** Conexión ancha y a nivel con la sala principal, luces bajas de piedra y un cierre de roca detrás de Bruma. El ramal queda opcional.
- **Grieta.** Sala final cerrada, receptáculo de piedra en el anillo y luz de llegada. El techo deja abierto el pozo de la columna. La protagonista acerca el ascua al receptáculo con E y entra en la luz para subir al Cabo.
- **Viento y recuperación del ascua.** Las calmas duran 13 segundos, los refugios tienen suelo más ancho y el HUD enseña a leer el polvo. Si se apaga el ascua, el objetivo y Q llevan a su último nicho. Se conserva el reto de aprovechar las pausas del viento.

Respaldo previo en `Backups/Bahia_Jugabilidad_2026-12-08/`. Las sondas en los FBX reimportados confirmaron las cuatro vigas sobre el eje de las campanas, la unión sin huecos del ramal, el suelo ante la grieta y los cierres de roca en ambos fondos. Los ensamblados de juego y editor se compilaron con las referencias de Unity.

En Unity, `-desde 7 -rapido` verificó la crecida forzada y la recuperación, un cruce de la calzada de unos 68 segundos sin saltos ni caídas, el apagado y la recuperación del ascua, la ida y vuelta de Bruma, las tres corrientes y la llegada al Cabo. El ascenso reveló que el retorno de marea podía activarse dentro del pozo. `RegresoDeMarea` queda suspendido durante el ascenso de la columna. Se añadió la prueba enfocada `-bahiatest -prueba grieta`.
La prueba enfocada terminó con «RESULTADO: todo correcto»: la columna atravesó el nivel de las nubes y dejó a la protagonista en el Cabo con cero retornos.

## 2026-12-09 — Pistas de los espejos y la lente del faro

- En la llegada a la terraza, la inscripción de Ilen explica cómo orientar los espejos y luego encender los braseros. Los símbolos del reloj, el árbol y la campana se repiten en la inscripción y en los braseros, junto a su orden.
- El texto de interacción conserva el destino actual mientras la protagonista está junto al espejo. Una nota suave y unas motas doradas confirman la orientación correcta. Si falla el orden, el aviso remite a la inscripción.
- Tras las tres luces aparece la figura de cinco estrellas en el marco del espejo de la Huella, con la indicación «Este». Su posición correcta apunta a la constelación de la escena. La lente tiene un pedestal visible y, al acertar, se ilumina con el rótulo «[E] Encender». El objetivo del HUD cambia del espejo al pedestal.
- Respaldo previo en `Backups/Bahia_Faro_2026-12-09/`. La prueba enfocada se lanza con `-bahiatest -prueba huella`.
Unity confirmó con «RESULTADO: todo correcto» el objetivo previo al giro, la indicación de la constelación, el cambio de objetivo al pedestal y el encendido de la lente.

### Revisión del tramo final y continuidad con El Rescoldo

La inscripción de Ilen se integró en el muro del faro que queda frente al desembarco de la rampa. La Escalera de luz cede el control durante la secuencia, coloca a la protagonista sobre el último rellano antes del arco y la mantiene allí durante el fundido. La pausa incluye «Reiniciar mundo», con confirmación y alcance exclusivo a Bahía.

En El Rescoldo, el plano del Umbral del Llano muestra un título. Dos costras nuevas a los lados de las losas después de Amparo tienen huecos de aproximadamente un metro, medidos en los FBX reimportados. Las Celdas tienen faroles de acceso, contrapesos identificados, ceniza de reserva a 40 m y una celda con fondo detrás de la puerta de Lía. El puente oriental comparte piso y pretil de piedra y la Fragua dispone de apoyo continuo entre sus anillos. El menú de El Rescoldo ofrece las mismas acciones de pausa, con el guardado al salir.
Verificado en Unity: A0 y A1 completados hasta el mirador, con los ascensores a 60 y 80 m. En una segunda prueba se recorrió el puente oriental en los dos sentidos, pasando por la Fragua y activando el checkpoint de la Cantera. El punto final de la Escalera se contrastó con el suelo del FBX del Umbral.
