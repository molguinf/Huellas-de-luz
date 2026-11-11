# Mundo 2 — Propuesta de diseño: El Rescoldo

**Estado:** propuesta para revisión. No se ha construido nada, no se ha modificado la Bahía y no hay commits.
**Planos:** [plano desde arriba](Mundo2/plano_rescoldo.png) y [corte sur-norte](Mundo2/corte_rescoldo.png), generados por `Tools/Diseno/plano_rescoldo.py`. Las coordenadas de este documento son las del plano.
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

Propongo corregirlo todo junto cuando apruebes el texto.

**Otra contradicción, ya conocida y que no toco sin permiso:** el GDD sigue diciendo que el protagonista es un hombre, y el juego ya tiene una protagonista. Si quieres, lo corrijo en la misma pasada.

**No modifico el GDD todavía.** Solo propongo el texto.

---

## 2. Concepto narrativo y visual

### Dónde estamos

El primer mundo era **el primer escalón**: la Bahía, fría y quieta, donde las almas no saben dejar ir a quien se marchó. La Escalera de luz sube desde el Umbral y **atraviesa el suelo del nivel siguiente**: la protagonista sale de la luz por un agujero redondo en medio de un llano de ceniza. Los niveles están apilados, y el suelo de este es el techo de la Bahía.

### El Rescoldo

Es una caldera inmensa: un cráter apagado de unos 620 m de ancho, con paredes de 250 a 330 m. Por dentro, la pared norte es la más alta, y en su borde se ve la única luz pálida del cielo. Esa luz es la salida.

En el centro, sobre una columna de basalto rodeada por una grieta de brasas, se alza **la Fragua Mayor**, con una chimenea de 120 m. En la pared norte sube **la Gran Escala**, una escalera de hierro forjado que zigzaguea hasta el borde y está rota a media altura. Ambas se ven desde el primer segundo.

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

**Este es el punto más delicado de la propuesta y necesita tu aprobación** (sección 13).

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

Esta revelación también requiere tu aprobación, porque amplía la historia del Guardián.

### Identidad visual en una frase

Si la Bahía es **hora azul sobre nubes**, el Rescoldo es **crepúsculo de brasas bajo ceniza**: el primer mundo con luz cálida, pero todavía áspera y escondida.

---

## 3. Plano general

![Plano desde arriba](Mundo2/plano_rescoldo.png)

![Corte sur-norte](Mundo2/corte_rescoldo.png)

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
| Vado de Pómez | De 90 a 200 m de altura en ~200 m de recorrido | — |
| Gran Escala | De 200 a 320 m, 5 tramos de ~45 m | — |

La huella es parecida a la de la Bahía (850 × 650 m), pero el mundo es más vertical.

---

## 4. Zonas, función y conexiones

Cada zona tiene una sola función y un hito propio.

| # | Zona | Coordenada | Altura | Función | Conecta con |
|---|---|---|---|---|---|
| 1 | **El Ojo** | (40, −235) | 0 m | Llegada, Guardián, primera vista | Llano |
| 2 | **Llano de los Sentados** | (−30, −170) | 0–6 m | Peligro enseñado; Amparo; los Sentados | Ojo, Celdas, Pie de la Escala*, Brecha* |
| 3 | **Las Celdas** | (−275, −40) | 6–80 m | Lía y el acertijo 1; aldea vertical | Llano, Puente de Escoria, Cornisa del Viento, Senda de la Brecha* |
| 4 | **La Fragua Mayor** | (0, 0) | 90 m (chimenea 210) | Centro del mundo y de la historia; Bastián | Celdas (oeste), Obsidiana (este), Vado (norte, tras encenderla) |
| 5 | **Cantera de Obsidiana** | (270, 30) | 90–150 m | Vera y el acertijo 2; el fuego | Fragua por el Puente de la Veta; Jardín de Vidrio* |
| 6 | **Los Fuelles** | (−190, 215) | ~145 m | Damián y el acertijo 3; el aire | Celdas por la Cornisa del Viento |
| 7 | **El Pie de la Escala** | (150, 240) | 0 m | Restos del escalón; acertijo 4 | Llano, por el borde de la Herida |
| 8 | **Vado de Pómez** | (0, 45 → 240) | 90 → 200 m | Reto de plataformas en la corriente; acertijo 5 | Fragua y Rellano de la Escala |
| 9 | **Gran Escala** | (−70…60, 250–312) | 200 → 320 m | Ascenso final; acertijo 6 | Vado y Borde |
| 10 | **El Borde – Puerta del Alba** | (0, 318) | 320 m | Guardián y salida | Siguiente mundo |

\* Zona opcional o camino opcional.

### Caminos

| Camino | Recorrido | Ancho | Notas |
|---|---|---|---|
| **Senda de Amparo** | Ojo → Llano → pie de las Celdas | 3 m | Ceniza barrida. Fuera de ella, costra que cede. |
| **Ascensores y escaleras de las Celdas** | 6 → 40 → 60 → 80 m | — | Acertijo 1 |
| **Puente de Escoria** | Celdas (z 60) → Fragua (z 90), ~210 m | 4 m | Pendiente suave; arco de escoria negra sobre la Herida |
| **Puente de la Veta** | Fragua (z 90) → Obsidiana (z 100), ~210 m | 4 m | Lleva tallado un surco por el que correrá la veta de brasas |
| **Cornisa del Viento** | Celda de Lía (z 80) → Fuelles (z 145), ~260 m | 2,5–3 m | Repisa por la pared oeste y norte, con tramos de escalones tallados. Los ductos de los Fuelles bajan junto a ella. |
| **Borde de la Herida** | Llano → Pie de la Escala, ~350 m | — | Rodea la grieta por el este. Camino largo y seguro. |
| **Vado de Pómez** | Fragua → Rellano de la Escala | — | Solo existe tras encender la Fragua |
| **Gran Escala** | Rellano (z 200) → Borde (z 320) | 3 m | Zigzag de 5 tramos |

### Rutas alternativas y atajos

- **Llano → Pie de la Escala:** siempre se puede ir andando. Desde el principio dejo que el jugador se acerque a la Escala y vea el escalón roto, inalcanzable, a 245 m de altura.
- **Atajo de vuelta:** tras el acertijo 3, un tobogán de ceniza baja de los Fuelles al Llano (unos 40 s), reutilizando el deslizamiento del puerto.
- **Atajo de subida:** tras el acertijo 1, los ascensores de las Celdas quedan funcionando para siempre.
- **Orden libre:** las ramas de la Obsidiana y los Fuelles se pueden hacer en cualquier orden.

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
El Pie de la Escala ─ los tres juntos ─ [A4 La noche de la caída] ─ la verdad
  │
LA FRAGUA SE ENCIENDE ── cambio de todo el mundo (sección 7)
  │
Ascenso en la corriente (momento guiado, como el descenso del puerto, pero hacia arriba)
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
| **El Guardián** | El Ojo (52, −228, 0) mirando al agujero de luz. El Borde (14, 322, 320), junto a la Puerta. | Recibe y despide | Su farol, que fue su cadena | La que ya existe |
| **Amparo** | Senda del Llano (10, −195, 1); después recorre el Llano barriendo | Guía y orientación, como Sereno y Tadeo. Ya soltó su cadena y se queda por elección para barrer el camino de quien llega. | Nada | Anciana con escoba de ramas de ceniza; sin cadena |
| **Lía** | Celda alta (−282, 22, 80); después, Pie de la Escala | La que cayó | La cadena de su madre: no supo cuidarla al final | Joven, con la cadena enrollada a los brazos como un abrazo |
| **Bastián** | Fragua Mayor (−8, −8, 90) | El herrero | Haber «forjado mal» | Ancho, delantal de cuero, martillo que nunca suelta |
| **Damián** | Los Fuelles (−205, 222, 145) | El de los fuelles | Haberle gritado a Lía; lo tapa culpando a Bastián | Grandes guantes, hombros cargados, voz alta |
| **Vera** | Cantera de Obsidiana (285, 45, 115) | La que no se mira | Decidió por su padre cuando él ya no podía decidir | Velo de ceniza sobre la cara; cadena fina como un collar |
| **Ciro*** | Jardín de Vidrio (300, 85, 105) | Soplador de vidrio; contraste tranquilo | Nada: hace flores de vidrio para nadie | Caña de soplar, bolsa de vidrios |
| **Fermín*** | Llano (−90, −150, 2), entre los Sentados | El Sentado que habla si te sientas con él | Cree que no merece levantarse | Sentado, cubierto de ceniza hasta los hombros |
| **Los Sentados** | Llano, unas 40 figuras | Fondo vivo: se levantan cuando se enciende la Fragua | — | Figuras sentadas con la cadena en el regazo |

\* Opcional.

**Vera y la protagonista:** la historia de Vera es la más cercana a la de la protagonista sin nombrar a la perrita. Una decisión tomada por amor por alguien que ya no podía decidir.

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
   - Se detecta por posición, en una esfera de 1,5 m, y por la dirección de la cámara (menos de 12°).
   - Las tres imágenes son lo que el padre veía desde su silla:
     1. Vera de niña.
     2. Vera cuidándolo.
     3. Vera durmiendo a su lado la última noche.
8. **Qué cambia:**
   - Las paredes se limpian y la cantera se llena de reflejos del cálido resplandor de la Herida.
   - Vera se quita el velo, desentierra la veta ella misma y da su cadena.
   - **La veta de brasas** corre por el surco del Puente de la Veta hasta la Fragua: una línea viva que cruza media caldera y se ve desde todas partes, como las cascadas de la Bahía.
   - Se abre el Jardín de Vidrio.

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
   - Se abre el tobogán de vuelta al Llano.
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

   | Tramo | Cómo se recorre | Gana |
   |---|---|---|
   | **Ascenso guiado** | Desde el tejado de la Fragua, una columna de chispas eleva a la protagonista. Es el momento bello del mundo, el reflejo del descenso al puerto, y reutiliza ese sistema. | De 90 a 120 m |
   | 1 | Piedras quietas, saltos de 2 a 3 m, subidas de hasta 0,8 m. Tutorial. | — |
   | 2 | Piedras que suben y bajan 1 m con la respiración de la caldera. Su cima es siempre estable y la respiración avisa con un brillo. | — |
   | 3 | Dos columnas de corriente que elevan unos 25 m. Se entra a pie, y basta con mantenerse en las chispas. | — |
   | 4 | Piedras pequeñas, saltos de hasta 3,5 m (la distancia máxima corriendo es unos 4 m), y llegada al Rellano. | Hasta 200 m |

6. **Caídas:**
   - Se cae sobre piedras más bajas o en la columna de corriente, que te sube de nuevo.
   - Si se cae a la Herida, se reaparece en el último checkpoint: el del tejado de la Fragua o el de mitad del Vado.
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
   - Si intenta saltar el hueco, aparece un escalón provisional de luz. Al pisarlo con la correa en la mano, cruje y se deshace.
   - Cae a una repisa segura, 4 m más abajo, junto a un **yunque pequeño**. Es el del Guardián, traído hasta aquí: sin castigo y sin perder el camino.
   - En el yunque se ofrece una única acción: **«Dejar la correa»**.
6. **Pistas:**
   - Es la misma escena que el eco de A4.
   - La frase de Bastián: *«La escalera no sostiene lo que no se suelta.»*
   - El yunque tiene su marca, un farol.
7. **Qué cambia:**
   - La correa se funde en un escalón que lleva grabada **la constelación de la huella**.
   - La Puerta del Alba se abre y una luz pálida y cálida baja por la caldera.
   - En el Llano florecen **flores de brasa** de color ámbar.
8. **Conexión:** el Guardián espera en el Borde.

**Interacción:** pulsación simple con E. No requiere mantener pulsado, porque es una decisión y no un esfuerzo.

---

## 8. Secretos, opcionales y recompensas de exploración

| # | Secreto | Dónde | Cómo se llega | Recompensa |
|---|---|---|---|---|
| S1 | **La Brecha** | Muesca de la pared sur (−60, −300, ~120) | Tras A1, una repisa desde lo alto de las Celdas (Senda de la Brecha, con saltos sencillos). Se ve la entrada desde el Llano, pero no el camino. | Por la muesca se ve, muy abajo entre nubes, **la Bahía con el faro encendido**. Hay un banco. Es lo que ha conseguido el jugador visto desde arriba. |
| S2 | **Boca de la Chimenea** | Cima de la chimenea (25, 18, 210) | Tras encender la Fragua, una columna de corriente secundaria en el tramo 3 del Vado sube hasta la chimenea | El **yunque viejo con la marca del farol** y una hoja del Registro. Anticipa la revelación del Guardián. |
| S3 | **Jardín de Vidrio** | Fondo de la Obsidiana (305, 95, 105) | Tras A2 | Ciro. Si le llevas un **trozo del escalón roto** (S5), hace una flor de vidrio para Lía y cambia su despedida, como la carta de Eloy. |
| S4 | **Registro de la Fragua** | Seis hojas: Celdas, Fragua, Obsidiana, Fuelles, Chimenea, Pie de la Escala | Exploración | El cuaderno de Bastián. Cada hoja anota un escalón y lo que su alma dejó en él. Las hojas son la voz del mundo, como las páginas de Ilen. |
| S5 | **Trozo del Escalón Roto** | Borde de la Herida, en un saliente, al noreste de la Fragua (60, 60, ~20) | Bajada con saltos desde el Puente de la Veta | Para Ciro (S3) |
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
| `PiedraPomez`, `ColumnaDeCorriente` | A5 | `DescensoDelViento`, para el ascenso guiado |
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

**Fuente de verdad del mapa:** `Tools/Blender/Rescoldo/rescoldo_mapa.py`, con sitios, caminos, plazas, piedras y escalones. Genera `RescoldoMapa.g.cs`, igual que `bahia_mapa.py`. Las coordenadas de este documento son el primer borrador de ese archivo.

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
│   │   ├── Z8_Vado         (Piedras, Columnas)
│   │   ├── Z9_Escala       (Tramos, Escalones_Forjables, Hueco_Final)
│   │   └── Z10_Borde       (Puerta_Alba)
│   ├── Puentes             (Escoria, Veta, Cornisa)
│   └── Secretos            (Brecha, Boca_Chimenea, Hojas_Registro, Trozo_Escalon)
├── Almas                   (Guardian_Llegada, Guardian_Borde, Amparo, Lia, Bastian, Damian, Vera, Ciro, Fermin)
├── Acertijos               (A1 … A6, cada uno con sus piezas y su bandera)
├── Transformaciones        (una por fila de la tabla de la sección 9)
├── Checkpoints             (CP_Ojo, CP_Celdas, CP_Fragua, CP_Obsidiana, CP_Fuelles, CP_Vado_Techo, CP_Vado_Medio, CP_Rellano, CP_Escala)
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

## 14. Decisiones que necesito de ti

1. **Tema y nombre:** ¿te convence la culpa como tema de este mundo y «El Rescoldo» como nombre?
2. **La correa:** que la carga de la protagonista sea la correa vacía y que la forje en el último escalón. Es el punto más emotivo y el más delicado.
3. **El Guardián:** ¿apruebas revelar aquí que su farol fue su cadena y que por eso no sube?
4. **Vera:** su historia roza de cerca una decisión de final de vida. ¿La quieres así, o más suave?
5. **La Brecha:** ¿quieres que desde aquí se vea la Bahía con el faro encendido?
6. **GDD:** ¿aplico las correcciones de la sección 1, incluida la de la protagonista?

Cuando apruebes, el primer paso sería el mismo que en la Bahía: **una sola vista antes que todo**. El Ojo al llegar, con la caldera, la chimenea y la Escala, para juzgar si da ganas de quedarse mirando antes de construir el resto.
