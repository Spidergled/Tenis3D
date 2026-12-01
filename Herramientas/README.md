# Herramientas (Blender)

Scripts de Python para Blender que usamos para preparar los personajes y crear las animaciones. No hacen falta para jugar: los FBX que generan ya están en `Assets/TenisReplay/Resources`.

## preparar_personaje.py

Coge un personaje de Mixamo y lo deja listo para el juego:

1. Lo importa (tiene que estar descargado en **FBX Binary** y **T-pose**, sin animación).
2. Deja el esqueleto en metros y lo escala para que todos midan lo mismo (1,65 m hasta la base de la cabeza, como nuestro tenista).
3. Se queda solo con la textura de color de cada material y la reduce. Si el material tenía transparencia (pelo, pestañas) la mete en el canal alfa y le añade `_Alpha` al nombre, y el juego lo convierte en recorte al cargarlo.
4. Le pone la raqueta de nuestro tenista en la mano derecha.
5. Crea las animaciones con `animar_en_blender.py` y exporta el FBX.

```
blender --background --python preparar_personaje.py -- <mixamo.fbx> <salida.fbx> <altura_cabeza_m> <textura_px> [raqueta.fbx] [carpeta_renders]
```

## animar_en_blender.py

Crea las **9 animaciones** (Espera, Correr, Derecha, Revés, Saque, Caminar, Sentado, Aplaudir y Trofeo) poniendo poses clave en los huesos del esqueleto de Mixamo y exporta el FBX. Las rotaciones se definen sobre los ejes del mundo en la pose de reposo, así sirven para cualquier personaje con ese esqueleto.

```
blender --background --python animar_en_blender.py -- <Tenista.blend> <salida.fbx> [carpeta_renders]
```

Si se le pasa una carpeta de renders, saca imágenes de cada animación para revisarlas sin abrir Unity. `personajes.jpg`, `animaciones.jpg` y `animaciones_shannon.jpg` son esas imágenes.
