# Relación con el trabajo de OpenCV

## El primer trabajo

El primer trabajo de la asignatura fue `tenis_cv`, un programa en Python con OpenCV que analiza vídeos de partidos de tenis grabados con cámara fija. La norma era usar solo visión clásica (nada de redes neuronales, MediaPipe, etc.). A grandes rasgos hace esto:

1. **Fondo**: mediana de muchos fotogramas para tener la pista sin jugadores.
2. **Líneas de la pista**: top-hat morfológico + filtro HSV + transformada de Hough probabilística.
3. **Homografía**: con las esquinas de la pista y RANSAC calcula la transformación de píxeles a metros reales.
4. **Jugadores**: resta de fondo, operaciones morfológicas y contornos. El punto de los pies se pasa a metros con la homografía.
5. **Pelota**: diferencia de tres fotogramas y filtros de tamaño y brillo.
6. **Salida**: `posiciones.csv`, el mapa de calor, el minimapa y algunas métricas.

## El formato de los CSV

Los CSV de `Assets/TenisReplay/Resources/Partidos/` son copias de `salida/<video>/posiciones.csv`:

```
fotograma, segundo, fondo_x_m, fondo_y_m, cerca_x_m, cerca_y_m, pelota_x_px, pelota_y_px
```

- `fondo` es el jugador del fondo de la imagen y `cerca` el de abajo.
- Las posiciones de los jugadores están en metros sobre la pista: x de 0 a 10,97 (ancho) e y de 0 a 23,77 (largo, 0 es el fondo lejano).
- La pelota está en **píxeles**, porque la homografía solo vale para puntos del suelo y la pelota va casi siempre por el aire.

| CSV | Partido → uso en el juego |
|---|---|
| `video_input8` | Tsitsipas - Rublev → Tsitsipas, rival de tierra batida |
| `video_input2` | Djokovic - Sonego → Djokovic, rival de pista dura |
| `video_input4` | Monfils - Paire → Monfils, rival de césped |
| `video_input3` | Nadal - Dimitrov → Nadal (partida rápida) |
| `video_input6` | Shapovalov - Tiafoe → Shapovalov (partida rápida) |
| `partido_prueba` | Djokovic - Sonego en Viena, el vídeo con el que hicimos las pruebas del primer trabajo |

## Qué hace el juego con esos datos

`DatosPartido.cs` lee el CSV y calcula la distancia y la velocidad de cada jugador igual que `metricas.py`. Con eso:

- **Velocidad del rival**: la máxima que alcanzó en su vídeo, limitada entre 4,5 y 7,5 m/s (el tracker tiene algún pico de ruido y un rival a 9 m/s sería imposible) y multiplicada según la dificultad.
- **Dónde se coloca**: entre punto y punto espera en una de las posiciones reales que tuvo el jugador en el vídeo.
- **El entrenador**: calcula cuánto juega detrás de la línea, cuánto abarca a lo ancho, su velocidad máxima y los metros que recorre por segundo, y te da consejos con eso.
- **Mapa de calor** (tecla M): la misma idea que `mapa_calor.png`, pero pintado en la pista en directo.

Lo que **no** usamos es la pelota: como está en píxeles no sabemos en 3D dónde golpeaba cada jugador ni con qué efecto, así que el rival no puede copiar los golpes del jugador real.

## El camino de vuelta: vídeos para evaluar el tracker

El juego también sirve para probar el tracker, porque en Unity sabemos la posición exacta de todo:

1. En un partido se pulsa **R**. La cámara de TV se queda fija, se quita la interfaz y `Registro.cs` va apuntando en `Grabaciones/verdad_<fecha>.csv` la posición real de los jugadores y la pelota en cada fotograma, con el mismo formato que `posiciones.csv` (y algunas columnas más: altura de la pelota y golpes).
2. Al terminar, en el menú, **GENERAR VÍDEO** vuelve a reproducir esa partida fotograma a fotograma (`GeneradorVideo.cs`) y el Recorder guarda `partida_<fecha>.mp4` a 30 fps.
3. Ese vídeo se pasa por `tenis_cv` y con `comparar.py` se compara su `posiciones.csv` con `verdad.csv`: sale el error del tracker en centímetros.

En nuestra prueba salió un error medio de **34 cm en el jugador cercano y 45 cm en el del fondo**. Tiene sentido que al fondo sea mayor: allí cada píxel del vídeo abarca más metros de pista.

Lo hicimos en dos pasos porque grabar el vídeo mientras se juega hacía que todo fuera a tirones. Esto solo funciona dentro del editor de Unity, porque el Recorder no existe en un ejecutable.

## Añadir un partido nuevo

1. Analizar el vídeo con `tenis_cv`.
2. Copiar `salida/<video>/posiciones.csv` a `Assets/TenisReplay/Resources/Partidos/<nombre>.csv`.
3. Usar ese nombre como CSV del rival (ver [ampliar.md](ampliar.md)).
