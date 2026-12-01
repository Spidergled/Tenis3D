using UnityEngine;

/// <summary>
/// Sonidos generados por código (no hace falta ningún archivo de audio):
/// el "toc" del golpe y el bote, un aplauso al ganar el punto y el público: ovación en los
/// puntazos (aces, golpes ganadores, peloteos largos), un "oooh" en las bolas muy justas
/// y un aplauso continuo en la entrega del trofeo.
///
/// Las voces del público se sintetizan con una "tabla de onda" de una vocal (a / o):
/// una forma de onda con los formantes de esa vocal, leída a distinta velocidad por
/// decenas de voces desafinadas entre sí. Sumadas suenan a multitud.
/// </summary>
public static class Sonido
{
    static AudioSource fuente;
    static AudioClip golpe, bote, aplauso;

    static void Preparar()
    {
        if (fuente != null) return;
        var go = new GameObject("Sonido");
        Object.DontDestroyOnLoad(go);
        fuente = go.AddComponent<AudioSource>();
        fuente.spatialBlend = 0f;
        golpe = Toc("Golpe", 1100f, 0.09f, 0.6f);
        bote = Toc("Bote", 420f, 0.07f, 0.35f);
        aplauso = Ruido("Aplauso", 1.6f, 260, false);
    }

    public static void Golpe() { Preparar(); fuente.PlayOneShot(golpe, 0.9f); }
    public static void Bote() { Preparar(); fuente.PlayOneShot(bote, 0.6f); }
    public static void Aplauso() { Preparar(); fuente.PlayOneShot(aplauso, 0.35f); }

    // ------------------------------------------------------------------
    // Público
    // ------------------------------------------------------------------
    static AudioClip ovacion, oooh, aplausoLargo;
    static AudioSource ambiente;

    /// Ovación del público (grito + aplauso). fuerza 0..1: puntazo normal o espectacular.
    public static void Ovacion(float fuerza)
    {
        Preparar();
        if (ovacion == null) ovacion = Multitud("Ovacion", 3.2f, 46, 0.25f, 1.1f, 0f, false);
        fuente.PlayOneShot(ovacion, Mathf.Lerp(0.35f, 0.7f, fuerza));
        fuente.PlayOneShot(aplauso, 0.3f + 0.2f * fuerza);
    }

    /// "¡Oooh!": el público contiene la respiración (bola que roza la línea).
    public static void Oooh()
    {
        Preparar();
        if (oooh == null) oooh = Multitud("Oooh", 1.8f, 36, 0.12f, 0.5f, 0.28f, true);
        fuente.PlayOneShot(oooh, 0.55f);
    }

    /// Aplauso continuo (en bucle) mientras dura la celebración del título.
    public static void Celebracion(bool si)
    {
        Preparar();
        if (ambiente == null)
        {
            ambiente = fuente.gameObject.AddComponent<AudioSource>();
            ambiente.spatialBlend = 0f;
            ambiente.loop = true;
        }
        if (aplausoLargo == null) aplausoLargo = Ruido("AplausoLargo", 4f, 1100, true);
        if (si)
        {
            ambiente.clip = aplausoLargo;
            ambiente.volume = 0.45f;
            if (!ambiente.isPlaying) ambiente.Play();
            Ovacion(1f);
        }
        else ambiente.Stop();
    }

    /// Muchas voces a la vez. 'sube'/'baja' son los segundos de subida y caída del grito;
    /// 'glide' hace que el tono caiga (el "oooh" empieza agudo y baja).
    static AudioClip Multitud(string nombre, float duracion, int voces, float sube, float baja, float glide, bool vocalO)
    {
        const int F = 22050;
        int n = Mathf.CeilToInt(F * duracion);
        var datos = new float[n];
        var rnd = new System.Random(nombre.Length * 31 + voces);

        // Tabla de onda de la vocal: un periodo con 14 armónicos pesados por los formantes
        // (calculados para una voz de 220 Hz)
        const int T = 512;
        var tabla = new float[T];
        float f1 = vocalO ? 450f : 750f, f2 = vocalO ? 800f : 1200f;
        for (int k = 1; k <= 14; k++)
        {
            float f = 220f * k;
            float g = Mathf.Exp(-Mathf.Pow((f - f1) / 220f, 2)) + 0.6f * Mathf.Exp(-Mathf.Pow((f - f2) / 300f, 2)) + 0.25f / k;
            for (int i = 0; i < T; i++) tabla[i] += g * Mathf.Sin(2f * Mathf.PI * k * i / T);
        }

        for (int v = 0; v < voces; v++)
        {
            float f0 = 150f + 240f * (float)rnd.NextDouble();         // voces graves y agudas
            float inicio = 0.35f * (float)rnd.NextDouble() * duracion * 0.4f;
            float fin = duracion - (float)rnd.NextDouble() * duracion * 0.35f;
            float vib = 4f + 3f * (float)rnd.NextDouble(), fase = 0f;
            float vol = 0.5f + 0.5f * (float)rnd.NextDouble();
            for (int i = (int)(inicio * F); i < n; i++)
            {
                float t = i / (float)F;
                if (t > fin) break;
                float local = t - inicio, resto = fin - t;
                float env = Mathf.Clamp01(local / sube) * Mathf.Clamp01(resto / baja);
                float tono = f0 * (1f + glide * (1f - local / (fin - inicio))) * (1f + 0.02f * Mathf.Sin(2f * Mathf.PI * vib * t));
                fase += tono * T / F;                       // la tabla es UN periodo
                if (fase >= T) fase -= T * Mathf.Floor(fase / T);
                datos[i] += vol * env * tabla[(int)fase];
            }
        }

        // Soplo de fondo (ruido suavizado) para que no suene a coro afinado
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)F;
            float env = Mathf.Clamp01(t / sube) * Mathf.Clamp01((duracion - t) / baja);
            lp += 0.25f * (((float)rnd.NextDouble() * 2f - 1f) - lp);
            lp2 += 0.02f * (lp - lp2);
            datos[i] += (lp - lp2) * env * voces * 0.18f;
        }

        float pico = 0.0001f;
        for (int i = 0; i < n; i++) pico = Mathf.Max(pico, Mathf.Abs(datos[i]));
        for (int i = 0; i < n; i++) datos[i] *= 0.9f / pico;
        var clip = AudioClip.Create(nombre, n, 1, F, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // ------------------------------------------------------------------
    // Lluvia y voces de los jugadores
    // ------------------------------------------------------------------
    static AudioSource fuenteLluvia;
    static AudioClip clipLluvia, grito, lamento;

    /// Lluvia en bucle: 0 = nada; 1 = tormenta.
    public static void Lluvia(float intensidad)
    {
        Preparar();
        if (fuenteLluvia == null)
        {
            fuenteLluvia = fuente.gameObject.AddComponent<AudioSource>();
            fuenteLluvia.loop = true;
            fuenteLluvia.spatialBlend = 0f;
        }
        if (clipLluvia == null) clipLluvia = RuidoLluvia();
        if (intensidad <= 0f) { fuenteLluvia.Stop(); return; }
        fuenteLluvia.clip = clipLluvia;
        fuenteLluvia.volume = 0.15f + 0.35f * intensidad;
        if (!fuenteLluvia.isPlaying) fuenteLluvia.Play();
    }

    /// "¡Vamos!" del jugador tras un puntazo (una sola voz que sube).
    public static void Grito()
    {
        Preparar();
        if (grito == null) grito = Voz("Grito", 0.55f, 210f, 1.35f, false);
        fuente.PlayOneShot(grito, 0.6f);
    }

    /// Lamento ("ohhh...") tras un error.
    public static void Lamento()
    {
        Preparar();
        if (lamento == null) lamento = Voz("Lamento", 0.8f, 190f, 0.75f, true);
        fuente.PlayOneShot(lamento, 0.45f);
    }

    /// Una voz: tono que va de f0 a f0·factor, con la vocal 'a' (o la 'o' si vocalO).
    static AudioClip Voz(string nombre, float duracion, float f0, float factor, bool vocalO)
    {
        const int F = 22050;
        int n = Mathf.CeilToInt(F * duracion);
        var datos = new float[n];
        float f1 = vocalO ? 450f : 750f, f2 = vocalO ? 800f : 1200f, fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)F, u = t / duracion;
            float tono = f0 * Mathf.Lerp(1f, factor, Mathf.Sqrt(u)) * (1f + 0.015f * Mathf.Sin(2f * Mathf.PI * 6f * t));
            fase += tono / F;
            float s = 0f;
            for (int k = 1; k <= 12; k++)
            {
                float f = tono * k;
                float g = Mathf.Exp(-Mathf.Pow((f - f1) / 200f, 2)) + 0.6f * Mathf.Exp(-Mathf.Pow((f - f2) / 280f, 2)) + 0.2f / k;
                s += g * Mathf.Sin(2f * Mathf.PI * k * fase);
            }
            datos[i] = s * Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((duracion - t) / 0.25f);
        }
        float pico = 0.0001f;
        for (int i = 0; i < n; i++) pico = Mathf.Max(pico, Mathf.Abs(datos[i]));
        for (int i = 0; i < n; i++) datos[i] *= 0.8f / pico;
        var clip = AudioClip.Create(nombre, n, 1, F, false);
        clip.SetData(datos, 0);
        return clip;
    }

    /// Lluvia: ruido suavizado con gotas sueltas, 3 s que se repiten sin corte.
    static AudioClip RuidoLluvia()
    {
        const int F = 22050;
        int n = F * 3;
        var datos = new float[n];
        var rnd = new System.Random(5);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            lp += 0.35f * (((float)rnd.NextDouble() * 2f - 1f) - lp);
            datos[i] = lp * 0.5f;
        }
        for (int k = 0; k < 900; k++)                    // gotas
        {
            int ini = rnd.Next(n);
            float vol = 0.2f + 0.4f * (float)rnd.NextDouble();
            for (int i = 0; i < 120; i++) datos[(ini + i) % n] += ((float)rnd.NextDouble() * 2f - 1f) * vol * Mathf.Exp(-i / 18f);
        }
        float pico = 0.0001f;
        for (int i = 0; i < n; i++) pico = Mathf.Max(pico, Mathf.Abs(datos[i]));
        for (int i = 0; i < n; i++) datos[i] *= 0.7f / pico;
        var clip = AudioClip.Create("Lluvia", n, 1, F, false);
        clip.SetData(datos, 0);
        return clip;
    }

    static AudioClip fanfarria;
    /// Fanfarria de campeón: un arpegio de trompeta sintetizado (do-mi-sol-do).
    public static void Fanfarria()
    {
        Preparar();
        if (fanfarria == null)
        {
            const int F = 44100;
            float[] notas = { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f };
            float[] duraciones = { 0.18f, 0.18f, 0.18f, 0.45f, 0.15f, 0.9f };
            int total = 0;
            foreach (float d in duraciones) total += Mathf.CeilToInt(F * d);
            var datos = new float[total];
            int pos = 0;
            for (int k = 0; k < notas.Length; k++)
            {
                int n = Mathf.CeilToInt(F * duraciones[k]);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)F;
                    float env = Mathf.Min(1f, t * 60f) * Mathf.Exp(-t * 2.5f);
                    float w = 2f * Mathf.PI * notas[k] * t;
                    // varios armónicos para que suene a metal
                    datos[pos + i] = 0.35f * env * (Mathf.Sin(w) + 0.5f * Mathf.Sin(2 * w) + 0.3f * Mathf.Sin(3 * w));
                }
                pos += n;
            }
            fanfarria = AudioClip.Create("Fanfarria", total, 1, F, false);
            fanfarria.SetData(datos, 0);
        }
        fuente.PlayOneShot(fanfarria, 0.8f);
    }

    /// Tono corto que se apaga rápido, con un poco de ruido al principio (el impacto).
    static AudioClip Toc(string nombre, float frecuencia, float duracion, float ruido)
    {
        const int F = 44100;
        int n = Mathf.CeilToInt(F * duracion);
        var datos = new float[n];
        var rnd = new System.Random(1);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)F;
            float env = Mathf.Exp(-t * 55f);
            float tono = Mathf.Sin(2f * Mathf.PI * frecuencia * t) * (1f - ruido);
            float r = ((float)rnd.NextDouble() * 2f - 1f) * ruido * Mathf.Exp(-t * 200f);
            datos[i] = (tono + r) * env;
        }
        var clip = AudioClip.Create(nombre, n, 1, F, false);
        clip.SetData(datos, 0);
        return clip;
    }

    /// Aplauso: muchas palmadas cortas al azar. Si 'bucle', no se apaga en los extremos
    /// (las palmadas que se salen por el final siguen por el principio) para repetirlo sin cortes.
    static AudioClip Ruido(string nombre, float duracion, int palmadas, bool bucle)
    {
        const int F = 22050;
        int n = Mathf.CeilToInt(F * duracion);
        var datos = new float[n];
        var rnd = new System.Random(7);
        for (int k = 0; k < palmadas; k++)
        {
            int inicio = (int)(rnd.NextDouble() * (bucle ? n : n - 600));
            float vol = 0.15f + 0.25f * (float)rnd.NextDouble();
            for (int i = 0; i < 500; i++)
            {
                int j = inicio + i;
                if (j >= n) { if (!bucle) break; j -= n; }
                datos[j] += ((float)rnd.NextDouble() * 2f - 1f) * vol * Mathf.Exp(-i / 60f);
            }
        }
        if (bucle)
        {
            float pico = 0.0001f;
            for (int i = 0; i < n; i++) pico = Mathf.Max(pico, Mathf.Abs(datos[i]));
            for (int i = 0; i < n; i++) datos[i] *= 0.8f / pico;
        }
        else
            for (int i = 0; i < n; i++)
                datos[i] *= Mathf.Clamp01(Mathf.Min(i / (0.1f * F), (n - i) / (0.5f * F)));
        var clip = AudioClip.Create(nombre, n, 1, F, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
