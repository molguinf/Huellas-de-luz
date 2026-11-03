# Recursos y licencias del Mundo 1

Todos los recursos del Mundo 1 son originales de este proyecto. No se ha usado ningún recurso externo, de pago ni con licencia de terceros.

| Recurso | Ruta | Origen | Cómo regenerarlo |
|---|---|---|---|
| Modelos 3D | `Assets/04_Models/Mundo1` | Generados con scripts de Blender 4.3 | `Tools/Blender/build_all.py` |
| Islas y vegetación dispersa | Se generan al cargar la escena | Código C# con semilla | `ProceduralIsland`, `ScatterField` |
| Música y efectos | `Assets/05_Audio/Mundo1` | Síntesis con Python y numpy; conversión a OGG con el módulo de audio de Blender | `Tools/Audio/make_audio.py` y `Tools/Audio/convert_ogg.py` |
| Textura de ruido | `Assets/03_Materials/Mundo1/T_Ruido.png` | Generada por script | `Tools/make_textures.py` |
| Shaders | `Assets/03_Materials/Mundo1/Shaders` | Escritos para este proyecto | No aplica |
| Fuente de la interfaz | `LegacyRuntime.ttf` | Incluida con Unity | No aplica |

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
