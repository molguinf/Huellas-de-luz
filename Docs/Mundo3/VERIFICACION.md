# Mundo 3 — Verificación en Unity

Generado 2026-12-07 19:50 por `RuinasVerificacion` sobre `Assets/00_Scenes/Mundo3_RuinasDelRecuerdo.unity`. GPU: Intel(R) UHD Graphics 620 (Direct3D11).

## Escena

| Zona | Renderers activos | Triángulos activos | Renderers inactivos (variantes, recuerdos) | Colliders | Luces puntuales | Sistemas de partículas |
|---|---|---|---|---|---|---|
| Z01_Atrio | 28 | 142.229 | 2 | 11 | 8 | 1 |
| Z02_Puente | 47 | 46.330 | 6 | 19 | 13 | 3 |
| Z03_Barrio | 34 | 92.387 | 11 | 11 | 8 | 0 |
| Z04_Acueducto | 46 | 136.915 | 22 | 17 | 10 | 2 |
| Z05_Plaza | 42 | 137.098 | 3 | 15 | 9 | 0 |
| Z06_Archivo | 61 | 192.618 | 16 | 19 | 19 | 0 |
| Z07_Jardines | 36 | 198.601 | 6 | 16 | 10 | 1 |
| Z08_Palacio | 40 | 158.300 | 17 | 21 | 10 | 3 |
| Z09_Puerta | 15 | 66.123 | 1 | 4 | 5 | 0 |
| Z00_Entorno | 5 | 77.695 | 0 | 0 | 0 | 9 |
| **Total** | **354** | **1.248.296** | | | **92** | |

Materiales distintos: 16. Pipeline: PC_RPAsset.

## Recorrido físico (estado restaurado, puertas abiertas)

Cápsula de 1,8 m × 0,35 m, escalón 0,4 m, pendiente 45°, 4 m/s, gravedad 20 m/s². Se marca **atasco** si avanza menos de 0,3 m en 1,5 s y **caída** si baja más de 2,5 m respecto al tramo.

| Tramo | Metros | Resultado |
|---|---|---|
| Atrio | 94 | sin problemas |
| Puente | 90 | sin problemas |
| Senda al barrio | 67 | sin problemas |
| Barrio · entrada | 45 | sin problemas |
| Barrio · casa taza | 24 | sin problemas |
| Barrio · casa carta | 20 | sin problemas |
| Barrio · casa farol | 32 | sin problemas |
| Barrio · salida | 50 | sin problemas |
| Plaza → Acueducto | 69 | sin problemas |
| Pasarela sur | 145 | sin problemas |
| Pasarela norte | 104 | sin problemas |
| Escalinata de los Relojes | 93 | sin problemas |
| Plaza · relojes | 83 | sin problemas |
| Plaza · puertas | 43 | sin problemas |
| Plaza · puerta archivo | 46 | sin problemas |
| Plaza → Archivo | 70 | sin problemas |
| Archivo · interior | 245 | sin problemas |
| Archivo → Palacio | 100 | sin problemas |
| Jardín T1 · fuente | 33 | sin problemas |
| Jardín T1 → T3 | 113 | sin problemas |
| Atajo (restaurado) | 59 | sin problemas |
| Jardines → Palacio | 76 | sin problemas |
| Palacio · salón | 136 | sin problemas |
| Escalinata final | 76 | sin problemas |
| Puerta del Perdón | 35 | sin problemas |

**Todas las rutas se recorren sin atascos ni caídas.**

## Render por vista (1280×720, posproceso incluido)

Media 49,5 ms · máximo 115,7 ms (Z01_A0_CAM_Observacion).
Tiempo de pared de `Camera.Render` + lectura en este equipo (incluye la sincronización con la GPU); orientativo, no sustituye al perfilador en juego.

| Vista | ms |
|---|---|
| Z01_A0_CAM_Observacion | 115,7 |
| Z02_A1_CAM_Tramo03 | 114,2 |
| jugador 20 Pasarela sur | 77,6 |
| jugador 01 Atrio | 75,5 |
| Z08_A5_CAM_Relieves | 64,8 |
| Z01_Z01_CAM_Patio | 64,4 |
| Z06_A4_CAM_Galerias | 61,5 |
| jugador 02 Atrio | 61,4 |
| jugador 04 Puente | 60,8 |
| Z02_A1_CAM_Tramo02 | 60,6 |
| Z05_A2_CAM_Plaza | 59,7 |
| Z07_Z07_CAM_Terrazas | 57,1 |

## Vistas oscuras (luminancia media < 0,16)

Ninguna.
