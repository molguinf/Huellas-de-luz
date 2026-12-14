# Mundo 1 — Propuesta de rediseño: La Bahía del Faro

**Estado:** aprobado. La Orilla y su atmósfera están aprobadas (6 de noviembre de 2026) y el mundo completo está en construcción.
**Sustituye a:** `Docs/MUNDO_1_DISENO.md`, que se conserva como historia del diseño anterior.
**Ver también:** la sección 15, que concreta la geografía real y afina los acertijos.

---

## 1. Qué entendí

**Lo que pediste:** un primer mundo que provoque asombro y que parezca diseñado con intención. Sin animales, con almas humanas, acertijos que nazcan del lugar, orientación fiable y una señal a petición. Con más contenido real y un nivel visual a la altura de la protagonista y la perrita.

**Lo que supongo yo** (corrígelo si no es así):

- El faro y las tres formas de amar a quien ya no está (esperar, volver, partir) se pueden conservar, porque el problema era cómo se presentaban, no la idea. Solo cambian quienes las encarnan.
- Este mundo sigue siendo un plano bajo: bello pero frío. Los rosas, los dorados plenos y los árboles en flor del tablero se reservan para los mundos altos.
- La perrita no aparece aquí, pero su rastro sí puede: el medallón y la constelación de la huella.

**Cómo lo medimos:** la primera vista debe hacer que alguien se detenga a mirar, cualquier jugador debe poder decir por qué existe cada acertijo, y nadie debe perderse más de un minuto con la señal disponible.

---

## 2. Diagnóstico del mundo actual

Revisé el código que construye la escena, el guion y los sistemas. **No lo jugué ni abrí la escena en Unity**, así que las sensaciones de juego las tomo de lo que tú me contaste.

| Problema | Causa encontrada |
|---|---|
| Las luces llevan en dirección contraria | Las tres luces del inicio van hacia el noroeste, al Guardián (`Mundo1Builder.Regions.cs`, línea 212), y la salida está al norte. Después del Guardián ninguna luz lleva a la salida. La constelación, que el juego presenta como lo primero que se ve, queda al sur, a espaldas del camino. |
| Parece un conjunto de islas | Las zonas son discos separados unidos por puentes, sin relación de terreno entre sí. |
| Es corto | Casi todo el contenido es «ve, toca tres cosas, vuelve». |
| Acertijos genéricos | Tres cristales, tres campanas y tres huellas son la misma mecánica con otra apariencia. |
| Objetos sin sentido | El Reloj de la noche solo muestra un texto: no hace nada en el mundo. |
| No se parece al tablero | La regla actual prohíbe la piedra y la tierra y pide nácar y turquesa. Tu tablero muestra piedra antigua azul grisácea, musgo, nubes enormes y luz difusa: es otro lenguaje. |
| Fallo de lógica | «Se apagó cuando murió su farera», pero aquí todos están muertos ya. |
| Animales | Tizón, Alba, Noa, Bruma y Musgo son animales. Contradice la progresión de los mundos. |

---

## 3. La idea central

**Un mundo que no son islas: una sola bahía inmensa de nubes, rodeada de acantilados, con forma de herradura.**

La protagonista despierta en una punta de la herradura. **En la punta opuesta, al otro lado del mar de nubes, se ve el faro apagado desde el primer segundo.** Todo el juego consiste en rodear la bahía subiendo hasta llegar a él.

Esta forma resuelve varios problemas a la vez:

- **Orientación:** el destino casi siempre está a la vista.
- **Inmensidad:** se ve la distancia real que falta por recorrer.
- **Progreso:** al mirar atrás se ve lo recorrido, cada vez más abajo y más lejos.
- **Transformación:** lo que restauras se ve desde el otro lado de la bahía.
- **Coherencia:** todos los lugares comparten un mismo terreno, una misma agua y una misma historia.

**Historia del lugar.** Las almas llegan a esta orilla como a la orilla de un mar. Antes, el faro las guiaba alrededor de la bahía hasta el umbral que sube a los planos altos, y a lo largo de ese camino creció una villa de peregrinos. Hoy está casi vacía.

**El giro.** Ilen, la farera, no murió: aquí nadie muere. **Ilen subió.** Terminó su camino y cruzó. Los tres que la querían no supieron dejarla ir, abandonaron cada uno su tarea y el faro se quedó sin nadie que lo encendiera. La luz no se apagó porque ella se fuera, sino porque ellos dejaron de vivir esperándola. Eso refleja justo lo que la protagonista debe aprender sobre su perrita.

**Reglas del universo, reveladas poco a poco:**

1. **Orilla:** esto no es el infierno. Es un nivel, y hay otros más arriba.
2. **Villa:** las almas no están castigadas. Se quedan por lo que no saben soltar.
3. **Galerías:** el mundo se sostiene con lo que las almas hacen unas por otras.
4. **Umbral:** subir no es olvidar. Y quienes amaron sin condiciones no pasan por aquí: empiezan arriba. Por eso aquí no hay animales. Es también el gancho para el siguiente mundo.

---

## 4. Mapa y recorrido

Es un esquema, no a escala. La altura sube de unos 0 m en la Orilla a unos 200 m en el Umbral.

```
                 3C  VILLA DE LAS VELAS  (centro del mundo, ~90 m)
             plaza del reloj · torre de Eloy · muelle hundido*
                 /            |               \
       3A JARDINES            |               3B CAMPANARIO
       DEL ACUEDUCTO          |               DE LOS VIENTOS
       (Alba, cascadas)       |               (Noa, peñascos rotos)
          ~120 m              |                  ~140 m
             |                | (marea baja)        |
             |          4  GALERÍAS DEL ECO          |
             |          (bajo el acantilado,         |
   2 PASO DE LOS        ascua de Ilen, cueva de Bruma*)
   CAMINANTES                 |                      |
      ~30 m                   v                      |
        |             5  CABO DEL FARO  <  -  -  -  -+  (vista, no camino)
        |              ascenso y rito, ~160 m
   1 LA ORILLA                |
   (inicio, ~0 m)             v
        .             6  EL UMBRAL (~200 m)
        .             Guardián · Escalera de luz
        .                     |
         ~ ~ ~ MAR DE NUBES ~ ~ ~        Roca Errante* (Musgo, deriva por la bahía)
                                         Siguiente mundo, entrevisto arriba

   * Opcional. La Orilla y el Faro están frente a frente a unos 700 m a través del mar de nubes.
```

**Recorrido principal:** Orilla → Paso → Villa → (Jardines y Campanario, en el orden que quieras) → reloj y marea → Galerías → Cabo del Faro → Umbral.

**La cadena lógica, para que nada sea arbitrario:**

- El reloj de la Villa funciona con **agua** (Jardines) y da las horas con **campanas** (Campanario). Por eso esas dos zonas son necesarias.
- Con el reloj en marcha vuelve la **marea de nubes**. La marea baja descubre la entrada a las Galerías.
- Las Galerías cruzan bajo la roca hasta el Cabo. Allí llevas el **ascua de Ilen**, que enciende el rito final.

---

## 5. Personajes

Todos son almas humanas con el mismo lenguaje que la protagonista: rostro oscuro y sencillo, ojos de luz, telas suaves. Se distinguen por la silueta y por lo que llevan en las manos.

| Alma | Papel | Lo que no sabe soltar | Silueta |
|---|---|---|---|
| **El Guardián** | Recibe a la protagonista y la espera arriba | Lleva siglos viendo marcharse a todos | Figura alta con cabeza de farol (ya existe) |
| **Tadeo**, caminante | Primer encuentro; enseña a mirar | Nada: está de paso y su calma es el contraste | Bastón y hatillo |
| **Eloy**, relojero, hermano de Ilen | **Quien espera** | Detuvo el reloj en la hora en que ella se fue | Encorvado, llave grande a la espalda |
| **Alba**, jardinera | **Quien vuelve** | Riega a mano un árbol muerto, cada día, por el camino por donde iba con su hermana Rocío | Cántaro en la cadera |
| **Noa**, campanera y aprendiz de Ilen | **Quien parte** | Quiere subir, pero siente que irse es traicionar | Delgada, cuerda enrollada al brazo |
| **Sereno**, vigía de la Villa | Da orientación y advierte | Sigue haciendo su ronda de noche, aunque ya no queda nadie | Farol apagado |
| **Bruma** (opcional) | Se esconde en las Galerías | Creyó que si no se movía no le dolería | Pequeña, encogida |
| **Musgo** (opcional) | Anciana en la Roca Errante | Nada: acompaña | Sentada, rodeada de objetos ajenos |
| **Ilen** (ausente) | Solo aparece en ecos y páginas | — | Figura de luz con un ascua |

Los **ecos** son figuras translúcidas que repiten un instante del pasado, como un gesto o un paseo. Muestran pistas sin palabras y son la forma principal en que las almas orientan. Los ecos no se recogen: cada uno enseña algo que sirve en ese lugar.

Los textos del guion actual que funcionan se reaprovechan: se cambian los nombres y se adaptan a personas. Las páginas de la farera se reescriben.

---

## 6. Las zonas

Cada una aporta algo nuevo. Las referencias entre comillas son las viñetas de tu tablero.

### 1. La Orilla — introducción
- **Momento clave:** la protagonista despierta en una playa de arena pálida junto a barcas varadas, con un mar de nubes delante. Al alzar la vista, el faro apagado se recorta enorme en la distancia, y sobre él, la constelación de la huella.
- **Aporta:** movimiento y primera sensación de escala. El Guardián la recibe en una conversación corta: no es el infierno, hay más arriba, sube.
- **Vestigios:** decenas de barcas vacías y un sendero gastado por muchos pies, que cuentan sin palabras que por aquí pasó mucha gente.
- **Arte («Atmósfera y niebla»):** azul profundo, lavanda, siluetas enormes en capas.

### 2. Paso de los Caminantes — aprender a observar
- **Momento clave:** un sendero excavado en el acantilado, con la bahía abriéndose al lado.
- **Aporta:** Tadeo y el primer eco. Acertijo 1.
- **Arte («Ruinas antiguas»):** arcos de piedra azul grisácea rotos, musgo apagado, escaleras talladas.

### 3C. Villa de las Velas — el corazón del mundo
- **Momento clave:** se cruza un gran arco y la villa aparece escalonada en la ladera, con la torre del reloj en lo alto. Desde el mirador se ven por primera vez la Orilla, ya pequeña, y el faro, más cerca.
- **Aporta:** Eloy y Sereno, el centro de la historia y el Reloj. Ahora tiene sentido: **es la máquina que mueve la marea de nubes.** Acertijo 4.
- **Arte («Arquitectura»):** óculos, arcos, velas apagadas en cada ventana que se encienden según avanzas.

### 3A. Jardines del Acueducto — restaurar
- **Momento clave:** un acueducto gigante y seco atraviesa un valle colgado. Al resolver el acertijo, el agua vuelve y **las cascadas caen de golpe al mar de nubes**. Se ve desde media bahía.
- **Aporta:** Alba y acertijo 2.
- **Arte («Caminos suspendidos», «Camino de las almas»):** el mayor cambio del mundo. Hierba y flores blancas y azules, pero sin rosas: esa flor es de los planos altos.

### 3B. Campanario de los Vientos — el único lugar flotante
- **Momento clave:** el barrio alto de la Villa se desprendió del acantilado y flota en trozos. Las islas flotantes existen aquí, con una razón: este barrio se rompió, y solo aquí.
- **Aporta:** Noa, el mayor reto de plataformas y acertijo 3.
- **Arte («Islas flotantes»):** el lugar más alto y abierto, con viento audible y telas al aire.

### 4. Galerías del Eco — la revelación
- **Momento clave:** oscuridad casi total y, al final, una **columna de luz dorada** que cae por una grieta. Es la primera vez que este mundo muestra tanto oro.
- **Aporta:** la verdad sobre Ilen, en relieves que solo se ven con el ascua. Acertijo 5.
- **Arte («Cuevas misteriosas»):** el momento más oscuro, justo antes del ascenso final.

### 5. Cabo del Faro — el clímax
- **Momento clave:** ascenso por la rampa exterior con toda la bahía a los pies, y arriba, los lugares que has restaurado se ven desde la terraza.
- **Aporta:** acertijo 6, y las tres almas acuden al encenderse la luz.
- **Arte («Inspiración general»):** silueta en lo alto del acantilado.

### 6. El Umbral — cierre
- **Momento clave:** la onda de restauración recorre toda la bahía mientras subes la Escalera de luz.
- **Aporta:** el verdadero encuentro con el Guardián, que explica lo que hasta ahora solo intuías. Arriba se entrevé un plano más luminoso y queda la pregunta abierta: *¿quién espera allí?*
- **Arte («Santuario celestial»):** una promesa vista de lejos, sin entrar.

### Lugares opcionales
- **Muelle hundido (marea baja):** la carta que Ilen dejó a Eloy y que él nunca fue a buscar. Cambia su despedida.
- **Roca Errante:** Musgo pasa junto a distintos acantilados según tu progreso. Si te sientas con ella, te cuenta quién fue Ilen antes del faro.
- **Cueva de Bruma:** ramal de las Galerías. Si la acompañas a la luz, aparece en la despedida final.
- **Seis páginas de Ilen:** en miradores y secretos, nunca como recoger por recoger.
- ~~**Bancos del caminante**~~ (retirados el 2026-11-27, ver sección 16): los miradores siguen; se contempla de pie.

---

## 7. Los acertijos

Seis mecánicas distintas, y ninguna se repite.

### Acertijo 1 — El paso en la niebla (Paso de los Caminantes) · *Observar*
1. **Qué ocurrió:** los peregrinos cruzaban una marisma de niebla por piedras que solo conocían los guías.
2. **Por qué existe:** es el camino real, y la niebla lo tapa desde que no hay faro.
3. **Alma:** Tadeo, que se sienta a mirar. *«No corras. Quien pasó antes ya te lo está enseñando.»*
4. **Qué debe comprender:** que el pasado sigue visible si miras.
5. **Qué observar:** un eco de una fila de peregrinos cruza zigzagueando.
6. **Pistas:** el eco se repite; las piedras firmes tienen musgo y las falsas no.
7. **Qué cambia:** al cruzar, tus pisadas dejan el paso marcado para siempre con luz.
8. **Conexión:** lleva al gran arco de la Villa, y enseña qué son los ecos.

### Acertijo 2 — El agua de Alba (Jardines) · *Encauzar*
1. **Qué ocurrió:** el acueducto regaba los jardines y movía el reloj. Tres compuertas quedaron cerradas cuando Alba dejó de atenderlas.
2. **Por qué existe:** Alba lleva agua a mano a un árbol muerto porque no soporta abrir un jardín que su hermana no verá.
3. **Alma:** Alba. Hay que ganarse su permiso: caminas con ella una vez su ruta diaria, sin más.
4. **Qué debe comprender:** que el agua tiene que llegar a todos los sitios, no solo al árbol.
5. **Qué observar:** los canales tallados en el suelo; se ve hacia dónde lleva cada compuerta.
6. **Pistas:** eco de Alba y Rocío abriendo compuertas; el agua se ve correr y se oye.
7. **Qué cambia:** las cascadas, el jardín florece y el árbol de Rocío revive. Una rueda del reloj empieza a moverse en la Villa.
8. **Conexión:** es la mitad de lo que necesita el reloj. Alba dice que volver no la trae, pero tampoco la borra.

### Acertijo 3 — La canción de Noa (Campanario) · *Escuchar*
1. **Qué ocurrió:** cada hora sonaba una melodía para que las almas recién llegadas supieran hacia dónde caminar.
2. **Por qué existe:** las campanas se dispersaron con el barrio roto, y Noa no se atreve a tocar sin Ilen.
3. **Alma:** Noa tararea la melodía, incompleta.
4. **Qué debe comprender:** que la melodía está en el viento: cada campana da una nota y hay que tocarlas en orden.
5. **Qué observar y oír:** cuatro campanas en peñascos distintos, cada una con su tamaño; las vibraciones se ven.
6. **Pistas:** Noa repite el tarareo, y carillones de la Villa dan la melodía entera. **Accesible sin sonido:** cada nota se ve como una onda de tamaño distinto.
7. **Qué cambia:** vuelve el viento. Corrientes de aire llevan entre los peñascos y las telas se alzan.
8. **Conexión:** el reloj ya puede dar las horas. Noa puede marcharse, y verla partir es la recompensa.

### Acertijo 4 — La marea del reloj (Villa) · *Comprender un sistema*
El acertijo central y la idea más propia del mundo.

1. **Qué ocurrió:** el reloj movía la marea de nubes. Eloy lo detuvo en la hora en que Ilen cruzó, y la bahía se quedó inmóvil.
2. **Por qué existe:** el reloj es el corazón del mundo y su parada es el duelo de Eloy.
3. **Alma:** Eloy. Con agua y campanas el reloj ya podría moverse, pero él se niega. Su recuerdo se desbloquea con lo que traes de Alba y Noa.
4. **Qué debe comprender:** que cada hora de la noche sube o baja las nubes, y que dejar pasar el tiempo abre caminos.
5. **Qué observar:** el reloj tiene tres marcas (primera estrella, luna alta, lucero); las manchas de humedad en los muros marcan hasta dónde llega cada marea.
6. **Pistas:** Sereno comenta en su ronda *«con la luna alta el agua del cielo baja hasta el muelle»*. Los ecos del puerto muestran barcas a distintas alturas.
7. **Qué cambia:** **el mundo entero:** las nubes suben o bajan por toda la bahía, el cielo cambia de hora y aparecen o se ocultan caminos.
8. **Conexión:** la marea baja descubre la entrada a las Galerías. La alta lleva a una azotea opcional.

### Acertijo 5 — El ascua de Ilen (Galerías) · *Llevar algo con cuidado*
1. **Qué ocurrió:** Ilen dejó su última ascua guardada en la cueva antes de subir, para quien viniera después.
2. **Por qué existe:** el faro necesita fuego, y solo este sigue vivo.
3. **Alma:** Ilen, en ecos y relieves. Y Bruma, si la encuentras.
4. **Qué debe comprender:** el ascua solo ilumina cerca y se apaga con las corrientes de aire. Hay que leer el aire para elegir la ruta.
5. **Qué observar:** el polvo en suspensión muestra hacia dónde corre el aire.
6. **Pistas:** los relieves solo se ven con el ascua; cuentan la historia y marcan las salas protegidas.
7. **Qué cambia:** al llegar al final, el ascua enciende la grieta: la columna de luz dorada. Si se apaga, vuelve a su nicho sin castigo, y los puntos intermedios ya encendidos se conservan.
8. **Conexión:** sales al Cabo del Faro con el fuego, y con la verdad: Ilen no murió, subió.

### Acertijo 6 — El rito del faro (Terraza) · *Reunir todo lo aprendido*
Se conserva el acertijo actual, que era el mejor, pero ahora sí funciona, porque **los tres hogares se ven de verdad desde la terraza**, al otro lado de la bahía.

1. **Qué ocurrió:** cada noche, Ilen encendía tres luces, una por cada persona a la que quería.
2. **Por qué existe:** es la tarea que todos abandonaron.
3. **Almas:** las tres, a través de lo que te contaron.
4. **Qué debe comprender:** a quién corresponde cada luz, hacia dónde y a qué hora.
5. **Qué observar:** la torre, el campanario y el árbol en flor, a lo lejos; los glifos de los espejos.
6. **Pistas:** el Cuaderno, y errores que explican sin resolver: *«La luz de quien espera se pierde en la niebla.»*
7. **Qué cambia:** el faro se enciende, la onda recorre la bahía y las almas llegan.
8. **Conexión:** falta **la cuarta luz, que es tuya:** el espejo de la huella se dirige a la constelación, vista desde el primer segundo. Ahora está sobre el faro, delante del jugador y no a su espalda. Después aparece la Escalera de luz.

---

## 8. Orientación

### La Llamada (tecla Q)

Al pulsar **Q**, la protagonista lleva la mano al medallón, el medallón late con un sonido suave y **de sus pies parte una estela de estrellas doradas**. Las estrellas corren a ras de suelo por el camino real, unos 25 m, y se apagan en unos 4 segundos.

En este plano no hay huellas de animales. La huella del medallón sigue siendo solo un símbolo personal de la protagonista.

| Situación | Qué muestra |
|---|---|
| Hay un objetivo claro | Estela hacia él por el camino real, nunca en línea recta sobre el vacío |
| Dos objetivos en cualquier orden | Dos estelas que se separan |
| Objetivo muy lejos | Estela, más un destello breve en el horizonte sobre el destino |
| Dentro de un acertijo | No señala la solución: el medallón late más fuerte al apuntar la cámara hacia la pista no vista más cercana |
| Fuera del camino | Primero te devuelve al camino |
| Diálogo o escena | No se puede usar |

**Cómo evita confundir:**
- El camino se dibuja a mano, nodo a nodo. Cada estado del guion indica su destino: es la misma lógica que hoy decide el texto del objetivo.
- La Llamada se recarga en 6 segundos y no tiene coste.
- Una prueba automática recorrerá el camino en cada estado del guion para asegurar que ninguna estela lleva a un sitio sin salida.

### Reglas para todo el nivel
- **Dorado cálido = ruta u objetivo.** Azul frío = ambiente. Un elemento decorativo nunca usa dorado.
- Se elimina la frase «Sigue las luces». El objetivo habla de personas y lugares.
- Toda luz, estrella o pista debe superar una revisión: se anota adónde señala y se comprueba sobre el mapa.
- La Villa, el faro y la torre son los puntos de referencia fijos. Por eso **se retira el reordenamiento de rutas y muros** de este mundo: aunque era una idea interesante, hacía mentir a las pistas.

---

## 9. Dirección artística

Basada en tu tablero, en la guía de dirección artística y en las láminas de la protagonista.

**Qué estudié en el tablero:**
- **Composición:** tres o cuatro capas de profundidad, cada una más pálida; una gran silueta por imagen; mucho aire libre.
- **Forma:** piedra maciza de arcos muy legibles contra nubes blandas y redondeadas. El contraste entre lo duro y lo suave es lo que hace bonita la imagen.
- **Luz:** difusa, con una sola fuente clara y un resplandor dorado localizado.
- **Color:** azul grisáceo, azul pálido, perla, lavanda, y el oro y el marrón apenas como acentos.

**Reglas nuevas** (sustituyen a la sección 6 del documento anterior):
- Vuelve la piedra antigua azul grisácea con musgo apagado. Se retiran el nácar, el turquesa, la aurora y los aros astrales.
- **Cielo:** hora azul permanente, con cúmulos enormes y una franja de luz en el horizonte. El cielo cambia con el reloj.
- **Solo una gran silueta por vista.** El vacío también compone.
- **Brillo solo en** almas, recuerdos, señales y puntos importantes. Sin partículas por todas partes.

**Presupuesto de color por zona:** cada zona desbloquea algo que antes no se había visto.

| Zona | Base | Lo nuevo | Antes → después |
|---|---|---|---|
| Orilla | Azul profundo, lavanda | La escala | Quieta → la marea se mueve |
| Paso | Azul grisáceo | Musgo apagado | — → huellas de luz |
| Villa | Azul lila, piedra | Velas cálidas | Oscura → ventanas encendidas |
| Jardines | Verde apagado, perla | Agua, flores blancas y azules | Seco → cascadas y flores |
| Campanario | Celeste, marfil | Telas y viento | Inmóvil → todo ondea |
| Galerías | Índigo casi negro | Oro por primera vez | Oscuro → columna dorada |
| Faro | Lavanda, marfil | Luz cálida | Apagado → encendido |
| Umbral | Marfil, oro pálido | Promesa del plano superior | — |

**Progresión entre mundos (decisión del 6 de noviembre de 2026):** este es uno de los mundos inferiores y debe sentirse claramente más bajo y apagado que los intermedios y superiores. La Orilla es profunda, fría, melancólica y misteriosa, sin llegar a ser gris ni tétrica. Cada mundo gana luminosidad, color y calidez hasta el Reino de los perritos.

**Toques de luz de la Orilla:** el faro sigue apagado, así que su linterna solo muestra un reflejo frío de la luna. La luz cálida es del reloj: sus marcas indican la hora de la marea. La Villa sigue a oscuras salvo tres velas.

**Reservado para mundos altos:** rosas, árboles en flor rosados, sol pleno y oro extenso. Si los usamos aquí, el Reino de los perritos no podría superar este mundo.

**Música y sonido:** cada zona suma un instrumento que antes faltaba. La melodía de Noa se convierte en el tema del mundo y suena completa cuando se enciende el faro. Silencio real en las Galerías.

---

## 10. Duración y ritmo

Son **objetivos de diseño, no mediciones**. Se validarán con cinco personas que no conozcan el juego, usando la mediana de tiempo de cada zona. La duración viene de contenido, no de distancia: recorrer la bahía caminando costaría solo unos minutos.

| Tramo | Ritmo | Objetivo (min) |
|---|---|---|
| Orilla | Lento, contemplativo | 5–8 |
| Paso + acertijo 1 | Aprender | 8–10 |
| Villa, primera visita | Exploración | 10–15 |
| Jardines + acertijo 2 | Calma, gran recompensa | 15–20 |
| Campanario + acertijo 3 | Tensión de plataformas | 15–20 |
| Reloj y marea + acertijo 4 | Descubrimiento central | 15–20 |
| Galerías + acertijo 5 | Oscuro, íntimo | 12–15 |
| Faro, rito | Clímax | 12–15 |
| Umbral | Cierre | 5 |
| **Total ruta principal** | | **~1 h 40 a 2 h** |
| Opcionales | | +30–45 min |

Es bastante más que ahora, y también bastante más trabajo. La sección 12 lo aborda.

---

## 11. Qué se conserva y qué cambia

**Se conserva** (ya funciona): movimiento y cámara, guardado, checkpoints, reaparición, diálogos, Cuaderno, objetivos, sistema de banderas, transformaciones, onda de restauración, rito del faro con espejos y braseros, corrientes de aire, cinemáticas, audio, dispersión de vegetación, menús.

**Se reutiliza con otro uso:** `SoulGuide` (base de los ecos), `LightOrderPuzzle` (campanas), `FlagMover` (marea), `DriftingIsland` (Roca Errante), `ProceduralIsland` (solo peñascos del Campanario y fondo), faro, guardián y varias piezas de ruinas.

**Se retira de este mundo, pero el código no se borra:** laberinto de muros, ruta cambiante (exige revocar la decisión D-24), modelos de almas animales, que pasan a guardarse para los mundos altos.

**Sistemas nuevos, cada uno ligado a su razón de ser:**

| Sistema | Para qué |
|---|---|
| Llamada | Orientación a petición |
| Ecos | Reproducir recuerdos que enseñan |
| Marea de nubes | Tres alturas de nubes con sus caminos |
| Red de agua | Compuertas, canales, cascadas |
| Objeto transportado | El ascua y las corrientes que la apagan |

**Escena:** se construiría una escena nueva. `Mundo1_Faro.unity` queda intacta hasta que apruebes el resultado.

**Documentos que habría que actualizar después:** el GDD dice que el protagonista es un hombre y que las almas animales aparecen desde el principio. Ambas cosas ya no son ciertas.

---

## 12. Riesgos, con franqueza

1. **La belleza es el mayor riesgo.** Tu tablero es pintura, y esto hay que lograrlo en tiempo real. La primera ronda de la protagonista demostró que el modelado por script tiene un techo, y un paisaje de este nivel no se consigue solo con más objetos. Para eso propongo probarlo antes de construir nada más (sección 13). Según el resultado, puede que necesitemos esculpir a mano las rocas grandes.
2. **Alcance.** Son 8 zonas, 5 sistemas nuevos y unas 9 almas por modelar. Es mucho más que el mundo actual. Si hay fecha de entrega, conviene recortar antes de empezar: lo primero que recortaría son los opcionales, y después el Campanario pasaría a una versión reducida.
3. **Rendimiento.** Una bahía visible de punta a punta exige capas lejanas muy simplificadas. Todavía no está definido el equipo objetivo (D-19).
4. **Cercanía a Sky.** Los recuerdos de otras almas y la llamada existen allí. Los nuestros se diferencian: los ecos resuelven acertijos en lugar de coleccionarse, y la Llamada es una estela de estrellas que nace del medallón. La marea de nubes es propia.

---

## 13. Después de tu aprobación

**Primer paso: una sola vista, antes que todo.** La Orilla al despertar, con el faro al otro lado de la bahía, y una versión mínima de la Llamada. Se juzga solo con una pregunta: *¿da ganas de quedarse mirando?* Si la respuesta es no, ajustamos el método antes de gastar trabajo en el resto.

Si funciona: terreno de toda la bahía en bloques simples y recorrido jugable sin arte → almas y guion → acertijos, uno a uno → arte por zonas → pruebas de duración y orientación.

---

## 14. Decisiones tomadas

1. **Guardián:** encuentro breve al inicio, que genera misterio y no explica la historia, y verdadero encuentro al final.
2. **La Llamada:** estela de estrellas doradas. Sin huellas de animales en este plano; la huella del medallón es solo un símbolo personal.
3. **Alba y Rocío:** hermanas. Sus formas de afrontar la pérdida son distintas y se entienden por sus historias y acciones.
4. **Fecha:** sin fecha propia para este mundo. La planificación general apunta a principios de diciembre de 2026, así que el alcance se organiza con cuidado.
5. **Duración:** objetivo inicial de 1 h 40 a 2 h de ruta principal y 30–45 min de opcionales. El requisito de «un día jugando» es de la experiencia completa y sigue pendiente de aclarar con el docente (D-01).

**Requisitos añadidos:** el reloj debe ser una estructura memorable, y la marea de nubes debe sentirse como un fenómeno natural y mágico de todo el escenario, no como una plataforma que sube y baja.

---

## 15. Construcción: geografía real y acertijos afinados

Esta sección manda sobre las anteriores donde difieran. Sale de medir el terreno aprobado.

### Geografía medida

- El **cabo es casi una isla**: entre la costa norte y el cabo hay unos 90 m de mar de nubes. Por eso se llega por debajo, y las Galerías cruzan bajo el lecho de la bahía.
- El **acueducto** une la Villa con el cabo y tiene dos tramos caídos. Esos tramos se ven desde la Orilla, y **por ahí caen las cascadas** cuando vuelve el agua: se ven desde media bahía.
- Los **Jardines** quedan al este de la Villa, junto al acueducto. El **Campanario** cuelga sobre la bahía desde el extremo sureste de la Villa.
- La **marisma** del acertijo 1 es una hondonada a unos 60 m, detrás del acantilado.

### El faro apagado

El faro sigue sin luz hasta el final, pero **no está muerto: guarda la memoria de Ilen**. Es lo único de marfil y bronce del mundo. Un hilo de oro late despacio por la rampa, que es el camino final dibujado desde el primer segundo. Tiene vidrieras con un resto de luz ámbar y una corona armilar que gira en torno a la linterna apagada, rematada por una estrella.

### La marea como mecanismo

Cuando el reloj vuelve a andar, la marea cambia sola entre las tres horas, y una campana avisa antes de cada cambio. Cada hora dura 80 s (antes 150 s y un banco dejaba pasar el tiempo; los bancos se retiraron el 2026-11-27), así que nadie espera más de minuto y medio.

| Hora | Nivel | Qué abre | Qué cierra |
|---|---|---|---|
| Primera estrella (baja) | −20 m | La Bajamar hacia las Galerías, el muelle hundido | La barca queda abajo |
| Luna alta (media) | −9 m | La barra de arena de la Orilla hacia los farallones | La Bajamar |
| Lucero (alta) | +0,8 m | La barca sube hasta la argolla y la capilla ahogada | La barra y el muelle |

Caer en las nubes no castiga: la marea te devuelve al último suelo seguro.

### Acertijo 2 afinado — El agua de Alba

No son tres palancas. Son **cuatro partidores de piedra**, y el agua sigue los canales tallados en el suelo. Se puede leer el recorrido antes de tocar nada. El instinto falla dos veces, y cada fallo cuenta algo:

- Mandar el agua directa al árbol lo moja, pero deja seco todo lo demás: es lo que Alba lleva años haciendo con su cántaro.
- Mandarla directa al acueducto mueve el reloj, pero el árbol sigue muerto: *«Llega a todas partes menos a ella.»*
- La solución es **el camino largo**: por las terrazas que Rocío cuidaba, después al árbol, y desde el árbol, al desbordar, al acueducto. El agua llega al árbol pasando por la vida, no en lugar de ella.

### Acertijo 3 afinado — La canción de Noa

Primero hay que **ir a buscar las campanas**: cada una está en un peñasco distinto, y al llegar se suelta su cuerda, que vuelve al campanario. Después, en el puesto de Noa, las cuatro cuerdas se tocan en orden. La melodía se aprende de dos fuentes incompletas: Noa recuerda el principio y el carillón de la plaza guarda el final. Cada nota también se ve como una onda de tamaño distinto.

### Acertijo 4 afinado — La marea del reloj

Eloy no arranca el reloj hasta que lo que traes de Alba y de Noa le demuestra que los otros dos ya se atrevieron. El reloj no retrocede: solo se puede dejar avanzar.

La verdadera prueba viene después. La reja de las Galerías está unida por una cadena a la argolla del puerto. **La marea es la máquina:** hay que amarrar la barca a la argolla con marea alta, único momento en que la barca llega hasta ella. Al bajar la marea, el peso de la barca tira de la cadena y levanta la reja. Las pistas son el mural del puerto, el eco de los estibadores y la frase de Sereno. Hay que dejar pasar el tiempo para que se abra el camino, justo lo que Eloy no sabía hacer.



---

## 16. Pulido integral (2026-11-27)

Mejora la organización, la comunicación y la presentación de lo que ya existía. No cambia la historia, las soluciones ni la identidad visual.

### Acertijo 3: un solo vocabulario
- Las cuatro campanas se llaman siempre igual, por su tamaño: **la grande, la mediana, la pequeña y la diminuta**. La grande suena grave y la diminuta, aguda. Lo usan Noa, las cuerdas («Tirar de la cuerda de la campana grande»), los peñascos («Soltar la cuerda de la campana mediana»), el carillón y el Cuaderno. La palabra «grave» solo aparece junto al nombre de la campana.
- Cada cuerda lleva colgada una campanita del tamaño de la suya, y el carillón tiene las mismas proporciones.
- La canción no cambia: grande, mediana, pequeña (lo que recuerda Noa) + diminuta, grande, mediana (lo que guarda el carillón).
- **El final de la canción** tiene sitio y señal: Noa dice que está en el carillón de la plaza, junto al reloj; mientras falta, el carillón reluce y deja escapar una nota de vez en cuando, y el objetivo y el medallón llevan hasta él.
- **Partitura** en el puesto de Noa: una piedra oscura con seis marcas del tamaño de cada campana. Las tres primeras se ven al conocer a Noa y las tres últimas al oír el carillón. Al tocar bien, cada marca se enciende en oro; una nota equivocada las apaga con un tono mate. Tras dos intentos fallidos, Noa da consejos que orientan sin dar la solución.
- Noa tararea de verdad las tres primeras notas al terminar de hablar con ella.

### Campanas y cuerdas
Cada campana soltada tiene su escena en cuatro planos: la campana que se mece, el hilo cruzando la bahía, la llegada al puesto y la vuelta junto a la protagonista. Las posiciones de cámara se buscan en sitios libres desde los que se ve el objetivo (`EncuadreSeguro`). La prueba comprueba que la cámara no entra en la geometría.

### Descenso al puerto: la Puerta del Viento
- Al sur de la plaza hay una entrada con postes, farolillos y cordeles de banderines que bajan por la ladera. Con el reloj parado está quieta y azul. Cuando el reloj anda, los banderines ondean, los farolillos se vuelven dorados y baja una corriente de motas. La escena del reloj termina mostrándola.
- Al cruzarla con el reloj en marcha empieza el descenso: la música crece, la protagonista se pone de lado con una postura propia (`PosturaDeDescenso`, solo en esta escena), la velocidad sube poco a poco y la cámara la acompaña en cuatro tiempos: detrás, de costado con la bahía, de frente y alta sobre el puerto. Abajo aparece el título «El Puerto» y vuelve el control.
- Antes del reloj la bajada se camina sin descenso.

### Orientación
- Lo pendiente reluce en oro suave mientras hace falta: las campanas de los peñascos (también se oyen), el carillón, los partidores y la argolla. El nicho del ascua se oye.
- Las zonas tienen nombre al llegar: Paso, Marisma, Jardines, Campanario y Galerías, además de los que ya existían.
- El objetivo nombra cada paso, también los que faltaban: hablar con Alba y Noa después de ayudarlas, bajar por la Puerta del Viento, leer el mural y escuchar el eco, amarrar la barca y esperar a la marea, y entrar por la reja. El medallón (Q) señala lo mismo.
- **Ayuda progresiva:** a los 2,5 min sin avanzar se recuerda el medallón, y a los 5 min traza su estela por sí solo una vez.
- Los acertijos tienen escena de consecuencia: la canción (las corrientes vuelven entre los peñascos), la reja (se levanta y el fondo lleva hasta ella) y el reloj (marea y Puerta del Viento).

### Construcción física
- `Bahia_Lejos` se hundía bajo las losetas dejando 5 m de margen en el borde de **cada** loseta de 64 m. En cada junta entre dos losetas el terreno lejano asomaba sobre el camino, y se veían baldosas hundidas o a la protagonista metida en la roca. Ahora el margen solo se deja en el borde exterior de la zona jugable, y el hundimiento pasa a ser de 10 m (5 m sobre las Galerías).
- Las rocas grandes y el arco roto de la playa tienen colisión. Antes se atravesaban. El camino del medallón las rodea.

### Interfaz
Tipografía Cormorant Garamond (OFL). Velos degradados en lugar de paneles opacos, un rombo y líneas finas como ornamento, la tecla en un círculo y colores perla y oro apagado. Se aplica solo en la Bahía (`InterfazBahia`); el HUD compartido no cambia.
