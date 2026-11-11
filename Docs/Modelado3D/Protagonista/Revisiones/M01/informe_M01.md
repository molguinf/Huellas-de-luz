# Informe técnico M01: cuerpo base

Blender 4.3.2. Archivo: `Protagonista_M01_CuerpoBase.blend`.

## Resultado

**Sin errores de geometría.**

## Geometría

| Medida | Malla base (nivel 0) | Suavizada (nivel 1) |
|---|---|---|
| Vértices | 1297 | 5200 |
| Caras | 1304 | 5198 |
| Triángulos | 2590 | 10396 |
| Quads | 1286 | 5198 |
| Triángulos sueltos | 18 | 0 |
| N-gons | 0 | 0 |

## Integridad (malla completa con simetría)

| Comprobación | Valor |
|---|---|
| Aristas abiertas | 0 |
| Aristas con más de dos caras | 0 |
| Vértices sueltos | 0 |
| Caras degeneradas | 0 |
| Normales incoherentes | 0 |
| Pares de caras que se cruzan, malla base | 0 |
| Pares de caras que se cruzan, suavizada | 0 |

## Simetría

- Error máximo entre lados, malla base: 0.000000 m
- Error máximo entre lados, suavizada: 0.000000 m
- Centro en X: 0.000000 m

## Dimensiones (suavizada)

| Medida | Valor |
|---|---|
| Altura | 1.653 m |
| Altura en cabezas | 5.97 |
| Ancho con brazos | 1.162 m |
| Fondo | 0.236 m |
| Punto más bajo | 0.0000 m |
| Ancho a la altura de hombros | 0.367 m |
| Ancho a la altura de cintura | 0.188 m |
| Ancho a la altura de cadera | 0.261 m |
| Ángulo del brazo | 45.9° bajo la horizontal |
| Punta del pie | y = -0.132 m |
| Origen del objeto | (0.0, 0.0, 0.0) |
| Medio cuerpo editable | 671 vértices, 1322 aristas |

## Objetos y colecciones

- `PROTA_Cuerpo`: `Prota_Cuerpo`
- `PROTA_Medidas`: `Guia_Seis_Cabezas`, `Guia_Capsula_Juego`, `Guia_Art_Cabeza`, `Guia_Art_Cuello`, `Guia_Art_Pecho`, `Guia_Art_Cintura`, `Guia_Art_Pelvis`, `Guia_Art_Hombro_L`, `Guia_Art_Codo_L`, `Guia_Art_Muneca_L`, `Guia_Art_Cadera_L`, `Guia_Art_Rodilla_L`, `Guia_Art_Tobillo_L`
- `PROTA_Referencias`: `Ref_Pose_A_Frente`, `Ref_Hoja_Personaje`

Modificadores de `Prota_Cuerpo`: `Simetria`, `Suavizado`.
