# Mundo 2 — Propuesta de diseño: El Rescoldo

**Estado:** diseño aprobado el 2026-11-11, con las decisiones de la sección 14 (D-25 a D-31 del plan). Las correcciones de compatibilidad están aplicadas (versión 2, sección 15.3) y validadas por simulación. Construido hasta ahora: la vista de llegada de El Ojo y, desde el 2026-11-18, su interfaz funcional y base de estado local (sección 16). A0–A6 siguen pendientes. La Bahía no se ha tocado.
**Planos (versión 2):** [plano desde arriba](Mundo2/plano_rescoldo.png), [alzado de la pared norte](Mundo2/alzado_pared_norte.png) y [perfil del Vado](Mundo2/perfil_vado.png), generados por `Tools/Diseno/plano_rescoldo.py`.
**Fuente única de medidas:** `Tools/Blender/Rescoldo/rescoldo_mapa.py`. Las coordenadas de este documento salen de ahí, y `Tools/Diseno/validar_rescoldo.py` las comprueba contra el controlador real ([último resultado](Mundo2/validacion_rescoldo.txt)).
**Convención:** igual que la Bahía. +X es el este, +Y el norte y Z la altura, en metros. El centro de la caldera es (0, 0).

---

## 0. Lo que analicé antes de diseñar

**Documentos:** el GDD, `MUNDO_1_REDISENO.md` (la Bahía), el plan de desarrollo y las notas de dirección artística y de progresión entre mundos.

**La Bahía, tal como está construida:**
- `bahia_mapa.py` es la fuente única de sitios, caminos, plazas y canales. El terreno y las zonas se generan con Blender (`bahia_terreno.py`, `bahia_zonas.py`) y la escena se monta con `BahiaBuilder` (partes `Mundo`, `Agua` y `Viento`). El guion vive en `BahiaGuion.cs` y la revisión en partida en `BahiaAutotest`.
- **Tamaño:** unos 850 × 650 m. La altura va de 0 m en la Orilla a 258 m en la terraza del faro, y el Umbral está a 430 m.
- **Contenido:** 8 zonas, 6 acertijos con mecánicas distintas, 7 almas con nombre, 6 bancos, 6 páginas y 3 lugares opcionales.
- **Métricas reales del personaje:** camina a unos 4 m/s y corre a unos 7 m/s. El salto alcanza unos 1,4 m de altura y unos 4 m corriendo. Las cadenas de peñascos del Campanario se diseñaron con esas medidas.

**Lo que ya está fijado y no cambia:**
- El Guardián es una figura alta con cabeza de farol. Recibe a la protagonista en la Orilla y la despide en el Umbral con estas frases: *«Yo llevo siglos viendo marcharse a todos. Yo también tengo lo mío»* y *«Sube. Yo enciendo la luz por donde te vas.»*
- La regla del universo ya está en el guion: *«Los que amaron sin condiciones no pasan por esta orilla. Empiezan arriba.»* Coincide con la decisión de que no hay animales en el inframundo.
- La perrita no aparece en los niveles bajos. Su rastro sí: el medallón con la huella, la constelación de la huella y la correa vacía que la protagonista recuerda al despertar.
- La orientación funciona igual en todos los mundos: la Llamada (Q) hace salir del medallón una estela dorada, el dorado cálido significa ruta u objetivo y el azul frío es ambiente.

**Sistemas de la Bahía que este mundo puede reutilizar:** banderas y guardado, diálogos y Cuaderno, objetivos, la Llamada, ecos (`EcoRecuerdo`), bancos (`BancoContemplar`), el viaje guiado de `DescensoDelViento` (sirve para un ascenso), los hilos de luz (`CuerdaDeLuz`), la cinta de agua de `RedDeAgua` (sirve para una veta de brasas), el suelo firme y la reaparición, la música por zona y las cinemáticas.

---

## 1. Corrección de la historia: no hay almas de animales en el inframundo

### Qué apartados del GDD la contradicen

| Apartado | Texto actual | Propuesta |
|---|---|---|
| §1 Visión general | «Conoce almas de animales que conservan recuerdos…» | «Conoce almas humanas que no saben soltar algo: un recuerdo, un afecto, una culpa. Al ayudarlas…» |
| §1.1 Experiencia | «Empatía hacia las almas animales y sus historias.» | «Empatía hacia las almas que encuentra y sus historias.» |
| §2 Propuesta distintiva | «Ayudar a un alma animal no debe limitarse…» | «Ayudar a un alma no debe limitarse…» |
| §4.1 Premisa | «…conocer las historias de otras almas animales…» | «…conocer las historias de otras almas…» |
| §4.2 Desarrollo | «Las almas animales tienen historias y necesidades propias.» | «Las almas humanas tienen historias y necesidades propias.» Y añadir la regla: *los animales no pasan por el inframundo: amaron sin condiciones y empiezan en los reinos altos.* |
| §5 Regiones | «Camino de las almas: presentar varias almas animales y sus encargos.» | «…varias almas humanas y sus encargos.» |
| §6.4 | Título «Encargos de las almas animales» y paso 1 «encuentra un alma animal». | «Encargos de las almas» y «encuentra un alma». |
| §6.7 Recompensas | «Historias y recuerdos de las almas animales.» | «Historias y recuerdos de las almas.» |
| §9.2 | «Personajes y almas animales.» | «Personajes y almas.» |
| §15 Progresión | «…las historias de las almas animales.» | «…las historias de las almas.» |
| §17 Riesgos | «Historia de cada alma animal.» | «Historia de cada alma.» |

**Añadido propuesto para §4.2:** *el perro de la protagonista no está en el inframundo. Está en el reino celestial desde el principio, porque no tuvo nada que aprender abajo. El Guardián lo insinúa al final del primer mundo, y el viaje entero sube hacia él.*

**Fuera del GDD también lo dicen:**
- En `PLAN_DE_DESARROLLO.md`: la Etapa 6 («Encargos y progreso de las almas animales»), T-6.5 y D-08.
- En dos de tus Skills: *Level Designer* («misiones de almas animales») y *Art Director* («al ayudar a las almas animales»).

**Aplicado el 2026-11-11 (D-31):** el GDD (v2.1), el plan de desarrollo y las dos Skills ya están corregidos con este texto. La regla del universo quedó en el GDD §4.2.

**Protagonista (D-30):** el GDD decía que era un hombre. Se corrigió en todo el documento: es una mujer, y su compañera es una perrita.

---

## 2. Concepto narrativo y visual

### Dónde estamos

El primer mundo era **el primer escalón**: la Bahía, fría y quieta, donde las almas no saben dejar ir a quien se marchó. La Escalera de luz sube desde el Umbral y **atraviesa el suelo del nivel siguiente**: la protagonista sale de la luz por un agujero redondo en medio de un llano de ceniza. Los niveles están apilados, y el suelo de este es el techo de la Bahía.

### El Rescoldo

Es una caldera inmensa: un cráter apagado de unos 620 m de ancho, con paredes de 250 a 330 m. Por dentro, la pared norte es la más alta, y en su borde se ve la única luz pálida del cielo. Esa luz es la salida.

En el centro, sobre una columna de basalto rodeada por una grieta de brasas, se alza **la Fragua Mayor**, con una chimenea de 120 m. Por la pared norte cruza en diagonal **la Gran Escala**, una escalera de hierro forjado que sube desde un rellano al noreste hasta la Puerta, en el centro del borde, y está rota a media altura. Ambas se ven desde el primer segundo.

Un *rescoldo* es la brasa que sigue viva bajo la ceniza, y esa es la metáfora del mundo: **aquí las almas no castigan a nadie, se castigan solas. Lo que las retiene es la culpa, y la culpa es amor que no sabe adónde ir.**

### La regla del lugar

Quien llega a este nivel trae lo que le pesa convertido en **una cadena** que cuelga de las manos.

- **Antes:** las almas llevaban su cadena a la Fragua y el herrero, **Bastián**, la fundía y la convertía en **un escalón más de la Gran Escala**. Así se construyó la salida: cada escalón es la culpa de alguien, transformada en camino para quien viene después.
- **La corriente:** el calor de la Fragua levantaba una corriente que arrastraba la ceniza hacia arriba y mantenía en el aire las **piedras de pómez** del Vado, el puente flotante que lleva a la Escala.

### Qué pasó: la noche en que cayó Lía

**Lía** subía por la Escala sin haber soltado su cadena, porque no quiso dársela a la Fragua. Un escalón cedió bajo ella y cayó hasta el suelo de la caldera. Aquí nadie muere, pero desde entonces **tres almas creen que fue culpa suya**:

| Alma | Lo que cree |
|---|---|
| **Bastián**, el herrero | «Forjé mal ese escalón.» Apagó la Fragua: ya no se fía de sus manos. |
| **Damián**, el de los fuelles | «Le grité que subiera más deprisa.» Culpa a Bastián en voz alta para no oírse a sí mismo, y cerró los fuelles. |
| **Lía** | «No quise soltar mi cadena. Rompí la escalera de todos.» Se encerró en la celda más alta. |

**Consecuencias:**
- Sin Fragua no hay corriente. La ceniza cae y lo cubre todo, las piedras de pómez se hundieron en la grieta y la Escala dejó de crecer.
- Las almas que llegaron después se sentaron en el llano con su cadena en el regazo y la ceniza las fue cubriendo. Son **los Sentados**: no están castigados, solo no ven razón para levantarse.

**La verdad,** que el jugador reconstruye en el acertijo 4: **no fue culpa de nadie.** Un escalón siempre cede bajo quien sube cargando su cadena; así funciona la Escala. Bastián forjó bien, Damián no la empujó y Lía no rompió nada: simplemente aún no estaba lista.

### La protagonista en este mundo

Al salir de la luz, la protagonista también trae algo en la mano: **la correa vacía**, que aquí pesa como una cadena. Nadie le explica de qué se culpa; eso depende de la decisión pendiente D-09 sobre cómo y por qué llega aquí. El mundo le enseña, a través de los demás, que **la culpa no prueba que tengas la culpa**. Al final forja la correa en el último escalón. No suelta a su perrita: suelta lo que se dice a sí misma, y lo convierte en el camino que sube hacia ella.

> *Guardián:* «No te pido que la sueltes a ella. Te pido que sueltes lo que te repites cada noche.»

**Aprobado (D-26), con una condición:** tiene que quedar claro que **no renuncia a su perrita, sino que deja de castigarse por su pérdida**. Reglas para escribirlo:
- Ningún diálogo, rótulo ni cuaderno le pide olvidarla, soltarla a ella o dejarla atrás. Lo que se suelta es el castigo: lo que se repite a sí misma.
- La correa no desaparece: se convierte en el escalón que sube hacia la perrita y lleva grabada su huella. El vínculo sigue ahí, hecho camino.
- **Aprobado:** el rótulo de A6 es **«Forjar la correa»**, porque «Dejar la correa» podía leerse como renunciar.

### La lección de cada mundo

| Mundo | Lo que enseña |
|---|---|
| Bahía | Querer a quien se fue no es quedarse esperando. |
| Rescoldo | Lo que te pesa no es la prueba de que hiciste algo mal. |

### El Guardián

Es coherente con la Bahía: él no resuelve nada, solo recibe y despide.

- **Llegada (El Ojo):** está esperando, porque los guardianes nunca suben escaleras: ya están. *«Te dije que te esperaría arriba. Esto es arriba, aunque no lo parezca.»* Mira la correa y no dice nada de ella. Señala la Fragua y la Escala.
- **Durante el mundo:** no aparece. Su presencia está en un secreto: en la boca de la chimenea hay un yunque antiguo con su marca, un farol grabado.
- **Salida (El Borde):** el verdadero encuentro. Revela una parte de «lo suyo»: él fue el primero en llegar a esta caldera con una cadena. **No la forjó en escalón: la forjó en farol, el que lleva por cabeza**, para alumbrar a los que suben. Por eso no puede subir él. Revela solo esa parte y deja el resto para los mundos altos.

**Aprobado (D-27): es un secreto.** El jugador lo va intuyendo por pistas, y solo se revela del todo en el Borde. Ninguna pista lo dice abiertamente, y se puede llegar al final sin haberlo deducido. Pistas propuestas, de la más sutil a la más clara:

| Dónde | Pista | ¿Obligatoria? |
|---|---|---|
| El Ojo | Aquí abajo la luz de su farol es ámbar, del color de las brasas, no azul como en la Bahía. Mira la correa y no dice nada. | Sí |
| Llano | Amparo, de pasada: *«Hubo uno que llegó antes que todos. No subió. Dijo que alguien tenía que alumbrar.»* | Sí |
| Gran Escala | El primer escalón es el único sin inscripción. Solo lleva grabado un farol pequeño. | No |
| Registro de la Fragua (S4) | Bastián anota que el primer escalón no salió de ninguna cadena: *«El primero no me trajo su cadena. Se la llevó encendida.»* | No |
| Boca de la Chimenea (S2) | El yunque viejo con la marca del farol. | No |
| A6 | El yunque pequeño de la repisa tiene la misma marca. Así, todo jugador ve al menos una vez el farol junto a una forja. | Sí |
| El Borde | La revelación completa. | — |

### Identidad visual en una frase

Si la Bahía es **hora azul sobre nubes**, el Rescoldo es **crepúsculo de brasas bajo ceniza**: el primer mundo con luz cálida, pero todavía áspera y escondida.

---

## 3. Plano general

![Plano desde arriba](Mundo2/plano_rescoldo.png)

![Alzado de la pared norte](Mundo2/alzado_pared_norte.png)

![Perfil del Vado](Mundo2/perfil_vado.png)

### Forma

Es **un cuenco**, no un archipiélago:
- **Bahía:** se avanzaba rodeando el agua en horizontal.
- **Rescoldo:** se avanza **subiendo por dentro del cráter**. El suelo es la parte más oscura y el borde la más clara, de modo que el ascenso se ve, se siente y se oye.

### Orientación sin perderse

- La chimenea de la Fragua, en el centro, se ve desde cualquier punto.
- La Gran Escala, al norte, está siempre a la vista y su escalón roto brilla débilmente en rojo.
- La luz del borde norte siempre indica dónde está la salida.
- Al mirar abajo se ve lo recorrido, igual que en la Bahía.

### Dimensiones y escala respecto a la protagonista (1,7 m)

| Elemento | Medida | Equivale a |
|---|---|---|
| Diámetro interior de la caldera | ~620 m | 365 veces su altura; cruzarla corriendo, ~90 s |
| Pared norte (salida) | 320–330 m | Un rascacielos de 100 plantas |
| Pared sur | ~250 m | — |
| Columna de la Fragua | 90 m, radio 42 m | — |
| Chimenea | 120 m sobre la Fragua | La silueta del mundo |
| Grieta de brasas (la Herida) | Anillo de 42 a 95 m de radio, fondo a −35 m | — |
| Celdas | 4 niveles de 6 a 80 m | — |
| Obsidiana | 90–150 m | — |
| Fuelles | ~145 m | — |
| Vado de Pómez | De 130 a 197,5 m en 265 m de recorrido: 33 piezas, 2 columnas de corriente de 27 m | — |
| Gran Escala | De 200 a 317,5 m en diagonal por la pared norte: 5 tramos de 40,7 m (94 peldaños de 0,25 × 0,433 m, 30°), 4,8 m de ancho, 244 m por su eje | — |
| Hueco de A6 | 11,3 m de largo; el Borde, a 320 m, queda 2,5 m por encima | — |

La huella es parecida a la de la Bahía (850 × 650 m), pero el mundo es más vertical.

---

## 4. Zonas, función y conexiones

Cada zona tiene una sola función y un hito propio.

| # | Zona | Coordenada | Altura | Función | Conecta con |
|---|---|---|---|---|---|
| 1 | **El Ojo** | (40, −235) | 0 m | Llegada, Guardián, primera vista | Llano |
| 2 | **Llano de los Sentados** | (−30, −170) | 0–6 m | Peligro enseñado; Amparo; los Sentados | Ojo, Celdas, Pie de la Escala*, Brecha* |
| 3 | **Las Celdas** | Terraza al pie de la pared oeste (−271, −28); celda de Lía (−300, 23) | 6–80 m | Lía y el acertijo 1; aldea vertical | Llano, Puente de Escoria, Cornisa del Viento, Senda de la Brecha* |
| 4 | **La Fragua Mayor** | (0, 0) | 90 m (chimenea 210) | Centro del mundo y de la historia; Bastián | Celdas (oeste), Obsidiana (este), Vado (norte, tras encenderla) |
| 5 | **Cantera de Obsidiana** | (270, 30) | 90–150 m | Vera y el acertijo 2; el fuego | Fragua por el Puente de la Veta; Jardín de Vidrio* |
| 6 | **Los Fuelles** | Terraza tallada en la pared noroeste (−197, 211) | 145 m | Damián y el acertijo 3; el aire | Celdas por la Cornisa del Viento; Pie por el tobogán (tras A3) |
| 7 | **El Pie de la Escala** | (141, 239), justo debajo del escalón roto (146, 248, 245) | 0 m | Restos del escalón; acertijo 4 | Llano por el Borde de la Herida; toboganes de la Cantera y los Fuelles; ascenso al Vado (tras encender la Fragua) |
| 8 | **Vado de Pómez** | Arranque (30, 70) → Rellano (216, 187), en curva | 130 → 197,5 m | Reto de plataformas en la corriente; acertijo 5 | Pie y Fragua (por la corriente); Rellano |
| 9 | **Gran Escala** | Pared norte, de 43° a 90°: Rellano (222, 191) → Puerta (0, 319) | 200 → 317,5 m | Ascenso final; acertijo 6 | Vado y Borde |
| 10 | **El Borde – Puerta del Alba** | (0, 319) | 320 m | Guardián y salida | Siguiente mundo |

\* Zona opcional o camino opcional.

### Caminos

| Camino | Recorrido | Ancho | Notas |
|---|---|---|---|
| **Senda de Amparo** | Ojo → Llano → pie de las Celdas, 384 m | 4,8 m | Ceniza barrida. Fuera de ella, costra que cede. |
| **Ascensores y escaleras de las Celdas** | 6 → 40 → 60 → 80 m | — | Acertijo 1 |
| **Puente de Escoria** | Celdas (z 60) → Fragua (z 90), 254 m, 10° como máximo | 6 m, con pretil | Pendiente suave; arco de escoria negra sobre la Herida |
| **Puente de la Veta** | Fragua (z 90) → Obsidiana (z 100), 200 m, 4° como máximo | 6 m, con pretil | Lleva tallado un surco por el que correrá la veta de brasas |
| **Cornisa del Viento** | Celda de Lía (z 80) → Fuelles (z 145), 225 m, 17° como máximo | 4,8 m, con pretil | Repisa a 4 m de la pared oeste y noroeste. Donde sube más, escalones tallados de 0,25 m. Los ductos de los Fuelles bajan junto a ella. |
| **Borde de la Herida** | Llano → Pie de la Escala, 494 m | 4,8 m | Rodea la grieta por el este. Camino largo y seguro: 71 s corriendo. |
| **Senda de la Brecha*** | Celdas (z 80) → Brecha (z 120), 364 m, 7° como máximo | 4,8 m | Repisa por la pared sur. Entre 244° y 248° se corta: tres saltos sencillos de 2,4 m. |
| **Tobogán de la Cantera** | Obsidiana (z 90) → Borde de la Herida (z 0), 207 m | — | Bajada guiada. Se abre con A2. |
| **Tobogán de los Fuelles** | Fuelles (z 145) → Pie de la Escala (z 0), 401 m | — | Bajada guiada por el pie de la pared norte. Se abre con A3. |
| **Ascenso del Pie** | Pie (z 0) → arranque del Vado (z 130), 262 m | — | Subida guiada en la corriente, sobre la Herida. Se abre al encender la Fragua; funciona en los dos sentidos. |
| **Ascenso de la Fragua** | Techo de la Fragua (z 90) → arranque del Vado (z 130), 59 m | — | Segunda entrada al Vado, para quien vuelve del Llano o de las Celdas. En los dos sentidos. |
| **Vado de Pómez** | Arranque (z 130) → Rellano (z 200) | — | Solo existe tras encender la Fragua. Perfil en la lámina del Vado. |
| **Gran Escala** | Rellano (z 200) → Borde (z 320) | 4,8 m, con pretil | Una diagonal de 5 tramos con 4 descansos de 4,8 m, encajada en una roza de la pared |

### Rutas alternativas y atajos

- **Llano → Pie de la Escala:** siempre se puede ir andando. Desde el principio dejo que el jugador se acerque a la Escala y vea el escalón roto, inalcanzable, a 245 m de altura.
- **Hacia A4, desde cualquier rama:**
  - el tobogán de la Cantera (tras A2) deja en el Borde de la Herida, a 271 m del Pie: menos de 1 min en total, frente a los ~1,2 km a pie de antes;
  - el tobogán de los Fuelles (tras A3) deja en el mismo Pie, en unos 31 s.
- **Tras A4:** el ascenso sale del propio Pie y lleva al Vado. Ya no hace falta volver andando a la Fragua (~1 km).
- **Vuelta abajo:** las dos corrientes funcionan en los dos sentidos. Así, todo lo opcional sigue al alcance después de encender la Fragua.
- **Atajo de subida:** tras el acertijo 1, los ascensores de las Celdas quedan funcionando para siempre.
- **Orden libre:** las ramas de la Obsidiana y los Fuelles se pueden hacer en cualquier orden. `validar_rescoldo.py` comprueba, en cada estado de la partida, que el siguiente objetivo se alcanza, que el Vado y el Borde no se abren antes de tiempo y que desde cualquier lugar se puede volver.

---

## 5. Recorrido principal

```
El Ojo ─ Guardián
  │
Llano de los Sentados ─ Amparo enseña la costra y la senda
  │
Las Celdas ─ Lía encerrada ─ [A1 Contrapesos] ─ Lía sale y cuenta su versión
  │
Puente de Escoria
  │
La Fragua Mayor ─ Bastián se niega: «no me fío de mis manos»; cuenta su versión
  │
  ├── Puente de la Veta ─ Obsidiana ─ Vera ─ [A2 Mirar desde su sitio] ─ el FUEGO baja por la veta
  │
  └── Cornisa del Viento ─ Fuelles ─ Damián ─ [A3 Fuelles] ─ el AIRE baja por los ductos
                                         (cuenta su versión)
  │   (en cualquier orden; con fuego y aire, Bastián sigue sin encender)
  │
  │   (toboganes de la Cantera y de los Fuelles hasta el Pie)
  │
El Pie de la Escala ─ los tres juntos ─ [A4 La noche de la caída] ─ la verdad
  │
LA FRAGUA SE ENCIENDE ── cambio de todo el mundo (sección 7)
  │
Ascenso en la corriente desde el Pie, sobre la Herida (momento guiado, el reflejo del descenso al puerto)
  │
Vado de Pómez ─ [A5 Vado en la corriente]
  │
Rellano de la Escala ─ las almas forjan sus cadenas: aparecen los escalones que faltaban
  │
Gran Escala ─ [A6 La correa] ─ la protagonista forja el último escalón
  │
El Borde ─ Guardián ─ Puerta del Alba ─ siguiente mundo
```

### Por qué hace falta cada cosa

1. **La Escala está incompleta** y es la única salida. Los escalones se forjan con cadenas, y las cadenas se funden en la Fragua.
2. **La Fragua necesita tres cosas:**
   - **Fuego:** la veta que sale de la Obsidiana, que Vera enterró.
   - **Aire:** los Fuelles de Damián.
   - **Un herrero que se atreva a golpear:** Bastián.
3. **Bastián solo vuelve a golpear** cuando ve que la caída no fue culpa de su hierro. Por eso hace falta el acertijo 4, y por eso este acertijo necesita a los tres que vivieron aquella noche.
4. **La Fragua encendida** levanta la corriente, y la corriente sube las piedras del Vado. Solo así se llega a la Escala.

---

## 6. Personajes

Todos son almas humanas, con el mismo lenguaje visual que en la Bahía: rostro oscuro y sencillo, ojos de luz y telas suaves. Aquí todas llevan además una cadena, de distinto tamaño y forma según lo que pesa. Se distinguen por la silueta y por lo que llevan.

| Alma | Ubicación | Papel | Lo que no sabe soltar | Silueta |
|---|---|---|---|---|
| **El Guardián** | El Ojo (52, −228, 0) mirando al agujero de luz. El Borde (6, 317, 320), junto a la Puerta. | Recibe y despide | Su farol, que fue su cadena | La que ya existe |
| **Amparo** | Senda del Llano (10, −195, 1); después recorre el Llano barriendo | Guía y orientación, como Sereno y Tadeo. Ya soltó su cadena y se queda por elección para barrer el camino de quien llega. | Nada | Anciana con escoba de ramas de ceniza; sin cadena |
| **Lía** | Celda alta (−300, 23, 80); después, Pie de la Escala | La que cayó | La cadena de su madre: no supo cuidarla al final | Joven, con la cadena enrollada a los brazos como un abrazo |
| **Bastián** | Fragua Mayor (−8, −8, 90) | El herrero | Haber «forjado mal» | Ancho, delantal de cuero, martillo que nunca suelta |
| **Damián** | Los Fuelles (−206, 217, 145) | El de los fuelles | Haberle gritado a Lía; lo tapa culpando a Bastián | Grandes guantes, hombros cargados, voz alta |
| **Vera** | Cantera de Obsidiana (285, 45, 115) | La que no se mira | Una decisión que tomó por su padre cuando él ya no podía tomarla. El juego nunca dice cuál. | Velo de ceniza sobre la cara; cadena fina como un collar |
| **Ciro*** | Jardín de Vidrio (300, 85, 105) | Soplador de vidrio; contraste tranquilo | Nada: hace flores de vidrio para nadie | Caña de soplar, bolsa de vidrios |
| **Fermín*** | Llano (−90, −150, 2), entre los Sentados | El Sentado que habla si te sientas con él | Cree que no merece levantarse | Sentado, cubierto de ceniza hasta los hombros |
| **Los Sentados** | Llano, unas 40 figuras | Fondo vivo: se levantan cuando se enciende la Fragua | — | Figuras sentadas con la cadena en el regazo |

\* Opcional.

**Vera y la protagonista:** la historia de Vera es la más cercana a la de la protagonista sin nombrar a la perrita. Una decisión tomada por amor por alguien que ya no podía decidir.

**Aprobado (D-28), con delicadeza.** Reglas para todo lo que diga o muestre Vera:
- **Nunca se dice qué decisión tomó.** Ni ella, ni el eco del padre, ni el Registro, ni ninguna otra alma.
- **El juego no la juzga.** Nadie afirma que fuera culpable ni que fuera inocente. La frase de Bastián en A4 («No fue el hierro. Ni tu grito. Ni tú.») habla solo de la caída de Lía, nunca de Vera.
- **A2 no la absuelve:** lo que cambia es que Vera **se deja mirar**. Las tres imágenes muestran lo que su padre veía de ella, que es amor, no un veredicto.
- La lección del mundo («lo que te pesa no es la prueba de que hiciste algo mal») tampoco dice lo contrario: el peso no prueba nada, ni en un sentido ni en el otro.

**Bahía:** ningún personaje de la Bahía se modifica. Opcionalmente, Noa o Eloy podrían verse ya subiendo por la Escala, de espaldas. Lo dejo como posibilidad, no como propuesta.

---

## 7. Acertijos y mecanismos

Son seis, y ninguno repite una mecánica de la Bahía:

| Mundo | Mecánicas |
|---|---|
| Bahía | Observar, encauzar, escuchar, sistema de mareas, transportar, reunir |
| Rescoldo | Contrapesar, perspectiva, ritmo, deducir y colocar, plataformas en la corriente, soltar |

Cada uno sigue la misma ficha de ocho puntos que la Bahía.

### A0 — La senda de Amparo (Llano) · Enseñanza, no acertijo
- **Qué enseña:** la ceniza del Llano esconde una **costra** sobre brasas. Si la pisas, cruje, suelta chispas y cede. Caes un metro, a un hueco poco profundo, y la reaparición te deja en la senda, sin castigo.
- **Cómo se reconoce:**
  - Donde hay costra, la ceniza sube en remolinos pequeños y se ven grietas rojas muy tenues.
  - La senda está barrida y tiene marcas de escoba.
- **Para qué sirve:** enseñar a leer el suelo con algo visual y sin texto. Lo mismo se aplica después en el borde de la Herida.

### A1 — Los contrapesos de las Celdas · *Contrapesar*
1. **Qué ocurrió:** las Celdas son una aldea vertical tallada en la pared. Sus ascensores son cestas colgadas de poleas, y se mueven con contrapesos de ceniza. Lía, al encerrarse, cortó las escaleras de mano y vació los contrapesos.
2. **Por qué existe:** la aldea se construyó así a propósito. «Lo que baja sube a los que suben»: la ceniza que cae es el peso que eleva a la gente.
3. **Alma:** Lía, desde arriba, sin dejarse ver: *«No subas. Todo lo que sube por aquí se cae.»*
4. **Qué debe comprender:** que llenar una cesta de ceniza la hace bajar y sube la plataforma que está unida a ella.
5. **Qué observar:**
   - Tres ascensores de distinto tamaño, unidos por cadenas visibles.
   - Rayas de altura pintadas en la pared.
   - En las cestas, marcas de «lleno» y de «medio».
6. **Pistas:**
   - Un eco de dos aldeanos llenando una cesta con palas.
   - La pala está siempre junto a un montón de ceniza.
   - Cada palada se ve y se oye.
7. **Mecánica (solo estados discretos, sin física):**
   - Cada cesta tiene tres niveles: vacía, media y llena.
   - La plataforma unida sube 0, 1 o 2 tramos según ese nivel.
   - Se carga y se vacía con E junto a la cesta.
   - El ascensor grande necesita las dos cestas pequeñas llenas. Hay que llevar ceniza de una a otra, y eso obliga a bajar a por más.
   - No hay forma de bloquearse: siempre hay ceniza abajo.
8. **Qué cambia:**
   - Los ascensores funcionan para siempre y se convierten en el atajo de la zona.
   - Las celdas se iluminan nivel a nivel con farolillos ámbar.
   - Lía abre su puerta: es la primera luz cálida del mundo.
   - Lía cuenta su versión y baja sola al Pie de la Escala, «a ver si la veo desde abajo».

### A2 — Mirar desde su sitio (Obsidiana) · *Perspectiva*
1. **Qué ocurrió:** la cantera es de vidrio negro, y cualquier brasa la vuelve un espejo. Vera **enterró la veta de brasas** que alimentaba la Fragua y tapó con ceniza todas las paredes para no ver su cara.
2. **Por qué existe:** el fuego de la Fragua no se enciende sin la veta, y la veta está bajo la ceniza que Vera echó.
3. **Alma:** Vera. *«No me mires. Ya me miro yo bastante, por dentro.»*
4. **Qué debe comprender:** que hay cosas que solo se ven **desde donde estaba la otra persona**.
5. **Qué observar:**
   - Esquirlas grabadas en paredes, columnas y bloques sueltos de la cantera, a distancias distintas.
   - Una silla de piedra gastada, la del padre de Vera, en un saliente.
6. **Pistas:**
   - Un eco del padre, sentado.
   - Al acercarse al punto correcto, las esquirlas se iluminan un poco más. Es una pista visual, además de la de posición.
   - Si se usa la Llamada dentro del acertijo, el medallón late más fuerte al mirar hacia el siguiente punto, como en la Bahía.
7. **Mecánica:**
   - Hay tres «miradas».
   - Para cada una se quita la ceniza de varios paneles (E) y se busca el punto desde el que las esquirlas forman una imagen: un dibujo grabado y partido en piezas que solo encajan vistas desde un sitio.
   - Se detecta por posición, en una esfera de 1,5 m, y por la dirección de la mirada (menos de 12°).
   - **Mirada temporal a la altura de los ojos:** al entrar en la esfera, una cámara propia del acertijo se coloca a 1,55 m, donde están los ojos de la protagonista. La imagen se compone en esa vista y se mira con el ratón. Al salir de la esfera vuelve la cámara de siempre, que no se modifica. La cámara de juego va 6 m detrás y la `Deoccluder` la mueve, así que con ella la imagen no encajaría.
   - Las tres imágenes son lo que el padre veía desde su silla:
     1. Vera de niña.
     2. Vera cuidándolo.
     3. Vera durmiendo a su lado la última noche.
8. **Qué cambia:**
   - Las paredes se limpian y la cantera se llena de reflejos del cálido resplandor de la Herida.
   - Vera se quita el velo, desentierra la veta ella misma y da su cadena.
   - **La veta de brasas** corre por el surco del Puente de la Veta hasta la Fragua: una línea viva que cruza media caldera y se ve desde todas partes, como las cascadas de la Bahía.
   - Se abre el Jardín de Vidrio.
   - Se abre el **tobogán de la Cantera**, hacia el Borde de la Herida y el Pie.

### A3 — Los Fuelles · *Ritmo*
1. **Qué ocurrió:** la caldera **respira**. Por las fumarolas de la pared norte sale aire caliente cada pocos segundos, y los Fuelles lo recogían en el momento justo y lo empujaban hacia la Fragua por los ductos. Damián marcaba el ritmo.
2. **Por qué existe:** sin aire la Fragua no tira, y Damián cerró los Fuelles el día que Bastián apagó el fuego.
3. **Alma:** Damián. *«¿Para qué? ¿Para que el santo del martillo vuelva a fallar?»* Después de un rato admite: *«Yo le grité que subiera.»*
4. **Qué debe comprender:** que los fuelles no se fuerzan; se acompañan, siguiendo la respiración de la caldera.
5. **Qué observar:**
   - Tres fuelles enormes de cuero y bronce.
   - Fumarolas que se hinchan de brillo justo antes de soplar.
6. **Pistas:**
   - El ritmo se ve: las fumarolas se iluminan.
   - El ritmo se oye: un golpe grave y un siseo.
   - Damián lo marca con el pie una vez que deja de negarse.
7. **Mecánica:**
   - Se pisa la palanca de cada fuelle (E) cuando su fumarola está llena.
   - Hay tres fuelles con respiraciones de distinta duración: 3, 4 y 6 segundos.
   - Cada fuelle necesita cuatro aciertos seguidos.
   - Si fallas, el fuelle tose ceniza y su contador baja uno. No vuelve a cero.
   - Hay ventana amplia: 0,6 s.
   - **Accesible sin sonido:** todas las pistas son también visuales.
8. **Qué cambia:**
   - Los ductos zumban y suben las telas rasgadas de la pared.
   - El viento barre la ceniza de la Cornisa.
   - Se abre el **tobogán de los Fuelles**, que baja al Pie de la Escala.
   - Damián cuenta su versión de la noche y baja al Pie de la Escala.

### A4 — La noche de la caída (Pie de la Escala) · *Deducir y colocar*
1. **Qué ocurrió:** los restos del escalón roto están al pie de la pared norte, donde cayó Lía.
2. **Por qué existe:** Bastián no volverá a golpear hasta ver que la caída no fue culpa de su hierro. Las tres versiones están incompletas porque cada uno miraba desde otro sitio.
3. **Almas:** Lía, Damián y Bastián, que baja si ya hay fuego y aire. Están los tres juntos por primera vez y no se miran.
4. **Qué debe comprender:** que cada versión es verdad desde el lugar donde estaba quien la cuenta, y que juntas cuentan otra cosa.
5. **Qué observar:**
   - Tres **brasas de recuerdo**, una por cada versión, que el jugador recibió al oír cada relato.
   - En el suelo hay tres marcas antiguas, cada una orientada hacia un punto de la pared:
     - una hacia la Fragua;
     - una hacia la Cornisa;
     - una hacia el escalón.
6. **Pistas:** cada relato dice desde dónde se vio:
   - Bastián: *«Yo lo vi desde la Fragua, con el martillo en la mano.»*
   - Damián: *«Yo estaba en la cornisa, gritando.»*
   - Lía: *«Yo solo veía el escalón, y la cadena.»*
7. **Mecánica:**
   - Se coloca cada brasa en la marca que corresponde a su testigo.
   - Si la colocación es errónea, el eco se proyecta en la pared, se contradice y se deshace. Lo dice quien corresponde: *«Desde ahí no se veía eso.»*
   - Si es correcta, **las tres versiones se superponen** en un único eco grande sobre la pared norte. Se ve a Lía subiendo con la cadena, el escalón que se agrieta bajo el peso de la cadena y no de ella, y la caída.
8. **Qué cambia:**
   - Llega la verdad, dicha por Bastián: *«No fue el hierro. Ni tu grito. Ni tú. La escalera no sostiene lo que no se suelta. Nunca lo ha hecho.»*
   - Bastián sube a la Fragua y **la enciende**.
   - La corriente recoge a la protagonista en el mismo Pie y la sube hasta el Vado (ascenso guiado).

### El cambio central: la Fragua encendida

No es un acertijo: es la transformación de todo el mundo.

- **La chimenea** expulsa una columna de chispas que sube hasta el cielo.
- **La ceniza invierte su caída:** deja de caer y sube despacio, ligeramente luminosa. Es la imagen más reconocible del mundo.
- **El cielo** pasa de carbón violáceo a ciruela y cobre, y deja ver la franja pálida del borde.
- **El Vado:** las piedras de pómez salen de la Herida y suben flotando a su sitio.
- **Los Sentados** se levantan, se sacuden la ceniza y caminan en procesión hacia la Fragua con su cadena.
- **La música** suma el instrumento del mundo: un metal que resuena, como un yunque afinado.

### A5 — El Vado en la corriente · *Plataformas*
1. **Qué ocurrió:** el Vado era el puente natural entre la Fragua y la Escala, y vuelve a existir.
2. **Por qué existe:** las piedras de pómez son tan ligeras que la corriente caliente las sostiene. Sin Fragua, se hundieron.
3. **Alma:** ninguna. Es el reto del cuerpo, como el Campanario en la Bahía.
4. **Qué debe comprender:** que la corriente sube y baja con la respiración de la caldera, y que las chispas muestran dónde levanta.
5. **Recorrido:**

   Las columnas hacen la mayor parte de la subida (54 m) y los saltos son el obstáculo (13,5 m en 28 saltos). Huecos medidos de borde a borde.

   | Tramo | Cómo se recorre | Altura |
   |---|---|---|
   | **Ascenso guiado** | Desde el Pie, la corriente la lleva en arco sobre la Herida, 262 m. Es el momento bello del mundo, el reflejo del descenso al puerto. El sistema es propio de El Rescoldo. | 0 → 130 m |
   | Arranque | Isla de 6 m de radio. Punto de control. | 130 m |
   | 1 | 8 piedras quietas de 2,6–3,6 m de radio, huecos de 2,0–3,0 m y subidas de 0,4–0,6 m. Tutorial. | 130 → 133,9 m |
   | 2 | 8 piedras que suben y bajan ±0,4 m con la respiración de la caldera, cada una en fase opuesta a la anterior. En el peor momento hay que subir 0,9 m; la respiración avisa con un brillo, y basta esperar la buena. Huecos de 2,4–2,7 m. | → 134,7 m |
   | 3 | Columna 1 (+27 m), Isla de la Corriente (punto de control), 2 saltos cortos y columna 2 (+27 m). Se entra a pie y basta con mantenerse en las chispas: arriba la corriente se debilita y la deja sobre la isla, que toca la columna. | → 189,5 m |
   | 4 | Isla Alta (punto de control) y 10 piedras pequeñas de 2,0–2,2 m de radio, huecos de 2,4–2,9 m y +0,8 m por salto. | → 197,5 m |
   | Llegada | 10 peldaños tallados en el frente del Rellano. | → 200 m |

   El salto más justo, el 15 del tramo 2 en su peor fase, deja 1,03 m de margen sobre el alcance simulado.

6. **Caídas:**
   - Se cae sobre piedras más bajas o en la columna de corriente, que te sube de nuevo.
   - Si la caída pasa de 16 m o llega a la Herida, `RegresoDeCeniza` la devuelve a la última piedra firme pisada, no al principio (sección 15.4).
   - Puntos de control en el Arranque (130 m), en la Isla de la Corriente (161,7 m) y en la Isla Alta (189,5 m).
7. **Qué cambia:** llegar al Rellano dispara la escena de la forja (A6, primera parte).
8. **Conexión:** desde arriba se ve por primera vez todo lo que se ha encendido.

### A6 — La correa (Gran Escala) · *Soltar*

**Primera parte (escena):**
- En la Fragua, Bastián funde las cadenas que le traen. Por cada una, un escalón incandescente sube por la pared norte y se enfría a bronce.
- Aportan cadena Lía, Damián, Vera, los Sentados y, si se encontró, Fermín.
- La Escala se completa hasta el borde, **menos un hueco** justo bajo la Puerta.

**Segunda parte (jugable):**
1. **Qué ocurrió:** falta un escalón: el de quien está subiendo ahora.
2. **Por qué existe:** es la regla del mundo, que el jugador ya ha visto en el eco de Lía.
3. **Alma:** la propia protagonista.
4. **Qué debe comprender:** lo mismo que entendió viendo a Lía, ahora aplicado a ella.
5. **Mecánica:**
   - **Medidas:**
     - el último descanso está a 317,5 m;
     - el hueco mide 11,3 m de largo;
     - el Borde, con la Puerta, queda 2,5 m más alto, a 320 m;
     - la repisa del yunque está 4 m más abajo, a 313,5 m, y ocupa todo el hueco, con pretil.
   - **Por qué no se puede saltar:** el mejor salto posible, incluso bajando y con el margen del borde, llega a 7,5 m, y la Puerta queda 2,5 m por encima, cuando el salto alcanza 1,4 m y el escalón 0,4 m.
   - Si intenta saltar el hueco o pisa fuera del descanso, aparece un escalón provisional de luz. Al pisarlo con la correa en la mano, cruje y se deshace.
   - Cae a la repisa, 4 m más abajo, junto a un **yunque pequeño**. Es el del Guardián, traído hasta aquí. Caer 4 m no hace daño y no activa la recuperación: sin castigo y sin perder el camino.
   - En el yunque se ofrece una única acción: **«Forjar la correa»**.
   - **Acceso tras forjarla:** desde la misma repisa sube un tramo forjado de 26 peldaños de 0,25 m, 11,3 m que ocupan justo el hueco, hasta el Borde. Se sube andando, como el resto de la Escala.
6. **Pistas:**
   - Es la misma escena que el eco de A4.
   - La frase de Bastián: *«La escalera no sostiene lo que no se suelta.»*
   - El yunque tiene su marca, un farol.
7. **Qué cambia:**
   - La correa se funde en el tramo forjado. Su último peldaño, el de la Puerta, lleva grabada **la constelación de la huella**.
   - La Puerta del Alba se abre y una luz pálida y cálida baja por la caldera.
   - En el Llano florecen **flores de brasa** de color ámbar.
8. **Conexión:** el Guardián espera en el Borde.

**Interacción:** pulsación simple con E. No requiere mantener pulsado, porque es una decisión y no un esfuerzo.

---

## 8. Secretos, opcionales y recompensas de exploración

| # | Secreto | Dónde | Cómo se llega | Recompensa |
|---|---|---|---|---|
| S1 | **La Brecha** | Muesca de la pared sur (−60, −300, 120) | Tras A1, la Senda de la Brecha sale de lo alto de las Celdas y tiene tres saltos sencillos. Se ve la entrada desde el Llano, pero no el camino. | Por la muesca se ve, muy abajo entre nubes, **la Bahía con el faro encendido**. Hay un banco. Es lo que ha conseguido el jugador visto desde arriba. |
| S2 | **Boca de la Chimenea** | Borde de la boca de la chimenea (0, 8,5, 210) | Tras encender la Fragua, un viaje guiado de ida y vuelta sale de la Isla de la Corriente (tramo 3 del Vado) | El **yunque viejo con la marca del farol** y una hoja del Registro. Anticipa la revelación del Guardián. |
| S3 | **Jardín de Vidrio** | Fondo de la Obsidiana (305, 95, 105) | Tras A2 | Ciro. Si le llevas un **trozo del escalón roto** (S5), hace una flor de vidrio para Lía y cambia su despedida, como la carta de Eloy. |
| S4 | **Registro de la Fragua** | Seis hojas: Celdas, Fragua, Obsidiana, Fuelles, Chimenea, Pie de la Escala | Exploración | El cuaderno de Bastián. Cada hoja anota un escalón y lo que su alma dejó en él. Las hojas son la voz del mundo, como las páginas de Ilen. |
| S5 | **Trozo del Escalón Roto** | Saliente de la pared norte, 6 m sobre el Pie (174, 229, 6), en la misma pared desde la que cayó Lía | Siete repisas desde el suelo del Pie: huecos de 1,9 m y +0,87 m por salto | Para Ciro (S3) |
| — | **Fermín** | Llano, entre los Sentados | Sentarse a su lado en un banco de piedra; habla en tres visitas, una por cada estado del mundo | Su historia. Se levanta antes que los demás y su cadena se convierte en un escalón propio. |
| — | **Inscripciones de la Escala** | Escalones del primer tramo | Leer con E | Frases breves de quienes subieron antes: «Aquí dejé la vergüenza», etc. Contexto sin texto obligatorio. |
| — | **Bancos** | Ojo, Celdas, Fragua, Obsidiana, Rellano y Brecha | — | Contemplación. Se reutiliza el banco ya corregido. |

---

## 9. Cambios del entorno

| Momento | Causa | Cambio visible | Cambio sonoro | Persiste |
|---|---|---|---|---|
| Llegada | Escalera de luz | El agujero de luz se cierra tras ella y queda una costra brillante | Silencio que se abre | Sí |
| A1 | Contrapesos | Ascensores en marcha, farolillos ámbar nivel a nivel, la puerta de Lía abierta | Poleas y cadenas | Sí |
| A2 | Vera mira | Obsidiana limpia y reflectante; la veta cruza el Puente; se abre el Jardín | Vidrio que vibra, brasa que corre | Sí |
| A3 | Fuelles | Ductos que zumban, telas al viento, la Cornisa barrida, el tobogán | Respiración grave rítmica | Sí |
| A4 | La verdad | Los tres juntos; Bastián sube a la Fragua | — | Sí |
| **Fragua encendida** | Bastián golpea | Ceniza que sube, cielo ciruela y cobre, Vado flotando, los Sentados en pie | Entra el yunque afinado | Sí |
| Rellano | Forja de cadenas | Escalones incandescentes que se enfrían a bronce, uno a uno | Golpes de martillo con la melodía | Sí |
| A6 | La correa | Último escalón con la huella; Puerta abierta; flores de brasa en el Llano | El tema del mundo completo | Sí |

**Persistencia:** cada fila es una bandera en `GameState`, como en la Bahía. Al cargar, cada sistema lee su bandera y se coloca en su estado final, sin repetir animaciones.

---

## 10. Dirección artística

### Paleta

**Base, antes de restaurar:**

| Color | Hex | Uso |
|---|---|---|
| Carbón violáceo | `#1d1a22` | Pared, sombra |
| Ceniza perla | `#bdb6b0` | Suelo, ceniza que cae |
| Ciruela | `#3b2a4a` | Cielo alto, niebla |
| Brasa | `#e0662f` | **Solo** grietas, fragua y escalón roto |

**Lo nuevo de este mundo:**

| Color | Hex | Uso |
|---|---|---|
| Ámbar | `#f2b26b` | Luz cálida restaurada: farolillos, veta, escalones |
| Bronce forjado | — | Escala y Puerta |
| Violeta | — | Reflejos de la obsidiana |

**Reservado para mundos altos:**
- Rosa, sol pleno, oro extenso, cielos azules diurnos y vegetación verde.
- Aquí la vida vuelve como **flores de brasa** de color ámbar y como líquenes de cobre, no como hierba.

### Por qué no es «lava y fuego»

- **El material dominante es la ceniza, pálida y suave.** El fuego casi no se ve: está debajo, en grietas finas, y en tres sitios concretos.
- **La amenaza es la quietud:** la ceniza que lo cubre todo y las figuras sentadas. No hay llamas por todas partes.
- **La belleza viene del contraste:** pared casi negra, ceniza clara y un solo punto cálido por vista.
- **Hay elementos que no son infernales,** como el vidrio negro reflectante, la ceniza que cae como nieve y luego sube como luciérnagas y las piedras que flotan.

### Luz

- **Dos fuentes:**
  - **desde abajo,** el resplandor rojo de la Herida, inquietante, que ilumina las caras desde el suelo;
  - **desde arriba,** la franja pálida del borde norte, fría al principio y algo más dorada al final.
- **Niebla:** de ceniza, espesa abajo y más clara al subir. **Sube literalmente con el jugador.**
- **Comparación con la Bahía:** más luz total y más calidez, pero sin perder misterio.

### Composición por zona

| Zona | Composición | Silueta | Referencias de tu tablero |
|---|---|---|---|
| El Ojo | Contrapicado desde el suelo: la pared enorme, la chimenea en el centro y la Escala rota al fondo | Chimenea | «Atmósfera y niebla» |
| Llano | Llano pálido con figuras sentadas en filas irregulares, y ceniza cayendo en primer plano | Los Sentados contra la Fragua | «Camino de las almas» |
| Celdas | Encuadre vertical: farolillos en columna, poleas y cadenas cruzando el plano | La pared de celdas | «Arquitectura», «Ruinas antiguas» |
| Puentes | Arcos largos sobre el resplandor rojo, vistos desde abajo y de lado | El arco | «Caminos suspendidos» |
| Fragua | Interior con un único foco: el yunque y el hueco de la chimenea | El yunque | — |
| Obsidiana | Pasillos de vidrio negro con reflejos que multiplican la única luz | Las paredes espejo | «Cuevas misteriosas» |
| Fuelles | Maquinaria gigante contra el vacío, con telas | Los fuelles | — |
| Vado | Piedras claras flotando sobre el brillo rojo y chispas subiendo | Columnas de chispas | «Islas flotantes» |
| Escala | Escalera de bronce colgada de una pared inmensa, con la caldera a los pies | La Escala | «Inspiración general» |
| Borde | Arco de dos pilares forjados con la luz detrás; promesa, sin entrar | La Puerta | «Santuario celestial» |

### Música y sonido

- **Música:** original y sintetizada, como la de la Bahía.
- **Fondo:** drones graves, ceniza que cae (un siseo casi inaudible) y metal que resuena lejos.
- **Instrumento del mundo:** el «yunque afinado», un golpe metálico con armónicos. Cada zona restaurada suma una voz.
- **Tema:** la melodía de la Bahía (la canción de Noa) **vuelve transformada** en el último escalón, como enlace entre mundos.

---

## 11. Qué habría que construir

### Blender (scripts en `Tools/Blender/Rescoldo/`, mismo método que la Bahía)

| Pieza | Notas |
|---|---|
| **Terreno de la caldera** | Paredes, suelo, Herida, columna de la Fragua, Brecha. Versión lejana y versión cercana, como `bahia_terreno.py`, con caminos y explanadas tallados desde el mapa. |
| **Fragua Mayor** | Edificio, yunque grande, chimenea de 120 m y forja abierta |
| **Gran Escala** | Kit modular: escalón, barandilla, soporte de pared y rellano. Estados: roto, ausente e incandescente. |
| **Celdas** | Kit: celda con puerta, escalera tallada, cesta, polea, contrapeso y farolillo |
| **Puentes** | Arco de escoria (oeste); puente con surco para la veta (este) |
| **Obsidiana** | Paredes y bloques de vidrio, esquirlas grabadas (las tres imágenes) y silla del padre |
| **Fuelles** | Tres fuelles, ductos y fumarolas |
| **Piedras de pómez** | 30–40 variantes a partir de un generador con semilla. Las del recorrido se colocan a mano. |
| **Puerta del Alba** | Dos pilares forjados |
| **Atrezo** | Cadenas (kit), árboles de ceniza petrificados, flores de brasa, yunque del Guardián, restos del escalón, bancos de piedra |

### Personajes

**Por ahora no se modelan.** Como dijiste en su momento, se verá aparte. Mientras tanto:
- Se usa el modelo base de alma con un accesorio que define cada silueta (martillo, escoba, velo, guantes, caña) y su cadena.
- Los Sentados son el mismo modelo, sentado y con material de ceniza.

### Unity: shaders y efectos

| Elemento | Base |
|---|---|
| Material de ceniza con grietas que brillan | Variante del de paisaje |
| Obsidiana | Fresnel y reflejo de sonda. Una sola sonda por sala, por rendimiento. |
| Ceniza que cae o sube | Un sistema de partículas que invierte la gravedad |
| Veta de brasas | La cinta de `RedDeAgua` con otro color y otra textura |
| Columnas de chispas | — |
| Cielo con dos estados | — |

### Unity: sistemas nuevos

Cada uno existe por un acertijo o por el cambio central:

| Sistema | Para qué | Reutiliza |
|---|---|---|
| `CorrienteCaliente` | Estado global de 0 a 1: piedras, ceniza, cielo, niebla | Patrón de la marea |
| `AscensorContrapeso` | A1 | — |
| `MiradaAnamorfica` | A2 | — |
| `FuelleRitmo` | A3 | — |
| `TestigoDeLaCaida` | A4 | `EcoRecuerdo` |
| `PiedraPomez`, `ColumnaDeCorriente` | A5 | Patrón de `PlataformaMarea` para llevarla encima. Es código nuevo: la Bahía no se toca. |
| `CorrienteGuiada` | Ascensos del Pie y de la Fragua, en los dos sentidos | Patrón del viaje guiado de la Bahía, reescrito en `HuellasDeLuz.Rescoldo` |
| `ToboganDeCeniza` | Toboganes de la Cantera y de los Fuelles | Ídem |
| `RegresoDeCeniza` | Recuperación tras caídas (sección 15.4) | Propio. No usa ni modifica `RegresoDeMarea`. |
| `MiradaTemporal` | Cámara a la altura de los ojos para A2 | Una `CinemachineCamera` propia con prioridad temporal. La cámara de juego no cambia. |
| `EscalonQueCede`, `ForjaDeEscalones`, `CadenaProtagonista` | A6 | — |
| `Sentados` | Procesión al encender la Fragua | — |
| `CalderaGuion`, `CalderaIds`, destinos de la Llamada | Guion, banderas y orientación | — |
| Transición Bahía → Rescoldo | La Escalera de luz carga la escena nueva | Requiere decidir D-03 |

### Audio

| Pista o efecto | Nota |
|---|---|
| Música por zona y tema del mundo | — |
| Ascenso en la corriente | Equivalente de la música del descenso |
| Yunque afinado, poleas, palas, fuelles, vidrio y crujido de costra | Efectos |

---

## 12. Organización de la escena

**Escena nueva:** `Assets/00_Scenes/Mundo2_Rescoldo.unity`. La construye `CalderaBuilder` (Editor, en partes como `BahiaBuilder`) a partir del mapa generado. La Bahía y sus escenas no se tocan.

**Fuente de verdad del mapa:** `Tools/Blender/Rescoldo/rescoldo_mapa.py`, con sitios, caminos, piedras, escalones y puntos de control. Ya existe. Genera `RescoldoMapa.g.cs`, igual que `bahia_mapa.py`.

### Jerarquía

```
Mundo2_Rescoldo
├── Protagonista            (con CameraTarget, correa visible en la mano)
├── Camaras                 (Main Camera, CM Tercera Persona, CM Cinematica)
├── Sistemas                (GameState, guardado, guion, Llamada, música, CorrienteCaliente, HUD)
├── Mundo
│   ├── Cielo_y_Niebla
│   ├── Terreno             (Caldera_Lejos, Caldera_Cerca, Caldera_Colision)
│   ├── Zonas
│   │   ├── Z1_Ojo
│   │   ├── Z2_Llano        (Sentados, Senda, Costras)
│   │   ├── Z3_Celdas       (Ascensores, Celda_Lia)
│   │   ├── Z4_Fragua       (Yunque, Chimenea, Fuego)
│   │   ├── Z5_Obsidiana    (Miradas, Veta, Jardin_Vidrio)
│   │   ├── Z6_Fuelles      (Fuelles, Ductos, Tobogan)
│   │   ├── Z7_Pie_Escala   (Restos, Marcas_Testigo)
│   │   ├── Z8_Vado         (Arranque, Piedras, Columnas, Isla_Corriente, Isla_Alta, Llegada)
│   │   ├── Z9_Escala       (Tramos, Escalones_Forjables, Hueco_Final)
│   │   └── Z10_Borde       (Puerta_Alba)
│   ├── Puentes             (Escoria, Veta, Cornisa)
│   ├── Corrientes          (Ascenso_Pie, Ascenso_Fragua, Tobogan_Cantera, Tobogan_Fuelles)
│   └── Secretos            (Brecha, Boca_Chimenea, Hojas_Registro, Trozo_Escalon)
├── Almas                   (Guardian_Llegada, Guardian_Borde, Amparo, Lia, Bastian, Damian, Vera, Ciro, Fermin)
├── Acertijos               (A1 … A6, cada uno con sus piezas y su bandera)
├── Transformaciones        (una por fila de la tabla de la sección 9)
├── Checkpoints             (CP_Ojo, CP_Celdas, CP_Fragua, CP_Obsidiana, CP_Fuelles, CP_Pie, CP_Vado_Arranque, CP_Vado_Isla, CP_Vado_Alto,
│                            CP_Rellano, CP_Escala_Medio, CP_Descanso_Hueco)
└── Luces                   (resplandor de la Herida, franja del borde, sondas de reflejo)
```

### Código

- `Assets/01_Scripts/Rescoldo/`, con namespace `HuellasDeLuz.Rescoldo`.
- Los sistemas comunes que hoy viven en `Bahia/` (Llamada, banco, eco, viaje guiado) **no se mueven sin tu aprobación**. Propongo extraerlos a una carpeta común cuando empiece la construcción, porque moverlos cambia referencias.

### Pruebas

`RescoldoAutotest`, como el de la Bahía:
- recorrido completo;
- cada acertijo resuelto y fallado;
- la Llamada en cada estado del guion;
- los saltos del Vado medidos;
- carga en cada bandera;
- fotos de la cámara del juego.

---

## 13. Duración, alcance y riesgos

### Duración

Son **objetivos de diseño, no mediciones**, igual que en la Bahía.

| Tramo | Objetivo (min) |
|---|---|
| Ojo y Llano | 6–8 |
| Celdas y A1 | 12–15 |
| Fragua, primera visita | 5 |
| Obsidiana y A2 | 15–18 |
| Fuelles y A3 | 12–15 |
| Pie de la Escala y A4 | 10–12 |
| Fragua encendida y ascenso | 5 |
| Vado y A5 | 12–15 |
| Escala, A6 y Borde | 10–12 |
| **Total ruta principal** | **~1 h 30 a 1 h 50** |
| Opcionales | +25–40 |

### Riesgos

1. **Alcance:** es un mundo del mismo tamaño que la Bahía.
   - **Primer recorte:** el Jardín de Vidrio y Ciro (S3, S5).
   - **Segundo recorte:** los tramos 2 y 3 del Vado se simplifican.
2. **La verticalidad:**
   - Una caldera de 330 m exige que el fondo y las paredes lejanas sean mallas muy simples.
   - En el UHD 620, la ceniza en partículas y la obsidiana reflectante son lo más caro. Hay que medirlo pronto.
3. **El tema de la culpa** es delicado, sobre todo en la historia de Vera y en la correa.
   - Se trata sin detalles explícitos.
   - Ningún diálogo presenta la muerte como solución ni como camino para reunirse (GDD §4.3).
4. **Parecido con otros juegos:**
   - Una caldera, una fragua y una escalera son motivos genéricos.
   - Lo propio de este mundo es la regla de las cadenas convertidas en escalones, la ceniza que invierte su caída y la reconstrucción de las tres versiones.
   - No copio escenarios ni interfaces de ningún juego concreto.

---

## 14. Decisiones tomadas (2026-11-11)

| # | Decisión | Plan |
|---|---|---|
| 1 | Se aprueban el tema de la culpa y el nombre *El Rescoldo*. | D-25 |
| 2 | La correa vacía es la carga de la protagonista y se convierte en el último escalón. Debe quedar claro que no renuncia a su perrita: deja de castigarse por su pérdida (reglas en la sección 2). | D-26 |
| 3 | Se aprueba la revelación del Guardián. Es un secreto que se intuye por pistas y que solo se revela del todo en la salida (pistas en la sección 2). | D-27 |
| 4 | Se aprueba la historia de Vera, con delicadeza. Nunca se dice qué decisión tomó, y el juego no la juzga ni afirma que fuera culpable o inocente (reglas en la sección 6). | D-28 |
| 5 | Se aprueba la Brecha desde donde se ve la Bahía con su faro encendido. | D-29 |
| 6 | La protagonista es una mujer. El GDD quedó corregido en todo el documento. | D-30 |
| 7 | En el inframundo solo hay almas humanas; los animales pertenecen a los reinos superiores. Corregido en el GDD, el plan y las Skills. | D-31 |

**Orden de trabajo acordado:**
1. Revisión de compatibilidad (sección 15). Hecha.
2. Correcciones de la sección 15 aprobadas y aplicadas (versión 2, sección 15.3), con planos regenerados y validación sin fallos.
3. Construir **solo El Ojo**, la vista de llegada, para juzgar composición, escala, iluminación y atmósfera antes de seguir.

---

## 15. Revisión de compatibilidad con la protagonista y con la Bahía (2026-11-11)

**Qué se comprobó:** cada altura, distancia, salto, pendiente y recorrido del diseño se comparó con el controlador real. Los valores se leyeron del prefab `Assets/Personaje/Prefabs/Protagonista.prefab` y de `PlayerController.cs`, y el salto se simuló fotograma a fotograma con su misma física: subida con gravedad 20 y caída con gravedad 32.

**Qué no se comprobó:** todavía no hay escena, así que nada de esto se ha probado en partida. Los números de esta sección son cálculos, y cada salto obligatorio se medirá en `RescoldoAutotest` cuando exista, como se hizo en la Bahía.

### 15.1 Lo que puede hacer la protagonista

| Medida | Valor real |
|---|---|
| Altura del modelo / cápsula | 1,7 m / 1,8 m, radio 0,35 m |
| Velocidad | 4 m/s andando, 7 m/s corriendo |
| Salto | 1,4 m de altura; impulso de 7,48 m/s; 0,67 s de vuelo en llano |
| Margen tras dejar un borde | 0,12 s (unos 0,8 m corriendo) |
| Escalón que sube sin saltar | 0,4 m |
| Pendiente máxima | 50°; si es mayor, resbala a 9 m/s |
| Caída | Sin daño; velocidad máxima de 30 m/s |

**Alcance del salto, de centro a centro, sin contar el margen del borde:**

| Desnivel | Corriendo | Andando |
|---|---|---|
| −2 m (bajando) | 5,8 m | 3,3 m |
| 0 m | 4,7 m | 2,7 m |
| +0,4 m | 4,4 m | 2,5 m |
| +0,8 m | 4,0 m | 2,3 m |
| +1,2 m | 3,4 m | 1,9 m |
| más de +1,4 m | imposible | imposible |

**Referencia que ya se recorrió en partida:** los peñascos del Campanario están a 3,1–3,5 m de centro a centro y suben 0,9 m por salto.

**Escala de la Bahía:**
- Los caminos miden de 4,8 a 6,8 m de ancho.
- La cámara orbita a 6 m y la `CinemachineDeoccluder` la acerca cuando choca con algo.
- El plano lejano está a 6000 m.

**Reglas de salto para El Rescoldo,** con al menos 1 m de margen sobre el alcance:

| Desnivel | Hueco máximo de borde a borde |
|---|---|
| A nivel o bajando | 3,5 m |
| Subiendo hasta 0,9 m | 3,0 m |

Ningún salto obligatorio sube más de 0,9 m.

### 15.2 Lo que está bien

| Elemento | Resultado |
|---|---|
| Tamaño general | 620 m de diámetro: se cruza corriendo en unos 90 s. Comparable a la Bahía, que mide 850 × 650 m. |
| Altura total | De −35 a 330 m. La Bahía llega a 258 m en el faro y a 430 m en el Umbral. Es coherente con que este mundo sea más vertical. |
| Puente de Escoria | 211 m para subir de 60 a 90 m: 8°. |
| Puente de la Veta | 212 m para subir de 90 a 100 m: 3°. |
| Cornisa del Viento | 229 m para subir de 80 a 145 m: 16° de media. Es posible, siempre que los escalones tallados no pasen de 0,3 m (el límite es 0,4). |
| Senda de la Brecha | 305 m para subir de 80 a 120 m: 7,5°. |
| Ascensores (A1), columnas de corriente y ascenso guiado | No dependen del salto. Mueven a la protagonista con `Guiar` o `Empujar`, como la barca y el descenso de la Bahía. |
| Piedras que suben y bajan 1 m (Vado, tramo 2) | Mismo mecanismo que `PlataformaMarea`, que ya la lleva encima. |
| Toboganes | Fuelles → Pie: 401 m y 30° como máximo; Cantera → Borde: 207 m y 31° como máximo. A unos 13 m/s, como el deslizamiento de la Bahía, tardan 31 s y 16 s. |
| Costra del Llano | Un hueco de 1 m del que se sale saltando (el salto llega a 1,4 m). No atrapa. |
| Repisa de A6, 4 m más abajo | Caer 4 m no hace daño. |
| Vado, tramo 1 | Huecos de 2 a 3 m con subidas de hasta 0,8 m. Dentro del alcance. |

### 15.3 Correcciones aplicadas (versión 2, 2026-11-11)

Aprobadas por ti. Todas las medidas salen de `rescoldo_mapa.py` y las comprueba `validar_rescoldo.py`: **0 fallos** en el [último resultado](Mundo2/validacion_rescoldo.txt). Es una simulación con la física del controlador, **no una prueba en partida**.

| # | Problema de la versión 1 | Corrección | Medidas nuevas |
|---|---|---|---|
| 1 | El Vado no podía subir 80 m a saltos | Las columnas hacen la subida y los saltos son el obstáculo | De 130 a 197,5 m en 265 m. Columnas: 2 × 27 m. Saltos: 28, que suman 13,5 m. Margen mínimo: 1,03 m. |
| 2 | La Escala y el Rellano flotaban a 48 y 82 m de la pared | Se apoyan en la pared, calculados a partir de su forma | Eje a 3,4 m de la cara de la pared, encajado en una roza. Rellano de 24 × 14 m pegado a ella. |
| 2b | Con tramos en zigzag apilados, Lía habría caído sobre el tramo de abajo y no al suelo | La Escala pasa a ser **una sola diagonal** de 43° a 90° por la pared norte | 5 tramos de 40,7 m (94 peldaños de 0,25 × 0,433 m, 30°) y 4 descansos de 4,8 m. 244 m por su eje. Desde El Ojo se lee como una línea que sube de la derecha a la Puerta. |
| 3 | El hueco del último escalón se saltaba | Hueco largo y Borde más alto | Hueco de 11,3 m (el mejor salto llega a 7,5 m). Borde a +2,5 m (salto y escalón suman 1,8 m). Repisa a −4 m. Tras forjar, 26 peldaños desde la repisa hasta el Borde. |
| 4 | Sin recuperación de caídas | `RegresoDeCeniza`, propio de El Rescoldo (15.4) | Límite de caída a −20 m. Rescate al caer más de 16 m. Vuelta a la última piedra o al último peldaño firme. |
| 5 | El Pie no estaba bajo el escalón roto | El Pie se coloca donde cayó Lía | Escalón roto en (146, 248, 245); Pie en (141, 239, 0) y restos a 1,6 m en planta. Nada debajo entre ambos. |
| 6 | Vueltas de más de 1 km | Toboganes y ascenso desde el Pie | Obsidiana → Pie en menos de 1 min (antes 2,9 min corriendo). Fuelles → Pie en 31 s. Pie → Vado guiado. |
| 7 | Cifra del Borde de la Herida | Corregida | 494 m, 71 s corriendo. |
| 8 | Caminos estrechos | 4,8 m de referencia; puentes, 6 m | Ninguna excepción por ahora. |
| 9 | Las miradas de A2 dependían de la cámara | Cámara temporal a la altura de los ojos (1,55 m) | La cámara habitual no se toca. |
| 10 | Lugares apartados de la pared | Calculados con `en_pared()` | Celda de Lía a 6 m. Cornisa y Senda de la Brecha a 4 m en todo su recorrido. Celdas y Fuelles, sobre terrazas talladas de 24 y 18 m. |
| 11 | «Saltos de hasta 3,5 m» | Reglas de borde a borde | Ningún salto obligatorio pasa de 2,9 m subiendo. |
| — | El Trozo del Escalón estaba en (60, 60), dentro de la Herida, cuando Lía cayó en la pared norte | Se traslada a esa pared | Saliente a 6 m sobre el Pie. 7 repisas con huecos de 1,9 m. |
| — | Las repisas de la Brecha estaban a otra altura que su senda | Colocadas a la altura de la senda | Tres saltos de 2,4 m con +0,84 m. Margen de 1,37 m. |

**Integración visual de la Gran Escala:**
- Va encajada en **una roza continua** tallada en la pared, con ménsulas de hierro cada pocos metros. Donde faltan escalones sigue viéndose la roza, así que el recorrido completo hasta la Puerta se lee desde cualquier punto, incluso con la Escala rota.
- **Pretil** de hierro del lado del vacío.
- Los descansos llevan una ménsula más grande, que marca el ritmo de la subida.
- **Escalón roto, a 245 m, cerca del final del tramo 2:** emite un rojo tenue. Por encima solo quedan las ménsulas y algún peldaño suelto hasta que se forjen las cadenas.

**Conexiones nuevas, comprobadas entre sí** (grafo de `validar_rescoldo.py`):
- En los siete estados de la partida el siguiente objetivo es alcanzable.
- Antes de encender la Fragua no se llega ni al Vado ni al Rellano.
- El Borde no se abre hasta forjar la correa.
- Desde cualquier lugar alcanzado se puede volver al Ojo: los toboganes solo bajan, pero las dos corrientes suben y bajan.
- Lo opcional (Brecha, Jardín, Chimenea, Trozo, Fermín) sigue al alcance en todos los estados posteriores a cuando se abre.

### 15.4 Recuperación tras caídas: `RegresoDeCeniza`

Es un sistema nuevo en `HuellasDeLuz.Rescoldo`. **No usa, no hereda y no modifica `RegresoDeMarea`**, que es de la Bahía y depende de su marea de nubes. Solo toma la idea de recordar huellas.

**Huellas seguras:**
- Cada 1,2 s, si la protagonista está en el suelo, sin resbalar, sobre suelo llano (normal > 0,8) y fuera de una costra, guarda su posición en un anillo de 8 huellas.
- **Sobre una pieza que se mueve** (piedras que respiran), la huella guarda la pieza y la posición relativa a ella, no la posición del mundo. Al volver aparece encima de la piedra, esté donde esté en su respiración.
- No se guardan huellas en el aire, en columnas de corriente ni durante viajes guiados.

**Qué la devuelve:**

| Situación | Destino |
|---|---|
| Caída libre de más de 16 m (desde la Escala, el Vado, un puente o una cornisa) | Se la recoge en el aire, antes de tocar el fondo, y vuelve a la última huella. Así, caer del Vado nunca obliga a repetirlo entero. |
| Herida: por debajo de −20 m | Última huella |
| Resbalar más de 1,8 s por una ladera sin salida | Última huella |
| Romper una costra del Llano | Tras 0,6 s, última huella sobre la senda barrida. Como el hueco mide 1 m, también puede salir saltando, si quiere. |

**Si no hay huellas válidas:** usa el último punto de control. En el Vado hay tres (130, 161,7 y 189,5 m) y en la Escala dos (247 y 317,5 m).

**Cómo se ve:**
- Un fundido corto a color ceniza y brasa.
- La protagonista aparece mirando hacia donde iba.

**Lo que no cuenta como caída:** bajar a la repisa de A6 (4 m), los descensos dentro de un tobogán y las columnas. Ninguno llega a 16 m de caída libre.

**Pruebas previstas en `RescoldoAutotest`:**
- caer de cada tramo del Vado;
- caer de la Escala por encima y por debajo del escalón roto;
- caer a la Herida desde los dos puentes;
- romper una costra;
- caer de una piedra que respira en sus dos fases.

En cada caso se comprobará que vuelve a la piedra o al peldaño anterior y no al principio.

### 15.5 Nota para El Ojo

**Ángulos desde El Ojo (40, −235), con los ojos a 1,55 m:**

| Elemento | Distancia | Ángulo sobre el horizonte |
|---|---|---|
| Boca de la chimenea | 247 m | 40,2° |
| Puerta del Alba | 555 m | 29,8° |
| Borde norte | 558 m | 30,5° |
| Escalón roto | 495 m | 26,2° |
| Rellano | 463 m | 23,2° |

**Encuadre:** la cámara de juego llega a unos 38°, así que la boca de la chimenea queda justo fuera. La vista de llegada se compone con una cámara de llegada propia, en contrapicado, y la cámara de juego no se toca.

### 15.6 Pendiente

1. **Probar en partida.** Ningún salto, caída ni recorrido se ha medido todavía en el juego. Cuando exista cada zona, `RescoldoAutotest` medirá sus saltos con el controlador real, igual que en la Bahía.
2. **Cámara en la Cornisa y la Escala:** la `Deoccluder` contra la pared, con 4,8 m de ancho. Se verificará en partida al construir esas zonas.
3. **Detalle interior de la Cantera** (de 100 a 150 m) y de las Celdas (ascensores de A1). Se diseñará al construir esas zonas, con las mismas reglas.
4. **Rendimiento en la gráfica integrada:** ceniza en partículas y obsidiana reflectante, medidos ya en El Ojo y después en cada zona.


## 16. Estado de construcción — interfaz y arquitectura local (2026-11-18)

La usuaria aprobó la propuesta visual del 2026-11-16 y autorizó implementar primero la interfaz y los sistemas locales, sin acertijos. Se incorporaron HUD discreto, objetivos temporales, interacción contextual, conversación del Guardián, Cuaderno de descubrimientos y pausa propios de Rescoldo. Se prepararon banderas y valores intermedios persistentes, restauración de transformaciones y `RegresoDeCeniza` independiente.

La escena existente se conservó, con el radio provisional de 70 m. No se modificaron Bahía, sistemas compartidos, prefabs de origen, modelos, materiales ni cámaras. No se ejecutó el constructor completo. La dependencia heredada del prefab respecto de `AnimacionProtagonista` se deja intacta.

Implementación, archivos, controles, formato de estado y pruebas reales: [Interfaz y arquitectura, 2026-11-18](Mundo2/INTERFAZ_Y_ARQUITECTURA_2026-11-18.md). La validación final se ejecutó en Play Mode, también en un proceso nuevo para comprobar la continuidad. No equivale a una build completa ni al recorrido del mundo diseñado.

**Sigue pendiente:** A0–A6, la Llamada, los actores móviles, la transformación global de la Fragua, las rutas y recuperación específicas de cada acertijo y la transición entre mundos. Las tablas de compatibilidad de §15 se mantienen como diseño/simulación; los casos físicos comprobados en esta etapa se detallan en el informe, sin dar por verificado el Vado o la Escala.


### 16.1 Orientación actualizada (2026-11-23)

Por indicación de la usuaria, el objetivo pendiente queda visible durante la exploración. Se añade Q propia de Rescoldo, con estela por suelo transitable y destino según el progreso, y M para abrir un mapa que distingue El Ojo disponible de las zonas lejanas aún inaccesibles. La señal lleva primero al Guardián y después a un punto de observación cercano; no dirige al jugador hacia rutas o acertijos todavía sin implementar.

El reconocimiento de la vista se registra como descubrimiento local. No modifica la historia, las mecánicas A0–A6 ni las medidas del mapa. Implementación y prueba real en [el informe mantenido de interfaz](Mundo2/INTERFAZ_Y_ARQUITECTURA_2026-11-18.md#orientación-y-lectura-del-mapa--2026-11-23).
