# Mundo 4 — Personajes

Un grupo pequeño de almas humanas, cada una con su manera de estar en el jardín. Ninguna usa los nombres de la
protagonista ni de la perrita. Las figuras son siluetas estilizadas con el material `Huellas/Jardines/Alma`
(se construyen en `JardinesPersonajes.cs`; se modelarán aparte más adelante, como el resto de personajes del juego).
Cada una tiene `PuntoDialogo` (donde se coloca quien juega) y `CamaraDialogo` (encuadre de la conversación).

| Alma | Dónde | Papel | Obligatoria |
|---|---|---|---|
| **Olmo**, el jardinero | Bosque, junto a la llegada (4,2, −30) | Guía amable. Cuidaba el jardín antes de que se durmiera. Explica los brotes. | Recomendada (el objetivo inicial lleva a él) |
| **Bruno**, el pintor | Mirador del este (42,5, 159,5), con su caballete | Durante mucho tiempo solo pintaba en gris; hoy ha vuelto a mezclar un verde. | No (desvío) |
| **Abril** | Junto a la Poza seca, sentada (−8,5, 363) | Venía de niña con su hermano, que ya no está. Sabe de dónde venía el agua. | Recomendada (el objetivo lleva a ella) |
| **Celia** | Claro del Corazón (6,8, 477,5), con una maceta vacía | Espera para plantar algo cuando todo despierte; cuenta la historia de las semillas. | Recomendada |
| **Olmo** (final) | Promontorio (3,2, 557,5) | Aparece tras el despertar del Árbol. Cierra el mundo. | Sí (cierra el mundo) |

## Tono

Serenidad sin olvidar. Cada alma trae una pérdida o un cansancio y ninguna se «cura» por arte de magia: el agua no
devuelve al hermano de Abril, el verde de Bruno todavía tiembla, la maceta de Celia tarda en tener algo. Lo que cambia
es que pueden estar ahí sin que solo duela. La frase central la dice Olmo al final:

> «La belleza que vuelve no borra lo que pasó. […] Pero ahora crece algo encima. Y lo que crece encima de una herida no
> la esconde: la abraza.»

## Conversaciones (resumen; el texto completo está en los scripts de cada acertijo)

- **Olmo** (`A0SenderoDeLuz.LineasOlmo`): primera vez (bienvenida, el jardín dormido, el muro, los tres brotes, «no corras»);
  recordatorio con el recuento de brotes; tras A0, «sigue el agua».
- **Bruno** (`A0SenderoDeLuz.LineasBruno`): el gris, el verde nuevo, el brote de la piedra; después cambia según el brote 2.
- **Abril** (`A1AguaQueVuelve.LineasAbril`): la cascada y su hermano, el recorrido del agua; tras el lirio 1, «falta que
  caiga»; tras A1, con los pies en el agua: «Gracias. No por arreglarlo. Por dejarme oírlo otra vez.»
- **Celia** (`A2CorazonDelJardin.LineasCelia`): la maceta vacía a propósito, las tres semillas; tras A2, el brote diminuto.
- **Olmo final** (`A2CorazonDelJardin.LineasOlmoFinal`): todo el recorrido visto desde el promontorio y la despedida
  («Irás cuando quieras»).

Las líneas con hablante vacío son acotaciones (cursiva, sin nombre), como en las Ruinas. «Tú» es la protagonista.
