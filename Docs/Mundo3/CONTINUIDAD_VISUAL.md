# Mundo 3: Las Ruinas del Recuerdo. Continuidad visual

**Referencia:** `Ruinas_del_Recuerdo_Diseno_Claude.docx`.
**Escena:** `Assets/00_Scenes/Mundo3_RuinasDelRecuerdo.unity`. No está en Build Settings.
**Constructor:** `Huellas de Luz → Mundo 3 → Construir Las Ruinas del Recuerdo` (`RuinasBuilder`).
**Inventario de IDs y posiciones:** `INVENTARIO_TECNICO.md`. El constructor lo genera desde la escena real.

Este documento fija las reglas visuales del mundo. Sirve para que lo que se añada después (lógica, audio, cinemáticas) no rompa su lenguaje. La escena contiene solo arte, arquitectura, física y puntos de referencia: no tiene lógica de acertijos, progresión, diálogos ni HUD.

---

## 1. Identidad

Es una ciudad sagrada abandonada y suspendida sobre un mar de niebla. El mundo es mágico y espiritual, nunca realista.

Es el mundo más luminoso hasta ahora. Bahía es oscura y fría y El Rescoldo es brasa en penumbra. Las Ruinas están bañadas por una luz blanca alta que entra desde el noroeste, por detrás del Palacio. Esa luz es la meta visible de todo el recorrido.

**Paleta del documento.** Cada color de la paleta tiene un uso en la escena:

| Color | Hex | Uso |
|---|---|---|
| Azul profundo | `#192C45` | Cenit del cielo, juntas y sombras de la piedra |
| Piedra azul | `#354E6B` | Sillería base y losas |
| Niebla | `#557E9F` | Mar de niebla, bancos de los valles, horizonte |
| Lavanda | `#91A7C9` | Piedra clara, estatuas, iconos apagados |
| Violeta | `#88658E` | Lejanía del cielo y flores |
| Malva | `#B58EBD` | Enredaderas, flores y motas de los Jardines |
| Eco cian | `#A4E0ED` | Ecos, anclas, faroles, vetas del restaurado, iconos encendidos |
| Luz blanca | `#E6E5DA` | Sol, haces de luz, velo de la Puerta del Perdón |

**Prohibido:**
- Un filtro azul uniforme.
- Negro puro.
- Fotorrealismo.
- Texturas o modelos copiados de las referencias.

Toda la geometría es procedimental y se genera en `Assets/01_Scripts/Editor/RuinasDelRecuerdo`. Los sombreadores son propios (`Huellas/Ruinas/*`) y no hay texturas externas.

---

## 2. Materiales

Hay un material por tipo; el orden de submallas lo fija el enum `Mat`. Todos están en `Assets/03_Materials/RuinasDelRecuerdo`.

| Material | Sombreador | Qué es | Reglas |
|---|---|---|---|
| `M_Ruinas_Piedra` | Piedra | Sillería tallada | Juntas en coordenadas del mundo (1,6 × 0,62 m), nácar en aristas, musgo azulado al pie. El color sale del vértice: no crear materiales por pieza. |
| `M_Ruinas_Roca` | Piedra (sin juntas) | Acantilados y mesetas | Malla suave; más clara arriba. |
| `M_Ruinas_Liso` | Piedra (sin juntas) | Metal, madera, cerámica, papel, estatuas | — |
| `M_Ruinas_Restaurado` | Piedra + `_Vetas` | Estado restaurado | Vetas cian discretas que laten despacio. Nunca más brillantes que un ancla. |
| `M_Ruinas_Eco` | Eco | Arquitectura recordada | Relleno translúcido, contorno luminoso, juntas dibujadas con luz, bandas que suben. `_Aparicion` (0 → 1) es el parámetro que Codex anima para materializar. Intensidad 0,72 y cian saturado (`#6BCCEB`): con más, el bloom lo quemaba a blanco y parecía vidrio esmerilado. |
| `M_Ruinas_EcoFigura` | Eco (sin juntas, doble cara) | Personas en los recuerdos | Nunca tienen colisión. |
| `M_Ruinas_Alma` | Alma | Iriel, Elian, Mara, Nerea, Silas | Contorno de luz y ojos emisivos. |
| `M_Ruinas_Follaje` | Follaje | Hierba azul, flores, hojas | Balanceo con `_RR_Viento`; brillo propio suave. |
| `M_Ruinas_Luz` | Luz | Cristales, símbolos, núcleos | `_Encendido` permite apagarlos sin tocar la malla. |
| `M_Ruinas_Agua` / `M_Ruinas_Cascada` | Agua | Canales, depósitos, cascadas | `_Llenado` (0–1) recorta el agua a lo largo del tramo (uv0.y). Codex lo anima al desviar el agua. |
| `M_Ruinas_Niebla` / `M_Ruinas_Rayo` | Velo | Niebla y haces | Se desvanecen al acercarse, en los bordes y contra la geometría. Nunca se ven como láminas. |
| `M_Ruinas_Montana` | Piedra | Montañas lejanas | Sin sombras. |
| `M_Ruinas_Halo*` | Halo | Halos de faroles y anclas | Se orientan a la cámara y son aditivos. |

**Atmósfera global** (componente `Sistemas/Atmosfera`, clase `AtmosferaRuinas`):
- Niebla por distancia que nunca tapa del todo las siluetas (opacidad máxima 0,9).
- Mar de niebla bajo los −6 m.
- Dispersión hacia la luz blanca.
- Color de eco y viento.

Codex puede animar estos campos (por ejemplo, más luz al completar el Palacio) sin tocar materiales.

---

## 3. Los tres estados (contrato visual y físico)

| Estado | Grupo | Al cargar | Aspecto | Colisión |
|---|---|---|---|---|
| Presente | `Zxx/Presente` | activo | Ruina: huecos, tocones, piedra erosionada | Solo lo que existe |
| Eco temporal | `Zxx/EcoTemporal` | inactivo | La forma completa en cian con contorno y partículas | Hijo `Colision` de cada pieza. Codex decide cuándo activarla |
| Restaurado | `Zxx/Restaurado` | inactivo | La misma forma en piedra con vetas, más flora y luz donde corresponde | Estable |

**Las tres variantes de un elemento** (`<ID>_Presente`, `<ID>_Eco`, `<ID>_Restaurado`):
- Comparten pivote, rotación y dimensiones.
- Sus mallas se construyen desde la misma forma, así que encajan exactamente en el hueco.
- Cada una es además un prefab en `Assets/02_Prefabs/RuinasDelRecuerdo/Variantes`.

**Partículas del eco.** El eco trae su sistema `Particulas_Eco`, detenido y con forma de la propia malla; Codex lo reproduce al materializar.

**Recuerdos narrativos** (`Zxx/Recuerdos`):
- Son personas recordadas, cada una un objeto independiente con su punto `Camara`.
- Están inactivas.
- No son superficies físicas.

**Agua.** Cada tramo de agua es un objeto independiente en `Interactivos/Agua`. Las cascadas en los cortes rotos están activas al cargar. Los tramos que dependen de los desviadores empiezan inactivos.

---

## 4. Luz por zona

La luz sube de intensidad a lo largo del recorrido. Es la misma luz blanca, pero cada zona la recibe de un modo distinto: el documento pide «luz variable por zona; no usar un filtro azul uniforme».

| Zona | Cota | Carácter de la luz | Hitos que orientan |
|---|---|---|---|
| Z01 Atrio del Silencio | 0 | Penumbra fría bajo el gran arco, que se abre a un patio claro. El Palacio se ve al fondo, a contraluz. | Gran arco, arcada derrumbada, faroles cian junto a Iriel |
| Z02 Puente Quebrado | +12 | Abierto y ventoso: niebla abajo, un haz que cruza el puente | Tres anclas, cabeza norte iluminada, sello |
| Z03 Barrio Perdido | +25 | Cálido dentro de lo frío: faroles de calle, toldos, símbolos encendidos en las puertas | Calles de pavimento claro y un símbolo sobre cada puerta |
| Z04 Acueducto de los Ecos | +67 (valle +30) | Monumental: arcos a contraluz, agua cian que brilla en los canales | Pilas colosales, depósitos con estela de símbolo, flechas cian de los desviadores |
| Z05 Plaza de los Relojes | +48 | La más abierta del centro: luz cenital y haz sobre la torre | Torre del reloj a las 18:00, rosa de las horas, cuatro puertas |
| Z06 Archivo de los Recuerdos | +65 / +73 | Interior en penumbra con haces que entran por los huecos del tejado | Atril central, tres nichos con símbolo, haces de luz |
| Z07 Jardines Petrificados | +63,4 / 72 / 81 | Luz lavanda filtrada. Seco en el presente; en flor en el restaurado. | Árbol Antiguo, estanque y fuente, terrazas escalonadas |
| Z08 Palacio de los Ecos | +100 | Luz blanca intensa a través del rosetón; en el restaurado se añaden haces y flores (`Restaurado/LuzFinal`) | Tres arcos de memoria, poyo de contemplación |
| Z09 Puerta del Perdón | +130 | La más luminosa: velo de luz blanca en el vano (inactivo) | Portal de 54 × 34 m sobre la explanada |

**Luces de la escena.**
- **Direccional blanca** (`Luz_Blanca`): dirección `−HaciaLaLuz`, color `#EDEBDB`, intensidad 1,55, sombras suaves.
- **Relleno frío** (`Luz_Relleno`): sin sombras, desde el lado opuesto. Evita que las caras en sombra se hundan en negro.
- **Ambiente trilight:** cielo `#8094B8`, horizonte `#576685`, suelo `#33384F`.
- **Faroles:** uno de cada dos (uno de cada tres en el Archivo) lleva luz puntual (alcance 9–12 m, sin sombras) y todos llevan halo.

**Posproceso** (`Assets/Settings/Ruinas_VolumeProfile.asset`):

| Efecto | Ajustes |
|---|---|
| Tonemapping | Neutral |
| Bloom | Umbral 0,95; intensidad 0,65; tinte cian pálido |
| Ajustes de color | Exposición +0,25; contraste +10 |
| Viñeta | Suave, 0,22 |

---

## 5. Lenguaje arquitectónico

- **Arcos:** lobulados como norma; de medio punto en lo utilitario (acueducto, puente).
- **Columnas:** fustes con anillos y capiteles. Las rotas conservan una altura legible, nunca menos de 1,5 m.
- **Pavimento:** losas claras en las rutas y más oscuras fuera de ellas. La continuidad del pavimento claro es la orientación principal: no hay flechas ni texto.
- **Pretiles:** en todo borde transitable sobre un vacío.
  - Su colisión mide 1,6 m, más que el salto de la protagonista (1,4 m), para que nadie caiga saltando.
  - Visualmente miden 1,05 m.
  - Los rellanos intermedios de las escalinatas llevan pretil en sus lados abiertos.
- **Abismos intencionales** (Puente y grieta del Atrio): se leen claramente como hueco, sin pretil y con un borde de piedra rota.
- **Símbolos** (`RuinasSimbolos`): los mismos trazos se tallan en piedra, se encienden en las anclas y forman los iconos de la interfaz.
  - Identificadores: círculo, taza, carta, farol, gota, cuenco, cuenco2, hoja, nube, puerta, casa_vacia, puente, página, desagüe.
- **Vegetación:** agrupada en jardines, grietas y bordes; nunca dispersa sin motivo.
  - Hierba azul (`#283D6B` → `#8094DB`), enredaderas malva, árboles de hoja azul o malva.
  - El Árbol Antiguo es el único árbol petrificado.

---

## 6. Personajes

Iriel, Elian, Mara, Nerea y Silas son almas humanas. Usan `M_Ruinas_Alma`, tienen siluetas distintas y accesorios propios.

| Personaje | Ubicación |
|---|---|
| Iriel | Atrio |
| Elian | Estribo sur del Puente |
| Mara | Placita del Barrio y punto `Mara_Plaza` |
| Nerea | Mirador oeste del Acueducto |
| Silas | Junto al atril del Archivo |

**Cada personaje:**
- Está en `Zxx/Personajes` y es un prefab independiente.
- Tiene un `PuntoDialogo`, en suelo firme frente a él, y una `CamaraDialogo`.

**Personas de los recuerdos:**
- Son figuras humanas genéricas en material de eco, cada una independiente.
- No hay almas de animales. La perrita del Palacio aparece solo a través de objetos (correa, manta, huellas) en `A5_RECUERDO_PERRITA`, inactivo.

---

## 7. Interfaz: recursos locales

`Assets/06_UI/RuinasDelRecuerdo` contiene sprites generados desde los trazos de los símbolos, sin recursos externos:
- `Icono_<símbolo>.png`: encendido, cian con halo.
- `Icono_<símbolo>_Apagado.png`: lavanda.
- `Aro_Interaccion.png`.
- `Pagina_Cuaderno.png`.

No hay HUD funcional: solo los gráficos.

---

## 8. Ajustes respecto al documento maestro

Los ajustes son de escala o de cota, hechos para cumplir el propio documento. No cambian ninguna solución de acertijo.

1. **Acueducto: pasarela a +67 m, no a +35 m.**
   - **Motivo:** en A3 el agua tiene que bajar por gravedad desde el manantial hasta la fuente de los Jardines (+63,4). Con el canal a +35, el agua tendría que subir 28 m.
   - **Cómo queda:** el valle y la base de las pilas siguen a +30 m, la cota del documento. El canal corre sobre arcos colosales de dos órdenes.
   - **Accesos:** desde la Plaza, por un viaducto con dos tramos de escalera; hacia los Jardines, por una rampa del 3,5 %.
   - **Centro de la zona:** (110, 67, 230) en lugar de (110, 35, 220).
2. **Pretiles: colisión de 1,6 m** (ver §5). Es más alta que la malla visible, pero coherente con ella: el documento pide «no exigir saltos ciegos» y que no haya caídas accidentales.
3. **Atajo de los Jardines a la Plaza:** en el presente está derrumbado y cerrado con pretiles, sin callejón sin salida. Se abre con A3 (`A3_ATAJO_Restaurado` + `A3_PUERTA_ATAJO`).
4. **Puertas con requisito.** Son hojas cerradas con colisión y se documentan en el inventario (`Cerrada. Abrir: rotación Y local ±100°. Requisito: …`):
   - `A2_PUERTA_ACUEDUCTO`, `A2_PUERTA_ARCHIVO`, `A3_PUERTA_ARCHIVO`, `A3_PUERTA_ATAJO`, `A4_PUERTA_PALACIO`, `Puerta_JardinPalacio`.

---

## 9. Qué se evitó de la Bahía

| Problema de Bahía | Solución en las Ruinas |
|---|---|
| Colisiones invisibles o que no coinciden con lo visible | Colisión simplificada generada desde la misma geometría. Las variantes llevan la suya como hijo; nada invisible está activo al cargar. |
| Zonas demasiado oscuras para jugar | Luz direccional blanca más relleno y ambiente trilight claro. La verificación mide el brillo medio de cada vista y marca las que quedan por debajo de 0,16. |
| Objetos de acertijo fundidos con el escenario | Cada objeto que se mueve o aparece es independiente, tiene el ID del documento y su `PuntoInteraccion` y `Camara`. |
| Rutas confusas | Pavimento claro continuo, faroles, hitos visibles desde lejos y ningún callejón sin salida. |
| Caídas accidentales | Pretiles con colisión de 1,6 m. La única caída es el abismo intencional del Puente y de la grieta del Atrio, y en ambos se llega a suelo firme sin salto obligatorio. |

---

## 10. Rendimiento (objetivo: Intel UHD 620)

**Medidas tomadas:**
- Una pieza por grupo lógico, con submallas por material: pocas llamadas de dibujo.
- Materiales compartidos, con el color en los vértices; 15 materiales base más los halos por color.
- Estático marcado `BatchingStatic | OccludeeStatic`.
- Luces puntuales sin sombras, solo en uno de cada dos faroles (uno de cada tres en el Archivo).
- Niebla y haces sin texturas.
- Motas en 9 emisores de como máximo 220 partículas.
- Montañas sin sombras.

- Vegetación al 60 % de densidad (`Mundo3.DensidadVegetacion`).
- Agujas lejanas cortadas a −60 m (su pie queda dentro del mar de niebla).
- Una sola capa de mar de niebla.

**Medido en Unity sobre una Intel UHD Graphics 620 (Direct3D 11).** Es el tiempo de pared de `Camera.Render` a 1280 × 720 con posproceso, como mediana de 7 renders: orientativo, no es un perfil en juego.

| Escena | Tiempo |
|---|---|
| Ruinas, media por vista | 47–66 ms según la pasada (el portátil varía mucho entre pasadas) |
| Bahía, misma medida | 27 ms |
| El Rescoldo, misma medida | 39 ms |

En el diagnóstico (`DIAGNOSTICO_RENDIMIENTO.md`), sombras del sol y follaje son los dos ingredientes que más pesan: unos 5–10 ms cada uno. La sombra la fija el asset URP global (50 m, 4 cascadas, 2048), que no se ha tocado.

Pendiente: dividir las piezas más grandes (Z08_Salon, 80k triángulos; vegetación por zona) para que el recorte por cámara y por cascada sea más fino.

`VERIFICACION.md` recoge los triángulos, renderers, luces, el recorrido físico y el tiempo de cada vista.
