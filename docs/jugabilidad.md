# Física, golpes, IA y reglas

## La pelota

La pelota es un `Rigidbody` con gravedad, un colisionador esférico y un material físico que bota (`Pelota.cs`). Unity se encarga de moverla y de que choque con el suelo y la red.

Para **apuntar** y para **predecir** dónde va a botar no nos vale con dejar que Unity simule, así que en `FisicaTenis.cs` hacemos las cuentas del tiro parabólico. Si queremos que la pelota vaya del punto `p0` al punto `destino` en `T` segundos, la velocidad inicial sale despejando:

```
vx = dx / T
vy = (dy + ½·g·T²) / T
vz = dz / T
```

`T` sale de la distancia y de la velocidad que queremos darle al golpe. Si con esa velocidad la pelota no pasa por encima de la red (con un margen), se va alargando `T` poco a poco, lo que hace el golpe más bombeado.

Lo usamos para tus golpes, para los del rival y para la marca de "ayuda del bote" que dice dónde va a caer.

## Efectos

El efecto real (Magnus) lo aproximamos con una **gravedad extra** mientras la pelota va por el aire:

| Golpe | Gravedad extra | Resultado |
|---|---|---|
| Plano | 0 | normal |
| Liftado | +4,5 m/s² | cae antes, se puede pegar más fuerte |
| Cortado | −2,5 m/s² | flota |
| Dejada | −1,2 m/s² | flota y cae corta |
| Globo | (tiro muy alto y profundo) | para cuando el rival sube a la red |

Como la misma gravedad extra se usa al apuntar, la pelota sigue cayendo donde se apunta.

Además cada golpe cambia el **primer bote** según la superficie (el liftado salta mucho en tierra, el cortado y la dejada se quedan bajos en césped). A partir del primer bote el efecto ya se ha gastado.

## Superficies

Cada superficie tiene tres números (`Superficie.cs`):

| | Rebote | Velocidad que conserva al botar | Rozamiento |
|---|---|---|---|
| Tierra batida | 0,80 | 0,80 | 0,30 |
| Pista dura | 0,72 | 0,92 | 0,10 |
| Césped | 0,62 | 0,96 | 0,05 |

O sea: en tierra la pelota sube más y frena (puntos largos) y en césped bota bajo y sale rápida.

## Golpe cargado

Se mantiene el botón y se suelta. La barra se llena en 0,9 s:

- Carga corta: golpe suave.
- **Zona verde (65-85 %)**: golpe potente y el más preciso.
- Pasarse: un poco más de potencia pero el error se dispara.

## La IA del rival

Está en `Partida.cs`. Cuando le golpeas:

1. Predice con `FisicaTenis` dónde va a botar la pelota y dónde le va a llegar.
2. Espera su tiempo de reacción (0,25 s en fácil, 0,20 en normal, 0,18 en difícil).
3. Corre hacia allí a su velocidad, que es la velocidad real de su vídeo (ver [opencv.md](opencv.md)).
4. Al golpear elige el tipo de golpe según dónde estés tú: globo si estás en la red, dejada si estás muy atrás, y si no liftados y planos. Apunta con un error aleatorio que depende de la dificultad y compensa el viento.
5. Tiene una pequeña probabilidad de fallar (10 %, 5 % o 2 %), porque si no era imposible ganarle.

Federer (la final) usa lo mismo pero con números más bestias: 7,6 m/s, reacción de 0,12 s y casi no falla.

## Reglas

- Marcador normal de tenis: 15, 30, 40, iguales, ventaja y juego. Se elige a cuántos juegos se juega.
- El saque va en diagonal al cuadro de saque contrario.
- La bola que **toca** la línea es buena. En el código: el centro de la pelota tiene que estar a menos de media línea (las líneas miden 10 cm) más el radio de la pelota del borde.
- Doble bote o bola fuera: punto para el otro.
- Si pasan 6 segundos sin golpe se da el punto por terminado.

## Ojo de halcón y juez

- Si un bote cae a menos de **12 cm** de una línea, el juego va a cámara lenta (`Time.timeScale = 0.25`) y se dibuja la pelota ampliada sobre la línea con la distancia.
- En **tierra batida**, si el ojo de halcón dice FUERA, el juez baja de la silla, va andando hasta la marca, la mira y canta la bola (`InspeccionJuez.cs`). Lo pusimos porque en tierra es lo que se hace de verdad.
- El juez también pone avisos por conducta (si tiras la raqueta) y suspende el partido si llueve mucho.

## Viento, lluvia y energía

- **Viento**: una aceleración sobre la pelota (velocidad del viento × 0,32) con rachas. Las banderas de las esquinas dicen hacia dónde sopla.
- **Lluvia**: a partir de cierto punto el juez suspende, los recogepelotas cubren la pista con la lona y se reanuda cuando para.
- **Energía**: baja con los metros que corres. Por debajo del 30 % vas más lento (hasta el 65 % de tu velocidad). Entre puntos se recupera un poco.
