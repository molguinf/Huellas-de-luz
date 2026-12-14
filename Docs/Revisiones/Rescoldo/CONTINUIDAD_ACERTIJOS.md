# Continuidad de los acertijos de El Rescoldo

## A0 y entrada a Las Celdas

El recorrido limpio en Unity usó eventos de teclado del Input System, completó la llegada, habló con Amparo, recorrió el sendero, activó la cinemática del Umbral y llegó al checkpoint del pie de Las Celdas. Las pruebas previas de Mapa_A0 cubren Q, M y la conversación con Amparo. El mapa, el modelo de Amparo y su acertijo quedaron en los archivos que ya tenían.

El límite del corredor original dejaba un corte al pie. Una sonda de Unity mostró que el terreno de la terraza sube de alrededor de 0 m a 6 m bajo la línea directa del acceso. A1 abre un área local desde el checkpoint y añade una rampa exterior y una pasarela elevada sobre el talud. El terreno y la arquitectura existentes se conservaron.

## A1 · Los contrapesos de Las Celdas

- Estado inicial de cada cesta: vacía. Cada palada añade un tramo y dos paladas la dejan llena. La protagonista lleva una palada a la vez. El montón de la galería de 6 m siempre está disponible. E permite recoger, devolver, depositar o retirar en los puntos señalados.
- Las cotas son 6, 22, 40, 60 y 80 m. Cada cabina se puede llamar desde su muelle. Una vez a bordo, E permite elegir subir o bajar acercándose al mando correspondiente. Las cadenas, plataformas, contrapesos y colisiones se desplazan juntas.
- La solución es llenar I y II, llevar dos paladas a III y subir por III hasta la puerta de Lía. La cesta grande exige las dos pequeñas llenas. Los traslados de ceniza pueden corregirse retirando una palada y devolviéndola o pasando a otra cesta.
- Al alcanzar la galería alta se encienden los cinco faroles y se abre la puerta. El diálogo con Lía confirma la resolución. Su salida lleva al mirador, los ascensores quedan disponibles como atajo y se guarda la galería alta.
- Política aprobada: cada cambio confirmado guarda juntas las tres cargas y la palada transportada. Al cargar a mitad de A1 se vuelve al checkpoint del pie con las cargas conservadas y las cabinas en su primera parada. La resolución y el checkpoint alto se guardan en la misma actualización. La luz, la apertura, el atajo y la ubicación final de Lía se reconstruyen al cargar.
- Q sigue señalando el destino del estado actual y solicita ayudas graduadas. El Cuaderno registra el eco, la transformación y el mirador.

## Archivos

- Nuevos: `Assets/01_Scripts/Rescoldo/A1Celdas.cs`, `InteractuableCeldas.cs`, `RescoldoA1Prueba.cs` y `Assets/01_Scripts/Editor/RescoldoA1Instalacion.cs`, con sus metadatos.
- Integración local: `ContenidoRescoldo.cs`, `RescoldoSesion.cs`, `ProgresoRescoldo.cs`, `PuntoSeguroCeniza.cs`, `RegresoDeCeniza.cs`, `LimiteDeVista.cs`, `LlamadaRescoldo.cs` y `MapaRescoldoUI.cs`, bajo `Assets/01_Scripts/Rescoldo/`.
- `Assets/00_Scenes/Mundo2_Rescoldo.unity` incluye la raíz de A1 y las referencias a materiales. Los mecanismos y los modelos de Lía y los ecos se ensamblan al entrar en la escena. Respaldo previo en `Backups/Rescoldo_A1_20261129_231644/`.

## Pruebas dentro de Unity

- Partida nueva por teclado: A0, checkpoint del pie, eco, depósito sin ceniza, retiro de palada, corrección, guardar y cargar una cesta a medias, llenado de las tres cestas, viajes, ascenso a 80 m, diálogo con Lía y guardado de la resolución. El primer recorrido resolvió A1 y detectó una unión estrecha al salir al mirador. [Registro](A1/recorrido.txt)
- Después de ensanchar esa unión, una reapertura real desde disco confirmó la galería alta, cinco faroles encendidos, salida abierta, acceso al mirador, recuperación tras una caída y descenso por los tres ascensores. [Registro de reapertura anterior](A1/reapertura_previa.txt)
- Capturas de Play Mode: [galería inferior](A1/01_galeria_inferior.jpg), [cota 80 m](A1/02_puerta_de_lia.jpg) y [mirador](A1/03_mirador.jpg).

## Pendientes y siguiente tarea

Los efectos de paladas, cadenas y campana están implementados. Las ranuras de ambiente de cuerdas y recompensa musical quedan preparadas para las pistas aprobadas, que aún no están en Assets/05_Audio. La partida de prueba cubre el recorrido y la recuperación, pero no mide rendimiento en una build.

El punto jugable final de A1 es el mirador. Desde allí se señala la Cantera de Obsidiana al este, más allá de la Fragua. Siguiente tarea: al iniciar A2, conectar la salida de Las Celdas con el acceso transitable por los puentes hacia la Cantera. La salida de Lía del rellano se muestra al finalizar su diálogo. Su llegada al Pie de la Escala ocurre fuera de cámara.

Última acción: reapertura de la partida resuelta tras añadir la ubicación final de Lía al Pie de la Escala.

Validación final: la última reapertura confirmó diez comprobaciones, incluida la presencia de Lía al Pie de la Escala y el descenso por los tres ascensores tras una caída recuperada. [Registro final](A1/reapertura.txt)

## A2 y A3 · Cantera de Obsidiana y Los Fuelles

- Desde el mirador de Las Celdas se habilita el paso oriental por los puentes que rodean la Fragua. La terraza de interacción de la cantera queda en el borde interior de los bancales y la de los Fuelles queda sobre la piedra existente. La Cornisa del Viento se abre al resolver A2.
- A2: habla con Vera y limpia tres fragmentos por recuerdo. Al entrar a 1,5 m de la silla se activa una cámara a 1,55 m. Los trazos están proyectados sobre piezas que quedan a distintas profundidades. Se confirma la mirada dentro de 12°. Q ayuda a encontrar el encuadre y Esc cierra la vista. El diálogo final quita el velo, abre el Jardín de Vidrio y enciende progresivamente la veta.
- A3: Damián explica la respiración de tres fuelles con periodos de 3, 4 y 6 s. La boca se llena de ámbar y suena un golpe. Cada ventana dura 0,6 s. Se requieren cuatro aciertos por fuelle y cada pulsación incorrecta resta una marca. Tras el último diálogo vuelve el aire y se habilita el descenso al Pie de la Escala.
- Tanto los estados intermedios como las transformaciones se guardan en ProgresoRescoldo. Hay checkpoints en la cantera, los Fuelles y el Pie. La integración se activa desde la sesión de la escena existente.
- Archivos principales: PasoRescoldo.cs, ObsidianaA2.cs y FuellesA3.cs. Ajustes de integración en RescoldoSesion, LimiteDeVista, LlamadaRescoldo, ContenidoRescoldo, MapaRescoldoUI y ProgresoRescoldo. RescoldoA23Prueba.cs ejecuta una prueba dirigida con partida aislada.
- Pendiente para una revisión artística: inspeccionar a pie el recorrido continuo por los puentes y la cornisa, y comprobar los encuadres y el audio en una partida normal. A4 empieza en el Pie y no se implementó aquí.
- La prueba dirigida en Play Mode pasó 18 comprobaciones. Confirmó las tres miradas con entrada del ratón, los tres ritmos, la apertura de la Cornisa, el descenso y la persistencia. Se usó posicionamiento directo para aislar los puntos de interacción. [Registro](A2_A3_prueba.txt)

## A4 a A6 · Cierre de El Rescoldo

- En el Pie de la Escala se recogen los testimonios y se emparejan las brasas con sus lugares. Una marca incorrecta se puede corregir. El eco completo enciende la Fragua tras recuperar el fuego y el aire en A2 y A3.
- La corriente lleva al Vado. Las piedras, dos corrientes y puntos de recuperación conducen al Rellano, donde Bastián da paso a la Gran Escala. La guía de Q y el plano acompañan el avance.
- Al final de la Gran Escala, se cae a la repisa del yunque, se forja la correa para subir hasta el Guardián y se cruza la Puerta del Alba. El cierre queda en el guardado. La Puerta carga Las Ruinas del Recuerdo, registrada como `Mundo3_RuinasDelRecuerdo` en Build Settings.
- El Cuaderno registra las hojas y los hallazgos opcionales. El cierre se puede alcanzar por la ruta principal.
- La [prueba dirigida](A4_A6_prueba.txt) usa posicionamiento directo para comprobar las interacciones, los viajes guiados, el cierre y el guardado. La [prueba física del Vado](A4_A6_recorrido.txt) confirmó 28 saltos y detectó la unión con el Rellano, que se corrigió en el apoyo de llegada.
- La [prueba física desde la última piedra](A6_escalada.txt) confirmó la llegada al Rellano, la subida completa, la caída a la repisa, el uso del yunque, el cruce de la Puerta y la restauración del cierre. Esta partida de prueba precarga A4 y las dos columnas del Vado.

## 2026-12-09 — Entrada a la Cornisa y salida al Mundo 3

El mirador de las Celdas y el desvío a la Cornisa se unen en un solo rellano. Los tramos del puente empiezan después de la bifurcación. Se retiraron los pretiles que se cruzaban en los empalmes del Rellano con el arranque de la Gran Escala y se añadieron faroles en los primeros peldaños.

La repisa exhibe la correa y la hebilla sobre el yunque, con un farol y marcas en el suelo. Cuando aparecen las gradas, su llegada al Borde queda dentro del hueco del arco: se desplazaron ambas jambas del modelo de la Puerta del Alba. Una sonda sobre el FBX original detectó una jamba a la altura de los pies, el torso y la cabeza, y la misma sonda sobre el FBX nuevo deja el paso libre. La superficie transitable del Borde se une con la rampa mediante una colisión horizontal al ras del último peldaño.

La Puerta del Alba guarda el cierre de El Rescoldo, muestra el título de Las Ruinas del Recuerdo y carga `Mundo3_RuinasDelRecuerdo`. La escena está registrada en Build Settings. Respaldo en `Backups/Rescoldo_Final_Recorrido_2026-12-09/`.
