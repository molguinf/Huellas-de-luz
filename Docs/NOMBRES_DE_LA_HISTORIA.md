# Nombres de la historia

Al empezar una partida nueva, el jugador escribe su nombre y el de su perrita. Los dos nombres solo existen para
**dos momentos**: el inicio de la historia y el reencuentro final. En ningún otro sitio deben aparecer.

## Dónde viven

| Qué | Dónde |
| --- | --- |
| Datos | `SaveData.nombreJugador` y `SaveData.nombrePerrita`, dentro de `partida.json` (el guardado de siempre). |
| Acceso | `HuellasDeLuz.Save.NombresDeLaHistoria` (`Assets/01_Scripts/Save/NombresDeLaHistoria.cs`). |
| Pantalla | `PantallaNombre` (`Assets/01_Scripts/UI/PantallaNombre.cs`), abierta por `MainMenu` al elegir «Nueva partida». |
| Vigilancia | Menú **Huellas de Luz › Comprobar uso de los nombres** (`Editor/NombresDeLaHistoriaUso.cs`). |

- **Nueva partida**: se pregunta primero «Antes de comenzar, ¿cómo te llamas?» y después «¿Y cómo se llama tu
  perrita?». La partida anterior no se borra hasta confirmar el segundo nombre. Al confirmar se escribe
  `partida.json` enseguida, así que los nombres se conservan aunque se cierre el juego antes del primer guardado
  automático.
- **Continuar**: nunca vuelve a preguntar.
- **Reiniciar mundo** (pausa): reinicia el progreso pero conserva los nombres (`GameState.RestartProgress`).
- **Cambio de mundo**: Rescoldo y Ruinas guardan su estado aparte y no tocan los nombres. `GameState` sigue en
  memoria y en `partida.json`.
- **Partidas antiguas**: no tienen los campos y cargan con `""`. No hace falta migrar nada (`FormatVersion` sigue en 1).
  El juego funciona igual sin nombres.
- **Validación**: hasta 20 caracteres; letras latinas con tildes, ñ, ü, ç…; espacios, guiones, apóstrofos y puntos.
  Los espacios sobrantes se quitan y una tilde suelta se une a su letra. Lo que no podría ser un nombre (cifras,
  símbolos, `<etiquetas>`) no llega a escribirse en el campo.

## Inicio

`BahiaSecuencias.Despertar`, una sola vez por partida: sobre el negro y antes del título «Huellas de luz», aparece
solo el nombre, en cursiva y en oro: «Inés…». Sin diálogo ni explicación: como alguien que te llama mientras
despiertas. Si la partida no tiene nombre, el despertar es el de siempre.

## Reencuentro final (por construir)

La cinemática aprobada todavía no existe en el proyecto. Cuando se construya, el nombre se recupera así:

```csharp
using HuellasDeLuz.Save;

if (NombresDeLaHistoria.ParaElReencuentro(out string jugador, out string perrita))
{
    // versión con nombres
}
else
{
    // versión sin nombres (partidas antiguas): tiene que funcionar igual de bien
}
```

`NombresDeLaHistoria.Jugador` y `NombresDeLaHistoria.Perrita` también se pueden leer por separado (`HayJugador`,
`HayPerrita`).

### Cómo usarlo para que no parezca una simple sustitución

- **Una sola vez cada nombre.** Que no se repitan en varias líneas. Su fuerza está en haberlos oído solo al principio.
- **Que el nombre de la perrita y el de la protagonista cierren el arco.** El juego empieza con su nombre en el negro.
  El reencuentro puede responder a ese momento, con el mismo tratamiento (cursiva, oro, solo en pantalla, con silencio
  alrededor) y no dentro de una caja de diálogo.
- **Escribir a mano las dos versiones**, con nombres y sin nombres, en lugar de una plantilla con huecos
  («Hola, {nombre}»). La frase sin nombre no debe sentirse como la versión «a la que le falta algo».
- **Tiempo y silencio.** Sin máquina de escribir y sin otros textos en pantalla. Dejar una pausa antes y después y
  bajar la música, como en el despertar.
- **Mostrar el nombre tal cual se escribió**: sin forzar mayúsculas, sin traducir y sin adivinar el género a partir
  de él.
- **Prever nombres largos** (hasta 20 caracteres, con espacios): la línea tiene que caber en 1920×1080 con la talla
  que se elija.

### Al implementarla

1. Añadir el script de la cinemática a `Permitidos` en `Editor/NombresDeLaHistoriaUso.cs`, y solo ese.
2. Ejecutar **Huellas de Luz › Comprobar uso de los nombres**.

## Lo que no debe hacerse

Usar los nombres en diálogos normales, conversaciones con almas o con el guardián, objetivos, mapa, Cuaderno, nombres
de mundos, avisos o carteles. Tampoco cambiar el nombre interno de la protagonista: en el proyecto sigue siendo «la
protagonista».
