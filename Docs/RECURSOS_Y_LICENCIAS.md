# Recursos y licencias del Mundo 1

Todos los recursos del Mundo 1 son originales de este proyecto, salvo la tipografía de la interfaz de la Bahía (Cormorant Garamond, licencia libre SIL OFL 1.1, añadida el 2026-11-27). No se ha usado ningún recurso de pago.

| Recurso | Ruta | Origen | Cómo regenerarlo |
|---|---|---|---|
| Modelos 3D | `Assets/04_Models/Mundo1` | Generados con scripts de Blender 4.3 | `Tools/Blender/build_all.py` |
| Islas y vegetación dispersa | Se generan al cargar la escena | Código C# con semilla | `ProceduralIsland`, `ScatterField` |
| Música y efectos | `Assets/05_Audio/Mundo1` | Síntesis con Python y numpy; conversión a OGG con el módulo de audio de Blender | `Tools/Audio/make_audio.py` y `Tools/Audio/convert_ogg.py` |
| Textura de ruido | `Assets/03_Materials/Mundo1/T_Ruido.png` | Generada por script | `Tools/make_textures.py` |
| Shaders | `Assets/03_Materials/Mundo1/Shaders` | Escritos para este proyecto | No aplica |
| Fuente de la interfaz (menús y otros mundos) | `LegacyRuntime.ttf` | Incluida con Unity | No aplica |
| Fuente de la interfaz de la Bahía | `Assets/06_UI/Fuentes/CormorantGaramond-*.ttf` | Cormorant Garamond, © 2015 The Cormorant Project Authors, SIL Open Font License 1.1 (texto en `OFL_CormorantGaramond.txt`). Descargada de fontsource (subconjunto latino, pesos 600, 700 y 500 cursiva) | No aplica |

## Cómo regenerar el mundo

```bash
blender -b --factory-startup --python Tools/Blender/build_all.py
python Tools/Audio/make_audio.py
blender -b --factory-startup --python Tools/Audio/convert_ogg.py
python Tools/make_textures.py
```

Después, en Unity: **Huellas de Luz → Mundo 1 → Construir mundo y menú**.

## Pruebas por línea de comandos

Con el Editor cerrado:

| Script | Qué hace |
|---|---|
| `Tools/playtest.sh <log> [semilla]` | Juega el mundo completo en Play Mode con un bot y física real |
| `Tools/capture.sh <carpeta> -shot nombre:x,y,z:x,y,z` | Toma capturas de la escena |

El menú **Huellas de Luz → Mundo 1 → Validar semillas** comprueba 200 semillas de la ruta y de los muros.
