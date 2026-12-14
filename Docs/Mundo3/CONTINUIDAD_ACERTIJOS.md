# Mundo 3: Las Ruinas del Recuerdo. Continuidad de acertijos (A0–A2)

**Referencia de diseño:** `Ruinas_del_Recuerdo_Diseno_Claude.docx` (§05 mecánica del eco, §06 A0–A1, §07 A2, §10 interfaz).
**Escena:** `Assets/00_Scenes/Mundo3_RuinasDelRecuerdo.unity` (no se modificó).
**IDs y posiciones de la escena:** `INVENTARIO_TECNICO.md` (generado; no editar a mano).
**Reglas visuales:** `CONTINUIDAD_VISUAL.md`.

Este documento explica cómo está programada la jugabilidad de A0, A1 y A2, qué se guarda, cómo se probó y cómo seguir con A3–A5 sin romper lo que ya funciona.

---

## 1. Principio de la instalación: la escena aprobada no se toca

La escena contiene solo arte, física y puntos de referencia. La lógica se instala **en tiempo de ejecución**:

- `InstaladorRuinas` (`RuntimeInitializeOnLoadMethod` + `SceneManager.sceneLoaded`) detecta la escena `Mundo3_RuinasDelRecuerdo` y crea el objeto `Ruinas_Juego` con `ProgresoRuinas`, `HudRuinas` y `SesionRuinas`.
- Cada acertijo encuentra sus objetos por la ruta del inventario (`Ruinas_del_Recuerdo/Zxx/...`). Si falta uno, se lanza un error claro con el nombre que falta.
- `RecorridoVisualRuinas` (la cámara libre de revisión visual) ya no se instala sola. Se conserva con `Iniciar()` para quien la necesite. Hay copia en `Backups/Ruinas_A0A2_2026-12-11/`.

Ventaja: el arte se puede reconstruir con `RuinasBuilder` sin perder la jugabilidad, siempre que se respeten los nombres del inventario.

## 2. Scripts

Todos en `Assets/01_Scripts/RuinasDelRecuerdo/Juego/`, espacio de nombres `HuellasDeLuz.Ruinas`.

| Script | Función |
|---|---|
| `InstaladorRuinas` | Crea `Ruinas_Juego` al cargar la escena. `Desactivado` permite apagarlo en pruebas. |
| `SesionRuinas` | Equivalente a `RescoldoSesion`: teclas (E, Q, M, Tab, Esc), bloqueos de control, conversaciones, encuadres, zonas, puntos seguros, reinicio y salida. Crea A0, A1 y A2. |
| `ProgresoRuinas` | Estado y guardado propios del mundo (ver §5). |
| `ContenidoRuinas` | Constantes de progreso, notas del Cuaderno, zonas del mapa y conexiones entre zonas. |
| `HudRuinas` | Interfaz: objetivo, zona, indicación [E], avisos, barra del eco, diálogos, Cuaderno, mapa y pausa. Misma composición que la del Rescoldo, estilo de Bahía (`EstiloHuellas`). |
| `MapaRuinasUI` | Plano del mundo (norte arriba): zonas descubiertas, rutas abiertas, rutas cerradas con su requisito, destino y protagonista. |
| `GuiaRuinas` | Q: estela hasta el destino del objetivo por los recorridos verificados y pistas progresivas (tres niveles por objetivo). Respeta las compuertas cerradas. |
| `EcoDelPasado` | La mecánica del eco (ver §3). |
| `AnclaEco` | Estela interactuable que despierta un eco. Brilla mientras el eco está despierto. |
| `RegresoRuinas` | Recuperación de caídas (ver §4). |
| `InteractuableRuinas`, `AccionRuinas` | Base de lo que se usa con E y acción genérica (texto, condición, acción). |
| `AcertijoRuinas` | Base de cada acertijo: `Preparar`, `AplicarEstadoGuardado`, `Objetivo`, `Destino`, `Pistas`, `Personaje(...)`. |
| `EncuadreRuinas` | Cámara Cinemachine propia para conversaciones y encuadres breves. |
| `PuertaRuinas` | Puertas de dos hojas (`<ID>_HojaIzq` +100°, `<ID>_HojaDer` −100°). |
| `SonidosRuinas` | Sonidos procedimentales del mundo: eco, aviso, desvanece, tic, campana, sello, revisión. |
| `A0PrimerEco`, `A1PuenteAusente`, `A2HoraDetenida` | Los tres acertijos. |
| `Pruebas/RuinasAutotest` | Prueba en modo juego (solo editor, solo con `-ruinas-autotest`). |

Editor: `Assets/01_Scripts/Editor/RuinasDelRecuerdo/RuinasPruebaJuego.cs` lanza la prueba.

**Cambios en archivos existentes:** solo `RecorridoVisualRuinas.cs` (se quitó su arranque automático). No se modificaron Bahía, El Rescoldo, `PlayerController`, `Interactable`, `GameState`, `SaveSystem`, `AudioDirector`, `MainMenu` ni ningún prefab compartido.

## 3. La mecánica del eco (`EcoDelPasado`)

Cada elemento tiene tres variantes con el mismo pivote, como fija la escena:
`Zxx/Presente/<ID>_Presente`, `Zxx/EcoTemporal/<ID>_Eco` (hijo `Colision`, hijo `Particulas_Eco`) y `Zxx/Restaurado/<ID>_Restaurado`.

| Fase | Qué se ve | ¿Sostiene? |
|---|---|---|
| `Presente` | La ruina | No (el eco está apagado) |
| `Apareciendo` | El eco sube `_Aparicion` 0 → 1 | Sí, desde el 35 % |
| `Activo` | Eco entero; la ruina se oculta | Sí |
| `Sosteniendo` | El tiempo se acabó con ella encima: titila | Sí, hasta 0,5 s después de bajarse |
| `Desvaneciendo` | El eco se apaga; vuelve la ruina | **No**: la colisión se quita primero |
| `Restaurado` | Piedra restaurada, para siempre | Sí (su propia colisión) |

Reglas cumplidas del documento (§05):
- Duración 25 s, aviso a los 8 s con sonido, parpadeo y barra que pulsa.
- Tocar la estela otra vez renueva el tiempo sin penalización.
- Nunca hay colisión invisible: la colisión del eco solo existe mientras se ve sólido; al desvanecerse se quita antes que la imagen.
- Un eco no se guarda nunca. Al cargar, los ecos vuelven a ser ruina y la protagonista aparece en un punto seguro.
- La restauración se guarda y al cargar se aplica sin cinemática (`Restaurar(true)`).
- `EcoDelPasado.EsTemporal(collider)` dice si un suelo es temporal. Cualquier pieza bajo un grupo `EcoTemporal` cuenta como temporal aunque no tenga controlador.

## 4. Regreso seguro (`RegresoRuinas`)

- Guarda 8 huellas, una por segundo, **solo sobre suelo firme** (nunca sobre un eco).
- Devuelve a la última huella libre si cae más de 5 m, baja de y = −20 o resbala más de 1,8 s. Fundido corto, sin penalización.
- En el Puente, cualquier caída devuelve al último descanso o estribo pisado.
- La caída a la grieta del Atrio (3,5 m) no lo activa: la escena tiene la escalera de regreso (`CP_Z01_RegresoGrieta`).
- Si no hay huella válida, usa el punto seguro guardado y, si no hay, la llegada.

## 5. Progreso y guardado

**Archivo propio:** `Application.persistentDataPath/ruinas_estado_v1.json`, con escritura atómica (`.tmp` → reemplazo, copia `.bak`), igual que `ProgresoRescoldo`. No lee ni escribe `partida.json` ni los archivos de Bahía o del Rescoldo. Con `-ruinas-autotest` se usa `ruinas_autotest.json`.

Formato: `{ version, escena, banderas[], valores[{id, valor}], puntoSeguro }`. Todas las claves empiezan por `ruinas.`.

| Clave | Cuándo se activa |
|---|---|
| `ruinas.llegada` | Al entrar por primera vez |
| `ruinas.zona.z01` … `z09` | Al pisar cada zona (mapa) |
| `ruinas.a0.iriel`, `ruinas.a0.pista` | Al terminar la conversación con Iriel |
| `ruinas.a0.eco_visto` | Primera activación de `A0_ANCLA` (encuadre una sola vez) |
| `ruinas.a0.completado` | Al pisar suelo firme junto a `A0_PlataformaFinal` |
| `ruinas.a1.elian`, `ruinas.a1.pista` | Al terminar la conversación con Elian |
| `ruinas.a1.descanso1`, `ruinas.a1.descanso2`, `ruinas.a1.orilla` | Al pisar cada suelo firme del puente |
| `ruinas.a1.completado` | Al terminar la estabilización del sello |
| `ruinas.a2.mara`, `ruinas.a2.pista` | Al terminar la conversación con Mara |
| `ruinas.a2.recuerdo_taza` / `_carta` / `_farol` | Al terminar de mirar cada recuerdo |
| `ruinas.a2.plaza` | Al llegar a la Plaza de los Relojes |
| `ruinas.a2.reloj_taza` / `_carta` / `_farol` (valores) | Hora de cada aguja (0, 4, 8, 12, 16 o 18) |
| `ruinas.a2.completado` | Combinación correcta confirmada |
| `ruinas.a3.completado` … `a5` | Reservadas para A3–A5 |

**Puntos seguros.** `puntoSeguro` guarda solo el nombre de un checkpoint de la escena (`ruinas.cp.z02_descanso1`, por ejemplo). Se fija al pasar a menos de 2,6 m de un `CP_*` pisando suelo, o al completar un paso. Como los checkpoints están siempre en suelo firme, **nunca se carga sobre un eco**. Al continuar, la protagonista aparece en ese checkpoint con todo lo resuelto aplicado.

| Paso | Punto seguro |
|---|---|
| Hablar con Iriel | `CP_Z01_Patio` |
| A0 | `CP_Z01_Salida` |
| Descanso 1 / 2 del puente | `CP_Z02_Descanso1` / `CP_Z02_Descanso2` (por cercanía) |
| A1 | `CP_Z02_CabezaNorte` |
| Cada recuerdo de A2 | `CP_Z03_Placita` |
| A2 | `CP_Z05_Centro` |

Reiniciar las Ruinas (pausa, doble confirmación) borra solo el archivo de las Ruinas.

## 6. Los acertijos

### A0 · El primer eco (Atrio del Silencio, Iriel)

Objetos: `Z01_Atrio/Personajes/Iriel` (`PuntoDialogo`, `CamaraDialogo`), `Anclas/A0_ANCLA`, variantes `A0_ARCADA`, `Puntos/A0_PlataformaFinal`, `Camaras/A0_CAM_Observacion`.

1. Hablar con Iriel (presentación breve, pista «La piedra recuerda lo que alguna vez sostuvo»). Si se toca la estela antes, no responde y se explica que el guardián puede ayudar.
2. Tocar `A0_ANCLA`: la arcada recordada cubre la grieta. La primera vez hay un encuadre de 2,8 s desde `A0_CAM_Observacion`; las siguientes, no.
3. Cruzar el umbral hasta `A0_PlataformaFinal` y pisar suelo firme: se registra A0, la arcada queda restaurada y se abre el camino al Puente.

### A1 · El puente ausente (Puente Quebrado, Elian)

Objetos: `Z02_Puente/Personajes/Elian`, `Anclas/A1_TRAMO_01..03_ANCLA`, variantes `A1_TRAMO_01..03`, `Interactivos/A1_SELLO` (hijo `Disco`), `Interactivos/Puerta_Barrio`, `Camaras/A1_CAM_LateralEste`.

- Cada estela despierta un solo tramo, desde suelo firme: estribo sur → tramo 1, descanso 1 → tramo 2, descanso 2 → tramo 3. No se puede recordar todo de una vez.
- Los descansos de 6 × 6 m son firmes y son puntos seguros.
- Si el tramo expira con ella encima, la sostiene hasta el siguiente descanso.
- Si cae, vuelve al último descanso. Si recarga, aparece en el último descanso con los ecos apagados.
- En la orilla norte, `A1_SELLO` restaura los tres tramos uno tras otro (encuadre lateral), guarda A1 y abre `Puerta_Barrio`. El disco del sello gira despacio desde entonces.

### A2 · La hora detenida (Barrio Perdido y Plaza de los Relojes, Mara)

Objetos: `Z03_Barrio/Personajes/Mara`, `Interactivos/A2_TAZA|A2_CARTA|A2_FAROL` (`PuntoInteraccion`, `Camara`), `Recuerdos/A2_*_Recuerdo`, `Z05_Plaza/Interactivos/A2_RELOJ_TAZA|CARTA|FAROL` (`Aguja`, `LuzRevision`), `A2_CONFIRMAR` (`Campana`, `Camara`), `A2_PUERTA_ACUEDUCTO`, `A2_PUERTA_ARCHIVO`.

- Los tres recuerdos se miran en cualquier orden y tantas veces como se quiera. La escena del recuerdo aparece con `_Aparicion`, se encuadra y se narra. Al terminar, se anota en el Cuaderno (categoría Recuerdos) con su hora.
- Cada reloj avanza su aguja por las marcas 00 → 04 → 08 → 12 → 16 → 18 → 00. La hora se guarda en cada cambio.
- `A2_CONFIRMAR` con menos de tres recuerdos: la campana no responde y se dice cuántos faltan. No cuenta como intento.
- Combinación incorrecta: campana apagada y corta, y se enciende `LuzRevision` **solo** en los relojes equivocados. Los correctos no se tocan. Al mover una aguja señalada, su luz se apaga.
- Combinación correcta (taza 08, carta 12, farol 18): campana larga, encuadre, se abren las puertas del Acueducto y del Archivo exterior. El Archivo interior sigue dependiendo de A3, como dice el documento.
- La interfaz no revela la respuesta: las pistas remiten a los recuerdos del Cuaderno.

**Decisión de diseño a confirmar.** El documento no dice qué pasa si se confirma sin haber visto los recuerdos. Se eligió lo más conservador: la campana no responde hasta tener los tres. Así no se puede resolver probando combinaciones a ciegas.

## 7. Integración con los sistemas del juego

- **Interacción:** E sobre el `InteractuableRuinas` más cercano con línea de vista. Indicación «[E] …» en la interfaz.
- **Diálogos:** `SesionRuinas.Conversar` con la `CamaraDialogo` del personaje. El control vuelve al terminar. Los personajes cambian de texto según el progreso y no repiten la presentación.
- **Objetivos:** cada acertijo calcula su objetivo según el progreso y la posición. Por ejemplo, en el puente cambia en cada descanso.
- **Cuaderno (Tab):** categorías Pistas, Recuerdos, Personas, Páginas y Mapa. Las notas aparecen al activar su clave.
- **Mapa (M):** zonas descubiertas, rutas abiertas y cerradas con su requisito, destino y protagonista.
- **Q:** estela por los recorridos verificados de la escena (`Library/Ruinas_Recorridos.txt`, copiados en `GuiaRuinas`) y pista con tres niveles. Las compuertas (arcada, tramos, puertas) bloquean la ruta mientras están cerradas: Q no inventa pasos.
- **Pausa (Esc):** opciones, reiniciar las Ruinas (doble confirmación), salir al menú o al escritorio. El tiempo se detiene con el Cuaderno, el mapa y la pausa.

## 8. Conflictos encontrados (sin resolver: requieren autorización)

1. **Paso del Rescoldo a las Ruinas.** `FinalRescoldo` carga `Mundo3_RuinasDelRecuerdo` pero muestra el título «MUNDO 3 · POR AHORA SOLO VISUAL». Ese texto ya no es cierto. No se cambió porque es código del Rescoldo.
2. **Menú principal.** `MainMenu` → Continuar no sabe que existe el Mundo 3: si Bahía está completa carga el Rescoldo. Para continuar en las Ruinas habría que añadir la escena a esa lógica y a Build Settings (la escena no está en Build Settings). No se cambió porque es un sistema global.
3. **Sistemas del Rescoldo acoplados.** `RescoldoHUD`, `LlamadaRescoldo` y `ProgresoRescoldo` dependen de `ContenidoRescoldo` y de la clave `rescoldo.`, así que no se pueden reutilizar sin modificarlos. Se hizo un conjunto paralelo propio de las Ruinas que imita su diseño. Si algún día se generaliza (un HUD común parametrizado por contenido), las Ruinas son el segundo caso de uso.

## 9. Cómo seguir con A3–A5

1. Crear `A3...cs` heredando de `AcertijoRuinas`. Buscar los objetos con `Buscar(Sesion.Zona("Z04_Acueducto"), "...")` usando las rutas de `INVENTARIO_TECNICO.md`.
2. Para cada elemento con eco: `EcoDelPasado.Crear(transform, "<ID>", "<nombre>", zona, Sesion.Protagonista)` y `AnclaEco.Instalar(anchor, eco, "texto")`. Ecos de observación: `Recordar(sinLimite: true)` o una `AccionRuinas` con encuadre, como los recuerdos de A2.
3. Añadir el acertijo en `SesionRuinas.Awake` con `Nuevo<A3...>("A3 · ...")` **después** de A2: `AcertijoActual` es el primero sin completar, en orden.
4. Usar las claves reservadas (`ContenidoRuinas.A3` …) y añadir las intermedias en `ContenidoRuinas`, con su nota del Cuaderno si corresponde.
5. Si el acertijo abre o cierra pasos, añadir su `Compuerta` en `SesionRuinas.Compuertas()`. Si hay recorridos nuevos, añadirlos en `GuiaRuinas.Recorridos`.
6. Puntos seguros: usar los `CP_*` de la zona (`C.PuntoSeguro("CP_Z04_D1")`). No guardar posiciones libres.
7. `AplicarEstadoGuardado` debe dejar todo lo resuelto sin cinemáticas.
8. Ampliar `RuinasAutotest` con su recorrido y la comprobación de recarga.

Pendiente del documento para esa etapa: Nerea y el Acueducto (A3), el Archivo interior (requiere A3), los Jardines, el Palacio y la Puerta del Perdón (A4–A5).

## 10. Pruebas

Se ejecutan con el editor cerrado (son de modo juego):

```
Unity.exe -projectPath <proyecto> -executeMethod HuellasDeLuz.EditorTools.Ruinas.RuinasPruebaJuego.Recorrido -ruinas-autotest
Unity.exe -projectPath <proyecto> -executeMethod HuellasDeLuz.EditorTools.Ruinas.RuinasPruebaJuego.Recarga -ruinas-autotest -ruinas-recarga
```

La primera borra solo `ruinas_autotest.json` y juega A0–A2 con teclado virtual, caminando por las rutas de la guía. La segunda abre la partida que dejó la primera. Los informes y las capturas quedan en `Docs/Revisiones/Ruinas/A0_A2/`.

RESULTADOS_PENDIENTES
