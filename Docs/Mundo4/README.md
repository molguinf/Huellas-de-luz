# Mundo 4 — Los Jardines de las Almas

Documentación del cuarto mundo de *Huellas de Luz*. Escena: `Assets/00_Scenes/Mundo4_JardinesDeLasAlmas.unity`
(construida por código con **Huellas de Luz → Mundo 4 → Construir**, `JardinesBuilder`). No está en Build Settings ni
enlazada desde Las Ruinas: queda pendiente de autorización (ver [PENDIENTES.md](PENDIENTES.md)).

| Documento | Contenido |
|---|---|
| Este archivo | Diseño del mundo, estructura del mapa, zonas y conexiones |
| [ACERTIJOS.md](ACERTIJOS.md) | Los tres acertijos: diseño, objetos de escena, lógica y pistas |
| [PERSONAJES.md](PERSONAJES.md) | Las almas del jardín y sus conversaciones |
| [VISUAL_Y_AMBIENTE.md](VISUAL_Y_AMBIENTE.md) | Elementos visuales, efectos ambientales, sonido y rendimiento |
| [SCRIPTS_Y_DEPENDENCIAS.md](SCRIPTS_Y_DEPENDENCIAS.md) | Scripts, recursos generados y dependencias con el resto del proyecto |
| [GUARDADO_Y_PROGRESION.md](GUARDADO_Y_PROGRESION.md) | Banderas, puntos seguros, guardado y carga |
| [PRUEBAS.md](PRUEBAS.md) | Pruebas realizadas y sus resultados |
| [PENDIENTES.md](PENDIENTES.md) | Lo que falta o queda por decidir |
| `INVENTARIO_TECNICO.md` | Generado por el builder: objetos, triángulos y mallas por zona |
| `plano_relieve.png`, `senderos.txt` | Plano de alturas (0,5 m/píxel, norte arriba) y senderos, generados |

## Diseño del mundo

El mundo más luminoso del juego hasta ahora: después de la oscuridad fría de la Bahía, la ceniza del Rescoldo y la piedra
de las Ruinas, aquí vuelve la belleza. Esperanza, serenidad y asombro; la naturaleza como protagonista (no la magia
saturada). Recuperar la belleza **no borra lo que pasó**: las raíces, el cauce seco y el árbol dormido siguen ahí y lo
nuevo crece encima, abrazándolo.

- Paleta: verdes en capas, turquesas naturales en el agua, blancos perla, luz dorada de sol, acentos lavanda pequeños.
- Estilo: el del proyecto, «otro mundo» (mágico y espiritual, nunca realista): formas suaves, colores pintados en vértice,
  troncos monumentales, rayos de sol volumétricos, niebla de profundidad, polen y hojas.
- Duración prevista: 30–45 minutos explorando con calma (la prueba automática, que va directa y corriendo, lo recorre
  entero en pocos minutos; ver PRUEBAS.md).
- Solo tres acertijos, fáciles y visuales. El resto es paseo, miradores y conversaciones.
- Sin el alma de la perrita y sin reencuentro: eso pertenece a otro mundo.

## Estructura del mapa

Planta de 280 × 700 m jugables (x −140…140, z −100…600), norte = +z. El recorrido sube del bosque al sendero, baja al
cañón, sube por sus paredes hasta el manantial y la balsa alta, vuelve al fondo y sale por una grieta al Corazón. Alrededor,
un entorno lejano (`Z0_Entorno`) de 3,2 × 3,6 km: colinas, valles con arboledas, un río y cascadas lejanas, para que el mundo
compacto parezca enorme.

```
                     N (+z)
   z 600 ┌──────────────────────────────┐   gran valle del norte (lejano)
         │      promontorio (z 561)     │
   Z4    │   ○ Árbol antiguo (0, 505)   │   semillas: O (−29,497) · E loma (30,512) · N (−7,538)
   z 440 ├──────── grieta ──────────────┤
         │  manantial(50m) ─arco─ balsa(40m)   lirio 1 (26,424) · lirio 2 (−8,403)
   Z3    │      cascada madre ↓         │
         │   Poza (8,6) + nenúfares     │   Abril junto a la poza seca
         │   cornisa E ↑   bajada O ↓   │
   z 228 ├────── desfiladero ───────────┤   muro de raíces (0, 214)
   Z2    │ brote 3 ── puente ── arroyo  │  mirador E ── brote 2 ── Bruno (valle bajo al este)
         │      brote 1 (−15,127)       │
   z 120 ├──────────────────────────────┤
   Z1    │   bosque de gigantes         │   estanque (−31,58)
         │   llegada (0,−40) · Olmo     │
  z −100 └──────────────────────────────┘
```

## Zonas y conexiones

| Zona (objeto) | Nombre en juego | Área (x; z) | Qué hay |
|---|---|---|---|
| `Z1_Bosque` | EL BOSQUE DE LOS GIGANTES | −70…70; −60…120 | Llegada, Olmo, árboles gigantes con rayos de sol, estanque del bosque |
| `Z2_Sendero` | EL SENDERO DE LA LUZ | −70…70; 120…228 | Brote 1, mirador del este (Bruno, brote 2, cascada al valle), arroyo y puente de tronco, orilla (brote 3), muro de raíces |
| `Z3_Canon` | EL CAÑÓN DE LAS AGUAS | −50…50; 228…440 | Desfiladero, remanso, fondo del cañón, Poza (Abril), cornisa este, manantial (lirio 1), arco de piedra, balsa alta (lirio 2), bajada oeste tras el Velo, nenúfares, grieta |
| `Z4_Corazon` | EL CORAZÓN DEL JARDÍN | −70…70; 440…575 | Claro con el Árbol antiguo, anillo, tres semillas, Celia, estanque y cascada del Corazón, promontorio de contemplación |
| `Z0_Entorno` | — | alrededor | Relieve lejano, arboledas, río del valle, cascadas lejanas (solo decorado) |

Conexiones (las mismas que dibuja el mapa del Cuaderno):

| Desde → hasta | Requisito |
|---|---|
| Z1 → Z2 | libre (el sendero principal) |
| Z2 → Z3 | A0 · El Sendero de la Luz (el muro de raíces se recoge) |
| Z3 → Z4 | A1 · El agua que vuelve (los nenúfares flotan sobre la Poza) |

Desvíos y miradores: el mirador del este sobre el valle bajo (con Bruno), el estanque del bosque, la orilla del arroyo, el
remanso del cañón, la balsa alta y el promontorio final sobre el gran valle del norte.

Barreras invisibles (en `Colisiones/Barreras`): borde del mirador, cornisas del cañón y bordes del promontorio, para que
ningún mirador se convierta en una caída. Si aun así la protagonista cae o se hunde en la Poza, `RegresoJardines` la
devuelve a la última huella firme con un fundido corto, sin castigo.
