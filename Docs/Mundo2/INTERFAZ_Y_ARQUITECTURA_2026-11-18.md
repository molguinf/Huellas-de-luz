# El Rescoldo — Interfaz funcional y arquitectura local

Fecha: 2026-11-18. Referencia visual aprobada: `propuesta-interfaz-rescoldo.html`, con los ajustes de la usuaria: objetivos temporales, HUD discreto, diario ligado a descubrimientos y E únicamente con una interacción válida.


**Actualización vigente — 2026-11-23:** el objetivo pendiente permanece visible durante la exploración. Q activa la señal propia de Rescoldo y M abre un esquema de la caldera con la posición del jugador y las zonas aún inaccesibles. Esta decisión sustituye el comportamiento temporal aprobado el 18 de noviembre. Véase la sección final de orientación.

## Alcance

Esta etapa incorpora interfaz y estado propios a `Assets/00_Scenes/Mundo2_Rescoldo.unity`. No reconstruye terreno, no ejecuta `RescoldoBuilder.Build`, no modifica Bahía, sus sistemas, los prefabs compartidos, modelos, materiales o cámaras. No implementa A0–A6.

El plan de archivos y componentes se presentó en la conversación antes de editar. El cambio de archivo de guardado respecto de la propuesta inicial de auditoría es deliberado: la usuaria solicita sistemas propios y prohíbe modificar sistemas compartidos. Un estado lateral de Rescoldo permite conservar valores intermedios sin cambiar el formato de `SaveSystem` ni tocar `partida.json`. La futura continuidad entre mundos y su integración con el menú general requerirán una revisión específica.

## Interfaz implementada

- uGUI dentro de Unity, construida por `RescoldoHUD`; sin dependencias de `GameHUD`, `UiKit`, `PauseMenu`, `QuestDirector` o `Guion`.
- Superficies violeta carbón, texto claro y acentos ámbar. Resolución de referencia 1920×1080 con `CanvasScaler`.
- Objetivo inicial y recordatorio posterior al encuentro con el Guardián: permanecen visibles durante la exploración desde la actualización del 2026-11-23. Se pueden recordar desde el Cuaderno. Se ocultan durante los paneles de lectura.
- E solo aparece cuando hay un `InteractuableRescoldo` disponible, dentro del rango, con diferencia de altura admisible y sin una pared interpuesta. Desaparece al alejarse, hablar, abrir paneles o recuperarse de una caída.
- El Guardián existente recibe un componente de conversación en su instancia de escena, no en el FBX ni en su prefab. Su línea procede del diseño aprobado: «Te dije que te esperaría arriba. Esto es arriba, aunque no lo parezca.»
- Diálogo con revelado progresivo. E completa el texto y la siguiente pulsación avanza. Las intervenciones largas se dividen en páginas breves. El personaje y la órbita de cámara quedan bloqueados mientras se lee.
- Cuaderno propio: Pistas / Recuerdos / Páginas, índice y lectura separados con desplazamiento. Solo aparecen entradas descubiertas. Las páginas del Registro tienen un estado vacío; no se inventan hojas recogidas ni contenido de Bahía.
- Descubrimiento de El Ojo al terminar la llegada y registro del encuentro al terminar el diálogo. El diario se reconstruye desde esos identificadores al cargar.
- Pausa local con Reanudar, Cuaderno, Guardar estado y cambio del tamaño del cuerpo de texto. El tamaño usa una preferencia propia `rescoldo.ui.cuerpo`.
- Señal sonora breve de interfaz generada localmente, sin incorporar pistas ni modificar el director de audio compartido.

### Controles de esta etapa

| Control | Acción |
|---|---|
| E | Interactuar con el objetivo válido / completar y avanzar diálogo. |
| Tab | Abrir y cerrar Cuaderno. |
| Esc | Abrir y cerrar pausa; cerrar Cuaderno. No corta el diálogo. |
| Ratón | Selección y desplazamiento en los paneles. |

El soporte verificado se documenta al final. No se presenta como implementada la navegación completa con mando ni la reasignación de controles. Q utiliza `LlamadaRescoldo` desde el 2026-11-23; no se conecta a la Llamada de Bahía.

## Arquitectura y archivos nuevos

Los componentes de ejecución viven en `Assets/01_Scripts/Rescoldo/`, namespace `HuellasDeLuz.Rescoldo`.

| Archivo | Responsabilidad |
|---|---|
| `RescoldoHUD.cs` | Construcción y presentación de HUD, diálogo, Cuaderno y pausa. No decide la historia ni contiene estados de acertijos. |
| `ContenidoRescoldo.cs` | Catálogo local de notas y objetivos de esta etapa. No consulta selectores de otros mundos. |
| `RescoldoSesion.cs` | Composición local, acciones E/Tab/Esc, selección con oclusión, coordinación de movimiento/cámara/tiempo, avisos y guardado por eventos. |
| `InteractuableRescoldo.cs` | Registro de interactuables locales, radio, disponibilidad y punto de interacción. |
| `DialogoRescoldo.cs` | Conversación conectada a un descubrimiento estable. |
| `ProgresoRescoldo.cs` | Banderas idempotentes, valores enteros de progreso, checkpoint local y lectura/escritura segura con respaldo. |
| `TransformacionRescoldo.cs` | Vincular una bandera a geometría y estados visuales; transición al activarse, aplicación instantánea al cargar. No se conecta todavía a transformaciones narrativas del escenario. |
| `PuntoSeguroCeniza.cs` | Checkpoint de Rescoldo con ID estable. Esta etapa solo conecta el punto de El Ojo. |
| `RegresoDeCeniza.cs` | Huellas seguras, rescate y fundido propios. No usa ni hereda de `RegresoDeMarea`. |
| `MarcaSueloRescoldo.cs` | Metadato para excluir superficies futuras del registro de huellas. No implementa una costra ni un acertijo. |
| `RescoldoUIAutotest.cs` | Pruebas de esta etapa en Play Mode; se activa únicamente con `-rescoldo-ui-test`. |

`Assets/01_Scripts/Editor/RescoldoInterfazSetup.cs` instala incrementalmente los componentes y sus referencias en la escena existente. El menú es **Huellas de Luz → Mundo 2 → Instalar interfaz y sesión propia**. Es idempotente: no crea un segundo HUD, un segundo Guardián ni otro checkpoint al repetirse.

### Cambios en archivos existentes

- `LlegadaRescoldo.cs`: propiedad de solo lectura `Terminada`, para que la sesión espere el final real de la llegada.
- `LimiteDeVista.cs`: la caída bajo -20 m se delega a `RegresoDeCeniza` cuando está activo. Sigue vigente la contención radial provisional de 70 m.
- `Mundo2_Rescoldo.unity`: objeto `Sistemas/Rescoldo_Juego`, checkpoint local, componentes sobre las instancias de protagonista y Guardián y referencias serializadas. El `CursorLock` ya existente recibe `managed = true` solo en esta escena; su script no cambia.

No se aplican overrides a ningún prefab de origen. No se mueve ni renombra contenido previo.

## Contrato de estado

Archivo normal: `Application.persistentDataPath/rescoldo_estado_v1.json`. Archivo de pruebas: `rescoldo_ui_autotest.json`, completamente separado. No se leen ni escriben las partidas de Bahía.

Formato inicial:

```text
version: 1
escena: Mundo2_Rescoldo
banderas: lista de IDs estables rescoldo.*
valores: lista de { id: rescoldo.*, valor: entero }
puntoSeguro: ID de un PuntoSeguroCeniza existente
```

- `Activar(id)` solo notifica la primera activación; no duplica descubrimientos ni recompensas.
- `PonerValor(id, valor)` permite preparar estados intermedios, por ejemplo los niveles de una cesta futura. No decide la política de reinicio de A1 ni implementa la mecánica.
- `Cambio` comunica una modificación en juego; `Restaurado` comunica una carga. Los receptores de transformaciones distinguen animación de restauración instantánea.
- La escritura usa temporal y reemplazo con copia del estado anterior. La lectura valida formato, escena, prefijos y duplicados; si el principal falla, intenta el respaldo.
- Si ambos archivos son ilegibles, se muestran datos nuevos en memoria y se bloquea la sobrescritura de los originales. El error permanece visible; no se borra silenciosamente la partida.
- El punto seguro se identifica por ID, no por una posición arbitraria guardada en el aire.
- El guardado se solicita en cambios de progreso, desde pausa, al suspender la aplicación y al salir si hay cambios pendientes. No se escribe cada fotograma.

## Recuperación de caídas

- Anillo de ocho huellas, como máximo una cada 1,2 s, con suelo apoyado, sin resbalar y normal mayor de 0,8.
- Cada huella conserva collider y posición relativa a su transform. El destino se recalcula sobre el soporte actual y se comprueba espacio para la cápsula.
- No se registra mientras la protagonista está guiada o si `RegistroSuspendido` está activo. `MarcaSueloRescoldo` permite excluir futuras costras/columnas cuando se creen.
- Rescate por caída libre superior a 16 m, y < -20 m o deslizamiento prolongado de más de 1,8 s.
- Destino: huella válida más reciente; en su defecto checkpoint local o aparición segura.
- Fundido breve de ceniza y conservación de la orientación y los descubrimientos.

La repisa de A6, las piedras del Vado, las costras y los viajes guiados aún no existen como sistemas funcionales; sus casos específicos no se consideran verificados por probar esta base.

## Revisión y límites pendientes

- A0–A6, la Llamada, las rutas nuevas y las transformaciones narrativas siguen pendientes.
- La columna de luz de llegada, la geometría y la dirección artística del escenario se conservan. Esta etapa no corrige su peso visual.
- La continuidad Bahía → Rescoldo, Continuar desde el menú general y una build de los dos mundos no forman parte de esta instalación local.
- El sistema guarda valores intermedios, pero las políticas de reinicio/carga de cada acertijo deben definirse al implementarlo.
- No se reduce ni sustituye ninguna mecánica aprobada de contrapesos, perspectivas, ritmo, testimonios, corrientes o forja.

## Verificación

**Estado: implementado y verificado en Play Mode del Editor Unity 6000.5.5f1.** La ejecución completa final terminó con 37 comprobaciones correctas y 0 fallos. Una segunda ejecución en un proceso nuevo terminó con 4 comprobaciones correctas y 0 fallos. No se ha generado ni verificado una build independiente en esta etapa.

- [Resultado completo](../Revisiones/Rescoldo/Interfaz_2026-11-18/resultado.txt).
- [Recarga en proceso nuevo](../Revisiones/Rescoldo/Interfaz_2026-11-18/recarga_proceso.txt).
- [Cuaderno renderizado a 1080p](../Revisiones/Rescoldo/Interfaz_2026-11-18/05_cuaderno_1080.png).

### Comportamientos comprobados en ejecución

| Área | Evidencia real |
|---|---|
| Llegada | Se ejecutó la cámara de llegada normal, sin saltarla: movimiento e interacción bloqueados hasta terminar. |
| Interacción | El bot llegó caminando al Guardián; E solo apareció en rango. Un muro físico temporal anuló la interacción. |
| Diálogo | E enviada por Input System abrió la conversación y bloqueó el movimiento. Se completó y registró una sola vez. |
| Legibilidad | Texto largo paginado y altura de subtítulos comprobada a 1280×720. Capturas de Cuaderno a 720p y 1080p inspeccionadas visualmente. |
| Diario y pausa | Tab abrió/cerró el Cuaderno; Esc abrió/cerró la pausa; se comprobaron bloqueo y recuperación del control y `Time.timeScale`. |
| Progreso | Se guardaron y recargaron banderas y un valor intermedio. Una pieza física temporal cambió de posición por un evento; cargar no repitió el evento. |
| Recuperación de archivo | Un principal de pruebas dañado se recuperó desde el respaldo válido. |
| Recuperación física | Caída mayor de 16 m a huella cercana; caída de 4 m sin rescate; huella relativa sobre un soporte que se desplazó. |
| Continuidad | Otro proceso de Unity recuperó los descubrimientos, los valores, la bandera de transformación y el checkpoint; reconstruyó el Cuaderno. |
| Aislamiento | 1057 archivos previamente existentes protegidos comparados por SHA-256: 0 modificaciones. Incluyen Bahía, sus sistemas, prefabs y configuración compartida. |

Las piezas, obstáculos, textos largos y estados `rescoldo.prueba.*` solo existen en el ejecutor y su archivo aislado. No se guardaron en la escena ni se implementó con ellos un acertijo. Las pruebas no ejecutan ni validan las mecánicas futuras de A0–A6.

La primera ejecución detectó un límite del ejecutor en modo lote: no hay GameView dibujado para `ScreenCapture` y las entradas sintéticas respetaban el foco del editor. El ejecutor se adaptó con una copia de `InputSettings` en memoria y renderizado temporal del Canvas vivo por cámara. El juego normal conserva su Canvas Overlay; no se cambia la configuración compartida de entrada.


### Capturas y revisión manual

Las capturas proceden de los componentes de UI vivos durante Play Mode, renderizados a texturas de 1280×720 y 1920×1080. El ejecutor asigna temporalmente el Canvas a la cámara y después lo devuelve a `ScreenSpaceOverlay`. No son HTML ni montajes. El postproceso de esa ruta de captura puede suavizar el texto; el juego utiliza el Canvas Overlay. No se presenta esa captura como una medición exacta de una GameView visible a esas resoluciones en modo lote.

Se inspeccionaron exploración, interacción, diálogo, texto largo y Cuaderno. La valoración final de estilo y comodidad por parte de la usuaria sigue siendo una revisión de producto; no sustituye estas pruebas funcionales.

Durante el desarrollo hubo intentos fallidos del ejecutor: foco de entrada/captura en batch, doble E que reabría la conversación y acceso a botones eliminados durante una captura. Se corrigieron y se repitió la suite completa. Los resultados finales enlazados corresponden a las ejecuciones correctas; los logs previos se conservan en `Logs/Rescoldo_UI_20261118*.log`.

## Cómo revisar en Unity

1. Abrir `Assets/00_Scenes/Mundo2_Rescoldo.unity` y pulsar Play. La instalación ya está guardada en esa escena.
2. Esperar la llegada. El objetivo pendiente permanece visible; Q muestra la señal y M abre el mapa.
3. Acercarse al Guardián; E aparece únicamente cuando se puede hablar. Avanzar y completar la conversación con E.
4. Abrir el Cuaderno con Tab y consultar Pistas / Recuerdos. Páginas conserva su estado vacío.
5. Cerrar con Tab o Esc; comprobar pausa con Esc. Guardar estado desde la pausa y volver a entrar en Play para revisar la continuidad local.

No se debe ejecutar «Construir El Ojo» para revisar esta etapa: ese constructor rehace la vista inicial. Si se instala sobre otra copia conservada de la escena, utilizar el instalador incremental específico.


## Orientación y lectura del mapa — 2026-11-23

Cambio solicitado por la usuaria: recuperar Q, mantener el objetivo pendiente visible y aclarar qué puede recorrerse. No se implementa A0 ni otro acertijo.

### Funcionamiento actual

1. Tras la llegada, el objetivo visible es hablar con el Guardián. Q crea una estela dorada a ras de suelo hasta un punto de interacción cercano al personaje.
2. Al completar la conversación, el objetivo y Q cambian a un punto de observación situado 21 m al norte del Ojo, dentro de la zona transitable actual. Llegar registra `rescoldo.descubrimiento.panorama` y añade una nota de orientación. Es un descubrimiento local, no un acertijo.
3. Después se invita a explorar El Ojo y consultar el mapa. No se ofrecen rutas a las Celdas o a la Fragua como si ya pudieran recorrerse.
4. M abre y cierra la categoría Mapa del Cuaderno. Blanco identifica al jugador; ámbar señala El Ojo disponible; gris identifica lugares lejanos aún inaccesibles. El esquema sitúa Fragua en el centro, Celdas al oeste, Obsidiana al este, Fuelles al noroeste y la Gran Escala al norte/noreste.
5. Q no se activa durante diálogo, mapa, pausa, viaje guiado o recuperación. Tiene una recarga de seis segundos y la estela se apaga. El objetivo se oculta al leer un panel y reaparece al volver a explorar.

### Implementación

- `LlamadaRescoldo.cs`: selección del destino por progreso, búsqueda determinista sobre el suelo real de El Ojo y comprobaciones de espacio para la cápsula y de obstáculos. La ruta está limitada al área actual; no utiliza el grafo ni el código de Bahía. El cálculo se realiza al pedir la señal, no cada fotograma.
- `MapaRescoldoUI.cs`: esquema uGUI de la caldera y marcador de posición real. Las zonas grises se identifican expresamente como inaccesibles.
- `RescoldoSesion.cs`: acciones locales Q/M y conexión del nuevo componente al iniciar. No se modifica el Input Actions Asset compartido.
- `RescoldoHUD.cs`: objetivo persistente, mapa y ayuda de controles; no cambia la indicación E contextual.
- `ContenidoRescoldo.cs`: objetivos concretos y notas para entender la zona actual. No añade diálogos narrativos ni cambia la historia aprobada.
- Pruebas propias en `RescoldoOrientacionAutotest.cs` y `Editor/RescoldoOrientacionPruebas.cs`.

### Verificación real

[Informe de Play Mode](../Revisiones/Rescoldo/Orientacion_2026-11-23/resultado.txt): **14 comprobaciones correctas, 0 fallos**. Se pulsaron Q, E y M a través del Input System; el bot recorrió la estela usando la física real hasta el Guardián y hasta el punto de observación. Se comprobó que no se ofrece una ruta a la Fragua inaccesible, que las estrellas desaparecen, que M pausa y devuelve el control, y que el reconocimiento del panorama se conserva al cargar.

Se inspeccionaron los dos renders de UI viva guardados como JPEG en la carpeta del informe: `01_objetivo_y_q.jpg` y `02_mapa_actual.jpg`. Usan el mismo procedimiento de captura por cámara descrito anteriormente; el juego conserva Canvas Overlay. La primera ejecución detectó una composición incorrecta de componentes Graphic en las etiquetas del mapa; se corrigió y se repitió la prueba completa.

Las pruebas se ejecutaron **sobre el proyecto real**, después de que la usuaria cerrara el editor. No se creó ninguna copia del proyecto ni se reconstruyó la escena. Se usó únicamente `rescoldo_ui_autotest.json`, sin modificar `partida.json` ni el estado normal de Rescoldo. Comparación SHA-256 de 1082 archivos protegidos: sin diferencias, incluyendo Bahía, la escena, prefabs y configuración compartida. No se generó una build ni se hicieron commits o cambios de rama.
