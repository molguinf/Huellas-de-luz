# Corrección de cámaras, acertijos, transiciones y unificación de mundos — 13/12/2026

> Por indicación de la usuaria, la última parte se hizo **sin pruebas jugando en Unity**: ella lo probará.
> Lo que sí se probó está marcado como tal; todo lo demás está **implementado pero no probado**.

## 1. Problemas encontrados

| Mundo | Problema | Causa |
|---|---|---|
| Ruinas | La cámara de los recuerdos (carta, farol, taza) quedaba detrás de paredes o a 82 m | Los límites del sujeto incluían piezas lejanas o enormes (velos de luz, suelos, halos). |
| Ruinas | Elian quedaba tapada por un pilar en su conversación | El encuadre buscaba un hueco frente a ella sin considerar a la protagonista. |
| Ruinas | El acueducto no mostraba hacia dónde iba el agua al unir canales | Faltaba un plano que siguiera el agua y efectos de flujo. |
| Jardines | El agua del manantial «pasaba bajo tierra» unos 4,5 m antes del arco | La cinta de agua y la acequia tallada no seguían el mismo trazado. |
| Jardines | La protagonista quedaba atascada en el canal del arco | La barrera norte del arco estaba demasiado lejos del borde del canal. |
| Jardines | Nenúfares: se hundía y volvía atrás | La orilla final del sendero del Fondo quedaba ~1,3 m **bajo** el agua llena (7,3 m frente a 8,6 m), así que contaba como «bajo el agua»; además había un escalón de ~1,7 m hasta el primer nenúfar y las hojas solo se tocaban en un punto. |
| Jardines | Subida al manantial poco clara | Pendiente irregular (17° abajo, ~25° arriba), cornisa estrecha y sin nada que la señale en la pared. |
| Todos | Sin transición entre mundos | Cada final terminaba por su cuenta; no había «Fin del mundo» ni presentación al llegar. |
| Todos menos Bahía | HUD, ayudas y Q distintos a la Bahía | Cada mundo tenía su HUD clonado sin el estilo de la Bahía. |
| Ruinas, Jardines, Reino | Agua rígida | Ruido de flujo de una sola fase (se veía el «salto» al repetirse), sin orilla suave ni brillo. |
| Reino | Sol quemado y neblina gris al inicio | Término del sol muy fuerte y neblina demasiado densa y fría. |

## 2. Archivos y escenas modificados

**Nuevos**
- `Assets/01_Scripts/Camera/EncuadreCinematico.cs` — cámara de eventos común.
- `Assets/01_Scripts/RuinasDelRecuerdo/Juego/CorrienteVisible.cs` — gotas de flujo del acueducto.
- `Assets/01_Scripts/UI/InterfazMundo.cs`, `Assets/01_Scripts/UI/AyudaProgresivaMundo.cs`.
- `Assets/01_Scripts/Viaje/Mundos.cs`, `ViajeEntreMundos.cs`, `PresentacionMundo.cs`; `Assets/01_Scripts/Editor/Viaje/ViajePreparacion.cs`.
- `Assets/Resources/Huellas/Guardian/Guardian.prefab` (copia del Guardián de la Bahía para las presentaciones).
- `Docs/Mundo6/README.md`, este informe.

**Modificados**
- Cámara: `EncuadreRuinas`, `EncuadreJardines`, `EncuadreReino` (ahora subclases vacías del común).
- Ruinas: `A2HoraDetenida`, `A3AguaQueRecuerda`, `A5PalacioDeLosEcos`, `SesionRuinas`, `SonidosRuinas`, `RuinasAutotest*`; shader `RuinasAgua`.
- Jardines: `MundoJardines`, `SesionJardines`, `A1AguaQueVuelve`, `A2CorazonDelJardin`; editor `JardinesAgua`, `JardinesAcertijos`, `JardinesBuilder`, `JardinesPerfil`; shader `JardinesAgua`; escena `Mundo4_JardinesDeLasAlmas` (reconstruida).
- Reino: `SesionReino`, `AtmosferaReino`; shaders `ReinoAgua`, `ReinoCielo`, `ReinoNube`.
- Rescoldo: `FinalRescoldo` (termina con el viaje común).
- Menú: `MainMenu` (Continuar / Nueva partida respetan el viaje).
- HUDs de Ruinas, Jardines, Reino y Rescoldo: llaman a `InterfazMundo.Vestir` en su `Awake`.
- `ProjectSettings/EditorBuildSettings.asset`: se añadieron Mundo4 y Mundo6.

**No modificados:** la Bahía (escena, cámara, presentación, scripts) y el sistema de guardado global (`GameState` / `SaveSystem`).

**Respaldos:** `Backups/Agua_2026-12-13`, `Backups/Jardines_Manantial_2026-12-13`, `Backups/Jardines_Nenufares_2026-12-13`, `Backups/Reino_Inicio_2026-12-13`, `Backups/Ruinas_A3A5_2026-12-13`.

## 3. Cambios realizados

### Cámara (todos los mundos salvo la Bahía)
- `EncuadreCinematico`: entrada suave de 1,6 s y salida de 1,0 s (EaseInOut); el control vuelve en cuanto termina el plano.
- Busca un punto libre de paredes (`EncuadreSeguro` de la Bahía, reutilizado sin cambios) y comprueba que se vean también los puntos extra pedidos.
- Conversaciones: si el personaje está a menos de 4 m, plano de tres cuartos por encima del hombro con los dos personajes (`DosPersonajes`).
- Los límites del sujeto ignoran piezas a más de 12 m (velos, suelos y halos ya no alejan la cámara).
- La cámara de exploración no se tocó: es la misma que la de la Bahía.

### Ruinas
- Recuerdos de carta, farol y taza: el encuadre solo mide el objeto del recuerdo (sin partículas ni piezas grandes o lejanas).
- Elian: plano de dos personajes.
- Acueducto: gotas de luz recorren cada canal al unirse, plano que sigue el agua, sonido y luz en cada unión.

### Jardines
- Acequia del manantial: un único trazado (fuente → codo → arco) para el agua y el tallado; el agua ya no se esconde.
- Canal del arco más hondo con laderas suaves; barrera norte junto al borde para que la protagonista no entre al canal.
- **Nenúfares:** siete hojas cada 4,4 m (antes seis cada 5,3 m): se solapan ~1 m, con un paso de ~3 m de ancho, sin saltar. Las colisiones mantienen su tamaño. La orilla final del Fondo es ahora un rellano firme a 9,0 m, por encima del agua (8,6 m) y a la altura de las hojas (~9,0 m). «Bajo el agua» solo cuenta donde el suelo está realmente bajo la superficie.
- **Subida al manantial (Cornisa Este):** pendiente uniforme de ~20° de principio a fin, cornisa ensanchada de 1,8 a 2,2 m y una hilera de campanillas de luz junto a la pared, cada ~8 m, visibles desde el fondo del cañón (emisión y halo, sin luces reales, para la UHD 620).
- Lirio: el plano al abrirse usa el encuadre común.

### Transiciones
- Al terminar un mundo: «Fin del mundo: [nombre]», la pantalla se aclara y se carga el siguiente.
- Al llegar: nombre del mundo con el estilo de la Bahía, plano de paisaje, el Guardián de la Bahía y El Rescoldo dice una frase breve y vuelve la exploración.
- El progreso solo añade dos banderas por mundo a la partida común (`viaje.llegada.*`, `viaje.fin.*`); no se repite ni se salta ningún mundo, y Continuar lleva al más lejano alcanzado.

### Unificación con la Bahía
- `InterfazMundo.Vestir`: tipografía, panel de objetivo velado, «E» en círculo, barra de teclas en cursiva y velo de diálogo con el nombre en dorado, igual que la Bahía, en los cuatro HUD.
- `AyudaProgresivaMundo`: la Q de luz guía y su indicador inferior se comportan como en la Bahía (pista progresiva según el acertijo actual).

### Agua
- Ruinas: flujo de dos fases, reflejo del cielo, orilla suave y espuma de contacto, fresnel, destello del sol, oleaje en dos direcciones y cascadas con hebras.
- Jardines y Reino: flujo de dos fases (sin saltos al repetirse) y oleaje con dos senos.
- No se añadió agua donde no había.

### Reino
- Sol menos quemado; neblina del puente y las praderas más cálida y menos densa; relieve iluminado en el mar de nubes.

## 4. Sistemas comunes reutilizados
- `Bahia.EncuadreSeguro` (sin modificar) para buscar puntos libres de paredes.
- El rig de cámara de exploración de la Bahía (sin modificar).
- El Guardián de la Bahía (su modelo y material) para todas las presentaciones.
- La partida común `GameState` / `SaveSystem` (sin cambiar su formato).
- Los HUD, guías y cuadernos existentes de cada mundo: se visten y amplían, no se duplican.

## 5. Pruebas y resultados

| Prueba | Resultado |
|---|---|
| Compilación (`ViajePreparacion.Batch`) | Sin errores. |
| Ruinas A0–A2, recorrido automático en Unity (4.ª pasada) | Bien: presentación con el Guardián, A0, A1, Elian (cámara a 3,9 m, sin obstáculos), puente y Mara. **Falló** el recuerdo del farol (cámara a 82 m tras `COL_Z03_CasaFarol`). Se corrigió después, **sin volver a probarlo**. |
| Reconstrucción de Jardines (batch) | Sin errores de compilación ni excepciones; escena guardada (78 s, 1368k triángulos). Solo prueba que se construye, no que se juegue bien. |
| Recuerdos de carta, farol y taza | **No probado** tras la corrección. |
| Acueducto (A3) y final de Ruinas | **No probado.** |
| Jardines: nenúfares, cornisa, arco, agua, lirio | **No probado jugando.** |
| Reino (neblina, sol, nubes, agua) | **No probado.** |
| Rescoldo: final y paso a Ruinas | **No probado.** |
| Transiciones completas Bahía → Reino | **No probado.** |

## 6. Problemas pendientes
- Todo lo marcado como «no probado» arriba debe comprobarse jugando.
- **Mundo 5:** no existe en el proyecto. El viaje pasa de Los Jardines al Reino; cuando exista una escena `Mundo5` en la compilación, entra sola.
- **Para aprobar por la usuaria:**
  - Las frases del Guardián: Ruinas («Aquí las piedras recuerdan lo que la gente olvidó. Escúchalas, y sube.»), Jardines («Aquí sigue creciendo todo lo que alguien cuidó. Camina despacio. Te espero arriba.»), Reino («Ya no quedan escalones. Este último camino lo conoces mejor que yo.»).
  - Que en el Rescoldo se llame «Guardián» al personaje de Iriel en la presentación.
  - Que Nueva partida borre también los guardados propios de cada mundo.
  - Los cambios en Build Settings (Mundo4 y Mundo6 añadidos).
- El Mundo 6 sigue sin un recorrido completo probado.
- No se hizo ningún commit.

## 7. Evidencia
- Recorrido de Ruinas A0–A2: `Docs/Revisiones/Ruinas/A0_A2/recorrido.txt` y sus capturas (presentación del Guardián, Elian, Mara, A1).
- Capturas de la construcción del Reino: `Docs/Mundo6/capturas/`.
- Registro de la reconstrucción de Jardines: en el scratchpad de la sesión (`jardines_build.log`).
