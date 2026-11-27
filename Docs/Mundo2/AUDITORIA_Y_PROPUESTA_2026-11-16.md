# El Rescoldo — Auditoría y propuesta de interfaz

Fecha: 2026-11-16. Estado: diagnóstico y propuesta para revisión; no implementación de acertijos ni aprobación implícita de la propuesta.

## Alcance y evidencia

Se inspeccionaron el GDD v2.1, el plan, `MUNDO_2_DISENO.md`, el rediseño vigente de Bahía y sus notas de construcción, recursos y licencias, la escena serializada, sus GUID y prefab de protagonista, los scripts de Rescoldo, construcción, interfaz, interacción, guion, guardado y checkpoints, los generadores Blender y las capturas e informes existentes.

No se encontraron `AGENTS.md`, `CLAUDE.md` ni `SKILL.md` dentro del repositorio en la búsqueda, ni instrucciones en sus directorios antecesores. Las seis Skills especializadas de Unity citadas por la documentación no aparecen como archivos del repositorio ni en el catálogo disponible de esta sesión: no se presume haberlas leído. Se consultaron las Skills disponibles de visualización y control de aplicaciones para los trabajos correspondientes.

**Límites de verificación:** esta auditoría no ejecutó una nueva partida ni una build. La conexión de inspección del escritorio no estaba disponible. Las imágenes revisadas son capturas archivadas, no capturas nuevas del editor abierto. Los resultados anteriores de Play Mode se identifican expresamente como evidencia de la sesión de corrección, no como pruebas nuevas. Los cambios de esta sesión son documentación y una maqueta de propuesta, fuera de `Assets/`.

**Comprobación nueva de esta sesión:** `python -X utf8 -B Tools/Diseno/validar_rescoldo.py` terminó con 0 fallos y 0 avisos. Es validación matemática del mapa, no prueba de colisiones o acertijos en partida. La primera ejecución sin UTF-8 falló al imprimir una flecha; se repitió con UTF-8 sin modificar el validador.

### Fuentes principales

- [GDD](../GDD_Huellas_de_luz.md), especialmente §§2, 6–10, 12 y 16.
- [Plan](../PLAN_DE_DESARROLLO.md), decisiones D-25–D-32 y etapas 5, 7, 8, 15 y 19.
- [Diseño de Rescoldo](../MUNDO_2_DISENO.md), §§7, 9, 10, 12 y 15.
- [Rediseño de Bahía](../MUNDO_1_REDISENO.md), especialmente §§8, 11 y 15. `MUNDO_1_DISENO.md` figura como antecedente sustituido por este documento.
- `Assets/00_Scenes/Mundo2_Rescoldo.unity` y `Assets/01_Scripts/Editor/RescoldoBuilder.cs`.
- `Tools/Blender/Rescoldo/rescoldo_mapa.py`, fuente de medidas, y `rescoldo_ojo.py`, generador visual.

## Diagnóstico principal

**Existe una vista de llegada transitable de El Ojo, con la caldera como escenario y varias zonas representadas a distancia. Todavía no existe un segundo mundo narrativo completo.** Esto coincide con el alcance de construcción aprobado: juzgar primero la llegada, composición y atmósfera.

Ver una celda, un puente, una figura o la Escala no significa que tengan interacción, progresión o persistencia. Los hitos distantes y las almas están en buena parte combinados en mallas. No conviene reconstruir la escena para continuar: hay que conservar el escenario y añadir sistemas y piezas funcionales por zonas.

## Inventario y jerarquía real

Jerarquía reconstruida desde los objetos y relaciones serializadas, resumida sin expandir los huesos ni todos los hijos internos de los modelos:

```text
Mundo2_Rescoldo
├── Protagonista                  [prefab Personaje/Prefabs/Protagonista]
│   ├── Modelo                    [FBX, Animator humanoide]
│   └── CameraTarget
├── Main Camera                   [Camera, AudioListener, CinemachineBrain, URP]
├── CM Tercera Persona            [CinemachineCamera, órbita, composición, Deoccluder, entrada]
├── CM Llegada                    [CinemachineCamera independiente]
├── Mundo
│   ├── Terreno
│   │   ├── Rescoldo_Suelo
│   │   └── Rescoldo_Pared
│   ├── Z1_Ojo
│   │   ├── Rescoldo_Ojo
│   │   ├── Rescoldo_Luz
│   │   └── Rescoldo_Ojo_Atrezo
│   └── Hitos_Lejanos
│       └── Rescoldo_Hitos
├── Almas
│   ├── Rescoldo_Almas
│   └── Guardian_Llegada
└── Sistemas
    ├── Cursor
    ├── Volumen
    ├── Llegada
    ├── Atmosfera
    ├── Luz_Alta
    ├── Luz_Brasa
    └── Ceniza_que_cae
```

La escena contiene nueve instancias de prefab/modelo: siete FBX de Rescoldo, el Guardián de `04_Models/Orilla` y el prefab de protagonista. Hay seis `MeshCollider` serializados; el `CharacterController` se hereda del prefab. La presencia y habilitación de un collider no valida por sí sola cada recorrido.

Recursos propios identificados:

| Tipo | Inventario y función |
|---|---|
| Modelos de Rescoldo | `Rescoldo_Suelo`, `Rescoldo_Pared`, `Rescoldo_Ojo`, `Rescoldo_Ojo_Atrezo`, `Rescoldo_Luz`, `Rescoldo_Hitos`, `Rescoldo_Almas`. Los FBX también actúan como prefabs importados. |
| Materiales | Siete: Roca, Hitos, Alma, Guardian, Luz, Ceniza y Cielo, en `Assets/03_Materials/Rescoldo`. |
| Shaders | Cinco shaders `HuellasCaldera*`, el include `RescoldoAtmosfera.hlsl` y una textura de ruido generada. |
| Postproceso | `Assets/Settings/Rescoldo_VolumeProfile.asset`: tonemapping, bloom, color y viñeta. |
| Personaje | `Assets/Personaje/Prefabs/Protagonista.prefab`, modelo `Personaje_Etapa03.fbx`, controlador `AC_Protagonista`, clips de locomoción y salto. |
| Interfaz | `Assets/06_UI` está vacía; la interfaz existente del proyecto se construye por código uGUI. No hay un prefab de HUD de Rescoldo. |
| Audio | Existe infraestructura y audio de Mundo 1; no hay director de audio ni catálogo conectado a esta escena. |

### Responsabilidades del código específico

| Archivo | Responsabilidad actual |
|---|---|
| `AtmosferaRescoldo.cs` | Publicar parámetros globales de shader y orientar dos luces; no gestiona progreso de la Fragua. |
| `CenizaQueCae.cs` | Seguir la cámara con el emisor; no invertir ceniza por banderas. |
| `LlegadaRescoldo.cs` | Prioridad/movimiento de cámara de llegada y bloqueo temporal de movimiento. |
| `LimiteDeVista.cs` | Contener la demostración y devolver a la aparición por debajo de -20 m. |
| `RescoldoMapa.g.cs` | Coordenadas generadas; no construye NPC, checkpoints ni acertijos. |
| `RescoldoOjoAutotest.cs` | Prueba automatizada de movimiento, salto, límite y capturas; solo se activa con argumento/opción de prueba. |
| `RescoldoBuilder.cs` | Crear la vista inicial, configurar recursos/cámaras y ofrecer reparación/prueba de escena; no se ejecutó en esta auditoría. |
| `RescoldoAssetImport.cs` | Ajustes de importación de FBX propios de Rescoldo. |
| `RescoldoCapturas.cs` | Abrir la escena y tomar vistas de revisión fuera de Play Mode; no demuestra jugabilidad. |

## 1. Qué existe y funciona

| Elemento | Qué está implementado | Evidencia y límite |
|---|---|---|
| Movimiento y salto | `PlayerController`, cápsula, Input Actions, locomoción y actualización del aterrizaje con `CollisionFlags.Below`. | El informe anterior `Revisiones/Rescoldo/correccion_colisiones.txt` registra cuatro recorridos y tres saltos consecutivos correctos, salto de 1,34 m. No valida todo el mundo ni garantiza por sí solo la posición visual de cada pie animado. |
| Suelo del Ojo | Malla cercana y lejana, referencias de colisión y aparición ajustada a `(40, -0.38, -235)`. | Inspección de escena y evidencia anterior de apoyo real en torno a y = -0,43 m. |
| Cámara habitual | Órbita de 6 m, FOV 52°, seguimiento y evitación de obstáculos. | Referencias y configuración en escena/constructor. No se ha probado en esta sesión contra paredes de futuras Celdas o Escala. |
| Llegada | Cámara propia de FOV 62°, prioridad temporal, movimiento de 7 s y devolución del control; transición del Brain de 2,4 s. | Código conectado. Las pruebas con `-rescoldotest` se saltan la llegada, por lo que no la validan. |
| Atmósfera inicial | `AtmosferaRescoldo` publica iluminación y niebla propias en los shaders; dos luces para el material de la protagonista. | Código conectado y capturas archivadas. `RenderSettings.fog = false` no implica ausencia de niebla: se calcula en el shader. |
| Ceniza ambiental | Sistema de partículas y emisor que sigue a la cámara; partículas en espacio de mundo. | Código y referencias. Su movimiento es cosmético; no expresa progreso narrativo. |
| Límite de la demostración | `LimiteDeVista`, radio 70 m y retorno a aparición si y < -20 m. | Código y prueba anterior del límite. No es el sistema de recuperación definitivo. |
| Generación reproducible de recursos | Ruido y distribuciones con semillas fijas y mapa de lugares explícitos. | `rescoldo_lib.py`, `rescoldo_ojo.py`, `rescoldo_mapa.py`. Se genera fuera del juego y se exporta a FBX. |

No se considera «terminado» el mundo, la llegada narrativa, el arte definitivo, la UI ni la persistencia de Rescoldo. El informe anterior de ~60 FPS en batch no es una medición certificada del equipo objetivo ni de una build.

## 2. Qué existe, pero está incompleto o solo es visual

| Elemento visible o sistema disponible | Estado real |
|---|---|
| Guardián | Modelo y material colocados; no se conecta `GuardianNPC`, `TalkingSoul` ni otro interactuable. No recibe ni despide mediante diálogo. |
| Amparo, Fermín y Sentados | El generador añade 42 Sentados, Fermín y Amparo a una misma obra exportada como malla `Rescoldo_Almas`. No son NPC independientes, no barren, no conversan ni forman una procesión. |
| Fragua, puentes, Celdas, Fuelles, Obsidiana y Escala | Siluetas generadas en `Rescoldo_Hitos`; se instancian sin `solid: true`. No hay ascensores, cestas, mecanismos, rutas desbloqueables ni transformaciones narrativas conectadas. |
| Costras | Marcas de color/emisión y geometría de atrezo. No hay detección de pisada, rotura, hueco funcional ni recuperación de A0. |
| Escalera/columna de llegada | Malla luminosa estática; no hay estado persistente ni lógica de cierre tras aparecer. La cámara cambia, la columna no se cierra por ese código. |
| Correa de la protagonista | No se encontró componente/objeto de escena explícito que gestione la correa como carga, su interacción o su transformación en escalones. No se infiere esta mecánica del modelo. |
| HUD, objetivo, diálogos, Cuaderno y pausa | Existen `GameHUD`, `PauseMenu`, `QuestDirector` y guiones en el proyecto; no están conectados a Rescoldo ni a su prefab de protagonista. |
| Interacción y orientación | Existen `Interactable`, `PlayerInteractor` y la Llamada de Bahía; Rescoldo no tiene interactor, colección de interactuables ni destinos propios para Q. |
| Guardado y checkpoints | `GameState`, `SaveSystem`, `Checkpoint` y `RespawnController` existen como infraestructura. No hay checkpoints de Rescoldo, arranque de carga ni cambios persistentes propios conectados. Las coordenadas `CP_*` del mapa son datos, no GameObjects con comportamiento. |
| Sonido | El personaje solicita pasos mediante `AudioDirector.Sfx`, pero sin un director instanciado esa llamada no reproduce audio. Un `AudioListener` no sustituye un catálogo ni fuentes de sonido. |

### Estado real del procedural

Es híbrido en **la producción de recursos**: el mapa y las rutas son explícitos; el ruido y ciertos elementos secundarios usan semillas fijas. No hay en esta escena un generador de terreno narrativo en ejecución ni variaciones enlazadas a `GameState.WorldSeed`.

La excepción D-24 de la ruta cambiante del prototipo no autoriza rutas narrativas aleatorias en Rescoldo. Las futuras cestas, destinos, testimonios, miradas, corrientes y peldaños obligatorios deben conservar su colocación diseñada. Las semillas pueden variar detalle secundario respetando zonas protegidas.

## 3. Qué está mal organizado o dificulta continuar

1. **La documentación mezcla diseño, historia y estado actual.** El encabezado de Rescoldo remite a una sección 16 inexistente; el constructor real es `RescoldoBuilder`, no el `CalderaBuilder` citado. El plan mantiene decisiones como D-04, D-05 y D-23 pendientes aunque el código ya usa JSON, proximidad y uGUI. Esto no convierte esas decisiones en aprobadas.
2. **Las mallas combinadas son adecuadas para siluetas, insuficientes para actores móviles.** No se puede hacer caminar a una figura o mover una cesta independiente dentro de una única malla sin preparar piezas separadas. Deben conservarse los hitos lejanos como fondo/LOD y sustituir gradualmente solo las piezas funcionales necesarias; sin superponer duplicados.
3. **Hay una dependencia de Bahía ya heredada.** El prefab de protagonista contiene `HuellasDeLuz.Bahia.AnimacionProtagonista`. `PersonajeSetup` también usa utilidades de `BahiaBuilder`. Se registra y se deja intacta; no se propone moverla ni modificarla sin autorización.
4. **Las cámaras están en la raíz, las luces en Sistemas y Almas fuera de Mundo.** Es manejable en la demostración, pero no coincide con la jerarquía de producción documentada. No es razón para reparentar ahora: nombres, rutas y espacio local pueden afectar scripts y cámaras.
5. **El constructor concentra escena, materiales, perfil y partículas.** `Build()` crea una escena nueva y `Perfil()` borra/recrea un asset; ejecutarlo como «limpieza» puede descartar trabajo manual o cambiar referencias. No se ejecutó durante esta auditoría.
6. **Datos de guion y presentación están acoplados.** `PauseMenu` consulta `Guion.Journal`; `QuestDirector` consulta `Guion.Rules` y `Guion.Objective`. No basta con instanciar la UI existente para tener contenido de Rescoldo.

## 4. Problemas visuales detectados

Observaciones sobre capturas archivadas concretas, contrastadas con el código; requieren nueva valoración en el juego antes de cerrar correcciones artísticas:

| Prioridad | Observación | Consecuencia y propuesta |
|---|---|---|
| Alta | En `Correccion/juego_norte.png` y `juego_llano.png`, la columna ámbar ocupa casi todo el primer plano y baña a la protagonista. | Reduce el contraste de siluetas y la lectura del destino. Proponer cierre progresivo tras la llegada, tal como exige §9; no simplemente bajar la exposición global. |
| Alta | En `Ojo/01_llegada.png`, la columna compite con la chimenea. | La composición tiene destinos claros, pero el efecto de llegada concentra demasiado peso visual y oro extenso antes de la restauración. |
| Media | En `Ojo/07_llano_y_sentados.png` y `09_escala_general.png`, las bandas horizontales de la pared dominan la imagen. | Repetición demasiado uniforme; reducir contraste/frecuencia secundaria y reservar rupturas grandes para roza, terrazas y formas geológicas, conservando las medidas de pared. |
| Media | Figuras pequeñas y oscuras, árboles y restos comparten valores próximos al suelo. | Amparo y la senda necesitan jerarquía por silueta, textura barrida, gesto y un acento localizado. Evitar llenar de marcadores permanentes. |
| Media | Las costras cercanas se leen como bloques naranjas intensos. | El diseño pide grietas rojas tenues y remolinos. Afinar forma/emisión y enseñar con movimiento/sonido cuando A0 exista. |
| Media | Puentes y edificios tienen geometría de representación lejana y poca diferenciación cercana. | Mantenerlos como fondo hasta abordar su zona; no prometer que sus superficies o mecanismos son utilizables. |
| Por verificar | El Guardián y los personajes no tienen comportamiento expresivo conectado. | La captura muestra una pose abierta y estática. Una recepción con mirada/gesto discretos debe coordinarse con diálogo, sin revelar antes de tiempo su secreto. |

No se diagnostican recortes de texto o solapamientos de un HUD de Rescoldo inexistente. Tampoco se usa la ausencia de HUD en capturas como prueba única: `Camera.Render()` de las herramientas existentes no captura necesariamente un Canvas `ScreenSpaceOverlay`.

### UI existente: problemas comprobables por código

- Estilo actual: rectángulos azul marino, dorado y blanco frío; `LegacyRuntime.ttf`, resolución de referencia 1920×1080. Es coherente como base provisional, pero no tiene variante propia de carbón/ceniza para Rescoldo.
- HUD: objetivo de 640×96 a 40 px del borde; prompt de 640×58 a 270 px de la base; diálogo de 1240×230 a 50 px de la base. Son tamaños fijos de referencia, no diseños comprobados con textos largos.
- Los textos permiten desbordamiento vertical. El Cuaderno acumula entradas en un único `Text` de 1380×700, sin paginación ni `ScrollRect`: hay riesgo de que registros largos invadan el pie o salgan del área.
- La tecla E está escrita en el HUD; el Cuaderno y la pausa consultan teclas de `Keyboard` directamente. No se deduce soporte completo de mando o reasignación de la presencia del Input System.
- `PlayerInteractor` elige por distancia y diferencia de altura, sin prueba de oclusión o ángulo. Puede seleccionar al otro lado de una pared si se conecta sin adaptar; en las Celdas verticales es un riesgo concreto.
- El prompt aparece/desaparece de golpe y el texto de continuar pulsa continuamente. No hay ajustes propios de escala de texto, opacidad de subtítulos o movimiento reducido.

## 5. Qué sistemas faltan para los acertijos

| Sistema | Falta concreta, sin reducir la mecánica aprobada |
|---|---|
| Arquitectura común | IDs con prefijo de mundo, progresión de Rescoldo, guion propio, vista de objetivos y Cuaderno, coordinación de entrada/cámara, persistencia e interpretación determinista de estados. |
| A0 — Amparo | Costra que avisa y cede 1 m; pista visual/sonora; senda segura; enseñanza y respuesta de Amparo; salida saltando y recuperación razonable tras 0,6 s. |
| A1 — Celdas | Tres ascensores, cadenas y cestas separadas; niveles vacía/media/llena; cargar y vaciar con E; dependencia del ascensor grande de las dos pequeñas llenas; transporte seguro; farolillos por nivel; puerta, relato y desplazamiento de Lía; atajo permanente. |
| A2 — Vera | Paneles limpiables y tres imágenes, detección de posición/dirección, cámara temporal a 1,55 m, pistas sin absolverla ni inventar su decisión; veta física y tobogán. |
| A3 — Fuelles | Tres ritmos de 3/4/6 s, cuatro aciertos, ventana de 0,6 s, penalización de un acierto al fallar; señales visuales y sonoras; ductos, telas y Cornisa transformados. |
| A4 — Testimonios | Tres brasas, marcas de posición, validación y corrección de error; superposición del eco; convergencia de los tres personajes; condición de fuego + aire + verdad para la Fragua. |
| Transformación central | `CorrienteCaliente` o equivalente: ceniza ascendente, cielo/niebla, piedras que emergen, Sentados en procesión y música por progreso; aplicación final al cargar sin repetir la cinemática. |
| A5 — Vado | Piedras transitables, transporte relativo en piezas móviles, dos columnas de +27 m, ascensos guiados propios, checkpoints y recuperación a última piedra firme. |
| A6 — Correa | Forja de cadenas y peldaños independientes, repisa segura a -4 m, escalón provisional que cede, acción exacta «Forjar la correa», tramo final de 26 peldaños y huella, Puerta y flores de brasa persistentes. |
| Recuperación | `RegresoDeCeniza`: ocho huellas seguras, muestreo 1,2 s, rescate >16 m, deslizamiento >1,8 s, tratamiento de costras y soporte móvil; no heredar ni modificar `RegresoDeMarea`. |

**Persistencia pendiente de especificación detallada para A1:** los tres niveles intermedios no caben en una única bandera «resuelto». Hay que acordar si al cargar se restaura cada cesta o se reinicia la configuración intermedia en un estado alcanzable. La resolución permanente y el atajo sí deben conservarse. No se elige una política por cuenta propia.

## 6. Riesgos de romper elementos existentes

| Riesgo | Medida propuesta |
|---|---|
| Cambiar `UiKit`, `GameHUD`, `PauseMenu`, `Guion`, `QuestDirector` o `SaveSystem` afectaría a Bahía. | No modificar esos archivos en esta etapa; crear presentación/controladores propios en namespace Rescoldo. Cualquier cambio transversal requiere autorización concreta. |
| `Guion` solo distingue Bahía del mundo anterior. | No conectar `QuestDirector`/Cuaderno actuales directamente: Rescoldo recibiría `Mundo1Guion`. Proponer proveedor local de contenido, sin alterar el selector compartido. |
| `GameState.DefaultScene` es Bahía y Rescoldo no está en `EditorBuildSettings`. | Diseñar después un arranque que registre escena y checkpoint, y una incorporación controlada al perfil de build. No se cambia menú ni transición desde Bahía en esta sesión. |
| Guardado compartido sin IDs de mundo ni checkpoint de Rescoldo. | Prefijos estables y carga validada; usar archivo separado para pruebas. No tocar `partida.json` real. |
| Reparentar o renombrar rompe rutas `Find`, referencias y coordenadas. | Inventario y GUID antes/después; conservar objetos y nombres; agrupar solo tras comprobar búsquedas por ruta. |
| Mover el prefab o ajustar la cápsula/animaciones afecta otras escenas. | Mantener el prefab compartido; nuevos componentes exclusivos mediante instancia/variante local si se aprueba. |
| `AtmosferaRescoldo` publica valores globales con `ExecuteAlways`. | Mantener aislamiento por escena; probar restauración/limpieza si se adopta carga aditiva. D-03 sigue pendiente. |
| `PlayerInteractor` y `LlegadaRescoldo` pueden escribir ambos `InputEnabled`. | Proponer un coordinador local que gestione llegada, diálogo, pausa y recuperación; probar que ninguno devuelve entrada prematuramente. |
| `LimiteDeVista` impide alcanzar el resto del diseño. | Mantenerlo durante la demostración; retirarlo solo al disponer de rutas, checkpoints y recuperación propios, no antes. |
| Reexportar modelos combinados o reconstruir el perfil cambia IDs/referencias. | Mantener los `.meta`, verificar importación y no ejecutar Build como reparación genérica. |

## Contradicciones y decisiones que deben revisarse

Se notifican sin reescribir el diseño ni escoger una nueva versión:

1. Referencia a §16 inexistente y nombre de constructor `CalderaBuilder` frente a `RescoldoBuilder` real.
2. El plan cita GDD v2.0; el GDD actual es v2.1. Sus pendientes y el inventario histórico de «ningún script» no reflejan el proyecto actual; algunas secciones son explícitamente historia y otras requieren actualización de estado con evidencia.
3. Longitudes distintas dentro de Rescoldo: §4 da 254 m para Escoria, 225 m para Cornisa y 364 m para Brecha; §15 recoge 211, 229 y 305 m respectivamente. El documento identifica el mapa como fuente de medidas, pero hay que reconciliar las tablas antes de fabricar piezas funcionales.
4. A1 llama a la puerta de Lía «la primera luz cálida del mundo», mientras la llegada incluye farol ámbar y un gran efecto dorado. Falta precisar si significa primera luz cálida restaurada de la aldea. No se cambia ese significado sin revisión.
5. La tabla histórica de corrección del GDD en §1 de Rescoldo conserva referencias a «perro» y textos ya sustituidos. No se interpretan como autorización para cambiar la protagonista, la perrita ni la regla de almas humanas.
6. Algunas decisiones de implementación figuran pendientes en el plan aunque el código ya toma una opción; debe distinguirse implementación existente de aprobación formal.

Las restricciones de compatibilidad no son contradicciones: Puerta a +2,5 m cumple el mínimo de +2,2 m; caminos de referencia de 4,8 m admiten puentes de 6 m. Se conservan la Escala apoyada en pared, Pie bajo la caída de Lía y ascensos mediante corrientes.

## Propuesta visual para revisión

**Dirección recomendada:** conservar la sobriedad y el dorado de orientación del juego, con superficies carbón violáceo, texto ceniza claro y acentos ámbar pequeños. No usar brasa naranja para todos los botones: queda reservada a los peligros y fenómenos del mundo. Sin minimapa ni lista permanente de iconos.

La maqueta `propuesta-interfaz-rescoldo.html` muestra exploración, diálogo y Cuaderno sobre una captura archivada del escenario. **Es una propuesta, no una captura de UI implementada.** Los ejemplos de objetivos/registros son contenido de muestra basado en el diseño, no progreso guardado ni texto narrativo nuevo aprobado.

| Componente | Propuesta concreta a 1920×1080 |
|---|---|
| Tipografía | Sans legible para cuerpo, nombres y acciones; conservar inicialmente la fuente disponible. Títulos diferenciados por tamaño, espaciado y peso. Una segunda fuente editorial solo tras revisar licencia y cobertura española. |
| Tamaños | Cuerpo de diálogo 30–34 px; objetivo 26–28; interacción 28; etiquetas secundarias 20–22; títulos de Cuaderno 42–48. Validar a 1280×720 con escala de texto opcional, no reducir todo automáticamente para que quepa. |
| Márgenes | Zona segura de 48 px y ritmo de espaciado de 8 px. Alineaciones comunes entre subtítulos, hablante y controles. Ancho de texto limitado; evitar paneles de lado a lado. |
| Exploración | Un objetivo breve en una esquina; al cambiar, aparece y luego reduce énfasis. La Llamada sigue siendo la orientación activa. Prompt contextual pequeño, con tecla real y verbo específico. Centro y horizonte libres. |
| Diálogo | Hablante arriba, dos o tres líneas como máximo por página, fondo carbón de contraste suficiente y una única indicación de avance. Primera pulsación completa la línea, segunda avanza, conservando la lógica existente. |
| Objetivos y avisos | Prioridad diálogo > interacción > aviso; no apilar mensajes. Aviso discreto al anotar algo, con acceso al Cuaderno. Mostrar éxito de guardado solo tras confirmación real; el error permanece hasta poder leerlo. |
| Cuaderno | Mantener Pistas / Recuerdos / Páginas; listado de títulos y área de lectura separada, paginación o scroll explícito, entrada seleccionada y estado vacío claro. «Registro de la Fragua» como contenido de Páginas, no inventario nuevo. |
| Pausa y opciones | Misma tipografía, superficies y márgenes. Opciones locales de lectura y subtítulos; sin modificar el menú compartido de Bahía. |
| Transiciones | Fundidos de 0,15–0,25 s para interacción y paneles; 0,3–0,45 s para avisos. Sin pulso constante de texto; movimiento reducido y tiempo no escalado en menús. Son valores propuestos, aún no verificados. |

La UI no debe explicar con una barra abstracta lo que ya muestran una cesta que baja, una cadena que tira o una piedra que asciende. Debe nombrar acciones y registrar pistas, dejando la transformación en el entorno como recompensa principal.

## Propuesta técnica y organización segura

1. Mantener los objetos, GUID, FBX, materiales y cámaras actuales. No ejecutar `Build()`. Elaborar inventario de dependencias antes de agrupar.
2. Añadir después un punto de composición exclusivo de Rescoldo y presentación local: `RescoldoHUD`, diálogos, Cuaderno/pausa y proveedor de contenido propios, inicialmente con uGUI para mantener la tecnología existente. Los nombres son propuestos, no clases ya implementadas.
3. Mantener lectura/escritura del estado a través de APIs públicas existentes cuando sea suficiente; IDs como `rescoldo.a1.resuelto`. Si hace falta ampliar el formato o corregir código compartido, presentar ese cambio para autorización antes de hacerlo. Una copia de `SaveSystem` no se propone como solución definitiva.
4. Separar restauración instantánea de estado (`AplicarEstado`) de representación animada de una transición. Al cargar se restaura geometría, colisiones, actores y atmósfera sin repetir premios, desplazamientos ni escenas.
5. Implementar `RegresoDeCeniza` propio antes de retirar la protección de 70 m. Soporte móvil con posición relativa y exclusión de costras, viajes guiados y caídas previstas de A6.
6. Conservar `Rescoldo_Hitos` como referencia distante y preparar únicamente piezas de A0/A1 separadas. Nada de extraer sistemas de Bahía ni reorganizar el prefab compartido.
7. Si se aprueba agrupar cámaras o zonas, hacerlo por etapas, con comparativa de posiciones mundiales, referencias y búsquedas por nombre/ruta. La jerarquía de §12 es destino de organización, no instrucción para renombrar todo de inmediato.

## Etapas posteriores propuestas y condiciones de salida

| Etapa | Trabajo permitido tras revisión | Verificación necesaria |
|---|---|---|
| UI y arranque local | Composición exclusiva de Rescoldo, lectura y pantallas básicas. | Editor y build a 720p/1080p, texto largo, acentos, teclado/ratón, bloqueo correcto de entrada, cierre sin perder estado. |
| Arquitectura de progreso | IDs, aplicación inicial/final, persistencia y recuperación propios. | Cargar dos veces sin duplicados; caída y carga interrumpida; pruebas con archivo aislado, sin escribir sobre la partida real. |
| A0 | Costra, Amparo y senda con señales físicas/sonoras. | Aviso antes de ceder, caída de 1 m, salida por salto, vuelta a senda, ningún bloqueo. |
| A1 | Cestas discretas y transporte, luz por niveles, relato y salida de Lía. | Vacía/media/llena, cargar/vaciar, dos pequeñas necesarias para grande, reintento, caída en movimiento, guardar/cargar a mitad según política acordada y tras resolver. |
| Siguientes acertijos | A2, A3, A4, transformación central, A5 y A6, uno por etapa. | Sin iniciar esta producción hasta validar el tramo anterior; pruebas físicas, narrativas, de accesibilidad y persistencia por sistema. |

Esta sesión no modifica ni mueve Bahía o los sistemas compartidos, no implementa A0/A1, no reconstruye Rescoldo y no hace commits ni cambia de rama. La propuesta queda pendiente de revisión de la usuaria.


## Verificación de los entregables de esta auditoría

- La maqueta se renderizó localmente en Chrome con perfil temporal aislado. Se revisaron visualmente exploración, diálogo y Cuaderno, incluido un contenedor de 320 px. No se instaló ninguna dependencia ni se accedió a la sesión de navegación de la usuaria.
- Se comprobaron cambio de pantalla, cierre/continuación, selección de categoría y entrada, estado vacío y límites del contenido. Los resultados están en `Revision_UI/verificacion.json`; las capturas de revisión están en la misma carpeta. Son pruebas de la maqueta, no del juego.
- La primera captura estrecha tenía recorte de la ventana de Chrome; se repitió con un contenedor explícito de 320 px y se inspeccionó la imagen correcta `Revision_UI/cuaderno-320.png`.
- La sintaxis JavaScript de la propuesta pasó `node --check`; el fragmento ocupa menos de 1 MB y usa una copia comprimida incrustada de una captura existente. Los PNG originales permanecen intactos.
- Se compararon SHA-256 de 1.016 archivos de código, escenas, configuración y otros recursos del proyecto contra `auditoria_proteccion_2026-11-16.json`: sin diferencias. La lista excluye cachés y ciertos medios pesados; no es una afirmación de haber ejecutado pruebas de regresión de esos archivos.
- No se corrigieron silenciosamente las contradicciones documentales; quedaron registradas para revisión. El plan recibió una entrada de sesión sin marcar tareas de implementación como completadas.
