using UnityEngine;

/// Tipos de golpe (teclas J, K, L, I o botones del mando; ver Mandos.cs).
public enum TipoGolpe { Plano, Liftado, Cortado, Dejada, Globo }

/// <summary>
/// Cálculos de la trayectoria de la pelota (tiro parabólico) y de las reglas de las líneas.
/// No depende de ninguna escena: solo matemáticas. La física "real" del juego la hace
/// el Rigidbody de la pelota; esto sirve para APUNTAR (qué velocidad darle para que caiga
/// en un punto) y para PREDECIR dónde va a botar (el rival de la máquina y la marca de ayuda).
///
/// EFECTOS: cada tipo de golpe tiene
///  - una gravedad extra en el aire (el liftado "cae" antes; el cortado y la dejada "flotan"),
///    que la pelota aplica como una fuerza (Pelota.FixedUpdate) y que se usa también al apuntar;
///  - un cambio en el PRIMER bote, que depende de la superficie: el liftado salta mucho en
///    tierra, el cortado y la dejada se quedan muertos en césped.
/// Después del primer bote el efecto ya se ha "gastado" y la pelota bota normal.
/// </summary>
public static class FisicaTenis
{
    public const float G = 9.81f;
    public const float RADIO = 0.05f;           // radio de la pelota (algo mayor que la real para verla)
    // Dependen de la superficie: los cambia Configurar() al empezar cada partido
    public static float REBOTE = 0.72f;         // coeficiente de restitución en el suelo
    public static float ROCE_BOTE = 0.92f;      // velocidad horizontal que conserva al botar
    public static float FRICCION = 0.10f;       // rozamiento del material físico de la pelota
    public const float ALTURA_RED = 1.0f;
    /// Media línea (5 cm) + radio de la pelota: si el centro de la pelota está a menos de esto
    /// del centro de la línea, la toca y es buena (las líneas son parte del campo).
    public const float TOL_LINEA = PistaTenis.GROSOR_LINEA / 2f + RADIO;

    public struct Efecto
    {
        public float gExtra;        // m/s² de más (o de menos) en el aire
        public float fVertical;     // multiplica el rebote vertical del primer bote
        public float fHorizontal;   // multiplica la velocidad horizontal tras el primer bote
    }

    static Superficie superficie = Superficie.Dura;
    /// Viento del partido (m/s, en el suelo). Empuja la pelota: aceleración = viento · K_VIENTO.
    public static Vector3 viento;
    public const float K_VIENTO = 0.32f;
    /// Efecto de la pelota que está en juego y si ya se gastó (ya botó una vez).
    public static Efecto efecto = new Efecto { fVertical = 1f, fHorizontal = 1f };
    public static bool efectoGastado = true;

    /// Cómo actúa cada golpe en cada superficie.
    public static Efecto EfectoDe(TipoGolpe t, Superficie s)
    {
        bool tierra = s == Superficie.Tierra, cesped = s == Superficie.Cesped;
        switch (t)
        {
            case TipoGolpe.Liftado:   // cae rápido tras pasar la red y salta hacia arriba (sobre todo en tierra)
                return new Efecto { gExtra = 4.5f, fVertical = tierra ? 1.35f : cesped ? 1.0f : 1.15f,
                                    fHorizontal = tierra ? 0.98f : cesped ? 1.08f : 1.04f };
            case TipoGolpe.Cortado:   // flota, bota bajo y se frena (en césped casi no levanta)
                return new Efecto { gExtra = -2.5f, fVertical = tierra ? 0.8f : cesped ? 0.48f : 0.66f,
                                    fHorizontal = tierra ? 0.8f : cesped ? 0.9f : 0.85f };
            case TipoGolpe.Dejada:    // corta junto a la red y se muere (letal en césped)
                return new Efecto { gExtra = -1.2f, fVertical = tierra ? 0.7f : cesped ? 0.4f : 0.58f,
                                    fHorizontal = tierra ? 0.58f : cesped ? 0.38f : 0.48f };
            case TipoGolpe.Globo:     // muy alto, con un poco de liftado
                return new Efecto { gExtra = 1f, fVertical = 1.05f, fHorizontal = 1f };
            default:
                return new Efecto { gExtra = 0f, fVertical = 1f, fHorizontal = 1f };
        }
    }

    /// La pelota acaba de ser golpeada con este tipo de golpe.
    public static void NuevoEfecto(TipoGolpe t)
    {
        efecto = EfectoDe(t, superficie);
        efectoGastado = false;
    }

    public static void Configurar(Superficie s)
    {
        superficie = s;
        NuevoEfecto(TipoGolpe.Plano);
        efectoGastado = true;
        REBOTE = Superficies.Rebote(s);
        ROCE_BOTE = Superficies.Roce(s);
        FRICCION = Superficies.Friccion(s);
    }

    /// Velocidad para ir de p0 a destino en T segundos (tiro parabólico sin rozamiento).
    public static Vector3 VelocidadParaLlegar(Vector3 p0, Vector3 destino, float T, float gExtra = 0f)
    {
        Vector3 d = destino - p0;
        float g = G + gExtra;
        return new Vector3(d.x / T, (d.y + 0.5f * g * T * T) / T, d.z / T);
    }

    /// Altura de la pelota al cruzar la red (z = 0). Infinito si no la cruza.
    public static float AlturaEnRed(Vector3 p0, Vector3 v, float gExtra = 0f)
    {
        if (Mathf.Abs(v.z) < 1e-4f) return float.PositiveInfinity;
        float t = -p0.z / v.z;
        if (t < 0f) return float.PositiveInfinity;
        return p0.y + v.y * t - 0.5f * (G + gExtra) * t * t;
    }

    /// Velocidad del golpe para que la pelota bote en 'destino' yendo a 'velocidadHorizontal'
    /// (m/s). Si así no pasa la red, alarga el vuelo (golpe más bombeado) hasta que pase.
    /// 'gExtra': gravedad de más del efecto del golpe (así cae justo donde se apunta).
    public static Vector3 Tiro(Vector3 p0, Vector3 destino, float velocidadHorizontal, float margenRed = 0.3f, float gExtra = 0f)
    {
        destino.y = RADIO;
        float distancia = new Vector2(destino.x - p0.x, destino.z - p0.z).magnitude;
        float T = Mathf.Max(0.3f, distancia / Mathf.Max(1f, velocidadHorizontal));
        Vector3 v = VelocidadParaLlegar(p0, destino, T, gExtra);
        for (int i = 0; i < 100 && AlturaEnRed(p0, v, gExtra) < ALTURA_RED + margenRed; i++)
        {
            T += 0.04f;
            v = VelocidadParaLlegar(p0, destino, T, gExtra);
        }
        return v;
    }

    /// Simula un paso de la pelota (gravedad + bote en el suelo). Devuelve true si ha botado.
    /// Sin efecto (pelota "plana"): lo usan las pruebas.
    public static bool Paso(ref Vector3 p, ref Vector3 v, float dt)
    {
        bool gastado = true;
        return Paso(ref p, ref v, dt, ref gastado);
    }

    /// Igual, con el efecto de la pelota en juego mientras no se haya gastado ('gastado').
    public static bool Paso(ref Vector3 p, ref Vector3 v, float dt, ref bool gastado)
    {
        v.y -= (G + (gastado ? 0f : efecto.gExtra)) * dt;
        v.x += viento.x * K_VIENTO * dt;
        v.z += viento.z * K_VIENTO * dt;
        p += v * dt;
        if (p.y <= RADIO && v.y < 0f)
        {
            p.y = RADIO;
            v.y = -v.y * REBOTE * (gastado ? 1f : efecto.fVertical);
            float h = ROCE_BOTE * (gastado ? 1f : efecto.fHorizontal);
            v.x *= h;
            v.z *= h;
            gastado = true;
            return true;
        }
        return false;
    }

    /// Punto del primer bote a partir de la posición y velocidad actuales (con su efecto).
    public static Vector3 PrimerBote(Vector3 p, Vector3 v)
    {
        bool gastado = efectoGastado;
        for (int i = 0; i < 600; i++)
            if (Paso(ref p, ref v, 0.01f, ref gastado)) return p;
        return p;
    }

    /// Dónde debe ir un jugador para devolver la pelota (después del bote, a una altura
    /// cómoda). Elige el primer punto al que le da tiempo a llegar corriendo a 'velocidad'.
    /// 'lado' = +1 si el jugador está en la mitad lejana (z > 0), -1 si está en la cercana.
    /// Devuelve false si no llega a ninguno (entonces 'objetivo' es el segundo bote).
    /// 'retraso': segundos que tarda en reaccionar antes de empezar a correr.
    public static bool PuntoDeGolpeo(Vector3 p, Vector3 v, int lado, Vector3 jugador,
                                     float velocidad, float alcance, out Vector3 objetivo, float retraso = 0f)
    {
        const float dt = 0.01f;
        int botes = 0;
        bool gastado = efectoGastado;
        objetivo = p;
        for (int i = 1; i < 500; i++)
        {
            if (Paso(ref p, ref v, dt, ref gastado))
            {
                botes++;
                if (botes == 2) { objetivo = p; return false; }
            }
            if (botes != 1 || p.z * lado < 0.5f) continue;
            if (p.y < 0.35f || p.y > 1.5f) continue;
            float t = i * dt;
            float distancia = new Vector2(p.x - jugador.x, p.z - jugador.z).magnitude;
            if (Mathf.Max(0f, distancia - alcance * 0.6f) <= velocidad * Mathf.Max(0f, t - retraso))
            {
                objetivo = p;
                return true;
            }
        }
        return false;
    }

    /// ¿El bote es bueno? Pista individual; en el saque, el cuadro de saque en diagonal.
    /// ladoReceptor: +1 mitad lejana (z > 0), -1 mitad cercana (z < 0).
    public static bool Dentro(Vector3 bote, int ladoReceptor, bool saque, float xSacador)
    {
        const float tol = TOL_LINEA;         // tocar la línea es buena
        float zLado = bote.z * ladoReceptor;
        if (zLado < 0f) return false;
        float xMax = PistaTenis.ANCHO / 2f - PistaTenis.PASILLO;
        if (Mathf.Abs(bote.x) > xMax + tol) return false;
        if (!saque) return zLado <= PistaTenis.LARGO / 2f + tol;
        // saque: entre la red y la línea de saque, en el cuadro contrario (diagonal) al sacador
        if (zLado > PistaTenis.DIST_SAQUE + tol) return false;
        return bote.x * Mathf.Sign(xSacador) <= tol;
    }
}
