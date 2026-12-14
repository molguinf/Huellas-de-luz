# Personaje_Etapa03 — importación en Unity

## Contenido

| Archivo | Uso |
|---|---|
| `Personaje_Etapa03.fbx` | Armature (67 huesos deformadores) + 3 mallas + 3 clips de animación |
| `Textures/T_Personaje_BaseColor.png` | Color (sRGB), 4096×4096 |
| `Textures/T_Personaje_Normal.png` | Normal map (convención OpenGL, la misma que Unity), 4096×4096 |
| `Textures/T_Personaje_MetallicSmoothness.png` | **Para URP/Standard**: Metallic en R, Smoothness (= 1 − Roughness) en A |
| `Textures/T_Personaje_Metallic.png`, `T_Personaje_Roughness.png` | Mapas originales por separado (referencia / otros shaders) |

Clips incluidos en el FBX (Unity los muestra como `Personaje_Armature|<nombre>`):

| Clip | Fotogramas (24 fps) | Duración | Bucle | Velocidad de avance sin patinaje |
|---|---|---|---|---|
| Caminar | 1–25 | 1,00 s | Sí | **0,323 m/s** |
| Correr | 1–17 | 0,667 s | Sí | **1,042 m/s** |
| Saltar | 1–42 | 1,71 s | No | despegue f15, aterrizaje f27, vuelo ≈ 0,31 m |
| Idle | 1–121 | 5,00 s | Sí | quieto: pies fijos; 2 respiraciones por ciclo |

Las animaciones están **en el sitio** (sin desplazamiento horizontal): el controlador del juego mueve al personaje.
Si la velocidad del juego es otra, ajusta `Animator.speed = velocidadJuego / velocidadClip` para que los pies no patinen.

## Pasos de importación

1. Copia la carpeta `Exportaciones/Unity` completa (FBX + `Textures`) dentro de `Assets/` (por ejemplo `Assets/Personaje/`).
2. **Texturas** (seleccionar cada PNG en el Inspector):
   - `T_Personaje_BaseColor`: Texture Type *Default*, **sRGB activado**.
   - `T_Personaje_Normal`: Texture Type **Normal map**.
   - `T_Personaje_MetallicSmoothness`, `T_Personaje_Metallic`, `T_Personaje_Roughness`: **sRGB desactivado**.
   - Max Size 4096 (o menos si el rendimiento lo requiere).
3. **FBX → pestaña Model**: Scale Factor 1, *Convert Units* activado, *Import BlendShapes* desactivado
   (no hay), Normals *Import*, Tangents *Calculate Mikktspace*.
4. **FBX → pestaña Rig**:
   - Animation Type **Humanoid**, Avatar Definition *Create From This Model*, Skin Weights *Standard (4 Bones)*.
   - Pulsa **Configure…** y comprueba el mapeo (los nombres son estilo Mixamo, Unity los asigna solo):
     Hips · Spine · Chest = Spine1 · Upper Chest = Spine2 · Neck · Head · Shoulder = Left/RightShoulder ·
     Upper Arm = Left/RightArm · Lower Arm = Left/RightForeArm · Hand · Upper Leg = Left/RightUpLeg ·
     Lower Leg = Left/RightLeg · Foot · Toes = Left/RightToeBase. No hay dedos (opcionales en Humanoid).
   - La pose de reposo es una **pose A** (brazos ~38° bajo la horizontal): en Configure usa
     **Pose → Enforce T-Pose** y luego *Apply*.
5. **FBX → pestaña Animation** (para cada clip):
   - Renombra `Personaje_Armature|Caminar` → `Caminar`, etc.
   - Caminar, Correr e Idle: **Loop Time** y **Loop Pose** activados. Saltar: sin bucle.
   - Root Transform Rotation: *Bake Into Pose*, Based Upon *Body Orientation*.
   - Root Transform Position (XZ): *Bake Into Pose* (los clips están en el sitio).
   - Root Transform Position (Y):
     - Caminar/Correr/Idle: *Bake Into Pose*, Based Upon **Feet**.
     - Saltar: si quieres que **la animación** haga la altura del salto → *Bake Into Pose* activado.
       Si el salto lo hace **la física** del controlador → *Bake Into Pose* desactivado y *Apply Root Motion*
       desactivado en el Animator (el cuerpo no subirá dos veces).
   - **Mask**: deja *Create From This Model* con todos los transforms incluidos. Así los huesos que no son
     humanoides (falda, poncho, pelo, alas) conservan su movimiento secundario horneado.
6. **Material** (URP *Lit*): FBX → pestaña Materials → *Extract Materials…*, después en el material:
   Base Map = `T_Personaje_BaseColor`, Metallic Map = `T_Personaje_MetallicSmoothness`
   (Smoothness Source = *Metallic Alpha*), Normal Map = `T_Personaje_Normal`.

## Limitaciones conocidas

- El movimiento secundario (falda, poncho, alas, pelo) está **horneado** solo en estos 4 clips. Otras animaciones
  (por ejemplo, retargets de Mixamo) moverán el cuerpo, pero la falda y el poncho se quedarán rígidos. Para eso
  haría falta un sistema de huesos dinámicos en tiempo de ejecución, que no se ha añadido (pendiente de decidir).
- Con los brazos levantados hacia delante más de ~60°, el poncho se estira de forma visible.
- Con las rodillas muy flexionadas (muslo > ~65°), las rodillas se marcan a través de la falda delantera.
- No se ha probado dentro de Unity: la verificación se hizo reimportando el FBX en Blender (ver informe).

## Caminar y Correr rehechos (noviembre 2026)

Los clips Caminar y Correr de este FBX avanzaban demasiado poco y los pies patinaban a la velocidad del juego.
Ahora se usan los de `Personaje_Etapa03_Locomocion.fbx` (solo esqueleto y clips, 60 fps), generados con
`Tools/Blender/Protagonista/animar_locomocion.py` para avanzar exactamente 1,8 m/s (caminar) y 7 m/s (correr)
con la protagonista a 1,7 m. Unity los importa como Humanoid copiando el Avatar de este modelo; los originales
quedan como `Caminar_Original` y `Correr_Original`. Si cambian las velocidades del PlayerController, hay que
cambiarlas en el script y volver a exportar.
