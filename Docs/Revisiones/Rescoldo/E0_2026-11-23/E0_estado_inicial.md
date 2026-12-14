# El Rescoldo — E0: estado inicial (2026-11-23)

Etapa de diagnóstico autorizada por la usuaria. **Solo lectura** respecto a escenas, scripts, prefabs y recursos:
esta carpeta es lo único que se ha creado. No se abrió Unity, no se ejecutó ningún constructor, captura ni autotest.

## Archivos de esta carpeta

| Archivo | Contenido | Cómo se obtuvo |
|---|---|---|
| `linea_base_sha256.json` | SHA-256 de 1.357 archivos de `Assets`, `ProjectSettings`, `Packages`, `Tools` y `Docs` (sin cachés). Grupos: 519 de Bahía, 33 del personaje compartido, 151 de El Rescoldo | Lectura de disco. Es el árbol de trabajo actual, **con cambios sin commit**, no el commit `HEAD` |
| `geometria_fbx.json` | Vértices, triángulos y tamaño de cada malla de `Assets/04_Models/Rescoldo` | Importación en memoria en Blender 4.3 (`--factory-startup`), sin guardar nada |
| `metricas_capturas_previas.json` | Luminancia, contraste, saturación y porcentaje de píxeles cálidos de las 15 capturas guardadas | PIL sobre las capturas del 16-nov (`Ojo/`, `Correccion/`), reducidas a 320×180 |

## Geometría (FBX de El Rescoldo)

| Malla | Triángulos | Colisión (según `RescoldoBuilder.Place`) |
|---|---:|---|
| Rescoldo_Pared (+ Corona) | 127.658 + 12.586 | Sí |
| Rescoldo_Ojo | 115.200 | Sí |
| Rescoldo_Suelo | 100.258 | Sí |
| Rescoldo_Hitos (+ Brasas, Alba) | 18.252 + 36 | No |
| Rescoldo_Almas | 10.592 | No |
| Rescoldo_Ojo_Atrezo (+ Costra) | 1.119 + 958 | Sí |
| Rescoldo_Luz_Ojo | 448 | No |
| **Total** | **≈387.000** | 4 FBX con MeshCollider, unos 357.000 triángulos con colisión |

Las tres mallas con más colisión (Pared, Ojo y Suelo) son las que más conviene no volver a generar sin medir.

## Valores serializados en `Mundo2_Rescoldo.unity`

- **AtmosferaRescoldo:**
  - luz alta: color (0.50, 0.50, 0.62), fuerza 0.55, dirección (0, 0.62, 0.78);
  - cenit (0.075, 0.065, 0.10); suelo (0.07, 0.045, 0.045);
  - brasa (1, 0.36, 0.12), fuerza 1.5; Herida con radio 95, boca −6 y alcance 75;
  - aire: color (0.16, 0.13, 0.16), aire alto (0.30, 0.28, 0.36), densidad 0.0032, caída con la altura 0.010, calidez baja 0.9.
- **Luces:** dos direccionales sin sombras. Brasa con intensidad 0.77 y color (1, 0.36, 0.12); alta con intensidad 0.88 y color (0.5, 0.5, 0.62).
- **RenderSettings:** niebla de Unity desactivada (la niebla está en el shader), ambiente en modo 1 y skybox `M_Rescoldo_Cielo`.
- **Ceniza:** un sistema de partículas, máximo 3.000 partículas, vida 16 s.
- **LimiteDeVista:** centro (40, 0, −235), radio 70 m, aparición (40, −0.38, −235).
- **LlegadaRescoldo:** 7 s, avance (0, 0.25, 1.6), mirada que sube 3.
- **Rescoldo_VolumeProfile:**
  - viñeta 0.34;
  - post-exposición +0.15, contraste 16, saturación 2;
  - tonemapping en modo 1;
  - bloom con umbral 0.7, intensidad 0.85 y dispersión 0.72.
- **Calidad activa:** índice 1 («PC»). El asset URP del PC tiene HDR activo, MSAA 1 (desactivado), escala de render 1 y sombras principales soportadas.

## Métricas de las capturas previas (16-nov)

| Captura | Luminancia | Contraste | % cálido | Lectura |
|---|---:|---:|---:|---|
| Correccion/juego_* (cámara de juego, 5 vistas) | 147–167 | 33–60 | **66–89 %** | La columna de llegada baña casi toda la imagen de juego |
| Ojo/01_llegada | 127 | 57 | 44 % | La columna ocupa media imagen |
| Ojo/07_llano_y_sentados | 78 | **22** | 0 % | Plano y gris: la pared en bandas domina |
| Ojo/09_escala_general | 73 | **22** | 0 % | Todo en un mismo valor medio |
| Ojo/04_tele_escala_rota | 111 | 22 | 86 % | Teleobjetivo: niebla cálida uniforme |

Los valores son orientativos: las capturas `Ojo/` son renders de editor fuera de Play Mode, y las `Correccion/`, de juego. Sirven para comparar antes y después **con el mismo método**.

## Lo que E0 no pudo medir

- **Capturas nuevas y rendimiento real.** Necesitan Unity, y el proyecto está abierto en tu Editor (un Unity en modo batch no puede abrir el mismo proyecto a la vez). Además, no hay CLI ni paquete Pipeline para controlarlo desde fuera.
- **Efectos de las herramientas disponibles** (pendientes de tu autorización):
  - `RescoldoCapturas.Capturar`:
    - escribe PNG en la carpeta `-out`;
    - abre la escena y publica los globales del shader;
    - mueve en memoria los emisores de partículas y crea y destruye una cámara temporal.
    - No guarda la escena. Desde el menú pregunta antes si guardar la escena abierta.
  - `RescoldoOjoAutotest` (`-rescoldotest -report … -fotos …`):
    - escribe el informe y las fotos en las rutas indicadas;
    - mide los FPS en reposo, en batch y solo como referencia;
    - `ProgresoRescoldo` puede escribir `rescoldo_ui_autotest.json` o `rescoldo_estado_v1.json` en `persistentDataPath`, fuera del proyecto.
