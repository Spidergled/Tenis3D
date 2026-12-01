using UnityEngine;

/// <summary>
/// Modo historia: caminas por el polideportivo en tercera persona (tema "El jugador").
///
///  - WASD o flechas para andar, Shift para correr; botón derecho + ratón para girar la cámara.
///  - En la entrada de cada pista, E para jugar contra su profesional. La primera vez es en
///    nivel normal; si le ganas, la siguiente es en difícil; si también le ganas, ¡trofeo!
///  - Junto al club: el entrenador (E para hablar) y el tablero del torneo.
/// </summary>
public class Paseo : MonoBehaviour
{
    public Polideportivo polideportivo;
    public CamaraTenis camara;
    public System.Action AlSalir;
    public int juegosPorPartido = 2;

    CharacterController cuerpo;
    Jugador avatar;
    Entrenador entrenador;
    Tienda tienda;
    Sala sala;                                         // sala de trofeos (dentro del club)
    float distanciaAntesSala;
    Reto reto;
    Partida partida;
    Ceremonia ceremonia;
    Polideportivo.Pista pistaActual;
    float velocidadVertical;
    string aviso = "";
    float tAviso = -10f;
    bool verTablero;

    // Minimapa: una segunda cámara mirando desde arriba que pinta en una textura
    Camera camaraMapa;
    RenderTexture texturaMapa;
    bool mapaActivo = true;
    float tMapa;                          // el minimapa se repinta 5 veces por segundo, no en cada fotograma
    float fps, tFps;
    int fotogramas;

    void Start()
    {
        var go = new GameObject("Cuerpo del jugador");
        go.transform.position = Polideportivo.SALIDA;
        cuerpo = go.AddComponent<CharacterController>();
        cuerpo.height = 1.8f;
        cuerpo.radius = 0.35f;
        cuerpo.center = new Vector3(0f, 0.9f, 0f);
        avatar = Jugador.Crear(go.transform.parent, "Tú", false, Color.white, false, false, Personajes.TU);   // paseando, sin raqueta
        avatar.mirarAlMoverse = true;

        entrenador = gameObject.AddComponent<Entrenador>();
        entrenador.polideportivo = polideportivo;
        entrenador.AlReto = EmpezarReto;
        tienda = gameObject.AddComponent<Tienda>();
        tienda.avatar = avatar;

        camara.modo = CamaraTenis.Modo.Paseo;
        camara.objetivoPaseo = avatar.transform;
        camara.giroPaseo = 0f;
        camara.fija = false;

        texturaMapa = new RenderTexture(384, 384, 16);
        var gm = new GameObject("Cámara del minimapa");
        camaraMapa = gm.AddComponent<Camera>();
        camaraMapa.orthographic = true;
        camaraMapa.orthographicSize = 48f;
        camaraMapa.targetTexture = texturaMapa;
        camaraMapa.clearFlags = CameraClearFlags.SolidColor;
        camaraMapa.backgroundColor = new Color(0.2f, 0.35f, 0.2f);
        camaraMapa.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        camaraMapa.depth = -10;
        camaraMapa.enabled = false;                        // se enciende 5 veces por segundo (Update)
        Graficos.CamaraSencilla(camaraMapa);               // sin sombras ni postprocesado
        camaraMapa.cullingMask &= ~(1 << Publico.CAPA_GENTE);   // sin público ni paseantes
        MostrarAviso("Bienvenido al polideportivo. Ve a una pista y pulsa E para jugar. Junto al club: el entrenador (retos) y la tienda.");
    }

    void OnDestroy()
    {
        if (cuerpo != null) Destroy(cuerpo.gameObject);
        if (avatar != null) Destroy(avatar.gameObject);
        if (camaraMapa != null) Destroy(camaraMapa.gameObject);
        if (texturaMapa != null) texturaMapa.Release();
        if (partida != null) Destroy(partida);
        if (ceremonia != null) Destroy(ceremonia);
        if (entrenador != null) Destroy(entrenador);
        if (tienda != null) Destroy(tienda);
        if (sala != null) Destroy(sala.gameObject);
        if (reto != null) Destroy(reto);
    }

    bool Paseando { get { return partida == null && ceremonia == null && reto == null; } }

    void Update()
    {
        // Contador de fotogramas por segundo (abajo a la izquierda)
        fotogramas++;
        if (Time.unscaledTime - tFps >= 0.5f)
        {
            fps = fotogramas / (Time.unscaledTime - tFps);
            fotogramas = 0;
            tFps = Time.unscaledTime;
        }

        if (!Paseando) return;
        float dt = Time.deltaTime;

        if (tienda.Abierta)
        {
            if (Entrada.Pulsada(Entrada.Tecla.Escape) || Entrada.Pulsada(Entrada.Tecla.E) || Mandos.Volver()) tienda.Cerrar();
            avatar.Mover(cuerpo.transform.position, dt);
            return;
        }
        if (entrenador.Abierto)
        {
            if (Entrada.Pulsada(Entrada.Tecla.Escape) || Mandos.Volver()) entrenador.Cerrar();
            avatar.Mover(cuerpo.transform.position, dt);
            return;
        }
        if (Entrada.Pulsada(Entrada.Tecla.Escape) || Mandos.Pausa())
        {
            if (verTablero) verTablero = false;
            else if (AlSalir != null) { AlSalir(); return; }
        }

        // --- Movimiento relativo a la cámara ---
        Vector2 d = Mandos.Direccion(0, true);          // teclado y/o stick del primer mando
        Vector3 adelante = camara.Adelante, derecha = new Vector3(adelante.z, 0f, -adelante.x);
        Vector3 dir = (adelante * d.y + derecha * d.x);
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        float rapidez = Entrada.Mantenida(Entrada.Tecla.Shift) || Mandos.Correr() ? 5.5f : 2.2f;
        camara.giroPaseo += Mandos.StickDerecho().x * 110f * dt;     // stick derecho: girar la cámara
        velocidadVertical = cuerpo.isGrounded ? -1f : velocidadVertical - 9.81f * dt;
        cuerpo.Move((dir * rapidez + Vector3.up * velocidadVertical) * dt);
        Vector3 pie = cuerpo.transform.position;
        avatar.Mover(new Vector3(pie.x, Mathf.Max(0f, pie.y), pie.z), dt);
        if (d.sqrMagnitude > 0.01f && !Entrada.BotonDerecho())
            camara.giroPaseo = Mathf.MoveTowardsAngle(camara.giroPaseo, avatar.transform.eulerAngles.y, 40f * dt * Mathf.Max(0f, d.y));

        // --- Interacción con lo que hay cerca ---
        if (sala != null && (Entrada.Pulsada(Entrada.Tecla.E) || Mandos.Aceptar()))
        {
            if (Cerca(Sala.Salida, 2.2f)) SalirSala();
        }
        else if (Entrada.Pulsada(Entrada.Tecla.E) || Mandos.Aceptar())
        {
            var pista = PistaCercana();
            if (pista != null) EmpezarPartido(pista);
            else if (Cerca(Polideportivo.ENTRENADOR, 3f)) entrenador.Abrir();
            else if (Cerca(Polideportivo.TIENDA, 2.5f)) tienda.Abrir();
            else if (Cerca(Polideportivo.PUERTA_CLUB, 2.2f)) EntrarSala();
            else if (CercaEstadioCerrado())
                MostrarAviso("El estadio central está cerrado. Sé campeón de las tres pistas (normal y difícil) para jugar la gran final.");
            else if (Cerca(Polideportivo.TABLERO, 4f)) verTablero = !verTablero;
        }

        camaraMapa.transform.position = new Vector3(pie.x, 150f, pie.z);
        // El minimapa solo se pinta en uno de cada ~12 fotogramas (5 veces por segundo)
        bool toca = mapaActivo && Time.unscaledTime - tMapa > 0.2f;
        if (toca) tMapa = Time.unscaledTime;
        camaraMapa.enabled = toca;
    }

    bool Cerca(Vector3 punto, float radio)
    {
        Vector3 p = cuerpo.transform.position;
        return new Vector2(p.x - punto.x, p.z - punto.z).magnitude < radio;
    }

    Polideportivo.Pista PistaCercana()
    {
        foreach (var p in polideportivo.pistas) if (Cerca(p.puerta, 3.5f)) return p;
        var ex = polideportivo.exhibicion;
        if (ex != null && Cerca(ex.puerta, 3.5f)) return ex;
        var est = polideportivo.estadio;
        if (est != null && Progreso.FinalDesbloqueada && Cerca(est.puerta, 4.5f)) return est;
        return null;
    }

    void MostrarAviso(string s) { aviso = s; tAviso = Time.time; }

    // ------------------------------------------------------------------
    // Sala de trofeos: se construye al entrar (con lo conseguido hasta ahora) y se borra al salir
    // ------------------------------------------------------------------
    void EntrarSala()
    {
        sala = Sala.Crear(transform);
        Teletransportar(Sala.Entrada);
        camara.giroPaseo = 0f;                             // mirando hacia el interior (norte)
        distanciaAntesSala = camara.distanciaPaseo;
        camara.distanciaPaseo = 2.5f;                      // dentro, la cámara más cerca (que no atraviese paredes)
        mapaActivo = false;
        camaraMapa.enabled = false;
        MostrarAviso("Sala de trofeos: tus trofeos, tus fotos, tus récords y la galería del club.");
    }

    void SalirSala()
    {
        if (sala != null) Destroy(sala.gameObject);
        sala = null;
        Teletransportar(Polideportivo.PUERTA_CLUB + new Vector3(0f, 0.1f, 1.5f));
        camara.giroPaseo = 0f;
        camara.distanciaPaseo = distanciaAntesSala;
        mapaActivo = true;
    }

    void Teletransportar(Vector3 destino)
    {
        cuerpo.enabled = false;
        cuerpo.transform.position = destino;
        cuerpo.enabled = true;
        avatar.Reiniciar();
        avatar.Mover(destino, 0f);
    }

    bool CercaEstadioCerrado()
    {
        var est = polideportivo.estadio;
        return est != null && !Progreso.FinalDesbloqueada && Cerca(est.puerta, 4.5f);
    }

    // ------------------------------------------------------------------
    // Partido en una pista
    // ------------------------------------------------------------------
    void EmpezarPartido(Polideportivo.Pista p)
    {
        pistaActual = p;
        avatar.gameObject.SetActive(false);
        if (p.rivalEsperando != null) p.rivalEsperando.gameObject.SetActive(false);
        mapaActivo = false;
        camaraMapa.enabled = false;

        partida = gameObject.AddComponent<Partida>();
        partida.datosRival = p.datos;
        partida.dificultad = Progreso.Dificultad(p.indice);
        partida.juegosParaGanar = juegosPorPartido;
        partida.camara = camara;
        partida.raiz = p.raiz;
        partida.origen = p.origen;
        partida.superficie = p.superficie;
        partida.nombreRival = p.rival;
        partida.colorRival = p.colorRival;
        partida.modeloRival = p.modeloRival;
        partida.tinteRival = p.tinteRival;
        partida.AlPunto = g => polideportivo.Aplaudir(p, g == Partida.TU ? 2.5f : 1.2f);
        partida.dosJugadores = p == polideportivo.exhibicion;      // 1 contra 1 en pantalla dividida
        partida.clima = Clima.Aleatorio();                          // casi siempre bueno; a veces viento o lluvia
        if (p == polideportivo.estadio)
        {
            // La gran final: de noche, con los focos del estadio, a 3 juegos y contra el jefe final
            partida.jefeFinal = true;
            partida.dificultad = 2;
            partida.juegosParaGanar = 3;
            partida.clima = TipoClima.Despejado;
            partida.datosRival = polideportivo.pistas[1].datos;    // para el mapa de calor
            Graficos.AplicarHora(true);
        }
        partida.AlTerminar = AcabarPartido;
        partida.AlSalir = () => VolverAPasear("Has abandonado el partido.");
    }

    // ------------------------------------------------------------------
    // Retos del entrenador: en la pista de exhibición
    // ------------------------------------------------------------------
    void EmpezarReto(Reto.Tipo tipo)
    {
        entrenador.Cerrar();
        var ex = polideportivo.exhibicion;
        if (ex == null) return;
        avatar.gameObject.SetActive(false);
        mapaActivo = false;
        camaraMapa.enabled = false;
        reto = gameObject.AddComponent<Reto>();
        reto.tipo = tipo;
        reto.camara = camara;
        reto.raiz = ex.raiz;
        reto.origen = ex.origen;
        reto.superficie = ex.superficie;
        reto.AlSalir = AcabarReto;
    }

    void AcabarReto()
    {
        if (reto != null) Destroy(reto);
        reto = null;
        Time.timeScale = 1f;
        avatar.gameObject.SetActive(true);
        cuerpo.enabled = false;
        Vector3 junto = Polideportivo.ENTRENADOR + new Vector3(0f, 0.1f, -2f);
        cuerpo.transform.position = junto;
        cuerpo.enabled = true;
        avatar.Reiniciar();
        avatar.Mover(junto, 0f);
        camara.modo = CamaraTenis.Modo.Paseo;
        camara.fija = false;
        camara.giroPaseo = 0f;
        mapaActivo = true;
        MostrarAviso("¡Buen entrenamiento! Habla otra vez con el entrenador para otro reto.");
    }

    void AcabarPartido(int ganador)
    {
        var p = pistaActual;
        if (p == polideportivo.estadio)
        {
            if (ganador != Partida.TU)
            {
                VolverAPasear(Estadio.JEFE_NOMBRE + " sigue invicto. Entrena con el entrenador y vuelve a por él.");
                return;
            }
            bool primera = Progreso.FinalesGanadas == 0;
            Progreso.GanarFinal();
            Equipamiento.Ganar(150);                                   // premio gordo para la tienda
            Destroy(partida);
            partida = null;
            ceremonia = gameObject.AddComponent<Ceremonia>();
            ceremonia.pista = p;
            ceremonia.polideportivo = polideportivo;
            ceremonia.camara = camara;
            ceremonia.AlTerminar = () => VolverAPasear(primera
                ? "¡HAS DESTRONADO A " + Estadio.JEFE_APODO.ToUpper() + "! Eres el campeón absoluto del polideportivo (+150 monedas)."
                : "¡Has vuelto a ganar la gran final! (+150 monedas)");
            return;
        }
        if (p == polideportivo.exhibicion)
        {
            VolverAPasear("¡Gana el Jugador " + (ganador == Partida.TU ? "1" : "2") + "! Pulsa E para la revancha.");
            return;
        }
        if (ganador != Partida.TU)
        {
            VolverAPasear("Has perdido contra " + p.rival + ". ¡Habla con el entrenador y vuelve a intentarlo!");
            return;
        }
        bool finalAntes = Progreso.FinalDesbloqueada;
        Progreso.Ganar(p.indice);
        polideportivo.ActualizarTablero();
        string desbloqueo = !finalAntes && Progreso.FinalDesbloqueada
            ? " ¡Se ha abierto el ESTADIO CENTRAL! Ve al norte: te espera " + Estadio.JEFE_NOMBRE + ", «" + Estadio.JEFE_APODO + "»." : "";
        if (Progreso.Nivel(p.indice) >= 2)
        {
            Destroy(partida);
            partida = null;
            ceremonia = gameObject.AddComponent<Ceremonia>();
            ceremonia.pista = p;
            ceremonia.polideportivo = polideportivo;
            ceremonia.camara = camara;
            ceremonia.AlTerminar = () => VolverAPasear("¡Eres campeón de " + Superficies.Nombre(p.superficie) + "!" + desbloqueo);
        }
        else VolverAPasear("¡Has ganado a " + p.rival + "! La próxima vez jugará en nivel difícil.");
    }

    void VolverAPasear(string mensaje)
    {
        if (partida != null) Destroy(partida);
        if (ceremonia != null) Destroy(ceremonia);
        partida = null;
        ceremonia = null;
        Time.timeScale = 1f;
        Graficos.AplicarHora(Opciones.Noche);                      // tras la final nocturna, la hora de siempre
        var p = pistaActual;
        if (p.rivalEsperando != null)
        {
            p.rivalEsperando.gameObject.SetActive(true);
            p.rivalEsperando.Mover(p.origen + new Vector3(0f, 0f, PistaTenis.LARGO / 2f + 1f), 0f);
        }
        avatar.gameObject.SetActive(true);
        cuerpo.enabled = false;                                   // para poder teletransportarlo
        cuerpo.transform.position = p.puerta + new Vector3(0f, 0.1f, -1.5f);
        cuerpo.enabled = true;
        avatar.Reiniciar();
        avatar.Mover(p.puerta + new Vector3(0f, 0f, -1.5f), 0f);
        camara.modo = CamaraTenis.Modo.Paseo;
        camara.fija = false;
        camara.giroPaseo = 0f;
        mapaActivo = true;
        MostrarAviso(mensaje);
    }

    // ------------------------------------------------------------------
    // Interfaz
    // ------------------------------------------------------------------
    void OnGUI()
    {
        if (!Paseando || entrenador == null || entrenador.Abierto) return;
        // Monedas (para la tienda)
        Interfaz.Panel(Interfaz.R(20, 148 + 46 * polideportivo.pistas.Count, 300, 50));
        Interfaz.Texto(Interfaz.R(36, 154 + 46 * polideportivo.pistas.Count, 280, 40),
            "<color=#ffd23a>●</color> " + Equipamiento.Monedas + " monedas", 24, TextAnchor.UpperLeft, FontStyle.Bold);
        if (tienda.Abierta) return;
        float E = Interfaz.E, W = Screen.width / E, H = Screen.height / E;

        // Progreso del torneo
        Interfaz.Panel(Interfaz.R(20, 20, 520, 70 + 46 * (polideportivo.pistas.Count + 1)));
        Interfaz.Texto(Interfaz.R(40, 28, 480, 44), "Torneo del polideportivo", 30, TextAnchor.UpperLeft, FontStyle.Bold);
        for (int i = 0; i < polideportivo.pistas.Count; i++)
        {
            var p = polideportivo.pistas[i];
            int n = Progreso.Nivel(i);
            string estrellas = (n >= 1 ? "<color=#5dff6a>●</color>" : "○") + " " + (n >= 2 ? "<color=#ffd23a>●</color>" : "○");
            Interfaz.Texto(Interfaz.R(40, 78 + 46 * i, 480, 44), estrellas + "  " + p.rival + " · " + Superficies.Nombre(p.superficie), 24);
        }
        int nf = polideportivo.pistas.Count;
        string final = Progreso.FinalesGanadas > 0 ? "<color=#ffd23a>★</color>  Final: ¡campeón absoluto!"
                     : Progreso.FinalDesbloqueada ? "<color=#ffd23a>☆</color>  Final: " + Estadio.JEFE_NOMBRE + " (¡abierta!)"
                     : "<color=#888888>☆  Final: bloqueada</color>";
        Interfaz.Texto(Interfaz.R(40, 78 + 46 * nf, 480, 44), final, 24);

        // Minimapa
        float m = 300;
        if (texturaMapa != null)
        {
            GUI.DrawTexture(Interfaz.R(W - m - 20, 20, m, m), texturaMapa);
            Interfaz.Texto(Interfaz.R(W - m - 20, 20 + m / 2 - 20, m, 40), "<color=#ffeb3b>▲</color>", 26, TextAnchor.MiddleCenter);
        }

        // Qué se puede hacer aquí
        string accion = null;
        var cercana = sala != null ? null : PistaCercana();
        if (sala != null)
            accion = Cerca(Sala.Salida, 2.2f) ? "E: salir del club" : null;
        else if (Cerca(Polideportivo.PUERTA_CLUB, 2.2f))
            accion = "E: entrar al club · sala de trofeos y galería";
        else if (cercana != null && cercana == polideportivo.exhibicion)
            accion = "E: jugar contra tu amigo · pantalla dividida (mandos de PS5 o teclado)";
        else if (cercana != null && cercana == polideportivo.estadio)
            accion = "E: GRAN FINAL contra " + Estadio.JEFE_NOMBRE + " «" + Estadio.JEFE_APODO + "» · estadio central";
        else if (cercana != null)
            accion = "E: jugar contra " + cercana.rival + " en " + Superficies.Nombre(cercana.superficie) + " · " + Progreso.TextoNivel(cercana.indice);
        else if (CercaEstadioCerrado())
            accion = "Estadio central (cerrado): sé campeón de las 3 pistas, en normal y en difícil";
        else if (Cerca(Polideportivo.ENTRENADOR, 3f)) accion = "E: hablar con el entrenador · retos y consejos";
        else if (Cerca(Polideportivo.TIENDA, 2.5f)) accion = "E: tienda de equipación (" + Equipamiento.Monedas + " monedas)";
        else if (Cerca(Polideportivo.TABLERO, 4f)) accion = "E: ver el tablero del torneo";
        if (accion != null)
        {
            Interfaz.Panel(Interfaz.R(W / 2 - 480, H - 190, 960, 64));
            Interfaz.Texto(Interfaz.R(W / 2 - 480, H - 186, 960, 56), accion, 28, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
        if (Time.time - tAviso < 6f)
        {
            Interfaz.Panel(Interfaz.R(W / 2 - 480, 120, 960, 70));
            Interfaz.Texto(Interfaz.R(W / 2 - 480, 125, 960, 60), aviso, 28, TextAnchor.MiddleCenter);
        }
        if (verTablero) Tablero(W);

        if (Opciones.MostrarFps)
            Interfaz.Texto(Interfaz.R(W - m - 20, 20 + m + 4, m, 30), Mathf.RoundToInt(fps) + " FPS", 18, TextAnchor.UpperRight);

        Interfaz.Panel(Interfaz.R(0, H - 50, W, 50), 0.5f);
        Interfaz.Texto(Interfaz.R(20, H - 44, W - 40, 40),
            "WASD/flechas o stick: andar   ·   Shift o R2: correr   ·   Ratón (botón derecho) o stick derecho: cámara   ·   E o ✕: interactuar   ·   Esc u OPTIONS: menú",
            20, TextAnchor.MiddleCenter);
    }

    void Tablero(float W)
    {
        Interfaz.Panel(Interfaz.R(W / 2 - 560, 130, 1120, 820), 0.9f);
        Interfaz.Texto(Interfaz.R(W / 2 - 560, 145, 1120, 50), "Tablero del torneo", 38, TextAnchor.MiddleCenter, FontStyle.Bold);
        for (int i = 0; i < polideportivo.pistas.Count; i++)
        {
            var p = polideportivo.pistas[i];
            Interfaz.Texto(Interfaz.R(W / 2 - 500, 210 + 78 * i, 1000, 74),
                "<b>" + p.rival + "</b> · " + Superficies.Nombre(p.superficie) + "\n" + Progreso.TextoNivel(i), 26);
        }

        Interfaz.Texto(Interfaz.R(W / 2 - 500, 210 + 78 * polideportivo.pistas.Count, 1000, 40),
            "<b>Gran final</b> · estadio central · " + (Progreso.FinalesGanadas > 0 ? "¡Ganada " + Progreso.FinalesGanadas + " vez/veces!" :
            Progreso.FinalDesbloqueada ? "contra " + Estadio.JEFE_NOMBRE + " «" + Estadio.JEFE_APODO + "»" : "se abre al ser campeón de las tres pistas"), 24);
        // Últimos partidos (Historial.cs, guardados en un JSON)
        Interfaz.Texto(Interfaz.R(W / 2 - 500, 495, 1000, 44), "<b>Últimos partidos</b>", 28);
        var lista = Historial.Partidos;
        if (lista.Count == 0)
            Interfaz.Texto(Interfaz.R(W / 2 - 500, 540, 1000, 36), "Todavía no has jugado ningún partido.", 20);
        for (int i = 0; i < Mathf.Min(5, lista.Count); i++)
            Interfaz.Texto(Interfaz.R(W / 2 - 500, 540 + 36 * i, 1000, 36), Historial.Linea(lista[i]), 19);

        if (Interfaz.Boton(Interfaz.R(W / 2 - 180, 760, 360, 56), "Reiniciar el torneo", 24))
        {
            Progreso.Reiniciar();
            polideportivo.ActualizarTablero();
        }
        Interfaz.Texto(Interfaz.R(W / 2 - 560, 830, 1120, 36), "E o Esc para cerrar", 20, TextAnchor.MiddleCenter);
    }
}
