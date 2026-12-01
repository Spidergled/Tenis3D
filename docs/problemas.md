# Problemas que nos encontramos

Apuntamos aquí los problemas más gordos que fueron saliendo y cómo los arreglamos, por si a alguien le pasa lo mismo (o por si nos preguntan).

## El público hundía los FPS

Al principio cada espectador era un personaje completo con su esqueleto y sus animaciones. Con unas 150 personas de unos 55.000 triángulos cada una el polideportivo iba a muy pocos fotogramas.

**Solución:** como el público casi no se mueve, cada modelo se "hornea" una vez en su pose con `SkinnedMeshRenderer.BakeMesh` y todos los espectadores de ese modelo comparten esa malla fija. Para que aplaudan se hornean tres poses y se van alternando, como un flipbook. Está en `Publico.cs`.

## Grabar el vídeo para OpenCV daba tirones

Con el Recorder grabando mientras se jugaba, el juego iba a saltos y el vídeo salía mal.

**Solución:** separarlo en dos pasos. Jugando solo se apuntan números en `verdad.csv` (no cuesta nada) y luego, sin nadie jugando, `GeneradorVideo.cs` vuelve a reproducir la partida fotograma a fotograma y se graba tranquilamente a 30 fps.

## Los textos 3D se veían a través de las paredes

Los carteles hechos con `TextMesh` se veían desde fuera de la sala de trofeos, atravesando la pared. El material de fuente que trae Unity no hace la prueba de profundidad.

**Solución:** un shader propio (`Resources/Texto3D.shader`) que sí respeta la profundidad. Después los textos salían muy pálidos porque el proyecto trabaja en espacio de color lineal, así que el shader también convierte el color de gamma a lineal.

## El oro se veía negro

El trofeo y la moneda del sorteo salían casi negros. Les habíamos puesto metálico al máximo y, sin nada alrededor que reflejar, un metal puro se ve oscuro.

**Solución:** metálico a 0,3 más un poco de emisión dorada.

## Demasiadas luces de noche

Con los focos de las pistas, el estadio y las farolas, en modo noche no se encendían todas: el renderizado "Forward" normal de URP tiene un límite de luces por objeto.

**Solución:** pasar el renderer a **Forward+** (lo configura `Editor/ConfigurarGraficos.cs`).

## Las fotos de la galería salían en blanco o en negro

Las fotos de la galería se hacen con una cámara que renderiza a una textura. Llamando a `Camera.Render()` a mano con URP algunas salían vacías.

**Solución:** dejar la cámara activa unos instantes con su `targetTexture` (URP la renderiza sola) y luego desactivarla y borrar el plató. La textura se queda con la última imagen.

## El segundo mando no respondía

Con dos mandos para el 1 contra 1, el segundo aparecía conectado pero no movía nada (en el Input Debugger no mandaba datos). No era del código: era el cable. Con otro cable funcionó.

## Ropa teñida que quedaba mal

Para que cada rival tuviera su color teñimos la ropa con `MaterialPropertyBlock`. Solo queda bien en ropa blanca, así que en `Polideportivo.Configuracion` hay un `tenir` para decidir a quién se le tiñe y a quién no.

## La repetición 3D que quitamos

Tuvimos un modo para ver un punto real en 3D con los jugadores moviéndose según el CSV. Como no tenemos la pelota en 3D (está en píxeles), solo se veía a dos personas corriendo y no aportaba mucho, así que lo quitamos y nos centramos en la parte jugable.
