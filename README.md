# Tenis 3D

Trabajo de **Imagen Digital** (Grado en Ingeniería Informática, Universidad de Extremadura, curso 2026/27).

Hecho por **Hugo Muñoz Romero** y **Gledson De Araujo**.

![Partido en pista dura](docs/capturas/partido_dura.jpg)

## Qué es esto

Es un juego de tenis en 3D hecho en Unity. Es la continuación de nuestro primer trabajo de la asignatura: un tracker de tenis con OpenCV (solo visión clásica, nada de IA) que, a partir de vídeos de partidos grabados con cámara fija, detecta la pista y saca la posición en metros de cada jugador en cada fotograma.

La idea de este segundo trabajo era darle un uso a esos datos: que los rivales del juego **jueguen como los jugadores reales de los vídeos**. En concreto:

- La velocidad de cada rival es la velocidad máxima que medimos en su partido.
- Entre punto y punto se coloca en posiciones reales del jugador del vídeo.
- El entrenador del club lee los CSV y te da consejos con esas estadísticas.
- Y al revés: el juego puede grabar sus propios partidos junto a la posición exacta de todo (`verdad.csv`) para pasárselos a nuestro OpenCV y medir cuánto se equivoca el tracker.

Más detalles de esto en [docs/opencv.md](docs/opencv.md).

## Qué tiene el juego

- **Torneo en un polideportivo** en tercera persona: tres pistas (tierra batida, pista dura y césped), cada una con un rival (Tsitsipas, Djokovic y Monfils). Primero se le gana en normal, luego hay revancha en difícil y si ganas, ceremonia con trofeo.
- **Gran final en el estadio central** contra Federer «Su Majestad». Se desbloquea al ganar las tres pistas en normal y en difícil.
- **Partida rápida** desde el menú: eliges rival, pista, hora (día o noche), clima y dificultad.
- **1 contra 1** en la pista de exhibición, con pantalla dividida y dos mandos.
- **Golpe cargado** (barra con zona verde) y cinco golpes: plano, liftado, cortado, dejada y globo. Cada superficie hace botar la pelota de forma distinta.
- **Clima**: viento que empuja la pelota, lluvia (el juez suspende el partido y sale la lona) y modo noche con focos.
- **Ambiente**: público, juez de silla, recogepelotas, videomarcador, sorteo con moneda, ojo de halcón y celebraciones. En tierra batida, si el ojo de halcón da una bola fuera, el juez baja de la silla a mirar la marca como en los torneos de verdad.
- **El club**: entrenador al que le puedes preguntar cosas, minijuegos (dianas, máquina lanzapelotas y 20 golpes seguidos), tienda de equipación (solo estética) y sala de trofeos con tus vitrinas, fotos de tus victorias y una galería.

| | |
|---|---|
| ![Polideportivo](docs/capturas/polideportivo.jpg) | ![Noche y lluvia en tierra](docs/capturas/noche_lluvia_tierra.jpg) |
| ![Sorteo con moneda](docs/capturas/sorteo.jpg) | ![Sala de trofeos](docs/capturas/sala_trofeos.jpg) |

## Cómo abrirlo

1. Unity **6000.6.8f1** (Unity 6). Con otra versión de Unity 6 debería funcionar, pero es la que hemos usado.
2. Abrir la carpeta del proyecto desde Unity Hub. La primera vez tarda un rato porque tiene que importar todo.
3. Abrir la escena `Assets/Scenes/Tenis.unity` y darle a **Play**. Recomendamos poner la vista Game en *Play Maximized*.

No hay que configurar nada más. La escena solo tiene un objeto vacío con el componente `TenisJuego` y todo lo demás (pistas, gradas, luces, menús, personajes…) se construye por código al darle a Play. Si por lo que sea la escena no tiene ese objeto, `TenisJuego` se añade solo.

Paquetes que usa (vienen en `Packages/manifest.json`, Unity los descarga solo): Universal Render Pipeline, Input System y Recorder (este último solo para generar los vídeos para OpenCV desde el editor).

### Los personajes de Mixamo

Los personajes (`Assets/TenisReplay/Resources/Personajes/`) son de [Mixamo](https://www.mixamo.com) y su licencia no deja redistribuir los archivos, así que **no están en el repositorio** (están en el `.gitignore`). Sin ellos el juego funciona igual: se usa el tenista que modelamos nosotros (`Resources/Tenista/Tenista_Animado.fbx`) y, si faltara también, un muñeco hecho con primitivas.

Para tenerlos hay que descargarlos de Mixamo (Shannon, Bryce, Remy, Joe, Sophie y Megan, en FBX Binary y T-pose) y pasarlos por el script de Blender de la carpeta [Herramientas](Herramientas/README.md), que los escala, les pone la raqueta y les crea las 9 animaciones.

## Controles

| | Teclado | Mando |
|---|---|---|
| Moverse | WASD / flechas | Stick izquierdo |
| Correr (paseando) | Shift | R2 |
| Cámara (paseando) | Botón derecho + ratón | Stick derecho |
| Interactuar | E | ✕ |
| Golpes (mantener para cargar) | Espacio plano · J liftado · K cortado · L dejada · I globo | ✕ · ○ · □ · R1/L1 · △ |
| Apuntar al golpear | ← → a los lados, ↑ profundo, ↓ corto | Stick izquierdo |
| Cambiar cámara | C | |
| Mapa de calor | M | |
| Golpe automático | G | |
| Grabar para OpenCV | R | |
| Pausa / menú | P / Esc | OPTIONS |

En el editor hay dos atajos que hicimos para nosotros: **F9** guarda una captura de pantalla en la carpeta `Capturas/` y **F8** hace que el juez baje a revisar una marca (para enseñarlo sin esperar a que salga una bola dudosa).

## Estructura del proyecto

```
Assets/
  Scenes/Tenis.unity          la única escena (vacía, todo se crea por código)
  TenisReplay/
    Scripts/                  todo el código del juego (43 scripts)
    Editor/                   herramientas del editor (URP, grabar vídeo, capturas, probar juez)
    Resources/
      Partidos/               los CSV que sacamos con OpenCV
      Personajes/             personajes de Mixamo (no están en el repo)
      Tenista/                nuestro tenista y la pelota
      Texto3D.shader          shader de los textos 3D
    Graficos/                 assets de URP (los crea ConfigurarGraficos.cs)
    Tests/                    pruebas automáticas (Test Runner)
Herramientas/                 scripts de Blender para los personajes y animaciones
Grabaciones/                  partidos grabados con R (vídeo + verdad.csv); se crea al grabar y no se sube al repo
docs/                         documentación
```

## Documentación

- [docs/arquitectura.md](docs/arquitectura.md): cómo está organizado el código y qué hace cada script.
- [docs/opencv.md](docs/opencv.md): la relación con el trabajo de OpenCV, el formato de los CSV y la grabación de vídeos.
- [docs/jugabilidad.md](docs/jugabilidad.md): física de la pelota, golpes, superficies, IA del rival y reglas.
- [docs/problemas.md](docs/problemas.md): problemas que nos fuimos encontrando y cómo los solucionamos.
- [docs/ampliar.md](docs/ampliar.md): cómo añadir una pista, un rival o un personaje nuevo.

Todo el código está comentado en español.

## Créditos

- Personajes: [Mixamo](https://www.mixamo.com) (Adobe). Sus archivos no están en el repositorio por su licencia.
- Tenista propio, animaciones (generadas con los scripts de `Herramientas/`), código, pistas, sonidos (sintetizados por código) y capturas: hechos por nosotros.

## Pruebas

En `Assets/TenisReplay/Tests/` hay pruebas de modo edición (Window → General → Test Runner → EditMode). Comprueban el marcador (iguales, ventaja, cambio de saque), las líneas, que el ojo de halcón coincide con las reglas, que el tiro llega donde se apunta y pasa la red, y que cada superficie bota como debe.

## Cosas que se nos quedaron fuera

Ideas que teníamos y que no nos dio tiempo a hacer: modo juez (cantar tú las bolas), pistas locas (hielo, pelota gigante…), estaciones del año según la fecha real, opciones de accesibilidad, ciclo de día y noche en directo y partidos de dobles.
