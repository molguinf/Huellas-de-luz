# Mundo 4 — Guardado y progresión

## Archivo propio

`ProgresoJardines` (copia de la arquitectura de `ProgresoRuinas`, sin compartir su código) guarda en
`Application.persistentDataPath/jardines_estado_v1.json`. Las pruebas automáticas usan `jardines_autotest.json`
(argumento `-jardines-autotest`). **No toca** `partida.json`, el estado de El Rescoldo ni el de Las Ruinas, ni el menú.

Mismas garantías que en el Mundo 3: escritura atómica (`.tmp` + `File.Replace` con copia `.bak`), recuperación desde la
copia si el principal está dañado, y si ninguno se puede leer la sesión avisa y **no sobrescribe** nada. Se guarda al
activar cada bandera, al fijar un punto seguro, al pausar la aplicación y al salir.

Formato: `{ version, escena, banderas[], valores[], puntoSeguro }`. Todos los identificadores empiezan por `jardines.`
(validado).

## Banderas (`ContenidoJardines`)

| Bandera | Cuándo |
|---|---|
| `jardines.llegada` | al entrar por primera vez |
| `jardines.zona.z1…z4` | al pisar cada zona (mapa) |
| `jardines.a0.olmo`, `jardines.bruno` | conversaciones |
| `jardines.a0.muro_visto` | al tocar las raíces |
| `jardines.a0.brote1…3` | al despertar cada brote (en el momento de pulsar E) |
| `jardines.a0.completado` | al recogerse las raíces |
| `jardines.a1.abril`, `jardines.a1.abril_despues` | conversaciones con Abril |
| `jardines.a1.lirio1` | al abrir el lirio del manantial |
| `jardines.a1.completado` | cuando la Poza está llena (fija el punto seguro `poza`) |
| `jardines.a2.celia` | conversación |
| `jardines.a2.semilla1…3` | al despertar cada semilla |
| `jardines.a2.completado` | al terminar el despertar del Árbol (fija `corazon`) |
| `jardines.final` | tras la última conversación con Olmo (fija `contemplacion`) |

Las banderas que tienen nota en el Cuaderno avisan «Anotado en el Cuaderno: …» al activarse.

## Puntos seguros (checkpoints)

Objetos `Checkpoints/CP_*` de cada zona; se fijan al pasar a menos de 2,6 m sobre suelo firme (sonido `checkpoint`):
`CP_Llegada`, `CP_Bosque`, `CP_Brote1`, `CP_Arroyo`, `CP_Desfiladero`, `CP_Canon`, `CP_Poza`, `CP_Manantial`, `CP_Balsa`,
`CP_Grieta`, `CP_Corazon`, `CP_Contemplacion`. Identificador: `jardines.cp.<nombre sin CP_>`.

Al continuar, la protagonista aparece en su último punto seguro. Nunca aparece sobre algo que pueda no existir: los
nenúfares no son punto seguro.

## Carga: el mundo vuelve como estaba

`AplicarEstadoGuardado()` de cada acertijo, **sin cinemáticas**:

- A0: brotes despiertos (tallo, flores, hilo y nudo encendidos); si A0 está resuelto, raíces recogidas, bloqueo
  desactivado, flores del desfiladero y del sendero abiertas. Si se guardó justo entre el tercer brote y el muro, el muro
  termina de abrirse al cargar.
- A1: con el lirio 1, la primera etapa del agua corriendo (fuente, acequia, arco, balsa, Velo y brumas); con A1, todo el
  agua, la Poza llena y los nenúfares a flote.
- A2: semillas despiertas y venas del tronco proporcionales; con A2, el Árbol despierto, la copa florecida, el jardín
  crecido, rayos y partículas, el valle con su color (`radioVida` 420 m, aire «vivo») y Olmo en el promontorio.

Reiniciar desde la pausa (dos pulsaciones) borra solo el archivo de los Jardines.
