# Diagnóstico de rendimiento

GPU Intel(R) UHD Graphics 620. URP: PC_RPAsset.
Sombras: distancia 50 m, cascadas 4, resolución 2048. Escala de render 1. MSAA 1.

| Malla activa | Triángulos |
|---|---|
| Ruinas_del_Recuerdo/Z08_Palacio/Escenario/Z08_Salon [Piedra,Liso,Luz] | 80.288 |
| Ruinas_del_Recuerdo/Z06_Archivo/Escenario/Z06_Nave [Piedra,Liso,Luz] | 50.190 |
| Ruinas_del_Recuerdo/Z08_Palacio/Escenario/Z08_Terraza [Piedra,Roca,Liso,Luz] | 48.238 |
| Ruinas_del_Recuerdo/Z04_Acueducto/Escenario/Z04_Pasarela [Piedra,Liso,Luz] | 47.364 |
| Ruinas_del_Recuerdo/Z01_Atrio/Vegetacion/Z01_Vegetacion [Follaje] | 46.761 |
| Ruinas_del_Recuerdo/Z07_Jardines/Presente/JardinSeco/Z07_JardinSeco [Follaje] | 42.024 |
| Ruinas_del_Recuerdo/Z06_Archivo/Escenario/Z06_Terraza [Piedra,Roca,Liso,Follaje,Luz] | 39.294 |
| Ruinas_del_Recuerdo/Z00_Entorno/Escenario/Entorno_Montanas [Montana] | 39.200 |
| Ruinas_del_Recuerdo/Z00_Entorno/Escenario/Entorno_Agujas [Piedra,Roca] | 38.441 |
| Ruinas_del_Recuerdo/Z07_Jardines/Escenario/Z07_TerrazaT1 [Piedra,Roca] | 38.119 |
| Ruinas_del_Recuerdo/Z07_Jardines/Escenario/Z07_Jardin [Piedra,Roca,Liso,Follaje,Luz] | 37.670 |
| Ruinas_del_Recuerdo/Z05_Plaza/Escenario/Z05_Terraza [Piedra,Roca] | 32.806 |
| Ruinas_del_Recuerdo/Z03_Barrio/Escenario/Z03_Ruinas [Piedra,Liso,Follaje,Luz] | 31.153 |
| Ruinas_del_Recuerdo/Z06_Archivo/Escenario/Z06_Estanterias [Liso] | 29.904 |
| Ruinas_del_Recuerdo/Z09_Puerta/Escenario/Z09_Explanada [Piedra,Roca,Liso,Luz] | 29.082 |
| Ruinas_del_Recuerdo/Z04_Acueducto/Vegetacion/Z04_VegetacionValle [Follaje] | 28.308 |
| Ruinas_del_Recuerdo/Z05_Plaza/Escenario/Z05_Arquerias [Piedra,Roca,Liso,Follaje,Luz] | 27.964 |
| Ruinas_del_Recuerdo/Z01_Atrio/Escenario/Z01_Terraza [Piedra,Roca] | 27.694 |
| Ruinas_del_Recuerdo/Z01_Atrio/Escenario/Z01_Patio [Piedra,Roca,Liso,Follaje,Luz] | 26.692 |
| Ruinas_del_Recuerdo/Z07_Jardines/Escenario/Z07_TerrazaT2 [Piedra,Roca] | 26.510 |
| Ruinas_del_Recuerdo/Z05_Plaza/Escenario/Z05_TorreReloj [Piedra,Liso,Luz] | 26.228 |
| Ruinas_del_Recuerdo/Z01_Atrio/Escenario/Z01_GranArco [Piedra,Liso,Luz] | 25.472 |
| Ruinas_del_Recuerdo/Z09_Puerta/Escenario/Z09_Portal [Piedra,Liso,Luz] | 23.272 |
| Ruinas_del_Recuerdo/Z03_Barrio/Vegetacion/Z03_Vegetacion [Follaje] | 20.628 |
| Ruinas_del_Recuerdo/Z07_Jardines/Escenario/Z07_TerrazaT3 [Piedra,Roca] | 20.140 |
| Ruinas_del_Recuerdo/Z06_Archivo/Escenario/Z06_RutaPalacio [Piedra,Liso,Luz] | 19.688 |
| Ruinas_del_Recuerdo/Z06_Archivo/Escenario/Z06_Edificio [Piedra,Liso,Luz] | 19.190 |
| Ruinas_del_Recuerdo/Z05_Plaza/Escenario/Z05_EscalinataRelojes [Piedra,Liso,Luz] | 18.304 |
| Ruinas_del_Recuerdo/Z04_Acueducto/Escenario/Z04_Manantial [Piedra,Roca,Liso,Follaje,Luz] | 16.613 |
| Ruinas_del_Recuerdo/Z03_Barrio/Escenario/Z03_Terraza [Piedra,Roca] | 16.126 |

| Vista | base | sin sombras del sol | sin luces puntuales | sin niebla ni haces | sin halos | sin follaje | sin entorno lejano | sin partículas | sin posproceso |
|---|---|---|---|---|---|---|---|---|---|
| Jugador_Atrio | 62 | 54 | 59 | 73 | 68 | 50 | 51 | 55 | 78 |
| Jugador_Puente | 51 | 46 | 51 | 50 | 51 | 44 | 50 | 55 | 61 |
| A2_CAM_Relojes | 51 | 46 | 44 | 52 | 49 | 41 | 42 | 49 | 45 |
| A3_CAM_Canal01 | 49 | 40 | 47 | 51 | 52 | 47 | 46 | 53 | 45 |
| A3_CAM_Jardin | 47 | 39 | 46 | 49 | 50 | 45 | 47 | 53 | 47 |
| A4_CAM_Galerias | 55 | 45 | 49 | 60 | 60 | 54 | 72 | 66 | 56 |

Referencia con la misma medida (cámara principal de cada escena, tal como se guardó):

- Mundo1_Bahia: 27 ms
- Mundo2_Rescoldo: 39 ms
