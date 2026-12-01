# Cómo está organizado el código

Todo el juego está en `Assets/TenisReplay/Scripts` (43 scripts, unas 9.500 líneas). No hay prefabs ni cosas montadas a mano en la escena: la escena `Tenis.unity` solo tiene un objeto vacío con `TenisJuego`, y a partir de ahí todo se crea por código. Lo hicimos así para que todo se pueda leer en los scripts y no haya nada escondido en el Inspector, y porque trabajando los dos con git las escenas y los prefabs dan muchos conflictos.

Los modelos, animaciones y CSV se cargan con `Resources.Load` por nombre, por eso están dentro de carpetas `Resources`.

## Qué pasa al darle a Play

1. `TenisJuego` crea la cámara, la luz y el aspecto visual (`Graficos`) y enseña el menú.
2. Desde el menú se puede:
   - Entrar al polideportivo: se crea `Polideportivo`, que construye el mundo (terreno, pistas, gradas, club, estadio…) y `Paseo`, que es el jugador en tercera persona.
   - Jugar una partida rápida: se crea una pista con `PistaTenis` y un componente `Partida`.
3. En el polideportivo, al pulsar E en la entrada de una pista, `Paseo` crea una `Partida` en esa pista con su rival. Cuando acaba, vuelves a pasear.

`Partida` es el script más grande y es el corazón del juego: lleva las reglas, mueve a los dos jugadores, la IA del rival, los golpes, el marcador, las celebraciones, el clima, etc.

## Scripts por bloques

### Arranque e interfaz
| Script | Qué hace |
|---|---|
| `TenisJuego` | Punto de entrada. Crea lo básico y dibuja el menú principal. |
| `Opciones` | Opciones del menú (volumen, sombras, postprocesado, ojo de halcón, modo noche…). Se guardan con PlayerPrefs. |
| `Interfaz` | Funciones para dibujar la interfaz con OnGUI escalada a cualquier resolución (diseñada para 1920x1080). |
| `Entrada` | Teclado y ratón. Funciona con el Input System nuevo y con el antiguo. |
| `Mandos` | Mandos (PS5, PS4, Xbox…). El primero es el jugador 1 y el segundo el jugador 2. Vibración y luz del DualSense. |

### El mundo
| Script | Qué hace |
|---|---|
| `Polideportivo` | Construye el polideportivo: tres pistas, gradas, club, tienda, farolas, gente paseando, minimapa. |
| `Estadio` | El estadio central de la final (gradas altas, palco, cámaras de TV, torres de luz). |
| `Terreno` | Terreno de Unity con colinas hechas con ruido Perlin que cierran el mundo. |
| `PistaTenis` | Medidas oficiales de la pista (ITF), construcción de la pista 3D, la red, la silla del juez y los focos. También convierte coordenadas de OpenCV a Unity. |
| `Superficie` | Las tres superficies y sus números de bote y rozamiento. |
| `Graficos` | Cielo, sol, luz ambiente, postprocesado y modo noche. |
| `Clima` | Viento (empuja la pelota) y lluvia (con suspensión del partido y lona). |
| `Efectos` | Lo que se ve al botar: polvo y marca en tierra, briznas en césped… |
| `Texto3D` | Textos dentro del mundo 3D (usa el shader `Resources/Texto3D.shader`). |

### El partido
| Script | Qué hace |
|---|---|
| `Partida` | El partido: reglas, jugadores, IA del rival, saque, golpes, puntos, sorteo, celebraciones… |
| `Pelota` | La pelota (Rigidbody). Avisa cuando bota o toca la red. |
| `FisicaTenis` | Matemáticas del tiro parabólico para apuntar y predecir el bote, efectos y reglas de las líneas. |
| `Golpes` | Golpe cargado y tipos de golpe (plano, liftado, cortado, dejada, globo). Lo usan la partida y los retos. |
| `Marcador` | Marcador de tenis (15, 30, 40, iguales, ventaja, juego). |
| `OjoDeHalcon` | Revisión de botes dudosos a cámara lenta con la distancia a la línea. |
| `InspeccionJuez` | En tierra batida, el juez baja de la silla a mirar la marca de una bola fuera. |
| `CamaraTenis` | Las cámaras (TV, detrás, cenital, libre, paseo). |
| `Videomarcador` | El marcador gigante de la pista. |

### Las personas
| Script | Qué hace |
|---|---|
| `Jugador` | Cualquier persona del juego (tenistas, entrenador, paseantes). Carga el modelo, lo tiñe y lo anima. |
| `AnimadorTenista` | Animaciones con la API de Playables (sin Animator Controller). |
| `Personajes` | Qué modelo usa cada uno. |
| `Publico` | Público de las gradas en versión ligera (mallas "horneadas"). |
| `Recogepelotas` | Los cuatro recogepelotas. |
| `Ceremonia` | Ceremonia del trofeo al ganar en difícil. |

### Datos y OpenCV
| Script | Qué hace |
|---|---|
| `DatosPartido` | Lee los CSV de OpenCV y calcula distancias y velocidades. |
| `Registro` | Graba `verdad.csv` con la posición exacta de todo mientras se juega (tecla R). |
| `GeneradorVideo` | Vuelve a "rodar" una partida grabada para sacar el vídeo para OpenCV. |
| `MapaCalor` | Mapa de calor en la pista (tecla M). |
| `Historial` | Historial de partidos en un JSON. |

### El club
| Script | Qué hace |
|---|---|
| `Paseo` | El modo de pasear por el polideportivo en tercera persona. |
| `Entrenador` | El entrenador: IA por intenciones (y ChatGPT opcional) con los datos de OpenCV. |
| `Reto` | Minijuegos del entrenador: dianas, máquina y 20 golpes seguidos. |
| `Tienda` / `Equipamiento` | Tienda de equipación y monedas. |
| `Sala` / `Fotos` | Sala de trofeos y fotos de tus victorias. |
| `Progreso` | Progreso del torneo (qué pistas has ganado y en qué nivel). |
| `Sonido` | Todos los sonidos, sintetizados por código. |

### Editor (`Assets/TenisReplay/Editor`)
| Script | Qué hace |
|---|---|
| `ConfigurarGraficos` | Crea los assets de URP si no existen. |
| `GrabarVideo` | Usa el Recorder para guardar el vídeo que genera `GeneradorVideo`. |
| `Capturas` | F9: captura de pantalla a la carpeta `Capturas/`. |
| `ProbarJuez` | F8: el juez baja a revisar una marca (para enseñarlo en la demo). |

### Pruebas (`Assets/TenisReplay/Tests`)

| Script | Qué hace |
|---|---|
| `PruebasTenis` | Pruebas de modo edición (Test Runner): marcador, líneas, ojo de halcón, que el tiro llega donde se apunta y pasa la red, y el bote de cada superficie. |

## Dónde se guarda cada cosa

- **PlayerPrefs**: opciones, progreso del torneo, monedas, compras y récords.
- **`Application.persistentDataPath`**: `historial.json` y la carpeta `fotos/` con las fotos de victorias.
- **`Grabaciones/`** (en la carpeta del proyecto): los `verdad_*.csv` y los vídeos generados. No se sube al repositorio (está en el `.gitignore`).

## Convenciones

- Nombres y comentarios en español.
- Coordenadas de la pista: el origen de cada pista es el centro de la red. Para lo que viene de OpenCV usamos su sistema (x de 0 a 10,97 m, y de 0 a 23,77 m) y `PistaTenis.AUnity` lo convierte.
- En `Partida`, el jugador 0 es el rival (fondo) y el 1 eres tú (cerca), igual que en los CSV (`fondo_*` y `cerca_*`).
