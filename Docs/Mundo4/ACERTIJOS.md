# Mundo 4 — Acertijos

Tres acertijos fáciles, legibles de un vistazo y sin fallo posible: se trata de **despertar** cosas, nunca de combinar.
Cada uno sigue la arquitectura del Mundo 3 (`AcertijoJardines`): `Preparar()` busca sus objetos por nombre en la escena,
`AplicarEstadoGuardado()` restaura lo resuelto sin cinemáticas, y `Objetivo()`, `Destino()` y `Pistas()` alimentan el
panel de objetivo, la estela de **Q** y la ayuda progresiva (tres niveles: insistir con Q aclara la pista).

Todos los cambios visuales se hacen con **copias propias** de los materiales de cada objeto (`Propios()`), nunca con las
plantillas del proyecto.

---

## A0 · El Sendero de la Luz — `A0SenderoDeLuz.cs`

**Situación.** El sendero entra en un desfiladero (z = 214) cerrado por una maraña de raíces con tres nudos apagados.

**Mecánica.** Tres brotes de luz dormidos (capullos dorados que laten) en el bosque. E junto a uno:
1. encuadre corto (`A0_CAM_BroteN`), el capullo se enciende y se abre;
2. crecen el tallo y su flor de luz (`_Crecimiento` 0→1) y se abren flores alrededor, en ola según la distancia;
3. ya con control, un **hilo de luz** recorre el suelo hasta el muro (`_Avance` 0→1, 4,5 s) y enciende su nudo.

Con los tres: encuadre del muro (`A0_CAM_Muro`), las 18 raíces se **recogen hacia sus paredes** (escala a lo largo de su eje,
con retrasos escalonados y un leve temblor), desaparece el `Bloqueo`, florecen las paredes y, con el encuadre del sendero
(`A0_CAM_Sendero`), se abre una línea de flores luminosas hasta el cañón.

| Brote | Posición | Cómo se llega |
|---|---|---|
| 1 | (−15, 127) | junto al camino principal, a la izquierda |
| 2 | (40,5, 165) | final del sendero del mirador del este (junto a Bruno) |
| 3 | (−34, 193,5) | orilla del arroyo, al oeste, pasado el puente de tronco |

**Objetos** (`Z2_Sendero/Acertijos`): `A0_BroteN/{Cuna, Capullo, Tallo, Flores, Hilo, PuntoInteraccion, Luz, Halo}`,
`A0_MuroRaices/{Raiz_0…17, Nudo_1…3, Bloqueo, Flores, FloresSendero, PuntoInteraccion, Luz_Muro}`.

**Narrativa y ayuda.** Olmo (llegada) lo explica; su conversación no es obligatoria para despertar brotes. Tocar las raíces
da una descripción que cambia con los nudos encendidos. Pistas de Q: dónde están los brotes → orden y referencias → estela
al brote dormido más cercano.

**Guía.** Compuerta en el muro (radio 3 m): la estela no atraviesa el desfiladero hasta que A0 está resuelto.

---

## A1 · El agua que vuelve a fluir — `A1AguaQueVuelve.cs`

**Situación.** El cañón está seco: la gran cascada no cae, la Poza es un hueco de piedra y el cauce hacia el remanso es
una zanja. Abril espera junto a la poza seca y cuenta el recorrido del agua.

**Mecánica: dos mecanismos naturales, en orden, y una ruta de agua preparada** (sin simulación):

| Paso | Acción | Lo que pasa (en orden, con encuadres) |
|---|---|---|
| 1 | Abrir el **lirio de piedra del manantial** (cornisa este, cota 50) | los seis pétalos se abren y su núcleo turquesa se enciende → se llena la fuente → corre la acequia → el agua **cruza el arco de piedra** → pequeña cascada → se llena la **balsa alta** (cota 40) → asoma el **Velo** por la pared oeste |
| 2 | Abrir el **lirio del labio** de la balsa (se llega cruzando el arco) | segunda acequia → cae la **cascada madre** (40 m → 8,6 m) con su bruma → la **Poza sube** de 1,4 a 8,6 m (6,5 s) → **suben los nenúfares** → el **cauce** corre hasta el **remanso** |

Cada tramo de agua es una lámina con `_Llenado` (se llena a lo largo de su recorrido con un frente de espuma) o una cascada
con `_Presencia`. La Poza se mueve en altura. Las brumas se activan al caer cada cascada. Sonido: campanilla del lirio y
rumor de agua; las fuentes de sonido 3D de cada cascada solo suenan cuando su agua corre (`AmbienteSonoroJardines`).

Si se intenta abrir el lirio del labio antes que el del manantial: aviso «El lirio está cerrado y seco. Aquí todavía no
llega agua: tiene que venir de más arriba.» (no hay estado de error).

**Objetos** (`Z3_Canon`): `Acertijos/A1_Lirio1|2/{Base, Petalo_0…5, Nucleo, PuntoInteraccion, Luz, Halo}`,
`Acertijos/A1_Nenufares/Nenufar_0…5` (con colisión), `Agua/A1/{A1_Fuente, A1_Acequia1, A1_AguaArco, A1_CascadaPequena,
A1_Balsa, A1_Velo, A1_Acequia2, A1_CascadaMadre, A1_Poza, A1_Cauce, A1_Remanso, Brumas/*}`, cámaras `A1_CAM_*`.

**Paso al Corazón.** Los nenúfares son el único camino de la Poza a la grieta del norte (el borde de la grieta está 8 m
por encima del fondo seco). Compuerta de la guía en cada nenúfar hasta que A1 está resuelto. Si la protagonista se
hunde en la Poza llena, vuelve a la orilla (`SesionJardines.Sumergida`).

---

## A2 · El Corazón del Jardín — `A2CorazonDelJardin.cs`

**Situación.** Un Árbol antiguo y monumental (tronco de ~9 m de diámetro en la base, copa a 56 m) en un claro dormido:
el jardín está desaturado (el frente de vida `_JA_Corazon` no ha salido del tronco).

**Mecánica.** Tres semillas antiguas en cuencos de raíces. E junto a una: se enciende, florece a su alrededor y su **raíz
de luz** llega al tronco, cuyas venas se encienden un tercio más (`_Encendido` de la corteza viva).

| Semilla | Posición | Referencia |
|---|---|---|
| 1 | (−29, 497) | oeste, junto al estanque y la cascada del Corazón |
| 2 | (30, 512) | la loma del este |
| 3 | (−7, 538) | norte, camino del promontorio |

**Culminación (cinemática corta, ~15 s, tres encuadres):**
1. `A2_CAM_Final1`: la luz sube por las venas del tronco; se enciende la luz del Árbol.
2. `A2_CAM_Final2`: el color vuelve al valle en una **ola** desde el Árbol (`radioVida` −20 → 160 m), el aire pasa de
   «dormido» a «vivo», la copa **florece**, el jardín de alrededor **crece** en ola, se encienden los **rayos de sol** a
   través de la copa y caen **pétalos y motas doradas**.
3. `A2_CAM_Final3`: mirada hacia arriba; la ola termina de cubrirlo todo (420 m) y Olmo aparece en el promontorio.

Después: «Sube al promontorio del norte: Olmo te espera». La última conversación con Olmo cierra el mundo con el título
«Los Jardines de las Almas — FIN DEL CUARTO MUNDO» y un encuadre sobre el gran valle. Se puede seguir paseando; la
pausa permite volver al menú. **No hay alma de la perrita ni reencuentro.**

**Objetos** (`Z4_Corazon/Acertijos`): `A2_SemillaN/{Cuna, Semilla, Raiz, Flores, PuntoInteraccion, Luz, Halo}`,
`A2_Arbol/{Tronco, Copa, Floracion, Luz_Arbol, PuntoMirada}`, `A2_Jardin`, `A2_Rayos/Rayo_*`, `A2_Particulas/{Motas,
Petalos}`, cámaras `A2_CAM_*`; personajes `Celia` y `Olmo_Final`.
