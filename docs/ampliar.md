# Cómo ampliar el juego

## Un partido nuevo de OpenCV (rival para la partida rápida)

1. Analizar el vídeo con el proyecto `tenis_cv`.
2. Copiar `salida/<video>/posiciones.csv` a `Assets/TenisReplay/Resources/Partidos/<nombre>.csv`.
3. En `DatosPartido.TituloDe` añadir el título, por ejemplo `case "<nombre>": return "Alcaraz - Sinner";`. El rival aparece en el menú con el primer nombre (el jugador del fondo).
4. Opcional: en `DatosPartido.ColoresDe` poner los colores de la pista real.

## Cambiar los rivales o las pistas del polideportivo

Las tres pistas están en `Polideportivo.Configuracion`:

```csharp
new Config(Superficie.Tierra, "Tsitsipas", "video_input8", new Color(0.9f, 0.22f, 0.22f), Personajes.HUGO, true),
```

Los parámetros son: superficie, nombre del rival, CSV, color de su ropa, modelo 3D y si se le tiñe la ropa. Cambiando o añadiendo líneas aquí se cambia el torneo (si se añade una pista habría que revisar dónde se coloca, cada una está a `SEPARACION` metros de la anterior).

## Un personaje nuevo

1. Descargar el personaje de Mixamo en FBX Binary y T-pose.
2. Pasarlo por `Herramientas/preparar_personaje.py` (ver [el README de Herramientas](../Herramientas/README.md)). Sale un FBX con sus 9 animaciones.
3. Copiarlo a `Assets/TenisReplay/Resources/Personajes/`.
4. Usarlo con su ruta (`"Personajes/<Nombre>"`) en `Personajes.cs` o en la configuración de un rival.

## Un golpe nuevo

Los tipos de golpe están en `TipoGolpe` y su efecto en `FisicaTenis` (gravedad extra y cómo cambia el primer bote en cada superficie). La tecla se lee en `Golpes.cs` y a dónde apunta cada uno también está ahí.

## Una opción del menú

Se añade el campo en `Opciones.cs` (con su clave de PlayerPrefs) y el botón en el panel de opciones de `TenisJuego.cs`.
