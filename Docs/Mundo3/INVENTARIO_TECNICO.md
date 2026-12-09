# Mundo 3 — Las Ruinas del Recuerdo: inventario técnico

> Generado por `RuinasBuilder` (Huellas de Luz → Mundo 3 → Construir) a partir de la escena real.
> No editar a mano: se reescribe en cada construcción. Las decisiones y desvíos están en `CONTINUIDAD_VISUAL.md`.

Escena: `Assets/00_Scenes/Mundo3_RuinasDelRecuerdo.unity` (no añadida a Build Settings). Mallas: `Assets/04_Models/RuinasDelRecuerdo/<Zona>_Mallas.asset`. Prefabs: `Assets/02_Prefabs/RuinasDelRecuerdo`.

Convenciones de cada zona (`Ruinas_del_Recuerdo/<Zona>/...`): `Escenario` (estático), `Presente` / `EcoTemporal` / `Restaurado` (variantes con el mismo pivote; 
EcoTemporal y Restaurado empiezan inactivas), `Interactivos` (objetos móviles o que aparecen, con su colisión de hijo), `Anclas`, `Personajes`, 
`Recuerdos` (escenas inactivas), `Vegetacion`, `Luces`, `Atmosfera`, `Colisiones` (colisión simplificada de lo estático), `Camaras`, `Checkpoints`, `Puntos`.

## Z01_Atrio

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Ancla | `A0_ANCLA` | `Ruinas_del_Recuerdo/Z01_Atrio/Anclas/A0_ANCLA` | (4,6, 0, 17,2) | 209 | sí | Símbolo «circulo». Activar tras hablar con Iriel; reconstruye A0_ARCADA. |
| Checkpoint | `CP_Z01_Entrada` | `Ruinas_del_Recuerdo/Z01_Atrio/Checkpoints/CP_Z01_Entrada` | (0, 4, -36) | 0 | sí | Llegada desde El Rescoldo (vestíbulo, y = 4). |
| Checkpoint | `CP_Z01_Patio` | `Ruinas_del_Recuerdo/Z01_Atrio/Checkpoints/CP_Z01_Patio` | (0, 0, 12) | 0 | sí | Antes de la grieta. |
| Checkpoint | `CP_Z01_RegresoGrieta` | `Ruinas_del_Recuerdo/Z01_Atrio/Checkpoints/CP_Z01_RegresoGrieta` | (-29,7, 0, 21,2) | 180 | sí | Rellano de la escalera de regreso (por si cae a la grieta). |
| Checkpoint | `CP_Z01_Salida` | `Ruinas_del_Recuerdo/Z01_Atrio/Checkpoints/CP_Z01_Salida` | (0, 0, 28,5) | 0 | sí | Al otro lado de la arcada. |
| Personaje | `Iriel` | `Ruinas_del_Recuerdo/Z01_Atrio/Personajes/Iriel` | (-5,5, 0, 15,5) | 154 | sí | Guardián de los recuerdos. Junto a la arcada derrumbada. |
| Punto | `A0_PlataformaFinal` | `Ruinas_del_Recuerdo/Z01_Atrio/Puntos/A0_PlataformaFinal` | (0, 0, 28,5) | 0 | sí | Suelo firme después del umbral: aquí se registra A0. |
| Punto | `A0_PlataformaInicio` | `Ruinas_del_Recuerdo/Z01_Atrio/Puntos/A0_PlataformaInicio` | (0, 0, 18) | 0 | sí | Suelo firme antes del umbral. |
| Punto | `A0_PortalSalida` | `Ruinas_del_Recuerdo/Z01_Atrio/Puntos/A0_PortalSalida` | (0, 0, 31,5) | 0 | sí | Pie de la gran escalinata hacia el Puente. |
| Punto | `Z01_Llegada` | `Ruinas_del_Recuerdo/Z01_Atrio/Puntos/Z01_Llegada` | (0, 4, -36) | 0 | sí | Aparición de la protagonista (anillo de luz). |
| Punto de cámara | `A0_CAM_Lateral` | `Ruinas_del_Recuerdo/Z01_Atrio/Camaras/A0_CAM_Lateral` | (14, 4, 21) | 278 | sí | Lateral de la arcada sobre la grieta. |
| Punto de cámara | `A0_CAM_Observacion` | `Ruinas_del_Recuerdo/Z01_Atrio/Camaras/A0_CAM_Observacion` | (6,5, 2,6, 13,5) | 326 | sí | Desde el ancla: la arcada completa en el encuadre. |
| Punto de cámara | `Iriel/CamaraDialogo` | `Ruinas_del_Recuerdo/Z01_Atrio/Personajes/Iriel/CamaraDialogo` | (-4,87, 1,7, 10,48) | 358 | sí | Plano de conversación (sin lógica). |
| Punto de cámara | `Z01_CAM_Escalinata` | `Ruinas_del_Recuerdo/Z01_Atrio/Camaras/Z01_CAM_Escalinata` | (9, 8, 28) | 343 | sí | La escalinata y el arco del puente. |
| Punto de cámara | `Z01_CAM_Panorama` | `Ruinas_del_Recuerdo/Z01_Atrio/Camaras/Z01_CAM_Panorama` | (0, 7,5, -41) | 0 | sí | Panorama inicial: arco, patio, puente, ciudad y Palacio al fondo. |
| Punto de cámara | `Z01_CAM_Patio` | `Ruinas_del_Recuerdo/Z01_Atrio/Camaras/Z01_CAM_Patio` | (-18, 5, -16) | 33 | sí | Vista del patio y de Iriel. |
| Punto de interacción | `A0_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z01_Atrio/Anclas/A0_ANCLA/PuntoInteraccion` | (3,83, 0, 15,8) | 29 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `Iriel/PuntoDialogo` | `Ruinas_del_Recuerdo/Z01_Atrio/Personajes/Iriel/PuntoDialogo` | (-4,55, 0, 13,52) | 334 | sí | Donde se coloca la protagonista para hablar. |
| Variante eco | `A0_ARCADA_Eco` | `Ruinas_del_Recuerdo/Z01_Atrio/EcoTemporal/A0_ARCADA_Eco` | (0, 0, 23) | 0 | no | Umbral de 6 m sobre la grieta (z 20–26), tablero a y = 0, encaja con ambos bordes. Activa la colisión del eco al materializar. |
| Variante presente | `A0_ARCADA_Presente` | `Ruinas_del_Recuerdo/Z01_Atrio/Presente/A0_ARCADA_Presente` | (0, 0, 23) | 0 | sí | Umbral de 6 m sobre la grieta (z 20–26), tablero a y = 0, encaja con ambos bordes. Activa la colisión del eco al materializar. |
| Variante restaurada | `A0_ARCADA_Restaurado` | `Ruinas_del_Recuerdo/Z01_Atrio/Restaurado/A0_ARCADA_Restaurado` | (0, 0, 23) | 0 | no | Umbral de 6 m sobre la grieta (z 20–26), tablero a y = 0, encaja con ambos bordes. Activa la colisión del eco al materializar. |

## Z02_Puente

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Ancla | `A1_TRAMO_01_ANCLA` | `Ruinas_del_Recuerdo/Z02_Puente/Anclas/A1_TRAMO_01_ANCLA` | (4,4, 12, 64,6) | 256 | sí | Símbolo «puente». Desde el estribo sur. Reconstruye A1_TRAMO_01. |
| Ancla | `A1_TRAMO_02_ANCLA` | `Ruinas_del_Recuerdo/Z02_Puente/Anclas/A1_TRAMO_02_ANCLA` | (1,95, 12, 82,6) | 259 | sí | Símbolo «puente». Desde el descanso 1. Reconstruye A1_TRAMO_02. |
| Ancla | `A1_TRAMO_03_ANCLA` | `Ruinas_del_Recuerdo/Z02_Puente/Anclas/A1_TRAMO_03_ANCLA` | (1,95, 12, 100,6) | 259 | sí | Símbolo «puente». Desde el descanso 2. Reconstruye A1_TRAMO_03. |
| Checkpoint | `CP_Z02_CabezaNorte` | `Ruinas_del_Recuerdo/Z02_Puente/Checkpoints/CP_Z02_CabezaNorte` | (0, 12, 118,5) | 0 | sí | Al cruzar el tramo 3. |
| Checkpoint | `CP_Z02_Descanso1` | `Ruinas_del_Recuerdo/Z02_Puente/Checkpoints/CP_Z02_Descanso1` | (-0,6, 12, 81) | 4 | sí | Descanso firme 1 (6 × 6 m): recuperación de caídas del tramo 2. |
| Checkpoint | `CP_Z02_Descanso2` | `Ruinas_del_Recuerdo/Z02_Puente/Checkpoints/CP_Z02_Descanso2` | (-0,6, 12, 99) | 4 | sí | Descanso firme 2 (6 × 6 m): recuperación de caídas del tramo 3. |
| Checkpoint | `CP_Z02_EstriboSur` | `Ruinas_del_Recuerdo/Z02_Puente/Checkpoints/CP_Z02_EstriboSur` | (-0,5, 12, 64) | 2 | sí | Antes del tramo 1: recuperación de caídas del tramo 1. |
| Checkpoint | `CP_Z02_Salida` | `Ruinas_del_Recuerdo/Z02_Puente/Checkpoints/CP_Z02_Salida` | (-20,5, 12, 134,5) | 304 | sí | Tras el sello, ante la Puerta_Barrio. |
| Interactivo | `A1_SELLO` | `Ruinas_del_Recuerdo/Z02_Puente/Interactivos/A1_SELLO` | (0, 12, 127,5) | 0 | sí | Sello de Elian: estabiliza los tres tramos (restaurado) y desbloquea Puerta_Barrio. Hijo «Disco» para encender o girar. |
| Personaje | `Elian` | `Ruinas_del_Recuerdo/Z02_Puente/Personajes/Elian` | (-4,4, 12, 62,6) | 146 | sí | Antiguo constructor. Antes del primer tramo, mirando a quien llega. |
| Puerta (hoja) | `Puerta_Barrio_HojaDer` | `Ruinas_del_Recuerdo/Z02_Puente/Interactivos/Puerta_Barrio_HojaDer` | (-22,66, 12, 138,37) | 306 | sí | Cerrada. Abrir: rotación Y local -100°. Requisito: A1 (sello de Elian) |
| Puerta (hoja) | `Puerta_Barrio_HojaIzq` | `Ruinas_del_Recuerdo/Z02_Puente/Interactivos/Puerta_Barrio_HojaIzq` | (-25,34, 12, 134,63) | 306 | sí | Cerrada. Abrir: rotación Y local +100°. Requisito: A1 (sello de Elian) |
| Punto de cámara | `A1_CAM_Acceso` | `Ruinas_del_Recuerdo/Z02_Puente/Camaras/A1_CAM_Acceso` | (1,5, 15,2, 62,2) | 358 | sí | Desde el estribo: el extremo opuesto y los tres anclajes a la vista. |
| Punto de cámara | `A1_CAM_LateralEste` | `Ruinas_del_Recuerdo/Z02_Puente/Camaras/A1_CAM_LateralEste` | (34, 18, 96) | 263 | sí | Vista lateral (este). |
| Punto de cámara | `A1_CAM_LateralOeste` | `Ruinas_del_Recuerdo/Z02_Puente/Camaras/A1_CAM_LateralOeste` | (-34, 20, 90) | 90 | sí | Vista lateral del puente y los tramos. |
| Punto de cámara | `A1_CAM_Sello` | `Ruinas_del_Recuerdo/Z02_Puente/Camaras/A1_CAM_Sello` | (5, 15, 121) | 322 | sí | El sello con los tramos detrás. |
| Punto de cámara | `A1_CAM_Tramo01` | `Ruinas_del_Recuerdo/Z02_Puente/Camaras/A1_CAM_Tramo01` | (-1,5, 14,6, 62,8) | 5 | sí | Encuadre del tramo 1 desde su suelo firme. |
| Punto de cámara | `A1_CAM_Tramo02` | `Ruinas_del_Recuerdo/Z02_Puente/Camaras/A1_CAM_Tramo02` | (-1,5, 14,6, 80,8) | 5 | sí | Encuadre del tramo 2 desde su suelo firme. |
| Punto de cámara | `A1_CAM_Tramo03` | `Ruinas_del_Recuerdo/Z02_Puente/Camaras/A1_CAM_Tramo03` | (-1,5, 14,6, 98,8) | 5 | sí | Encuadre del tramo 3 desde su suelo firme. |
| Punto de cámara | `Elian/CamaraDialogo` | `Ruinas_del_Recuerdo/Z02_Puente/Personajes/Elian/CamaraDialogo` | (-3,07, 13,7, 57,72) | 350 | sí | Plano de conversación (sin lógica). |
| Punto de interacción | `A1_SELLO/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z02_Puente/Interactivos/A1_SELLO/PuntoInteraccion` | (0, 12, 125,1) | 0 | sí |  |
| Punto de interacción | `A1_TRAMO_01_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z02_Puente/Anclas/A1_TRAMO_01_ANCLA/PuntoInteraccion` | (3,16, 12, 64,29) | 76 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A1_TRAMO_02_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z02_Puente/Anclas/A1_TRAMO_02_ANCLA/PuntoInteraccion` | (0,98, 12, 82,41) | 79 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A1_TRAMO_03_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z02_Puente/Anclas/A1_TRAMO_03_ANCLA/PuntoInteraccion` | (0,98, 12, 100,41) | 79 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `Elian/PuntoDialogo` | `Ruinas_del_Recuerdo/Z02_Puente/Personajes/Elian/PuntoDialogo` | (-3,18, 12, 60,77) | 326 | sí | Donde se coloca la protagonista para hablar. |
| Variante eco | `A1_TRAMO_01_Eco` | `Ruinas_del_Recuerdo/Z02_Puente/EcoTemporal/A1_TRAMO_01_Eco` | (0, 12, 72) | 0 | no | Tramo 1: z 66–78 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |
| Variante eco | `A1_TRAMO_02_Eco` | `Ruinas_del_Recuerdo/Z02_Puente/EcoTemporal/A1_TRAMO_02_Eco` | (0, 12, 90) | 0 | no | Tramo 2: z 84–96 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |
| Variante eco | `A1_TRAMO_03_Eco` | `Ruinas_del_Recuerdo/Z02_Puente/EcoTemporal/A1_TRAMO_03_Eco` | (0, 12, 108) | 0 | no | Tramo 3: z 102–114 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |
| Variante presente | `A1_TRAMO_01_Presente` | `Ruinas_del_Recuerdo/Z02_Puente/Presente/A1_TRAMO_01_Presente` | (0, 12, 72) | 0 | sí | Tramo 1: z 66–78 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |
| Variante presente | `A1_TRAMO_02_Presente` | `Ruinas_del_Recuerdo/Z02_Puente/Presente/A1_TRAMO_02_Presente` | (0, 12, 90) | 0 | sí | Tramo 2: z 84–96 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |
| Variante presente | `A1_TRAMO_03_Presente` | `Ruinas_del_Recuerdo/Z02_Puente/Presente/A1_TRAMO_03_Presente` | (0, 12, 108) | 0 | sí | Tramo 3: z 102–114 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |
| Variante restaurada | `A1_TRAMO_01_Restaurado` | `Ruinas_del_Recuerdo/Z02_Puente/Restaurado/A1_TRAMO_01_Restaurado` | (0, 12, 72) | 0 | no | Tramo 1: z 66–78 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |
| Variante restaurada | `A1_TRAMO_02_Restaurado` | `Ruinas_del_Recuerdo/Z02_Puente/Restaurado/A1_TRAMO_02_Restaurado` | (0, 12, 90) | 0 | no | Tramo 2: z 84–96 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |
| Variante restaurada | `A1_TRAMO_03_Restaurado` | `Ruinas_del_Recuerdo/Z02_Puente/Restaurado/A1_TRAMO_03_Restaurado` | (0, 12, 108) | 0 | no | Tramo 3: z 102–114 (12 m), tablero 6 m a y = 12. Encaja con los descansos. |

## Z03_Barrio

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Checkpoint | `CP_Z03_Entrada` | `Ruinas_del_Recuerdo/Z03_Barrio/Checkpoints/CP_Z03_Entrada` | (-69, 25, 185) | 308 | sí | Entrada al barrio desde la senda del puente. |
| Checkpoint | `CP_Z03_Placita` | `Ruinas_del_Recuerdo/Z03_Barrio/Checkpoints/CP_Z03_Placita` | (-104, 25, 212) | 315 | sí | Placita de Mara. |
| Checkpoint | `CP_Z03_Salida` | `Ruinas_del_Recuerdo/Z03_Barrio/Checkpoints/CP_Z03_Salida` | (-68, 25, 254) | 36 | sí | Pie de la Escalinata de los Relojes. |
| Interactivo | `A2_CARTA` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_CARTA` | (-109,5, 26,08, 246) | 0 | sí | Objeto de recuerdo «carta». Despedida a las 12:00. Escena: A2_CARTA_Recuerdo. |
| Interactivo | `A2_FAROL` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_FAROL` | (-133, 26,08, 188,5) | 270 | sí | Objeto de recuerdo «farol». Evacuación a las 18:00. Escena: A2_FAROL_Recuerdo. |
| Interactivo | `A2_TAZA` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_TAZA` | (-142, 26,08, 211) | 270 | sí | Objeto de recuerdo «taza». Desayuno a las 08:00. Escena: A2_TAZA_Recuerdo. |
| Personaje | `Mara` | `Ruinas_del_Recuerdo/Z03_Barrio/Personajes/Mara` | (-100,5, 25, 210,5) | 119 | sí | Habitante del barrio. En la placita, junto al pozo; mira hacia la calle de llegada. |
| Punto de cámara | `A2_CARTA/Camara` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_CARTA/Camara` | (-110,6, 26,9, 243,4) | 23 | sí | Encuadre del objeto sobre su pedestal. |
| Punto de cámara | `A2_FAROL/Camara` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_FAROL/Camara` | (-130,4, 26,9, 187,4) | 293 | sí | Encuadre del objeto sobre su pedestal. |
| Punto de cámara | `A2_TAZA/Camara` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_TAZA/Camara` | (-139,4, 26,9, 209,9) | 293 | sí | Encuadre del objeto sobre su pedestal. |
| Punto de cámara | `Mara/CamaraDialogo` | `Ruinas_del_Recuerdo/Z03_Barrio/Personajes/Mara/CamaraDialogo` | (-97,07, 26,7, 206,78) | 322 | sí | Plano de conversación (sin lógica). |
| Punto de cámara | `Z03_CAM_Llegada` | `Ruinas_del_Recuerdo/Z03_Barrio/Camaras/Z03_CAM_Llegada` | (-66, 30,5, 180) | 312 | sí | Primera vista del barrio con la torre del reloj al fondo. |
| Punto de cámara | `Z03_CAM_Placita` | `Ruinas_del_Recuerdo/Z03_Barrio/Camaras/Z03_CAM_Placita` | (-96, 29,2, 205) | 313 | sí | Placita, Mara y las tres calles. |
| Punto de cámara | `Z03_CAM_TorreReloj` | `Ruinas_del_Recuerdo/Z03_Barrio/Camaras/Z03_CAM_TorreReloj` | (-108, 28, 216) | 40 | sí | La torre del reloj vista desde el barrio. |
| Punto de interacción | `A2_CARTA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_CARTA/PuntoInteraccion` | (-109,5, 25, 244,7) | 0 | sí |  |
| Punto de interacción | `A2_FAROL/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_FAROL/PuntoInteraccion` | (-131,7, 25, 188,5) | 270 | sí |  |
| Punto de interacción | `A2_TAZA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z03_Barrio/Interactivos/A2_TAZA/PuntoInteraccion` | (-140,7, 25, 211) | 270 | sí |  |
| Punto de interacción | `Mara/PuntoDialogo` | `Ruinas_del_Recuerdo/Z03_Barrio/Personajes/Mara/PuntoDialogo` | (-98,57, 25, 209,44) | 299 | sí | Donde se coloca la protagonista para hablar. |
| Recuerdo narrativo | `A2_CARTA_Recuerdo` | `Ruinas_del_Recuerdo/Z03_Barrio/Recuerdos/A2_CARTA_Recuerdo` | (-108,6, 25, 236,8) | 0 | no | Despedida a las 12:00, ante la puerta de la casa. (inactivo; personas independientes; no es superficie física) |
| Recuerdo narrativo | `A2_FAROL_Recuerdo` | `Ruinas_del_Recuerdo/Z03_Barrio/Recuerdos/A2_FAROL_Recuerdo` | (-97,06, 25, 224,98) | 0 | no | Evacuación a las 18:00: los habitantes salen hacia la escalinata. (inactivo; personas independientes; no es superficie física) |
| Recuerdo narrativo | `A2_TAZA_Recuerdo` | `Ruinas_del_Recuerdo/Z03_Barrio/Recuerdos/A2_TAZA_Recuerdo` | (-139,63, 25, 207,67) | 0 | no | Desayuno a las 08:00: la familia alrededor de la mesa. (inactivo; personas independientes; no es superficie física) |
| Vivienda | `Z03_CasaCarta` | `Ruinas_del_Recuerdo/Z03_Barrio/Escenario/Z03_CasaCarta` | (-108, 25, 243) | 0 | sí | Puerta abierta al sur, símbolo «carta» encendido sobre el dintel. |
| Vivienda | `Z03_CasaFarol` | `Ruinas_del_Recuerdo/Z03_Barrio/Escenario/Z03_CasaFarol` | (-131, 25, 186) | 0 | sí | Puerta abierta al este, símbolo «farol» encendido sobre el dintel. |
| Vivienda | `Z03_CasaTaza` | `Ruinas_del_Recuerdo/Z03_Barrio/Escenario/Z03_CasaTaza` | (-140, 25, 210) | 0 | sí | Puerta abierta al este, símbolo «taza» encendido sobre el dintel. |

## Z04_Acueducto

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Agua | `A3_AGUA_C1a` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_C1a` | (110, 66,22, 176,3) | 0 | sí | Primer tramo: lleno desde el inicio hasta la rotura. Activa al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_C1b` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_C1b` | (110, 66,08, 192) | 0 | no | Agua sobre el eco/restauración de A3_CANAL_01. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_C1c` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_C1c` | (110, 65,95, 206,4) | 0 | no | Hasta D1. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_C2a` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_C2a` | (110, 65, 238,5) | 0 | no | Sale del depósito A lleno. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_C2b` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_C2b` | (110, 64,82, 256) | 0 | no | Agua sobre el eco/restauración de A3_CANAL_02. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_C2c` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_C2c` | (110, 64,72, 266,4) | 0 | no | Hasta D2. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_C3` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_C3` | (110, 63,31, 344,6) | 0 | no | De D3 al jardín (continúa en A3_AGUA_Jardin). Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_Cascada_C1Roto` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_Cascada_C1Roto` | (110, 48, 184) | 0 | sí | Se derrama por la rotura 1 (activo hasta reconstruir A3_CANAL_01). Activa al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_Cascada_C2Roto` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_Cascada_C2Roto` | (110, 48, 248) | 0 | no | Se derrama por la rotura 2 si el depósito A está lleno y A3_CANAL_02 no existe. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D1` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D1` | (110, 65,9, 214) | 0 | no | Agua en la pila de A3_D1. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D1_Desague` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D1_Desague` | (113,6, 65,6, 214) | 0 | no | Salida al desagüe de A3_D1 (posición este): el agua cae visiblemente al valle. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D1_Norte` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D1_Norte` | (110, 65,6, 216) | 0 | no | Salida correcta de A3_D1 (posición norte). Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D2` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D2` | (110, 64,7, 270) | 0 | no | Agua en la pila de A3_D2. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D2_Desague` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D2_Desague` | (113,6, 64,4, 270) | 0 | no | Salida al desagüe de A3_D2 (posición este): el agua cae visiblemente al valle. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D2_Norte` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D2_Norte` | (110, 64,4, 272) | 0 | no | Salida correcta de A3_D2 (posición norte). Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D3` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D3` | (110, 63,9, 286) | 0 | no | Agua en la pila de A3_D3. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D3_Desague` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D3_Desague` | (113,6, 63,6, 286) | 0 | no | Salida al desagüe de A3_D3 (posición este): el agua cae visiblemente al valle. Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_D3_Norte` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_D3_Norte` | (110, 63,6, 288) | 0 | no | Salida correcta de A3_D3 (posición norte). Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Agua | `A3_AGUA_Manantial` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/Agua/A3_AGUA_Manantial` | (110, 66,6, 163,5) | 0 | sí | Manantial: pila llena y caño de la gruta (activo desde el inicio). Activa al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Ancla | `A3_CANAL_01_ANCLA` | `Ruinas_del_Recuerdo/Z04_Acueducto/Anclas/A3_CANAL_01_ANCLA` | (102, 67, 180) | 71 | sí | Símbolo «gota». Mirador oeste. Reconstruye A3_CANAL_01 (sin temporizador durante la prueba de flujo). |
| Ancla | `A3_CANAL_02_ANCLA` | `Ruinas_del_Recuerdo/Z04_Acueducto/Anclas/A3_CANAL_02_ANCLA` | (102, 67, 244) | 71 | sí | Símbolo «gota». Mirador oeste. Reconstruye A3_CANAL_02. |
| Checkpoint | `CP_Z04_D1` | `Ruinas_del_Recuerdo/Z04_Acueducto/Checkpoints/CP_Z04_D1` | (104,95, 67, 210) | 52 | sí | Recuperación de caídas en el primer tramo. |
| Checkpoint | `CP_Z04_D2` | `Ruinas_del_Recuerdo/Z04_Acueducto/Checkpoints/CP_Z04_D2` | (104,95, 67, 266) | 52 | sí | Recuperación de caídas en el segundo tramo. |
| Checkpoint | `CP_Z04_Llegada` | `Ruinas_del_Recuerdo/Z04_Acueducto/Checkpoints/CP_Z04_Llegada` | (104,5, 67, 300) | 176 | sí | Llegada desde la Plaza (unión con la pasarela). |
| Checkpoint | `CP_Z04_Manantial` | `Ruinas_del_Recuerdo/Z04_Acueducto/Checkpoints/CP_Z04_Manantial` | (105,75, 67, 163) | 0 | sí | Junto a la fuente. |
| Checkpoint | `CP_Z04_Salida` | `Ruinas_del_Recuerdo/Z04_Acueducto/Checkpoints/CP_Z04_Salida` | (105,75, 63,68, 396) | 10 | sí | Bajada al jardín. |
| Interactivo | `A3_D1` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D1` | (110, 65,6, 214) | 0 | sí | Desviador. Hacia el depósito A (norte). Hijo «Corona»: rotación local Y 0° = norte («cuenco», correcta), 90° = este («desague»). Empieza en 90°. |
| Interactivo | `A3_D2` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D2` | (110, 64,4, 270) | 0 | sí | Desviador. Hacia el depósito B (norte). Hijo «Corona»: rotación local Y 0° = norte («cuenco2», correcta), 90° = este («desague»). Empieza en 90°. |
| Interactivo | `A3_D3` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D3` | (110, 63,6, 286) | 0 | sí | Desviador. Hacia el jardín (norte). Hijo «Corona»: rotación local Y 0° = norte («hoja», correcta), 90° = este («desague»). Empieza en 90°. |
| Interactivo | `A3_DEPOSITO_A` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_DEPOSITO_A` | (113,5, 63, 222) | 0 | sí | Depósito «cuenco». Hijo «Agua» (inactivo) en «Nivel_Vacio» (y 63,05); subirlo a «Nivel_Lleno» (y 65,10). Boca sur a y 65,80, boca norte a y 64,80. |
| Interactivo | `A3_DEPOSITO_B` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_DEPOSITO_B` | (113,5, 61,6, 278) | 0 | sí | Depósito «cuenco2». Hijo «Agua» (inactivo) en «Nivel_Vacio» (y 61,65); subirlo a «Nivel_Lleno» (y 63,90). Boca sur a y 64,60, boca norte a y 63,60. |
| Personaje | `Nerea` | `Ruinas_del_Recuerdo/Z04_Acueducto/Personajes/Nerea` | (101,8, 67, 295,2) | 29 | sí | Cuidadora del agua. En el mirador junto a la llegada desde la Plaza. |
| Punto | `A3_D1/Salida_Correcta` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D1/Salida_Correcta` | (110, 65,9, 216,2) | 0 | sí |  |
| Punto | `A3_D1/Salida_Desague` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D1/Salida_Desague` | (113,6, 65,9, 214) | 0 | sí |  |
| Punto | `A3_D2/Salida_Correcta` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D2/Salida_Correcta` | (110, 64,7, 272,2) | 0 | sí |  |
| Punto | `A3_D2/Salida_Desague` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D2/Salida_Desague` | (113,6, 64,7, 270) | 0 | sí |  |
| Punto | `A3_D3/Salida_Correcta` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D3/Salida_Correcta` | (110, 63,9, 288,2) | 0 | sí |  |
| Punto | `A3_D3/Salida_Desague` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D3/Salida_Desague` | (113,6, 63,9, 286) | 0 | sí |  |
| Punto | `A3_DEPOSITO_A/Nivel_Lleno` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_DEPOSITO_A/Nivel_Lleno` | (113,5, 65,1, 222) | 0 | sí |  |
| Punto | `A3_DEPOSITO_A/Nivel_Vacio` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_DEPOSITO_A/Nivel_Vacio` | (113,5, 63,05, 222) | 0 | sí |  |
| Punto | `A3_DEPOSITO_B/Nivel_Lleno` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_DEPOSITO_B/Nivel_Lleno` | (113,5, 63,9, 278) | 0 | sí |  |
| Punto | `A3_DEPOSITO_B/Nivel_Vacio` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_DEPOSITO_B/Nivel_Vacio` | (113,5, 61,65, 278) | 0 | sí |  |
| Punto | `A3_FUENTE_ORIGEN` | `Ruinas_del_Recuerdo/Z04_Acueducto/Puntos/A3_FUENTE_ORIGEN` | (106,8, 67, 165,9) | 127 | sí | Fuente del manantial (marca de gota). |
| Punto de cámara | `A3_CAM_Canal01` | `Ruinas_del_Recuerdo/Z04_Acueducto/Camaras/A3_CAM_Canal01` | (100,6, 70,2, 174) | 28 | sí | Tramo roto 1 desde su mirador. |
| Punto de cámara | `A3_CAM_Canal02` | `Ruinas_del_Recuerdo/Z04_Acueducto/Camaras/A3_CAM_Canal02` | (100,6, 70,2, 238) | 28 | sí | Tramo roto 2 desde su mirador. |
| Punto de cámara | `A3_CAM_DescensoJardines` | `Ruinas_del_Recuerdo/Z04_Acueducto/Camaras/A3_CAM_DescensoJardines` | (62, 76, 352) | 45 | sí | De perfil: la pasarela (+67) baja en rampa hasta la terraza T1 de los Jardines (+63,4). |
| Punto de cámara | `A3_CAM_Flujo` | `Ruinas_del_Recuerdo/Z04_Acueducto/Camaras/A3_CAM_Flujo` | (98, 76, 196) | 15 | sí | Recorrido del agua: D1 → A → D2 → B → D3. |
| Punto de cámara | `A3_CAM_Panorama` | `Ruinas_del_Recuerdo/Z04_Acueducto/Camaras/A3_CAM_Panorama` | (74, 66, 300) | 148 | sí | El acueducto entero desde el viaducto de la Plaza. |
| Punto de cámara | `A3_CAM_Valle` | `Ruinas_del_Recuerdo/Z04_Acueducto/Camaras/A3_CAM_Valle` | (70, 40, 226) | 90 | sí | Los arcos colosales desde el valle. |
| Punto de cámara | `A3_D1/Camara` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D1/Camara` | (103,8, 70,2, 209,8) | 54 | sí |  |
| Punto de cámara | `A3_D2/Camara` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D2/Camara` | (103,8, 70,2, 265,8) | 54 | sí |  |
| Punto de cámara | `A3_D3/Camara` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D3/Camara` | (103,8, 70,2, 281,8) | 54 | sí |  |
| Punto de cámara | `A3_DEPOSITO_A_CAM` | `Ruinas_del_Recuerdo/Z04_Acueducto/Camaras/A3_DEPOSITO_A_CAM` | (104,2, 70,4, 211) | 40 | sí | La cuba desde la pasarela. |
| Punto de cámara | `A3_DEPOSITO_B_CAM` | `Ruinas_del_Recuerdo/Z04_Acueducto/Camaras/A3_DEPOSITO_B_CAM` | (104,2, 70,4, 267) | 40 | sí | La cuba desde la pasarela. |
| Punto de cámara | `Nerea/CamaraDialogo` | `Ruinas_del_Recuerdo/Z04_Acueducto/Personajes/Nerea/CamaraDialogo` | (105,55, 68,7, 298,6) | 233 | sí | Plano de conversación (sin lógica). |
| Punto de interacción | `A3_CANAL_01_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z04_Acueducto/Anclas/A3_CANAL_01_ANCLA/PuntoInteraccion` | (103,06, 67, 180,37) | 251 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A3_CANAL_02_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z04_Acueducto/Anclas/A3_CANAL_02_ANCLA/PuntoInteraccion` | (103,06, 67, 244,37) | 251 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A3_D1/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D1/PuntoInteraccion` | (106,6, 67, 214) | 90 | sí | En la pasarela, frente al atril. |
| Punto de interacción | `A3_D2/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D2/PuntoInteraccion` | (106,6, 67, 270) | 90 | sí | En la pasarela, frente al atril. |
| Punto de interacción | `A3_D3/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z04_Acueducto/Interactivos/A3_D3/PuntoInteraccion` | (106,6, 67, 286) | 90 | sí | En la pasarela, frente al atril. |
| Punto de interacción | `Nerea/PuntoDialogo` | `Ruinas_del_Recuerdo/Z04_Acueducto/Personajes/Nerea/PuntoDialogo` | (102,88, 67, 297,12) | 209 | sí | Donde se coloca la protagonista para hablar. |
| Variante eco | `A3_CANAL_01_Eco` | `Ruinas_del_Recuerdo/Z04_Acueducto/EcoTemporal/A3_CANAL_01_Eco` | (110,4, 65,78, 192) | 0 | no | Tramo roto 1: z 184–200. Orden superior del anillo este + canal; encaja con los bordes del canal fijo (fondo 65,85 → 65,71). |
| Variante eco | `A3_CANAL_02_Eco` | `Ruinas_del_Recuerdo/Z04_Acueducto/EcoTemporal/A3_CANAL_02_Eco` | (110,4, 64,52, 256) | 0 | no | Tramo roto 2: z 248–264. Orden superior del anillo este + canal; encaja con los bordes del canal fijo (fondo 64,60 → 64,44). |
| Variante presente | `A3_CANAL_01_Presente` | `Ruinas_del_Recuerdo/Z04_Acueducto/Presente/A3_CANAL_01_Presente` | (110,4, 65,78, 192) | 0 | sí | Tramo roto 1: z 184–200. Orden superior del anillo este + canal; encaja con los bordes del canal fijo (fondo 65,85 → 65,71). |
| Variante presente | `A3_CANAL_02_Presente` | `Ruinas_del_Recuerdo/Z04_Acueducto/Presente/A3_CANAL_02_Presente` | (110,4, 64,52, 256) | 0 | sí | Tramo roto 2: z 248–264. Orden superior del anillo este + canal; encaja con los bordes del canal fijo (fondo 64,60 → 64,44). |
| Variante restaurada | `A3_CANAL_01_Restaurado` | `Ruinas_del_Recuerdo/Z04_Acueducto/Restaurado/A3_CANAL_01_Restaurado` | (110,4, 65,78, 192) | 0 | no | Tramo roto 1: z 184–200. Orden superior del anillo este + canal; encaja con los bordes del canal fijo (fondo 65,85 → 65,71). |
| Variante restaurada | `A3_CANAL_02_Restaurado` | `Ruinas_del_Recuerdo/Z04_Acueducto/Restaurado/A3_CANAL_02_Restaurado` | (110,4, 64,52, 256) | 0 | no | Tramo roto 2: z 248–264. Orden superior del anillo este + canal; encaja con los bordes del canal fijo (fondo 64,60 → 64,44). |

## Z05_Plaza

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Aguja | `Z05_TorreReloj_Aguja1` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/Z05_TorreReloj_Aguja1` | (0, 78,5, 348,32) | 180 | sí | Aguja de la torre (decorativa). Rotación local Z = −15° × hora (00 arriba). Detenida a las 18. |
| Aguja | `Z05_TorreReloj_Aguja2` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/Z05_TorreReloj_Aguja2` | (4,32, 78,5, 344) | 270 | sí | Aguja de la torre (decorativa). Rotación local Z = −15° × hora (00 arriba). Detenida a las 18. |
| Aguja | `Z05_TorreReloj_Aguja3` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/Z05_TorreReloj_Aguja3` | (0, 78,5, 339,68) | 0 | sí | Aguja de la torre (decorativa). Rotación local Z = −15° × hora (00 arriba). Detenida a las 18. |
| Aguja | `Z05_TorreReloj_Aguja4` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/Z05_TorreReloj_Aguja4` | (-4,32, 78,5, 344) | 90 | sí | Aguja de la torre (decorativa). Rotación local Z = −15° × hora (00 arriba). Detenida a las 18. |
| Checkpoint | `CP_Z05_Atajo` | `Ruinas_del_Recuerdo/Z05_Plaza/Checkpoints/CP_Z05_Atajo` | (28, 48, 380,5) | 33 | sí | Llegada del atajo desde los Jardines. |
| Checkpoint | `CP_Z05_Centro` | `Ruinas_del_Recuerdo/Z05_Plaza/Checkpoints/CP_Z05_Centro` | (-6, 48, 326) | 33 | sí | Junto a los relojes. |
| Checkpoint | `CP_Z05_Entrada` | `Ruinas_del_Recuerdo/Z05_Plaza/Checkpoints/CP_Z05_Entrada` | (-40, 48, 335,5) | 89 | sí | Entrada a la plaza por el arco oeste. |
| Checkpoint | `CP_Z05_SalidaAcueducto` | `Ruinas_del_Recuerdo/Z05_Plaza/Checkpoints/CP_Z05_SalidaAcueducto` | (41, 48, 325) | 90 | sí | Ante la puerta del Acueducto. |
| Checkpoint | `CP_Z05_SalidaArchivo` | `Ruinas_del_Recuerdo/Z05_Plaza/Checkpoints/CP_Z05_SalidaArchivo` | (-28, 48, 380,5) | 329 | sí | Ante la puerta del Archivo. |
| Hito | `Z05_TorreReloj` | `Ruinas_del_Recuerdo/Z05_Plaza/Escenario/Z05_TorreReloj` | (0, 48, 344) | 0 | sí | Torre de 44 m: visible desde el barrio y el puente. |
| Interactivo | `A2_CONFIRMAR` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_CONFIRMAR` | (0, 48, 335,2) | 0 | sí | Reloj central. Hijo «Campana» (pivote en el yugo, balanceo en X local). Ventanas taza/carta/farol en el atril. |
| Interactivo | `A2_RELOJ_CARTA` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_CARTA` | (0, 48, 323) | 0 | sí | Reloj «carta». Solución 12. Posiciones 00, 04, 08, 12, 16, 18. Hijo «Aguja»: rotación local Z = −15° × hora (00 arriba; 18 = −270°). «LuzRevision» inactivo: anillo para señalar un reloj incorrecto. |
| Interactivo | `A2_RELOJ_FAROL` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_FAROL` | (15,5, 48, 330) | 297 | sí | Reloj «farol». Solución 18. Posiciones 00, 04, 08, 12, 16, 18. Hijo «Aguja»: rotación local Z = −15° × hora (00 arriba; 18 = −270°). «LuzRevision» inactivo: anillo para señalar un reloj incorrecto. |
| Interactivo | `A2_RELOJ_TAZA` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_TAZA` | (-15,5, 48, 330) | 63 | sí | Reloj «taza». Solución 08. Posiciones 00, 04, 08, 12, 16, 18. Hijo «Aguja»: rotación local Z = −15° × hora (00 arriba; 18 = −270°). «LuzRevision» inactivo: anillo para señalar un reloj incorrecto. |
| Puerta (hoja) | `A2_PUERTA_ACUEDUCTO_HojaDer` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_PUERTA_ACUEDUCTO_HojaDer` | (45, 48, 322,5) | 90 | sí | Cerrada. Abrir: rotación Y local -100°. Requisito: A2 (reloj central) |
| Puerta (hoja) | `A2_PUERTA_ACUEDUCTO_HojaIzq` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_PUERTA_ACUEDUCTO_HojaIzq` | (45, 48, 327,5) | 90 | sí | Cerrada. Abrir: rotación Y local +100°. Requisito: A2 (reloj central) |
| Puerta (hoja) | `A2_PUERTA_ARCHIVO_HojaDer` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_PUERTA_ARCHIVO_HojaDer` | (-27,92, 48, 386,39) | 326 | sí | Cerrada. Abrir: rotación Y local -100°. Requisito: A2 (reloj central): Archivo exterior |
| Puerta (hoja) | `A2_PUERTA_ARCHIVO_HojaIzq` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_PUERTA_ARCHIVO_HojaIzq` | (-32,08, 48, 383,61) | 326 | sí | Cerrada. Abrir: rotación Y local +100°. Requisito: A2 (reloj central): Archivo exterior |
| Puerta (hoja) | `A3_PUERTA_ATAJO_HojaDer` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A3_PUERTA_ATAJO_HojaDer` | (32,03, 48, 383,55) | 36 | sí | Cerrada. Abrir: rotación Y local -100°. Requisito: A3 (fuente del jardín): atajo seguro de retorno |
| Puerta (hoja) | `A3_PUERTA_ATAJO_HojaIzq` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A3_PUERTA_ATAJO_HojaIzq` | (27,97, 48, 386,45) | 36 | sí | Cerrada. Abrir: rotación Y local +100°. Requisito: A3 (fuente del jardín): atajo seguro de retorno |
| Punto | `Mara_Plaza` | `Ruinas_del_Recuerdo/Z05_Plaza/Puntos/Mara_Plaza` | (-7, 48, 331,5) | 62 | sí | Posición opcional de Mara en la plaza, junto al reloj central. |
| Punto de cámara | `A2_CAM_Plaza` | `Ruinas_del_Recuerdo/Z05_Plaza/Camaras/A2_CAM_Plaza` | (-22, 57, 306) | 36 | sí | Los tres relojes, el central y la torre. |
| Punto de cámara | `A2_CAM_Relojes` | `Ruinas_del_Recuerdo/Z05_Plaza/Camaras/A2_CAM_Relojes` | (0, 51,5, 311) | 0 | sí | Los tres relojes de pedestal con sus símbolos. |
| Punto de cámara | `A2_CONFIRMAR/Camara` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_CONFIRMAR/Camara` | (3,2, 51,2, 327,8) | 337 | sí |  |
| Punto de cámara | `A2_RELOJ_CARTA/Camara` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_CARTA/Camara` | (0, 51,1, 317,8) | 0 | sí | Esfera legible a pantalla completa. |
| Punto de cámara | `A2_RELOJ_FAROL/Camara` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_FAROL/Camara` | (20,12, 51,1, 327,62) | 297 | sí | Esfera legible a pantalla completa. |
| Punto de cámara | `A2_RELOJ_TAZA/Camara` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_TAZA/Camara` | (-20,12, 51,1, 327,62) | 63 | sí | Esfera legible a pantalla completa. |
| Punto de cámara | `Z05_CAM_Torre` | `Ruinas_del_Recuerdo/Z05_Plaza/Camaras/Z05_CAM_Torre` | (-30, 50, 330) | 65 | sí | Torre del reloj desde la entrada. |
| Punto de interacción | `A2_CONFIRMAR/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_CONFIRMAR/PuntoInteraccion` | (0, 48, 331,6) | 0 | sí |  |
| Punto de interacción | `A2_RELOJ_CARTA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_CARTA/PuntoInteraccion` | (0, 48, 320,6) | 0 | sí |  |
| Punto de interacción | `A2_RELOJ_FAROL/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_FAROL/PuntoInteraccion` | (17,63, 48, 328,9) | 297 | sí |  |
| Punto de interacción | `A2_RELOJ_TAZA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z05_Plaza/Interactivos/A2_RELOJ_TAZA/PuntoInteraccion` | (-17,63, 48, 328,9) | 63 | sí |  |

## Z06_Archivo

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Ancla | `A4_NICHO_ABANDONO_ANCLA` | `Ruinas_del_Recuerdo/Z06_Archivo/Anclas/A4_NICHO_ABANDONO_ANCLA` | (-113,6, 65, 495,2) | 149 | sí | Símbolo «casa_vacia». Eco del fragmento «III · La ciudad abandonada»: muestra A4_NICHO_ABANDONO_Recuerdo y la página A4_PAGINA_ABANDONO. |
| Ancla | `A4_NICHO_AVISO_ANCLA` | `Ruinas_del_Recuerdo/Z06_Archivo/Anclas/A4_NICHO_AVISO_ANCLA` | (-130,2, 65, 474,4) | 59 | sí | Símbolo «nube». Eco del fragmento «I · Aviso de la crecida»: muestra A4_NICHO_AVISO_Recuerdo y la página A4_PAGINA_AVISO. |
| Ancla | `A4_NICHO_EVACUACION_ANCLA` | `Ruinas_del_Recuerdo/Z06_Archivo/Anclas/A4_NICHO_EVACUACION_ANCLA` | (-89,8, 73, 485,6) | 239 | sí | Símbolo «puerta». Eco del fragmento «II · Evacuación de los habitantes»: muestra A4_NICHO_EVACUACION_Recuerdo y la página A4_PAGINA_EVACUACION. |
| Checkpoint | `CP_Z06_Atril` | `Ruinas_del_Recuerdo/Z06_Archivo/Checkpoints/CP_Z06_Atril` | (-110, 65, 462) | 0 | sí | Dentro, frente al atril. |
| Checkpoint | `CP_Z06_Galeria` | `Ruinas_del_Recuerdo/Z06_Archivo/Checkpoints/CP_Z06_Galeria` | (-110, 73, 495,6) | 0 | sí | Galería norte, ante la puerta del Palacio. |
| Checkpoint | `CP_Z06_Mirador` | `Ruinas_del_Recuerdo/Z06_Archivo/Checkpoints/CP_Z06_Mirador` | (-110, 73, 505) | 48 | sí | Mirador norte, salida al Palacio. |
| Checkpoint | `CP_Z06_Patio` | `Ruinas_del_Recuerdo/Z06_Archivo/Checkpoints/CP_Z06_Patio` | (-84, 65, 431,5) | 288 | sí | Llegada al patio del Archivo. |
| Checkpoint | `CP_Z06_Puerta` | `Ruinas_del_Recuerdo/Z06_Archivo/Checkpoints/CP_Z06_Puerta` | (-110, 65, 436) | 0 | sí | Ante la puerta (requiere A3). |
| Interactivo | `A4_ATRIL` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_ATRIL` | (-110, 65, 470) | 0 | sí | Atril central: tres ranuras numeradas 1–3 (orden aviso → evacuación → abandono). Estrado de 0,32 m (escalón). |
| Interactivo | `A4_PAGINA_ABANDONO` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_PAGINA_ABANDONO` | (-110, 66,12, 497,18) | 0 | no | III · La ciudad abandonada. Página independiente (inactiva) sobre el atril del nicho; se recoge y se coloca en A4_ATRIL. |
| Interactivo | `A4_PAGINA_AVISO` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_PAGINA_AVISO` | (-132,18, 66,12, 478) | 270 | no | I · Aviso de la crecida. Página independiente (inactiva) sobre el atril del nicho; se recoge y se coloca en A4_ATRIL. |
| Interactivo | `A4_PAGINA_EVACUACION` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_PAGINA_EVACUACION` | (-87,83, 74,12, 482) | 90 | no | II · Evacuación de los habitantes. Página independiente (inactiva) sobre el atril del nicho; se recoge y se coloca en A4_ATRIL. |
| Personaje | `Silas` | `Ruinas_del_Recuerdo/Z06_Archivo/Personajes/Silas` | (-115,5, 65, 466,5) | 166 | sí | Archivero. Junto al atril central, mirando hacia la entrada. |
| Puerta (hoja) | `A3_PUERTA_ARCHIVO_HojaDer` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A3_PUERTA_ARCHIVO_HojaDer` | (-107,5, 65, 440,5) | 0 | sí | Cerrada. Abrir: rotación Y local -100°. Requisito: A3 (fuente del jardín): interior del Archivo. |
| Puerta (hoja) | `A3_PUERTA_ARCHIVO_HojaIzq` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A3_PUERTA_ARCHIVO_HojaIzq` | (-112,5, 65, 440,5) | 0 | sí | Cerrada. Abrir: rotación Y local +100°. Requisito: A3 (fuente del jardín): interior del Archivo. |
| Puerta (hoja) | `A4_PUERTA_PALACIO_HojaDer` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_PUERTA_PALACIO_HojaDer` | (-107,8, 73, 499,3) | 0 | sí | Cerrada. Abrir: rotación Y local -100°. Requisito: A3 + A4 (atril central). Sale al mirador norte y a la ruta del Palacio. |
| Puerta (hoja) | `A4_PUERTA_PALACIO_HojaIzq` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_PUERTA_PALACIO_HojaIzq` | (-112,2, 73, 499,3) | 0 | sí | Cerrada. Abrir: rotación Y local +100°. Requisito: A3 + A4 (atril central). Sale al mirador norte y a la ruta del Palacio. |
| Punto | `A4_ATRIL/Ranura_1` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_ATRIL/Ranura_1` | (-110,85, 66,56, 469,94) | 0 | sí | Página del aviso (nube). |
| Punto | `A4_ATRIL/Ranura_2` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_ATRIL/Ranura_2` | (-110, 66,56, 469,94) | 0 | sí | Página de la evacuación (puerta). |
| Punto | `A4_ATRIL/Ranura_3` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_ATRIL/Ranura_3` | (-109,15, 66,56, 469,94) | 0 | sí | Página del abandono (casa vacía). |
| Punto de cámara | `A4_ATRIL/Camara` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_ATRIL/Camara` | (-108,6, 67,8, 466,6) | 337 | sí |  |
| Punto de cámara | `A4_CAM_Atril` | `Ruinas_del_Recuerdo/Z06_Archivo/Camaras/A4_CAM_Atril` | (-106, 67,9, 464,2) | 325 | sí | Las tres ranuras del atril. |
| Punto de cámara | `A4_CAM_Galerias` | `Ruinas_del_Recuerdo/Z06_Archivo/Camaras/A4_CAM_Galerias` | (-110, 76, 494) | 180 | sí | Desde la galería norte: nichos y atril a la vista. |
| Punto de cámara | `A4_CAM_Nave` | `Ruinas_del_Recuerdo/Z06_Archivo/Camaras/A4_CAM_Nave` | (-110, 68,2, 446) | 0 | sí | La nave, el atril y el ábside. |
| Punto de cámara | `Silas/CamaraDialogo` | `Ruinas_del_Recuerdo/Z06_Archivo/Personajes/Silas/CamaraDialogo` | (-115,93, 66,7, 461,46) | 10 | sí | Plano de conversación (sin lógica). |
| Punto de cámara | `Z06_CAM_Fachada` | `Ruinas_del_Recuerdo/Z06_Archivo/Camaras/Z06_CAM_Fachada` | (-84, 69, 424) | 308 | sí | La fachada del Archivo desde el patio. |
| Punto de interacción | `A4_ATRIL/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z06_Archivo/Interactivos/A4_ATRIL/PuntoInteraccion` | (-110, 65,32, 467,8) | 0 | sí | Sobre el estrado, al sur del pupitre. |
| Punto de interacción | `A4_NICHO_ABANDONO_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z06_Archivo/Anclas/A4_NICHO_ABANDONO_ANCLA/PuntoInteraccion` | (-112,98, 65, 494,17) | 329 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A4_NICHO_ABANDONO_PuntoPagina` | `Ruinas_del_Recuerdo/Z06_Archivo/Puntos/A4_NICHO_ABANDONO_PuntoPagina` | (-110, 65, 496,2) | 0 | sí | Frente al atril del nicho para recoger A4_PAGINA_ABANDONO. |
| Punto de interacción | `A4_NICHO_AVISO_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z06_Archivo/Anclas/A4_NICHO_AVISO_ANCLA/PuntoInteraccion` | (-129,17, 65, 475,02) | 239 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A4_NICHO_AVISO_PuntoPagina` | `Ruinas_del_Recuerdo/Z06_Archivo/Puntos/A4_NICHO_AVISO_PuntoPagina` | (-131,2, 65, 478) | 270 | sí | Frente al atril del nicho para recoger A4_PAGINA_AVISO. |
| Punto de interacción | `A4_NICHO_EVACUACION_ANCLA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z06_Archivo/Anclas/A4_NICHO_EVACUACION_ANCLA/PuntoInteraccion` | (-90,83, 73, 484,98) | 59 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A4_NICHO_EVACUACION_PuntoPagina` | `Ruinas_del_Recuerdo/Z06_Archivo/Puntos/A4_NICHO_EVACUACION_PuntoPagina` | (-88,8, 73, 482) | 90 | sí | Frente al atril del nicho para recoger A4_PAGINA_EVACUACION. |
| Punto de interacción | `Silas/PuntoDialogo` | `Ruinas_del_Recuerdo/Z06_Archivo/Personajes/Silas/PuntoDialogo` | (-114,98, 65, 464,36) | 346 | sí | Donde se coloca la protagonista para hablar. |
| Recuerdo narrativo | `A4_NICHO_ABANDONO_Recuerdo` | `Ruinas_del_Recuerdo/Z06_Archivo/Recuerdos/A4_NICHO_ABANDONO_Recuerdo` | (-110,2, 65, 487,5) | 0 | no | III · La ciudad abandonada (inactivo; personas independientes; no es superficie física) |
| Recuerdo narrativo | `A4_NICHO_AVISO_Recuerdo` | `Ruinas_del_Recuerdo/Z06_Archivo/Recuerdos/A4_NICHO_AVISO_Recuerdo` | (-128,15, 65, 478,13) | 0 | no | I · Aviso de la crecida (inactivo; personas independientes; no es superficie física) |
| Recuerdo narrativo | `A4_NICHO_EVACUACION_Recuerdo` | `Ruinas_del_Recuerdo/Z06_Archivo/Recuerdos/A4_NICHO_EVACUACION_Recuerdo` | (-93,95, 73, 484,25) | 0 | no | II · Evacuación de los habitantes (inactivo; personas independientes; no es superficie física) |

## Z07_Jardines

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Agua | `A3_AGUA_Jardin` | `Ruinas_del_Recuerdo/Z07_Jardines/Interactivos/Agua/A3_AGUA_Jardin` | (110, 63,4, 421) | 0 | no | Acequia y estanque de A3_FUENTE (llega desde A3_AGUA_C3). Inactiva al cargar. _Llenado 0..1 a lo largo (usar MaterialPropertyBlock). |
| Checkpoint | `CP_Z07_Atajo` | `Ruinas_del_Recuerdo/Z07_Jardines/Checkpoints/CP_Z07_Atajo` | (74,5, 63,4, 410) | 240 | sí | Inicio del atajo. |
| Checkpoint | `CP_Z07_Fuente` | `Ruinas_del_Recuerdo/Z07_Jardines/Checkpoints/CP_Z07_Fuente` | (103,6, 63,4, 424) | 115 | sí | Junto a la fuente. |
| Checkpoint | `CP_Z07_Llegada` | `Ruinas_del_Recuerdo/Z07_Jardines/Checkpoints/CP_Z07_Llegada` | (105,75, 63,4, 406) | 16 | sí | Llegada desde la pasarela del acueducto. |
| Checkpoint | `CP_Z07_T2` | `Ruinas_del_Recuerdo/Z07_Jardines/Checkpoints/CP_Z07_T2` | (110, 72, 470) | 0 | sí | Huerto (T2). |
| Checkpoint | `CP_Z07_T3` | `Ruinas_del_Recuerdo/Z07_Jardines/Checkpoints/CP_Z07_T3` | (104, 81, 504) | 306 | sí | Ante la puerta del Palacio. |
| Interactivo | `A3_FUENTE` | `Ruinas_del_Recuerdo/Z07_Jardines/Interactivos/A3_FUENTE` | (110, 63,4, 421) | 0 | sí | Fuente del jardín (marca «hoja»). Confirmar cuando ambos depósitos estén llenos. Hijo «Surtidor» inactivo (agua de las tazas y caños). |
| Presente | `Z07_JardinSeco` | `Ruinas_del_Recuerdo/Z07_Jardines/Presente/JardinSeco/Z07_JardinSeco` | (110, 72, 460) | 0 | sí | Hierba seca y tallos grises. Ocultar al resolver A3. |
| Puerta (hoja) | `Puerta_JardinPalacio_HojaDer` | `Ruinas_del_Recuerdo/Z07_Jardines/Interactivos/Puerta_JardinPalacio_HojaDer` | (87,89, 81, 518,94) | 301 | sí | Cerrada. Abrir: rotación Y local -100°. Requisito: A3 + A4: acceso al Palacio desde los Jardines |
| Puerta (hoja) | `Puerta_JardinPalacio_HojaIzq` | `Ruinas_del_Recuerdo/Z07_Jardines/Interactivos/Puerta_JardinPalacio_HojaIzq` | (85,31, 81, 514,66) | 301 | sí | Cerrada. Abrir: rotación Y local +100°. Requisito: A3 + A4: acceso al Palacio desde los Jardines |
| Punto de cámara | `A3_CAM_Jardin` | `Ruinas_del_Recuerdo/Z07_Jardines/Camaras/A3_CAM_Jardin` | (128, 70,4, 412) | 312 | sí | Jardín seco / restaurado desde el sureste. |
| Punto de cámara | `A3_FUENTE/Camara` | `Ruinas_del_Recuerdo/Z07_Jardines/Interactivos/A3_FUENTE/Camara` | (101, 66,8, 414) | 42 | sí | Fuente con el árbol antiguo detrás. |
| Punto de cámara | `Z07_CAM_Llegada` | `Ruinas_del_Recuerdo/Z07_Jardines/Camaras/Z07_CAM_Llegada` | (104,4, 66,6, 405) | 12 | sí | La fuente y el árbol antiguo al llegar. |
| Punto de cámara | `Z07_CAM_Palacio` | `Ruinas_del_Recuerdo/Z07_Jardines/Camaras/Z07_CAM_Palacio` | (110, 83, 515) | 304 | sí | El Palacio desde la columnata. |
| Punto de cámara | `Z07_CAM_Terrazas` | `Ruinas_del_Recuerdo/Z07_Jardines/Camaras/Z07_CAM_Terrazas` | (110, 65,4, 440) | 0 | sí | Las tres terrazas en escalera. |
| Punto de interacción | `A3_FUENTE/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z07_Jardines/Interactivos/A3_FUENTE/PuntoInteraccion` | (105, 63,4, 421) | 90 | sí | Al oeste del estanque, fuera de la balaustrada. |
| Restauración | `Z07_ArbolAntiguo_Flor` | `Ruinas_del_Recuerdo/Z07_Jardines/Restaurado/JardinRestaurado/Z07_ArbolAntiguo_Flor` | (110, 63,4, 433) | 0 | no | Copa en flor del árbol antiguo (inactiva). Encaja con el tronco petrificado. |
| Restauración | `Z07_JardinVivo` | `Ruinas_del_Recuerdo/Z07_Jardines/Restaurado/JardinRestaurado/Z07_JardinVivo` | (110, 72, 460) | 0 | no | Hierba azul y flores malva en los mismos parterres (inactivo). |
| Variante eco | `A3_ATAJO_Eco` | `Ruinas_del_Recuerdo/Z07_Jardines/EcoTemporal/A3_ATAJO_Eco` | (56, 59,55, 399) | 0 | no | Escalera del atajo Jardines → Plaza. Presente: derrumbada y cerrada con pretiles; restaurado al resolver A3 (el eco no se usa). |
| Variante presente | `A3_ATAJO_Presente` | `Ruinas_del_Recuerdo/Z07_Jardines/Presente/A3_ATAJO_Presente` | (56, 59,55, 399) | 0 | sí | Escalera del atajo Jardines → Plaza. Presente: derrumbada y cerrada con pretiles; restaurado al resolver A3 (el eco no se usa). |
| Variante restaurada | `A3_ATAJO_Restaurado` | `Ruinas_del_Recuerdo/Z07_Jardines/Restaurado/A3_ATAJO_Restaurado` | (56, 59,55, 399) | 0 | no | Escalera del atajo Jardines → Plaza. Presente: derrumbada y cerrada con pretiles; restaurado al resolver A3 (el eco no se usa). |

## Z08_Palacio

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Ancla | `A5_ANCLA_HOJA` | `Ruinas_del_Recuerdo/Z08_Palacio/Anclas/A5_ANCLA_HOJA` | (3,6, 100, 606,6) | 161 | sí | Símbolo «hoja». Eco 2 (hoja): muestra A5_ARCO_HOJA_Recuerdo y revela A5_TRAMO_2. |
| Ancla | `A5_ANCLA_PAGINA` | `Ruinas_del_Recuerdo/Z08_Palacio/Anclas/A5_ANCLA_PAGINA` | (11,6, 100, 599,6) | 199 | sí | Símbolo «pagina». Eco 3 (pagina): muestra A5_ARCO_PAGINA_Recuerdo y revela A5_TRAMO_3. |
| Ancla | `A5_ANCLA_PUENTE` | `Ruinas_del_Recuerdo/Z08_Palacio/Anclas/A5_ANCLA_PUENTE` | (-11,6, 100, 599,6) | 161 | sí | Símbolo «puente». Eco 1 (puente): muestra A5_ARCO_PUENTE_Recuerdo y revela A5_TRAMO_1. |
| Checkpoint | `CP_Z08_Descanso1` | `Ruinas_del_Recuerdo/Z08_Palacio/Checkpoints/CP_Z08_Descanso1` | (0, 110, 651) | 0 | sí | Descanso 1 de la escalinata final. |
| Checkpoint | `CP_Z08_Descanso2` | `Ruinas_del_Recuerdo/Z08_Palacio/Checkpoints/CP_Z08_Descanso2` | (0, 120, 675) | 0 | sí | Descanso 2 de la escalinata final. |
| Checkpoint | `CP_Z08_Escalinata` | `Ruinas_del_Recuerdo/Z08_Palacio/Checkpoints/CP_Z08_Escalinata` | (0, 100, 626,4) | 0 | sí | Pie de la escalinata final. |
| Checkpoint | `CP_Z08_Este` | `Ruinas_del_Recuerdo/Z08_Palacio/Checkpoints/CP_Z08_Este` | (50, 100, 578) | 270 | sí | Llegada desde los Jardines. |
| Checkpoint | `CP_Z08_Oeste` | `Ruinas_del_Recuerdo/Z08_Palacio/Checkpoints/CP_Z08_Oeste` | (-50, 100, 579) | 90 | sí | Llegada desde el Archivo. |
| Checkpoint | `CP_Z08_Salon` | `Ruinas_del_Recuerdo/Z08_Palacio/Checkpoints/CP_Z08_Salon` | (0, 100, 594) | 0 | sí | Centro del salón, ante los tres arcos. |
| Punto | `A5_Contemplacion` | `Ruinas_del_Recuerdo/Z08_Palacio/Puntos/A5_Contemplacion` | (0, 100, 620,4) | 0 | sí | Espacio seguro de contemplación (anillo blanco en el suelo). |
| Punto de cámara | `A5_ARCO_HOJA_CAM` | `Ruinas_del_Recuerdo/Z08_Palacio/Camaras/A5_ARCO_HOJA_CAM` | (0, 102,4, 602,4) | 0 | sí | El arco «hoja» con su relieve 2. |
| Punto de cámara | `A5_ARCO_PAGINA_CAM` | `Ruinas_del_Recuerdo/Z08_Palacio/Camaras/A5_ARCO_PAGINA_CAM` | (15, 102,4, 595,4) | 0 | sí | El arco «pagina» con su relieve 3. |
| Punto de cámara | `A5_ARCO_PUENTE_CAM` | `Ruinas_del_Recuerdo/Z08_Palacio/Camaras/A5_ARCO_PUENTE_CAM` | (-15, 102,4, 595,4) | 0 | sí | El arco «puente» con su relieve 1. |
| Punto de cámara | `A5_CAM_Arcos` | `Ruinas_del_Recuerdo/Z08_Palacio/Camaras/A5_CAM_Arcos` | (-4,5, 103, 590) | 16 | sí | Los tres arcos de memoria. |
| Punto de cámara | `A5_CAM_Contemplacion` | `Ruinas_del_Recuerdo/Z08_Palacio/Camaras/A5_CAM_Contemplacion` | (-3,4, 102,1, 617,8) | 35 | sí | Plano del recuerdo de la perrita (sin animal). |
| Punto de cámara | `A5_CAM_Escalinata` | `Ruinas_del_Recuerdo/Z08_Palacio/Camaras/A5_CAM_Escalinata` | (9, 105, 624) | 351 | sí | La escalinata y la Puerta del Perdón al fondo. |
| Punto de cámara | `A5_CAM_Relieves` | `Ruinas_del_Recuerdo/Z08_Palacio/Camaras/A5_CAM_Relieves` | (0, 103, 572) | 180 | sí | Los relieves 1–3 (puente, hoja, página) en el muro sur. |
| Punto de cámara | `Z08_CAM_Salon` | `Ruinas_del_Recuerdo/Z08_Palacio/Camaras/Z08_CAM_Salon` | (0, 106, 566) | 0 | sí | El salón con los tres arcos y la salida al abismo. |
| Punto de interacción | `A5_ANCLA_HOJA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z08_Palacio/Anclas/A5_ANCLA_HOJA/PuntoInteraccion` | (4,02, 100, 605,39) | 341 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A5_ANCLA_PAGINA/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z08_Palacio/Anclas/A5_ANCLA_PAGINA/PuntoInteraccion` | (11,18, 100, 598,39) | 19 | sí | Suelo firme frente a la estela. |
| Punto de interacción | `A5_ANCLA_PUENTE/PuntoInteraccion` | `Ruinas_del_Recuerdo/Z08_Palacio/Anclas/A5_ANCLA_PUENTE/PuntoInteraccion` | (-11,18, 100, 598,39) | 341 | sí | Suelo firme frente a la estela. |
| Recuerdo narrativo | `A5_ARCO_HOJA_Recuerdo` | `Ruinas_del_Recuerdo/Z08_Palacio/Recuerdos/A5_ARCO_HOJA_Recuerdo` | (0,25, 100, 612,1) | 0 | no | Cuidado: la cuidadora riega un jardín que ya no florece. (inactivo; personas independientes; no es superficie física) |
| Recuerdo narrativo | `A5_ARCO_PAGINA_Recuerdo` | `Ruinas_del_Recuerdo/Z08_Palacio/Recuerdos/A5_ARCO_PAGINA_Recuerdo` | (14,7, 100, 605,2) | 0 | no | Comprensión: el archivero escribe la última página. (inactivo; personas independientes; no es superficie física) |
| Recuerdo narrativo | `A5_ARCO_PUENTE_Recuerdo` | `Ruinas_del_Recuerdo/Z08_Palacio/Recuerdos/A5_ARCO_PUENTE_Recuerdo` | (-14,8, 100, 605,1) | 0 | no | Pérdida: el constructor ante su puente roto. (inactivo; personas independientes; no es superficie física) |
| Recuerdo narrativo | `A5_RECUERDO_PERRITA` | `Ruinas_del_Recuerdo/Z08_Palacio/Recuerdos/A5_RECUERDO_PERRITA` | (0, 100, 622) | 0 | no | Correa, manta y huellas de luz (objetos independientes, inactivos). No hay alma animal ni reencuentro. |
| Restauración | `Z08_RayosFinal` | `Ruinas_del_Recuerdo/Z08_Palacio/Restaurado/LuzFinal/Z08_RayosFinal` | (0, 120, 600) | 0 | no | A5: haces de luz blanca más intensos sobre el salón y la escalinata (inactivo). |
| Restauración | `Z08_VegetacionFinal` | `Ruinas_del_Recuerdo/Z08_Palacio/Restaurado/LuzFinal/Z08_VegetacionFinal` | (0, 100, 595) | 0 | no | A5: flores y enredaderas en flor del salón (inactivo). No reconstruye la ciudad. |
| Variante eco | `A5_TRAMO_1_Eco` | `Ruinas_del_Recuerdo/Z08_Palacio/EcoTemporal/A5_TRAMO_1_Eco` | (0, 105, 639) | 0 | no | Tramo 1 de la escalinata final: 100 → 110 m, z 630–648, ancho 7 m. Lo revela el eco «puente». |
| Variante eco | `A5_TRAMO_2_Eco` | `Ruinas_del_Recuerdo/Z08_Palacio/EcoTemporal/A5_TRAMO_2_Eco` | (0, 115, 663) | 0 | no | Tramo 2 de la escalinata final: 110 → 120 m, z 654–672, ancho 7 m. Lo revela el eco «hoja». |
| Variante eco | `A5_TRAMO_3_Eco` | `Ruinas_del_Recuerdo/Z08_Palacio/EcoTemporal/A5_TRAMO_3_Eco` | (0, 125, 687) | 0 | no | Tramo 3 de la escalinata final: 120 → 130 m, z 678–696, ancho 7 m. Lo revela el eco «pagina». |
| Variante presente | `A5_TRAMO_1_Presente` | `Ruinas_del_Recuerdo/Z08_Palacio/Presente/A5_TRAMO_1_Presente` | (0, 105, 639) | 0 | sí | Tramo 1 de la escalinata final: 100 → 110 m, z 630–648, ancho 7 m. Lo revela el eco «puente». |
| Variante presente | `A5_TRAMO_2_Presente` | `Ruinas_del_Recuerdo/Z08_Palacio/Presente/A5_TRAMO_2_Presente` | (0, 115, 663) | 0 | sí | Tramo 2 de la escalinata final: 110 → 120 m, z 654–672, ancho 7 m. Lo revela el eco «hoja». |
| Variante presente | `A5_TRAMO_3_Presente` | `Ruinas_del_Recuerdo/Z08_Palacio/Presente/A5_TRAMO_3_Presente` | (0, 125, 687) | 0 | sí | Tramo 3 de la escalinata final: 120 → 130 m, z 678–696, ancho 7 m. Lo revela el eco «pagina». |
| Variante restaurada | `A5_TRAMO_1_Restaurado` | `Ruinas_del_Recuerdo/Z08_Palacio/Restaurado/A5_TRAMO_1_Restaurado` | (0, 105, 639) | 0 | no | Tramo 1 de la escalinata final: 100 → 110 m, z 630–648, ancho 7 m. Lo revela el eco «puente». |
| Variante restaurada | `A5_TRAMO_2_Restaurado` | `Ruinas_del_Recuerdo/Z08_Palacio/Restaurado/A5_TRAMO_2_Restaurado` | (0, 115, 663) | 0 | no | Tramo 2 de la escalinata final: 110 → 120 m, z 654–672, ancho 7 m. Lo revela el eco «hoja». |
| Variante restaurada | `A5_TRAMO_3_Restaurado` | `Ruinas_del_Recuerdo/Z08_Palacio/Restaurado/A5_TRAMO_3_Restaurado` | (0, 125, 687) | 0 | no | Tramo 3 de la escalinata final: 120 → 130 m, z 678–696, ancho 7 m. Lo revela el eco «pagina». |

## Z09_Puerta

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Checkpoint | `CP_Z09_Llegada` | `Ruinas_del_Recuerdo/Z09_Puerta/Checkpoints/CP_Z09_Llegada` | (0, 130, 700) | 0 | sí | Cima de la escalinata. |
| Checkpoint | `CP_Z09_Portal` | `Ruinas_del_Recuerdo/Z09_Puerta/Checkpoints/CP_Z09_Portal` | (0, 130,57, 732) | 0 | sí | Ante el portal. |
| Interactivo | `A5_PUERTA_PERDON_Velo` | `Ruinas_del_Recuerdo/Z09_Puerta/Interactivos/A5_PUERTA_PERDON_Velo` | (0, 130, 736) | 0 | no | Velo de luz del vano (inactivo). Cruzarlo = salida al mundo 4 (Codex). |
| Luz | `A5_PUERTA_PERDON_Luz` | `Ruinas_del_Recuerdo/Z09_Puerta/Interactivos/A5_PUERTA_PERDON_Luz` | (0, 138,57, 738) | 0 | no | Luz blanca del portal abierto (inactiva). |
| Puerta (hoja) | `A5_PUERTA_PERDON_HojaDer` | `Ruinas_del_Recuerdo/Z09_Puerta/Interactivos/A5_PUERTA_PERDON_HojaDer` | (5, 130,57, 736) | 0 | sí | Cerrada. Abrir: rotación Y local -100°. Requisito: A5 (escalinata estabilizada): salida al mundo 4. |
| Puerta (hoja) | `A5_PUERTA_PERDON_HojaIzq` | `Ruinas_del_Recuerdo/Z09_Puerta/Interactivos/A5_PUERTA_PERDON_HojaIzq` | (-5, 130,57, 736) | 0 | sí | Cerrada. Abrir: rotación Y local +100°. Requisito: A5 (escalinata estabilizada): salida al mundo 4. |
| Punto | `A5_SalidaMundo4` | `Ruinas_del_Recuerdo/Z09_Puerta/Puntos/A5_SalidaMundo4` | (0, 130,57, 739) | 0 | sí | Tras el vano: disparador de transición (Codex). |
| Punto de cámara | `Z09_CAM_Ciudad` | `Ruinas_del_Recuerdo/Z09_Puerta/Camaras/Z09_CAM_Ciudad` | (0, 136, 730) | 180 | sí | Mirada atrás: la ciudad entera bajo la luz. |
| Punto de cámara | `Z09_CAM_Portal` | `Ruinas_del_Recuerdo/Z09_Puerta/Camaras/Z09_CAM_Portal` | (7, 133,5, 704) | 348 | sí | El portal desde la cima de la escalinata. |

## Z00_Entorno

| Categoría | Id | Ruta en la jerarquía | Posición | Rot. Y | Activo | Nota |
|---|---|---|---|---|---|---|
| Atmósfera | `Motas_Acueducto` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Acueducto` | (110, 69, 250) | 0 | sí | Motas de luz (partículas, siempre activas). |
| Atmósfera | `Motas_Archivo` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Archivo` | (-110, 75, 470) | 0 | sí | Motas de luz (partículas, siempre activas). |
| Atmósfera | `Motas_Atrio` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Atrio` | (0, 6, 0) | 0 | sí | Motas de luz (partículas, siempre activas). |
| Atmósfera | `Motas_Barrio` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Barrio` | (-110, 31, 220) | 0 | sí | Motas de luz (partículas, siempre activas). |
| Atmósfera | `Motas_Jardines` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Jardines` | (110, 76, 460) | 0 | sí | Motas de luz (partículas, siempre activas). |
| Atmósfera | `Motas_Palacio` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Palacio` | (0, 110, 600) | 0 | sí | Motas de luz (partículas, siempre activas). |
| Atmósfera | `Motas_Plaza` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Plaza` | (0, 56, 340) | 0 | sí | Motas de luz (partículas, siempre activas). |
| Atmósfera | `Motas_Puente` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Puente` | (0, 14, 90) | 0 | sí | Motas de luz (partículas, siempre activas). |
| Atmósfera | `Motas_Puerta` | `Ruinas_del_Recuerdo/Z00_Entorno/Atmosfera/Motas/Motas_Puerta` | (0, 140, 730) | 0 | sí | Motas de luz (partículas, siempre activas). |

## Conexiones entre zonas

| Zona | Desde | Hacia | Requisito | Nota |
|---|---|---|---|---|
| Z01 | Atrio (grieta) | Terraza norte / Puente | A0 | La arcada restaurada es el paso permanente. |
| Z02 | Atrio (escalinata) | Estribo sur | A0 | Arco del puente; Elian espera aquí. |
| Z02 | Estribo sur | Cabeza norte | A1 (eco de cada tramo) | Orden físico 1 → 2 → 3 desde suelo firme; tramos de 12 m. |
| Z02 | Orilla norte | Barrio | A1 (sello) | Puerta_Barrio; senda del acantilado (+12 → +25). |
| Z03 | Senda del puente | Placita | A1 | Calle de entrada con pavimento claro. |
| Z03 | Placita | Casas taza / carta / farol | — | Tres calles directas, sin callejones; puertas siempre abiertas. |
| Z03 | Placita | Escalinata de los Relojes | — | Calle de salida al noreste. |
| Z04 | Plaza (A2_PUERTA_ACUEDUCTO) | Pasarela (z 300) | A2 | Viaducto con dos tramos de escalera. |
| Z04 | Pasarela | Manantial (z 160) | — | Pasarela llana a +67 con pretiles a ambos lados. |
| Z04 | Pasarela | Jardines (T1, z 404) | — | Rampa del 3,5 % junto al canal 3. |
| Z05 | Escalinata de los Relojes | Plaza (arco oeste) | — | Arco siempre abierto. |
| Z05 | Plaza | Ruta al Acueducto | A2 | A2_PUERTA_ACUEDUCTO (este). |
| Z05 | Plaza | Ruta al Archivo (exterior) | A2 | A2_PUERTA_ARCHIVO (noroeste). El interior del Archivo requiere A3. |
| Z05 | Jardines (atajo) | Plaza | A3 | A3_PUERTA_ATAJO (noreste). |
| Z06 | Plaza (A2_PUERTA_ARCHIVO) | Patio del Archivo | A2 | Ruta con dos tramos de escalera. |
| Z06 | Patio | Interior | A3 | A3_PUERTA_ARCHIVO. |
| Z06 | Planta baja | Galería (+73) | — | Dos escaleras de 3 m en las naves laterales. |
| Z06 | Galería norte | Ruta del Palacio | A3 + A4 | A4_PUERTA_PALACIO → mirador norte. |
| Z07 | Pasarela del acueducto | T1 | — | Rampa del 3,5 %. |
| Z07 | T1 | T2 / T3 | — | Dos escaleras a T2, una a T3. |
| Z07 | T1 | Plaza (atajo) | A3 | A3_ATAJO restaurado + A3_PUERTA_ATAJO en la Plaza. |
| Z07 | T3 | Palacio | A3 + A4 | Puerta_JardinPalacio; ruta con dos tramos de escalera. |
| Z08 | Ruta del Archivo | Salón (puerta oeste) | A3 + A4 | Arco abierto. |
| Z08 | Ruta de los Jardines | Salón (puerta este) | A3 + A4 | Arco abierto. |
| Z08 | Salón | Puerta del Perdón | A5 | Tres tramos A5_TRAMO_1–3 entre descansos fijos. |
| Z09 | Escalinata (A5_TRAMO_3) | Explanada | A5 | Hueco en el pretil sur. |
| Z09 | Explanada | Mundo 4 | A5 | A5_PUERTA_PERDON (hojas) + velo de luz. |

## Archivos de mallas

- Z01_Atrio: 26 mallas en Assets/04_Models/RuinasDelRecuerdo/Z01_Atrio_Mallas.asset
- Z02_Puente: 49 mallas en Assets/04_Models/RuinasDelRecuerdo/Z02_Puente_Mallas.asset
- Z03_Barrio: 37 mallas en Assets/04_Models/RuinasDelRecuerdo/Z03_Barrio_Mallas.asset
- Z04_Acueducto: 68 mallas en Assets/04_Models/RuinasDelRecuerdo/Z04_Acueducto_Mallas.asset
- Z05_Plaza: 42 mallas en Assets/04_Models/RuinasDelRecuerdo/Z05_Plaza_Mallas.asset
- Z06_Archivo: 59 mallas en Assets/04_Models/RuinasDelRecuerdo/Z06_Archivo_Mallas.asset
- Z07_Jardines: 38 mallas en Assets/04_Models/RuinasDelRecuerdo/Z07_Jardines_Mallas.asset
- Z08_Palacio: 61 mallas en Assets/04_Models/RuinasDelRecuerdo/Z08_Palacio_Mallas.asset
- Z09_Puerta: 10 mallas en Assets/04_Models/RuinasDelRecuerdo/Z09_Puerta_Mallas.asset
- Z00_Entorno: 5 mallas en Assets/04_Models/RuinasDelRecuerdo/Z00_Entorno_Mallas.asset
