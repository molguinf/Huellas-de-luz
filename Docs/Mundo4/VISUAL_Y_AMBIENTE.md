# Mundo 4 — Elementos visuales, ambiente y rendimiento

## Referencias y criterio

Las dos fotografías de referencia (selva alta con rayos de sol y helechos; acantilados con musgo, cascada, río y pradera)
se usan por composición, escala y luz, **no** por realismo: el proyecto es «otro mundo», mágico y espiritual. Es el mundo
más luminoso y cálido hasta ahora (la progresión va del frío de la Bahía a la calidez del reino final).

## Elementos visuales

| Elemento | Cómo está hecho |
|---|---|
| Árboles gigantes | Troncos torneados con contrafuertes y raíces, copas en racimos de bolas deformadas, sombra de copa horneada en el suelo; ~600 árboles de cuatro tipos |
| Bosque en capas | Gigantes + medianos + árboles de flor + sotobosque (helechos, hierba, flores, arbustos, rocas, troncos caídos) por bloques |
| Acantilados con musgo | Paredes del cañón y del desfiladero en el relieve, con color de musgo según la pendiente y la luz |
| Cascadas | De varias alturas: la del mirador al valle, la del Corazón, el Velo, la pequeña del arco, la madre (31 m) y cuatro lejanas |
| Ríos y pozas | Láminas con flujo, frente de espuma y orillas; arroyo del sendero, cauce del cañón, pozas, estanques, río del valle lejano |
| Claros soleados | Claros planificados en la flora, con rayos de sol a lo largo de los senderos |
| Panoramas | Mirador del este (valle bajo abierto hacia el horizonte), balsa alta sobre el cañón, promontorio sobre el gran valle del norte |
| Árbol antiguo | Pieza única: tronco de corteza viva con venas de luz, seis ramas maestras, copa, floración de miles de pétalos |

## Efectos ambientales

- **Rayos de sol volumétricos** (`Velo`, modo rayo): más visibles a contraluz, a lo largo de los senderos y en claros.
- **Niebla de profundidad** propia por zona (`AtmosferaJardines`): densidad, opacidad, caída con la altura y bruma baja;
  mezcla suave entre zonas; capas de niebla en las zonas hondas (fondo del cañón, valle).
- **Polen y motas** doradas, **hojas** que caen (partículas con malla), **espuma y bruma** en el pie de cada cascada.
- **Viento** en la vegetación (balanceo por altura en el vértice) y **flores que reaccionan** a la cercanía de la
  protagonista (se apartan y brillan un poco).
- **Agua en movimiento**: desplazamiento de ondas, flujo en láminas y cascadas.
- **Transiciones de luz**: el aire cambia por zona (bosque, sendero, cañón, corazón dormido/vivo); en el final, el color
  vuelve en una ola desde el Árbol.
- **Crecimiento**: tallos, flores y jardín crecen con retraso por pieza (`_Crecimiento`), raíces que se recogen, pétalos de
  piedra que se abren, hilos de luz que recorren el suelo.

## Sonido

Todo sintetizado en tiempo de carga (sin archivos ni licencias): rumor de agua 3D en cada cascada/arroyo (las del A1
solo cuando corre su agua), viento suave, pájaros ocasionales (menos en el fondo del cañón) y los efectos de los
acertijos. **No hay música propia** todavía (pendiente de la banda sonora del proyecto; ver PENDIENTES.md).

## Rendimiento (objetivo: Intel UHD 620)

- Escena estática por bloques (terreno de 40 m, flora por bloques), con LOD de cribado por tamaño en pantalla para las
  plantas pequeñas y distancia de desvanecimiento en el sotobosque y las flores.
- Sin texturas; todo en color de vértice. Sombras solo del sol, y no en copas lejanas ni en efectos.
- Luces puntuales solo en los objetos de los acertijos (sin sombras).
- Triángulos: ver `INVENTARIO_TECNICO.md` (≈1,3–1,4 M en total en toda la escena, repartidos por zonas).
- Medición: la prueba automática anota los FPS del editor (orientativo; no es la GPU objetivo). La medición en un
  equipo con UHD 620 queda pendiente (ver PENDIENTES.md).
