using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La partida jugable: tú (abajo) contra la máquina (arriba).
///
///  - Te mueves con WASD o las flechas y golpeas con Espacio. Si al golpear mantienes
///    izquierda/derecha apuntas a ese lado; arriba = profundo, abajo = corto.
///  - El rival lo mueve la máquina: predice dónde va a botar la pelota y corre hacia allí.
///    Su posición de espera y su velocidad salen de los datos REALES del partido elegido
///    (el posiciones.csv que sacó el programa de OpenCV).
///  - Reglas: el primer bote tiene que entrar en el campo contrario (en el saque, en el cuadro
///    de saque en diagonal); si bota dos veces, punto para quien golpeó.
///  - Energía ("health"): baja con los metros que corres y, si se agota, corres más despacio.
///  - Tecla R: modo grabación para OpenCV (cámara fija de TV, sin interfaz, y guarda verdad.csv).
/// </summary>
public class Partida : MonoBehaviour
{
    public const int RIVAL = 0, TU = 1;          // los mismos índices que DatosPartido (FONDO, CERCA)

    // --- Configuración (la rellena TenisJuego antes de empezar) ---
    public DatosPartido datosRival;
    public int dificultad = 1;                   // 0 fácil, 1 normal, 2 difícil
    public int juegosParaGanar = 3;
    public CamaraTenis camara;
    public Transform raiz;
    public System.Action AlSalir;
    public Vector3 origen;                       // centro de la pista en el mundo (polideportivo)
    public Superficie superficie = Superficie.Dura;
    public string nombreRival;                   // si se deja vacío, se saca del partido real
    public Color colorRival = new Color(0.95f, 0.3f, 0.28f);
    public string modeloRival = Personajes.HUGO;       // su modelo 3D (Personajes.cs)
    public Color tinteRival = new Color(0.95f, 0.3f, 0.28f);   // color de su ropa (blanco = la original)
    public System.Action<int> AlTerminar;        // polideportivo: se llama al acabar con el ganador
    public System.Action<int> AlPunto;           // para que el público aplauda
    public bool dosJugadores;                    // 1 contra 1 en pantalla dividida (Mandos.cs)

    // La partida trabaja en coordenadas de SU pista (red en el origen); estas lo convierten
    Vector3 PL { get { return pelota.Posicion - origen; } }

    enum Estado { Preparando, Saque, Juego, FinPunto, FinPartida, Lluvia, Sorteo }
    Estado estado;
    float tEstado;

    readonly Jugador[] jug = new Jugador[2];
    readonly Vector3[] pos = new Vector3[2];
    Pelota pelota;
    readonly Marcador marcador = new Marcador();
    readonly Registro registro = new Registro();
    readonly int[] golpeRegistro = new int[2];        // animación de golpe de este fotograma (para el CSV)
    MapaCalor mapa;
    bool mapaReal;

    // estado del punto
    int ultimoGolpe = -1, botes;
    bool esSaque, tocoRed, saqueLanzado, iaFallara;
    float xSacador, tSaque, tUltimoGolpe;

    // jugadores humanos (tú y, en el modo de dos jugadores, también el de arriba)
    readonly Vector3[] velHumano = new Vector3[2];
    readonly float[] ventanaGolpe = new float[2];
    // Golpe cargado: mientras se mantiene el botón se llena la barra (0..1). La zona verde
    // (OPT_MIN..OPT_MAX) es el golpe perfecto; pasarse da más potencia pero mucho más error.
    readonly bool[] cargando = new bool[2];
    readonly float[] carga = new float[2];
    readonly TipoGolpe[] tipoCarga = new TipoGolpe[2];
    readonly float[] tGolpeHumano = { -10f, -10f }, cargaUltima = new float[2], tPerfecto = { -10f, -10f };
    readonly TipoGolpe[] tipoUltimo = new TipoGolpe[2];
    readonly float[] energia = { 100f, 100f };
    bool golpeAutomatico;

    // pantalla dividida
    CamaraTenis camara2;

    // rival
    Vector3 objetivoIA, baseIA;
    float tPlanIA, velIA, alcanceIA, errorIA, velBolaIA, falloIA, reaccionIA;

    // estadísticas (como las de la tele)
    readonly float[] distancia = new float[2];
    readonly int[] golpes = new int[2];
    readonly int[] aces = new int[2], ganadores = new int[2], errores = new int[2], faltas = new int[2];
    readonly float[] velocidadMaxima = new float[2];        // km/h
    int golpesPunto, peloteoMasLargo;
    bool golpeGanador;
    Recogepelotas recogepelotas;                             // niños que recogen la bola entre puntos
    public TipoClima clima = TipoClima.Despejado;            // viento o lluvia (Clima.cs)
    // Jefe final (Estadio.cs): Roger Federer, «Su Majestad». Más rápido, casi no falla, elige
    // mejor los golpes y, si le vas ganando, se enfada y sube aún más el nivel.
    public bool jefeFinal;
    // Sorteo con moneda (al empezar): elige cara o cruz quien no saca por defecto; el que lo
    // gana saca primero. La moneda es 3D: sube girando y cae enseñando su cara.
    Transform moneda;
    int eleccion = -1, resultadoSorteo, eligeSorteo;
    float tLanzamiento;
    CamaraTenis.Modo modoCamaraAntes, modoCamara2Antes;
    Vector3 centroCamaraAntes, centroCamara2Antes;
    bool furia;
    string fraseJefe = "";
    float tFrase = -10f, tPresentacion = -10f;
    static readonly string[] FrasesSufre = { "Bien jugado.", "Interesante...", "Eso no me lo esperaba.", "Vaya, tienes nivel." };
    static readonly string[] FrasesGana = { "Esta pista la conozco bien.", "La experiencia cuenta.", "Paciencia, joven.", "Un clásico." };
    Clima climaObj;
    bool suspendido;                                         // ya se suspendió una vez por lluvia
    readonly Vector3[] posAntesLluvia = new Vector3[2];
    // Celebraciones y avisos del juez de silla
    readonly int[] erroresSeguidos = new int[2], avisos = new int[2];
    string mensajeJuez = "";
    float tJuez = -10f;
    int monedasGanadas;
    readonly System.Collections.Generic.List<Videomarcador> videomarcadores = new System.Collections.Generic.List<Videomarcador>();
    float ultimoSaque; int quienSaco;                        // para el videomarcador (radar del saque)                                       // el punto acabó con un ace o un ganador
    bool guardadoEnHistorial;

    // efectos, radar y ojo de halcón
    Efectos efectos;
    string radar = "";
    float tRadar = -10f, tInfo;
    bool halcon;
    float tHalcon, margenHalcon;
    string lineaHalcon = "";
    Texture discoHalcon;
    // Tierra batida: el juez baja de la silla a revisar la marca de una bola fuera (InspeccionJuez.cs)
    InspeccionJuez inspeccion;
    Transform sillaJuez;
    bool camaraInspeccion;
    float giroAntes, inclinacionAntes, distanciaAntes;
    readonly List<Vector2>[] recorrido = { new List<Vector2>(), new List<Vector2>() };

    // visual
    bool grabando, pausa;
    string mensaje = "", rutaGuardada = "";
    float tMensaje = -10f, tGuardado = -10f;
    Transform ayudaBote;
    readonly List<KeyValuePair<GameObject, float>> marcas = new List<KeyValuePair<GameObject, float>>();
    Material matDentro, matFuera;

    string NombreRival
    {
        get
        {
            if (!string.IsNullOrEmpty(nombreRival)) return nombreRival;
            if (datosRival == null) return "el rival";
            string t = datosRival.titulo;
            int i = t.IndexOf(" - ");
            return i > 0 ? t.Substring(0, i) : t;     // "Djokovic - Sonego" -> "Djokovic"
        }
    }

    // ------------------------------------------------------------------
    // Inicio
    // ------------------------------------------------------------------
    void Start()
    {
        FisicaTenis.Configurar(superficie);              // cómo bota la pelota en esta superficie
        sillaJuez = BuscarSillaJuez();
        jug[RIVAL] = Jugador.Crear(raiz, "Rival", true, tinteRival, true, false, modeloRival);
        jug[TU] = Jugador.Crear(raiz, "Tu", false, Color.white, true, false, Personajes.TU);
        pelota = Pelota.Crear(raiz);
        pelota.AlBotar = Bote;
        pelota.AlTocarRed = () => tocoRed = true;
        camara.jugadorFondo = jug[RIVAL].transform;
        camara.jugadorCerca = jug[TU].transform;
        camara.modo = CamaraTenis.Modo.Television;
        camara.centro = origen;
        mapa = new MapaCalor(raiz);
        efectos = new Efectos(raiz, superficie);
        tInfo = Time.time;                               // explica cómo bota la pelota aquí

        // El rival corre como el jugador real (su velocidad máxima medida con OpenCV)
        float velReal = 6f;
        if (datosRival != null)
        {
            velReal = 0f;
            foreach (float v in datosRival.velocidad[DatosPartido.FONDO]) velReal = Mathf.Max(velReal, v);
        }
        float[] factor = { 0.8f, 1f, 1.08f };
        velIA = Mathf.Clamp(velReal, 4.5f, 7.5f) * factor[dificultad];
        alcanceIA = new[] { 1.5f, 1.6f, 1.7f }[dificultad];
        reaccionIA = new[] { 0.25f, 0.2f, 0.18f }[dificultad];     // segundos hasta que empieza a correr
        errorIA = new[] { 0.9f, 0.6f, 0.4f }[dificultad];
        velBolaIA = new[] { 16f, 19f, 22f }[dificultad];
        falloIA = new[] { 0.10f, 0.05f, 0.02f }[dificultad];
        if (jefeFinal)
        {
            velIA = 7.6f;                 // corre más que nadie
            alcanceIA = 1.85f;
            reaccionIA = 0.12f;
            errorIA = 0.32f;
            velBolaIA = 24f;
            falloIA = 0.012f;
            tPresentacion = Time.time;
            Sonido.Fanfarria();
            Sonido.Ovacion(1f);
        }

        matDentro = PistaTenis.MaterialTransparente(new Color(1f, 1f, 1f, 0.55f));
        matFuera = PistaTenis.MaterialTransparente(new Color(1f, 0.15f, 0.1f, 0.85f));
        matDentro.mainTexture = matFuera.mainTexture = Pelota.TexturaDisco();
        discoHalcon = matDentro.mainTexture;
        var ayuda = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(ayuda.GetComponent<Collider>());
        ayuda.name = "Ayuda bote";
        ayuda.transform.SetParent(raiz, false);
        ayuda.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        ayuda.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
        var matAyuda = PistaTenis.MaterialTransparente(new Color(1f, 0.95f, 0.2f, 0.45f));
        matAyuda.mainTexture = matDentro.mainTexture;
        ayuda.GetComponent<Renderer>().sharedMaterial = matAyuda;
        ayudaBote = ayuda.transform;

        // Recogepelotas y videomarcador gigante detrás del fondo (dos en pantalla dividida:
        // cada jugador ve el que tiene enfrente)
        recogepelotas = new Recogepelotas(raiz, origen, pelota);
        climaObj = new Clima(raiz, origen, clima);
        string nombrePista = Superficies.Nombre(superficie).ToUpper();
        videomarcadores.Add(new Videomarcador(raiz, origen, nombrePista, 1));
        if (dosJugadores) videomarcadores.Add(new Videomarcador(raiz, origen, nombrePista, -1));

        marcador.juegosParaGanar = juegosParaGanar;
        marcador.sacador = TU;
        if (dosJugadores) PrepararPantallaDividida();
        NuevoPunto();
        if (!grabando) EmpezarSorteo();
    }

    // ------------------------------------------------------------------
    // Sorteo con moneda
    // ------------------------------------------------------------------
    void EmpezarSorteo()
    {
        estado = Estado.Sorteo;
        tEstado = 0f;
        eleccion = -1;
        eligeSorteo = dosJugadores ? RIVAL : TU;            // en el 1 contra 1 elige el jugador 2
        pelota.gameObject.SetActive(false);

        moneda = new GameObject("Moneda").transform;
        moneda.SetParent(raiz, true);
        moneda.position = origen + new Vector3(0f, 1.3f, 0f);
        var oro = PistaTenis.MaterialOpaco(new Color(1f, 0.8f, 0.3f), 0.75f);
        if (oro.HasProperty("_Metallic")) oro.SetFloat("_Metallic", 0.3f);         // muy metálica se ve negra
        oro.EnableKeyword("_EMISSION");
        oro.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.3f) * 0.3f);
        PistaTenis.Primitiva(PrimitiveType.Cylinder, moneda, "Disco", Vector3.zero, new Vector3(0.7f, 0.02f, 0.7f), oro);
        // "CARA" arriba y "CRUZ" abajo (la de abajo se lee cuando la moneda cae dada la vuelta)
        var cara = Texto3D.Crear(moneda, "CARA", new Vector3(0f, 0.025f, 0f), 0.022f, new Color(0.35f, 0.22f, 0.05f));
        cara.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var cruz = Texto3D.Crear(moneda, "CRUZ", new Vector3(0f, -0.025f, 0f), 0.022f, new Color(0.35f, 0.22f, 0.05f));
        cruz.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        // Cámara cerca de la red para ver la moneda (en pantalla dividida, las dos)
        modoCamaraAntes = camara.modo;
        centroCamaraAntes = camara.centro;
        Encuadrar(camara, 0f);
        if (camara2 != null) { modoCamara2Antes = camara2.modo; centroCamara2Antes = camara2.centro; Encuadrar(camara2, 180f); }
    }

    void Encuadrar(CamaraTenis c, float giro)
    {
        c.modo = CamaraTenis.Modo.Libre;
        c.centro = origen + new Vector3(0f, 1.6f, 0f);
        c.giro = giro;
        c.inclinacion = 18f;
        c.distancia = 6.5f;
    }

    void ActualizarSorteo(float dt)
    {
        for (int j = 0; j < 2; j++) jug[j].Mover(origen + pos[j], dt);     // esperan quietos
        if (eleccion < 0)
        {
            moneda.position = origen + new Vector3(0f, 1.3f + 0.05f * Mathf.Sin(Time.time * 2f), 0f);
            moneda.localRotation = Quaternion.Euler(-35f, Time.time * 40f, 0f);
            if (jefeFinal && Time.time - tPresentacion < 6f) return;      // primero la presentación
            float x = Mandos.Direccion(Mando(eligeSorteo), !dosJugadores).x;
            if (x < -0.6f) Elegir(0);
            else if (x > 0.6f) Elegir(1);
            return;
        }
        // La moneda sube girando y cae (tiro parabólico) con la cara del resultado hacia arriba
        float t = tEstado - tLanzamiento;
        const float V0 = 6.5f, Y0 = 1.3f, G = 9.81f;
        float y = Y0 + V0 * t - 0.5f * G * t * t;
        float tSuelo = (V0 + Mathf.Sqrt(V0 * V0 + 2f * G * (Y0 - 0.03f))) / G;
        if (t < tSuelo)
        {
            moneda.position = origen + new Vector3(0f, y, 0f);
            float vueltas = 6f + resultadoSorteo * 0.5f;                     // termina en cara (0) o cruz (180°)
            moneda.localRotation = Quaternion.Euler(360f * vueltas * (t / tSuelo), 0f, 0f);
        }
        else
        {
            moneda.position = origen + new Vector3(0f, 0.03f, 0f);
            moneda.localRotation = Quaternion.Euler(resultadoSorteo * 180f, 0f, 0f);
            if (t - tSuelo < dt) { Sonido.Bote(); Sonido.Aplauso(); }
            if (t > tSuelo + 2.2f) TerminarSorteo();
        }
    }

    void Elegir(int lado)
    {
        eleccion = lado;
        resultadoSorteo = Random.value < 0.5f ? 0 : 1;
        tLanzamiento = tEstado;
        Sonido.Golpe();
    }

    /// Quien acierta saca primero.
    int GanadorSorteo { get { return eleccion == resultadoSorteo ? eligeSorteo : 1 - eligeSorteo; } }

    void TerminarSorteo()
    {
        if (moneda != null) Destroy(moneda.gameObject);
        camara.modo = modoCamaraAntes;
        camara.centro = centroCamaraAntes;
        if (camara2 != null) { camara2.modo = modoCamara2Antes; camara2.centro = centroCamara2Antes; }
        pelota.gameObject.SetActive(true);
        marcador.sacador = GanadorSorteo;
        NuevoPunto();
    }

    void InterfazSorteo(float W)
    {
        if (jefeFinal && Time.time - tPresentacion < 6f) return;
        Interfaz.Panel(Interfaz.R(W / 2 - 420, 120, 840, 170), 0.85f);
        Interfaz.Texto(Interfaz.R(W / 2 - 420, 130, 840, 50), "<b>SORTEO</b> · el juez lanza la moneda", 32, TextAnchor.MiddleCenter);
        string quien = NombreDe(eligeSorteo);
        string elige = quien == "Tú" ? "Tú eliges" : quien + " elige";
        if (eleccion < 0)
        {
            Interfaz.Texto(Interfaz.R(W / 2 - 420, 180, 840, 40),
                elige + ": ← <b>CARA</b>   o   <b>CRUZ</b> → (flechas, WASD o stick)", 24, TextAnchor.MiddleCenter);
            if (Interfaz.Boton(Interfaz.R(W / 2 - 300, 228, 260, 50), "CARA", 26)) Elegir(0);
            if (Interfaz.Boton(Interfaz.R(W / 2 + 40, 228, 260, 50), "CRUZ", 26)) Elegir(1);
            return;
        }
        string eligio = elige + " " + (eleccion == 0 ? "CARA" : "CRUZ");
        float t = tEstado - tLanzamiento;
        if (t < 1.6f)
            Interfaz.Texto(Interfaz.R(W / 2 - 420, 190, 840, 50), eligio + "...", 28, TextAnchor.MiddleCenter);
        else
            Interfaz.Texto(Interfaz.R(W / 2 - 420, 190, 840, 80),
                "¡Sale <b>" + (resultadoSorteo == 0 ? "CARA" : "CRUZ") + "</b>!\n<color=#ffd23a>Saca " + NombreDe(GanadorSorteo) + "</color>",
                30, TextAnchor.MiddleCenter);
    }

    // ------------------------------------------------------------------
    // Dos jugadores: cada uno tiene su mitad de la pantalla (izquierda el 1, derecha el 2)
    // y una cámara detrás de él. El 1 juega abajo y el 2 arriba, como en la tele.
    // ------------------------------------------------------------------
    bool Humano(int j) { return j == TU || dosJugadores; }
    static int Mando(int j) { return j == TU ? 0 : 1; }       // jugador 1 = primer mando

    string NombreDe(int j)
    {
        if (j == RIVAL) return NombreRival;
        return dosJugadores ? "Jugador 1" : "Tú";
    }

    void PrepararPantallaDividida()
    {
        var cam1 = camara.GetComponent<Camera>();
        cam1.rect = new Rect(0f, 0f, 0.5f, 1f);
        camara.modo = CamaraTenis.Modo.DetrasCerca;
        AlejarCamara(camara);

        var go = new GameObject("Cámara del jugador 2");
        var cam2 = go.AddComponent<Camera>();
        cam2.rect = new Rect(0.5f, 0f, 0.5f, 1f);
        camara2 = go.AddComponent<CamaraTenis>();
        camara2.centro = origen;
        camara2.jugadorFondo = jug[RIVAL].transform;
        camara2.modo = CamaraTenis.Modo.DetrasFondo;
        AlejarCamara(camara2);
        Graficos.CamaraJugador(cam2);
        camara.Saltar();
        camara2.Saltar();

        Mandos.ColorLuz(0, new Color(0.1f, 0.35f, 1f));      // azul, como la camiseta del jugador 1
        Mandos.ColorLuz(1, new Color(1f, 0.12f, 0.1f));      // rojo, el jugador 2
        tMandos = Time.time;
    }

    static void AlejarCamara(CamaraTenis c)
    {
        c.alturaDetras = 4.3f;
        c.distanciaDetras = 7.8f;
        c.campoDetras = 64f;
    }

    void QuitarPantallaDividida()
    {
        if (camara != null)
        {
            camara.GetComponent<Camera>().rect = new Rect(0f, 0f, 1f, 1f);
            camara.alturaDetras = 2.6f; camara.distanciaDetras = 5f; camara.campoDetras = 50f;
        }
        if (camara2 != null) Destroy(camara2.gameObject);
        camara2 = null;
    }
    float tMandos = -10f;

    void NuevoPunto()
    {
        estado = Estado.Preparando;
        tEstado = 0f;
        ultimoGolpe = -1;
        botes = 0;
        esSaque = true;
        tocoRed = false;
        saqueLanzado = false;
        golpesPunto = 0;
        if (recogepelotas != null) recogepelotas.NuevoPunto();
        cargando[0] = cargando[1] = false;
        for (int k = 0; k < 2; k++) if (jug[k] != null) jug[k].Calmar();
        ventanaGolpe[0] = ventanaGolpe[1] = 0f;

        int s = marcador.sacador, r = 1 - s;
        bool ladoDerecho = marcador.PuntosDelJuego % 2 == 0;       // par: se saca desde la derecha
        // La derecha del jugador de abajo es +X; la del de arriba, -X (mira hacia el otro lado)
        xSacador = (s == TU ? 1f : -1f) * (ladoDerecho ? 1.2f : -1.2f);
        pos[s] = new Vector3(xSacador, 0f, s == TU ? -(PistaTenis.LARGO / 2f + 0.3f) : PistaTenis.LARGO / 2f + 0.3f);
        pos[r] = new Vector3(-Mathf.Sign(xSacador) * 2.6f, 0f, r == TU ? -(PistaTenis.LARGO / 2f + 1f) : PistaTenis.LARGO / 2f + 1f);
        velHumano[0] = velHumano[1] = Vector3.zero;
        for (int j = 0; j < 2; j++) { jug[j].Reiniciar(); jug[j].Mover(origen + pos[j], 0f); }

        // Posición de espera del rival: una de las posiciones reales del jugador del fondo
        baseIA = new Vector3(0f, 0f, PistaTenis.LARGO / 2f + 1.2f);
        if (datosRival != null)
        {
            var reales = datosRival.posiciones[DatosPartido.FONDO];
            Vector2 p = reales[Random.Range(0, reales.Length)];
            if (DatosPartido.EsValida(p))
            {
                Vector3 u = PistaTenis.AUnity(p.x, p.y);
                baseIA = new Vector3(Mathf.Clamp(u.x, -4.5f, 4.5f), 0f,
                                     Mathf.Clamp(u.z, PistaTenis.LARGO / 2f - 1.5f, PistaTenis.LARGO / 2f + 4f));
            }
        }
        pelota.gameObject.SetActive(true);
        SujetarPelota(0f);
    }

    void SujetarPelota(float altura)
    {
        int s = marcador.sacador;
        float izquierda = s == TU ? -1f : 1f;           // lanza con la mano izquierda
        pelota.Sujetar(origen + pos[s] + new Vector3(0.3f * izquierda, 1.1f + altura, s == TU ? 0.25f : -0.25f));
    }

    // ------------------------------------------------------------------
    // Bucle principal
    // ------------------------------------------------------------------
    void Update()
    {
        if (Entrada.Pulsada(Entrada.Tecla.Escape))
        {
            // En la pantalla final, Esc es "Continuar": no se pierde el resultado del partido
            if (estado == Estado.FinPartida && AlTerminar != null) AlTerminar(marcador.ganador);
            else Salir();
            return;
        }
        Mandos.Actualizar();
        if (Entrada.Pulsada(Entrada.Tecla.P) || Mandos.Pausa()) { pausa = !pausa; Time.timeScale = pausa ? 0f : 1f; }
        // golpe automático, grabación y cambio de cámara no tienen sentido con la pantalla dividida
        if (Entrada.Pulsada(Entrada.Tecla.G) && !dosJugadores) golpeAutomatico = !golpeAutomatico;
        if (Entrada.Pulsada(Entrada.Tecla.R) && !dosJugadores) AlternarGrabacion();
        if (Entrada.Pulsada(Entrada.Tecla.C) && !grabando && !dosJugadores)
            camara.Siguiente(CamaraTenis.Modo.Television, CamaraTenis.Modo.DetrasCerca,
                             CamaraTenis.Modo.Cenital, CamaraTenis.Modo.Libre);
        if (Entrada.Pulsada(Entrada.Tecla.M)) AlternarMapa();
        if (pausa) return;

        // Ojo de halcón: cámara lenta durante ~1.3 s (tiempo real) después de un bote dudoso
        if (halcon) Time.timeScale = Time.unscaledTime - tHalcon < 1.3f ? 0.25f : 1f;

        float dt = Time.deltaTime;
        tEstado += dt;

        switch (estado)
        {
            case Estado.Preparando:
                if (tEstado > 0.8f) { estado = Estado.Saque; tEstado = 0f; }
                break;
            case Estado.Saque:
                ActualizarSaque(dt);
                break;
            case Estado.Juego:
                if (Time.time - tUltimoGolpe > 6f)
                {
                    if (botes >= 1) Ganador(ultimoGolpe); else ErrorNoForzado(ultimoGolpe);
                    FinPunto(botes >= 1 ? ultimoGolpe : 1 - ultimoGolpe, "Punto");
                }
                else if (PL.y < -2f) { ErrorNoForzado(ultimoGolpe); FinPunto(1 - ultimoGolpe, "¡Fuera!"); }
                break;
            case Estado.FinPunto:
                // tiempo para que el recogepelotas llegue a la bola (y, en tierra, a que el juez revise la marca)
                if (tEstado > 2.3f && (inspeccion == null || inspeccion.Liberada))
                {
                    if (camaraInspeccion) TerminarInspeccionCamara();
                    if (marcador.ganador >= 0) FinPartida();
                    else if (climaObj.tipo == TipoClima.Lluvia && !suspendido &&
                             marcador.puntosGanados[0] + marcador.puntosGanados[1] >= climaObj.puntoTormenta) EmpezarSuspension();
                    else NuevoPunto();
                }
                break;
            case Estado.Lluvia:
                ActualizarSuspension(dt);
                break;
            case Estado.Sorteo:
                ActualizarSorteo(dt);
                break;
        }
        climaObj.Actualizar(dt);
        if (inspeccion != null)
        {
            inspeccion.Actualizar(dt);
            if (inspeccion.Terminada) inspeccion = null;
        }

        if (estado != Estado.Preparando && estado != Estado.FinPartida && estado != Estado.Lluvia && estado != Estado.Sorteo)
        {
            MoverHumano(TU, dt);
            if (dosJugadores) MoverHumano(RIVAL, dt);
            else MoverRival(dt);
        }
        for (int j = 0; j < 2; j++) jug[j].Mover(origen + pos[j], dt);

        if (estado == Estado.Juego || estado == Estado.Saque)
            for (int j = 0; j < 2; j++)
                recorrido[j].Add(new Vector2(pos[j].x + PistaTenis.ANCHO / 2f, PistaTenis.LARGO / 2f - pos[j].z));

        if (recogepelotas != null) recogepelotas.Actualizar(dt);
        foreach (var v in videomarcadores)
            v.Actualizar(marcador, NombreDe(RIVAL), NombreDe(TU), ultimoSaque, NombreDe(quienSaco));

        ActualizarAyudas();
        registro.Anotar(pos[RIVAL], pos[TU], pelota, camara.GetComponent<Camera>(), origen, golpeRegistro[RIVAL], golpeRegistro[TU]);
        golpeRegistro[0] = golpeRegistro[1] = 0;
    }

    // ------------------------------------------------------------------
    // Saque
    // ------------------------------------------------------------------
    void ActualizarSaque(float dt)
    {
        int s = marcador.sacador;
        if (!saqueLanzado)
        {
            SujetarPelota(0f);
            bool empezar = Humano(s) ? Mandos.Golpe(Mando(s), !dosJugadores) : tEstado > 1.0f;
            if (empezar)
            {
                saqueLanzado = true;
                tSaque = 0f;
                AnimarGolpe(s, "Saque", 0f, 1f);
            }
            return;
        }
        // Lanzamiento de la bola hacia arriba y golpe en el punto más alto (0.66 s)
        tSaque += dt;
        float f = Mathf.Clamp01(tSaque / 0.66f);
        SujetarPelota(1.8f * Mathf.Sin(f * Mathf.PI / 2f));
        if (tSaque >= 0.66f) GolpearSaque();
    }

    void GolpearSaque()
    {
        int s = marcador.sacador, r = 1 - s;
        float x = -Mathf.Sign(xSacador) * Random.Range(0.8f, 3.2f);
        float profundidad = Random.Range(PistaTenis.DIST_SAQUE - 1.8f, PistaTenis.DIST_SAQUE - 0.5f);
        var destino = new Vector3(x, 0f, r == RIVAL ? profundidad : -profundidad);
        destino += Error(Humano(s) ? 0.2f : errorIA * 0.5f);
        float velocidad = Humano(s) ? 24f : velBolaIA + 4f;
        var v = FisicaTenis.Tiro(PL, destino, velocidad, 0.2f);
        pelota.Lanzar(v);
        NuevoGolpe(s);
        Radar(s, v, "Saque");
        esSaque = true;
        estado = Estado.Juego;
        tEstado = 0f;
    }

    // ------------------------------------------------------------------
    // Tú
    // ------------------------------------------------------------------
    /// Mueve a un jugador humano con su mando (o teclado) y golpea si pulsa el botón.
    /// El de arriba mira hacia -Z: para él "hacia la red" y "derecha" son al revés en el mundo.
    void MoverHumano(int j, float dt)
    {
        bool sacando = estado == Estado.Saque && marcador.sacador == j;
        Vector2 d = sacando ? Vector2.zero : Mandos.Direccion(Mando(j), !dosJugadores);
        float signo = j == TU ? 1f : -1f;
        float factorEnergia = Mathf.Lerp(0.65f, 1f, Mathf.Clamp01(energia[j] / 30f));
        float factorCarga = cargando[j] ? 0.7f : 1f;                 // cargando el golpe se corre menos
        Vector3 deseada = Vector3.ClampMagnitude(new Vector3(signo * d.x, 0f, signo * d.y), 1f) * 6.2f * factorEnergia * factorCarga;
        velHumano[j] = Vector3.MoveTowards(velHumano[j], deseada, 45f * dt);
        Vector3 nueva = pos[j] + velHumano[j] * dt;
        nueva.x = Mathf.Clamp(nueva.x, -PistaTenis.ANCHO / 2f - 5f, PistaTenis.ANCHO / 2f + 5f);
        nueva.z = j == TU ? Mathf.Clamp(nueva.z, -PistaTenis.LARGO / 2f - 6f, -0.8f)
                          : Mathf.Clamp(nueva.z, 0.8f, PistaTenis.LARGO / 2f + 6f);
        float paso = Vector3.Distance(nueva, pos[j]);
        distancia[j] += paso;
        energia[j] = Mathf.Max(0f, energia[j] - paso * 0.9f);
        pos[j] = nueva;

        if (estado != Estado.Juego) { cargando[j] = false; ventanaGolpe[j] = 0f; return; }

        // Golpe cargado: al pulsar empieza a cargar; si la bola llega mientras sigue pulsado,
        // golpea con lo cargado. Si suelta antes, hace el gesto y golpea si la bola llega enseguida.
        TipoGolpe tipo;
        if (!cargando[j] && ventanaGolpe[j] <= 0f && Mandos.EmpiezaGolpe(Mando(j), !dosJugadores, out tipo))
        {
            cargando[j] = true;
            carga[j] = 0f;
            tipoCarga[j] = tipo;
        }
        if (cargando[j])
        {
            carga[j] = Mathf.Min(1f, carga[j] + dt / Golpes.TIEMPO_CARGA);
            if (PuedeGolpear(j)) { cargando[j] = false; Golpear(j, true, tipoCarga[j], carga[j]); }
            else if (!Mandos.MantieneGolpe(Mando(j), !dosJugadores, tipoCarga[j]))
            {
                cargando[j] = false;
                ventanaGolpe[j] = 0.35f;
                AnimarGolpe(j, LadoGolpe(j), 0.25f, 1.3f);
            }
        }
        else if (ventanaGolpe[j] > 0f)
        {
            ventanaGolpe[j] -= dt;
            if (PuedeGolpear(j)) { Golpear(j, false, tipoCarga[j], carga[j]); ventanaGolpe[j] = 0f; }
        }
        if (golpeAutomatico && j == TU && PuedeGolpear(j)) Golpear(j, true, TipoGolpe.Plano, 0.5f);
    }

    /// A dónde manda la pelota un jugador humano (Golpes.cs). El de arriba apunta al campo
    /// de abajo, con la "derecha" vista desde su lado.
    Vector3 DestinoHumano(int j, TipoGolpe tipo, float c, out float velocidad)
    {
        var destino = Golpes.Destino(Mandos.Direccion(Mando(j), !dosJugadores), tipo, c, out velocidad);
        return j == TU ? destino : new Vector3(-destino.x, 0f, -destino.z);
    }

    // ------------------------------------------------------------------
    // Rival (la máquina)
    // ------------------------------------------------------------------
    void MoverRival(float dt)
    {
        bool sacando = estado == Estado.Saque && marcador.sacador == RIVAL;
        if (sacando) return;
        if (estado == Estado.Juego && ultimoGolpe == TU)
        {
            tPlanIA -= dt;
            if (tPlanIA <= 0f)
            {
                tPlanIA = 0.1f;
                Vector3 obj;
                FisicaTenis.PuntoDeGolpeo(PL, pelota.Velocidad, 1, pos[RIVAL], velIA, alcanceIA, out obj);
                objetivoIA = new Vector3(obj.x + 0.5f, 0f, obj.z);   // que la pelota le quede de derecha
            }
        }
        else if (estado == Estado.Juego || estado == Estado.FinPunto)
        {
            objetivoIA = baseIA;
        }
        else return;

        Vector3 nueva = Vector3.MoveTowards(pos[RIVAL], objetivoIA, velIA * dt);
        nueva.z = Mathf.Max(nueva.z, 0.8f);
        distancia[RIVAL] += Vector3.Distance(nueva, pos[RIVAL]);
        pos[RIVAL] = nueva;

        if (estado == Estado.Juego && !iaFallara && PuedeGolpear(RIVAL) && PL.y <= 2.2f)
            Golpear(RIVAL, true);
    }

    /// El rival también varía: más liftado en tierra, más cortados y dejadas en césped,
    /// y globo si subes a la red.
    TipoGolpe ElegirGolpeIA()
    {
        if (jefeFinal)
        {
            // Federer lee tu posición: globo si subes, dejada si estás muy atrás, si no, liftado y planos
            if (pos[TU].z > -5f && Random.value < 0.6f) return TipoGolpe.Globo;
            if (pos[TU].z < -(PistaTenis.LARGO / 2f + 2.5f) && Random.value < 0.3f) return TipoGolpe.Dejada;
            float r0 = Random.value;
            return r0 < 0.35f ? TipoGolpe.Liftado : r0 < 0.5f ? TipoGolpe.Cortado : TipoGolpe.Plano;
        }
        if (pos[TU].z > -4.5f && Random.value < 0.4f) return TipoGolpe.Globo;
        float r = Random.value;
        float lift = superficie == Superficie.Tierra ? 0.45f : 0.25f;
        float cort = superficie == Superficie.Cesped ? 0.28f : 0.14f;
        float dej = superficie == Superficie.Cesped ? 0.07f : 0.03f;
        if (r < lift) return TipoGolpe.Liftado;
        if (r < lift + cort) return TipoGolpe.Cortado;
        if (r < lift + cort + dej) return TipoGolpe.Dejada;
        return TipoGolpe.Plano;
    }

    Vector3 DestinoIA(TipoGolpe tipo, ref float velocidad)
    {
        float L = PistaTenis.LARGO / 2f;
        if (tipo == TipoGolpe.Dejada)
        {
            velocidad = 8.5f;
            return new Vector3(Random.Range(-3f, 3f), 0f, -Random.Range(1.6f, 3f)) + Error(errorIA * 0.4f);
        }
        if (tipo == TipoGolpe.Globo)
        {
            velocidad = 9.5f;
            return new Vector3(Random.Range(-3f, 3f), 0f, -(L - Random.Range(1.2f, 2.5f))) + Error(errorIA * 0.6f);
        }
        if (tipo == TipoGolpe.Liftado) velocidad *= 0.95f;
        if (tipo == TipoGolpe.Cortado) velocidad *= 0.8f;
        return DestinoIA();
    }

    Vector3 DestinoIA()
    {
        float xMax = PistaTenis.ANCHO / 2f - PistaTenis.PASILLO;
        float lado = pos[TU].x > 0f ? -1f : 1f;                  // lejos de ti...
        if (Random.value < (jefeFinal ? 0.15f : 0.3f)) lado = -lado;   // ...aunque a veces te pilla a contrapié
        float x = lado * Random.Range(1f, xMax - 0.5f);
        float z = Random.value < 0.15f ? Random.Range(3.5f, 6f) : Random.Range(7.5f, PistaTenis.LARGO / 2f - 1f);
        return new Vector3(x, 0f, -z) + Error(errorIA);
    }

    // ------------------------------------------------------------------
    // Golpes y reglas
    // ------------------------------------------------------------------
    bool PuedeGolpear(int j)
    {
        if (estado != Estado.Juego || ultimoGolpe == j || botes >= 2) return false;
        if (esSaque && botes == 0) return false;                  // el saque se devuelve después del bote
        Vector3 b = PL;
        bool miLado = j == TU ? b.z < 0f : b.z > 0f;
        if (!miLado || b.y > 2.6f || b.y < 0.03f) return false;
        float alcance = Humano(j) ? 1.9f : alcanceIA;
        return new Vector2(b.x - pos[j].x, b.z - pos[j].z).magnitude <= alcance;
    }

    string LadoGolpe(int j)
    {
        // derecha si la pelota está a la derecha del jugador (la derecha del de arriba es -X)
        float rel = (PL.x - pos[j].x) * (j == TU ? 1f : -1f);
        return rel >= 0f ? "Derecha" : "Reves";
    }

    /// Golpea la bola. Para la máquina, 'tipo' y 'c' se ignoran: elige ella su golpe.
    void Golpear(int j, bool conAnimacion, TipoGolpe tipo = TipoGolpe.Plano, float c = 0.5f)
    {
        float velocidad = velBolaIA;
        Vector3 destino;
        if (Humano(j)) destino = DestinoHumano(j, tipo, c, out velocidad);
        else
        {
            tipo = ElegirGolpeIA();
            destino = DestinoIA(tipo, ref velocidad);
            // la máquina apunta contra el viento (casi todo lo que la va a desviar)
            float T = new Vector2(destino.x - PL.x, destino.z - PL.z).magnitude / Mathf.Max(1f, velocidad);
            destino -= FisicaTenis.viento * FisicaTenis.K_VIENTO * 0.5f * T * T * 0.85f;
        }
        if (conAnimacion) AnimarGolpe(j, LadoGolpe(j), 0.3f, 1.3f);
        float gExtra = FisicaTenis.EfectoDe(tipo, superficie).gExtra;
        var v = FisicaTenis.Tiro(PL, destino, velocidad, Golpes.MargenRed(tipo), gExtra);
        pelota.Lanzar(v, tipo);
        NuevoGolpe(j);
        Radar(j, v, Golpes.Nombre(tipo, LadoGolpe(j) == "Derecha"));
        if (Humano(j))
        {
            tGolpeHumano[j] = Time.time;
            cargaUltima[j] = c;
            tipoUltimo[j] = tipo;
            if (Golpes.Perfecto(c))
            {
                tPerfecto[j] = Time.time;
                Mandos.Vibrar(Mando(j), 0.9f, 0.18f);            // el golpe perfecto se nota más
            }
        }
    }

    void NuevoGolpe(int j)
    {
        ultimoGolpe = j;
        botes = 0;
        esSaque = false;
        tocoRed = false;
        tUltimoGolpe = Time.time;
        golpes[j]++;
        golpesPunto++;
        if (Humano(j)) Mandos.Vibrar(Mando(j), 0.5f, 0.12f);      // el mando "nota" el golpe
        peloteoMasLargo = Mathf.Max(peloteoMasLargo, golpesPunto);
        if (j == TU)
        {
            iaFallara = Random.value < falloIA;               // ¿fallará el rival esta bola?
            tPlanIA = reaccionIA;                             // tarda un poco en reaccionar
            objetivoIA = pos[RIVAL];
        }
        Sonido.Golpe();
    }

    void Bote(Vector3 p)
    {
        if (estado != Estado.Juego) return;
        efectos.Bote(p, pelota.Velocidad);              // polvo, hierba o marca según la superficie
        p -= origen;
        Sonido.Bote();
        botes++;
        int receptor = 1 - ultimoGolpe;
        int ladoReceptor = receptor == RIVAL ? 1 : -1;
        if (botes == 1)
        {
            bool dentro = FisicaTenis.Dentro(p, ladoReceptor, esSaque, xSacador);
            Marca(p, dentro);
            bool enSuLado = p.z * ladoReceptor < 0f;
            if (!enSuLado) RevisarOjoDeHalcon(p, ladoReceptor);
            if (!dentro)
            {
                string texto = enSuLado ? "¡Red!" : esSaque ? "¡Falta!" : "¡Fuera!";
                if (esSaque) faltas[ultimoGolpe]++; else errores[ultimoGolpe]++;
                FinPunto(receptor, texto);
            }
        }
        else
        {
            Ganador(ultimoGolpe);
            FinPunto(ultimoGolpe, golpesPunto == 1 ? "¡Ace!" : "Doble bote");
        }
    }

    /// El rival no llegó a la bola de j: golpe ganador (o ace, si fue el saque).
    void Ganador(int j)
    {
        if (golpesPunto == 1) aces[j]++;
        else ganadores[j]++;
        golpeGanador = true;
    }

    void ErrorNoForzado(int j)
    {
        if (golpesPunto == 1) faltas[j]++; else errores[j]++;
    }

    /// Velocidad de la bola al salir de la raqueta, como el radar de la tele.
    void Radar(int j, Vector3 v, string golpe)
    {
        float kmh = v.magnitude * 3.6f;
        velocidadMaxima[j] = Mathf.Max(velocidadMaxima[j], kmh);
        if (golpe == "Saque") { ultimoSaque = kmh; quienSaco = j; }
        radar = golpe + (j == TU && !dosJugadores ? " (tú)" : " (" + NombreDe(j) + ")") + ":  <b>" + kmh.ToString("0") + " km/h</b>";
        tRadar = Time.time;
    }

    /// Si el bote ha caído muy cerca de una línea, se revisa con el ojo de halcón.
    void RevisarOjoDeHalcon(Vector3 bote, int ladoReceptor)
    {
        if (!Opciones.OjoDeHalcon || grabando) return;
        string linea;
        float m = OjoDeHalcon.Margen(bote, ladoReceptor, esSaque, xSacador, out linea);
        if (Mathf.Abs(m) > OjoDeHalcon.UMBRAL) return;
        halcon = true;
        Sonido.Oooh();                                   // el público contiene la respiración
        foreach (var v in videomarcadores) v.Aviso("OJO DE HALCÓN");
        tHalcon = Time.unscaledTime;
        margenHalcon = m;
        lineaHalcon = linea;
        // En tierra batida, si es FUERA, el juez baja a comprobar la marca como en los torneos
        if (superficie == Superficie.Tierra && m < 0f && sillaJuez != null && inspeccion == null)
            EmpezarInspeccion(bote);
    }

    /// La silla del juez de esta pista (la que está junto a la red, en el lado +X).
    Transform BuscarSillaJuez()
    {
        Transform mejor = null;
        float dMin = 3f;
        Vector3 donde = origen + new Vector3(PistaTenis.X_SILLA, 0f, 0f);
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name != "Juez de silla") continue;
            float d = Vector3.Distance(t.position, donde);
            if (d < dMin) { dMin = d; mejor = t; }
        }
        return mejor;
    }

    void EmpezarInspeccion(Vector3 bote)
    {
        inspeccion = new InspeccionJuez(raiz, sillaJuez, origen, bote, texto =>
        {
            Juez(texto);
            foreach (var v in videomarcadores) v.Aviso("FUERA · MARCA REVISADA");
        });
        foreach (var v in videomarcadores) v.Aviso("EL JUEZ REVISA LA MARCA");
        // La cámara se acerca a la marca (no con la pantalla dividida: cada uno tiene la suya)
        if (!dosJugadores)
        {
            camaraInspeccion = true;
            modoCamaraAntes = camara.modo;
            centroCamaraAntes = camara.centro;
            giroAntes = camara.giro; inclinacionAntes = camara.inclinacion; distanciaAntes = camara.distancia;
            camara.modo = CamaraTenis.Modo.Libre;
            camara.centro = inspeccion.Marca + new Vector3(0f, 0.6f, 0f);
            camara.giro = bote.z > 0f ? 205f : -25f;         // desde fuera de la pista, mirando hacia la marca
            camara.inclinacion = 24f;
            camara.distancia = 7.5f;
        }
    }

    void TerminarInspeccionCamara()
    {
        if (camaraInspeccion)
        {
            camaraInspeccion = false;
            camara.modo = modoCamaraAntes;
            camara.centro = centroCamaraAntes;
            camara.giro = giroAntes; camara.inclinacion = inclinacionAntes; camara.distancia = distanciaAntes;
        }
    }

    void FinPunto(int ganador, string texto)
    {
        estado = Estado.FinPunto;
        tEstado = 0f;
        bool juego = marcador.Punto(ganador);
        if (jefeFinal) ReaccionJefe(ganador);
        mensaje = texto + "\n" + (ganador == TU && !dosJugadores ? "Punto para ti" : "Punto para " + NombreDe(ganador));
        if (juego) mensaje += "\n¡Juego!";
        tMensaje = Time.time;
        for (int j = 0; j < 2; j++) energia[j] = Mathf.Min(100f, energia[j] + 15f);
        // Público: ovación en los puntazos (ace, golpe ganador o peloteo largo), aplauso normal si no
        bool puntazo = golpeGanador || golpesPunto >= 8;
        if (puntazo && !grabando)
        {
            float fuerza = golpesPunto >= 12 || (golpeGanador && golpesPunto == 1) ? 1f : 0.7f;
            if (ganador == RIVAL && !dosJugadores) fuerza *= 0.6f;   // al rival también se le aplaude, menos
            Sonido.Ovacion(fuerza);
        }
        else if (ganador == TU || dosJugadores) Sonido.Aplauso();

        // Celebraciones: el que gana un puntazo levanta el puño y grita; el que falla se lamenta
        // y, si encadena errores, puede tirar la raqueta (y el juez le da un aviso)
        int perdedor = 1 - ganador;
        erroresSeguidos[ganador] = 0;
        if (!grabando)
        {
            if (puntazo && Random.value < 0.8f) { jug[ganador].Celebrar(1.4f); Sonido.Grito(); }
            if (!golpeGanador && golpesPunto >= 1)
            {
                erroresSeguidos[perdedor]++;
                if (erroresSeguidos[perdedor] >= 2 && Random.value < 0.45f && jug[perdedor].TirarRaqueta())
                {
                    erroresSeguidos[perdedor] = 0;
                    avisos[perdedor]++;
                    string quien = NombreDe(perdedor);
                    Juez(avisos[perdedor] == 1 ? "Aviso por conducta: abuso de raqueta, " + quien + "."
                                               : "Segundo aviso por conducta, " + quien + ". ¡Cuidado con la raqueta!");
                    Sonido.Lamento();
                    foreach (var vm in videomarcadores) vm.Aviso("AVISO POR CONDUCTA: " + quien.ToUpper());
                }
                else if (Random.value < 0.6f) { jug[perdedor].Lamentar(1.3f); Sonido.Lamento(); }
            }
        }

        // Videomarcador: aviso grande del punto
        string aviso = juego ? "¡JUEGO " + NombreDe(ganador).ToUpper() + "!"
                     : golpeGanador && golpesPunto == 1 ? "¡ACE!"
                     : golpeGanador ? "¡GOLPE GANADOR!"
                     : golpesPunto >= 8 ? "¡PELOTEO DE " + golpesPunto + " GOLPES!"
                     : texto.Split('\n')[0].ToUpper();
        if (Time.time - tJuez > 0.1f) foreach (var v in videomarcadores) v.Aviso(aviso);
        if (recogepelotas != null) recogepelotas.PuntoTerminado();
        golpeGanador = false;
        if (AlPunto != null) AlPunto(ganador);
    }

    void FinPartida()
    {
        if (inspeccion != null) { inspeccion.Terminar(); inspeccion = null; }
        estado = Estado.FinPartida;
        if (dosJugadores) QuitarPantallaDividida();       // el resumen y el mapa, a pantalla completa
        pelota.gameObject.SetActive(false);
        mapaReal = false;
        mapa.Recalcular(recorrido);
        mapa.Visible = true;
        camara.modo = CamaraTenis.Modo.Cenital;
        if (grabando) AlternarGrabacion();
        GuardarEnHistorial();
        // Foto de la victoria para la sala de trofeos (Fotos.cs, Sala.cs)
        if (!dosJugadores && marcador.ganador == TU)
            Fotos.Hacer(camara.GetComponent<Camera>(),
                "Victoria contra " + NombreDe(RIVAL) + " (" + marcador.juegos[TU] + "-" + marcador.juegos[RIVAL] + ")\n" +
                Superficies.Nombre(superficie) + " · " + System.DateTime.Now.ToString("dd/MM/yyyy"));
        if (!dosJugadores)
        {
            // monedas para la tienda: 1 por punto ganado, 2 por ace y 25 por ganar
            monedasGanadas = marcador.puntosGanados[TU] + 2 * aces[TU] + (marcador.ganador == TU ? 25 : 0);
            Equipamiento.Ganar(monedasGanadas);
        }
    }

    void GuardarEnHistorial()
    {
        if (guardadoEnHistorial) return;
        guardadoEnHistorial = true;
        Historial.Anadir(new Historial.Partido
        {
            rival = dosJugadores ? NombreRival + " (2 jugadores)" : NombreRival,
            superficie = Superficies.Nombre(superficie),
            juegosTu = marcador.juegos[TU],
            juegosRival = marcador.juegos[RIVAL],
            ganado = marcador.ganador == TU,
            golpes = golpes[TU],
            aces = aces[TU],
            ganadores = ganadores[TU],
            errores = errores[TU],
            faltas = faltas[TU],
            pelotaMasLarga = peloteoMasLargo,
            velocidadMaxima = velocidadMaxima[TU],
            metros = distancia[TU],
        });
    }

    static Vector3 Error(float sigma)
    {
        // ruido normal (Box-Muller) en el suelo
        float u1 = Mathf.Max(1e-6f, Random.value), u2 = Random.value;
        float r = Mathf.Sqrt(-2f * Mathf.Log(u1)) * sigma;
        return new Vector3(r * Mathf.Cos(2f * Mathf.PI * u2), 0f, r * Mathf.Sin(2f * Mathf.PI * u2));
    }

    // ------------------------------------------------------------------
    // Grabación, mapa de calor, ayudas visuales
    // ------------------------------------------------------------------
    /// Empieza la animación de golpe y la apunta para la grabación.
    void AnimarGolpe(int j, string tipo, float desde, float ritmo)
    {
        jug[j].Golpe(tipo, desde, ritmo);
        golpeRegistro[j] = tipo == "Saque" ? 3 : tipo == "Reves" ? 2 : 1;
    }

    /// Lo que hace falta para volver a rodar el partido (GeneradorVideo.cs).
    string EscenaGrabada()
    {
        var e = new GeneradorVideo.Escena
        {
            superficie = (int)superficie,
            modeloRival = string.IsNullOrEmpty(modeloRival) ? Personajes.HUGO : modeloRival,
            tinteRival = tinteRival,
        };
        return JsonUtility.ToJson(e, true);
    }

    void AlternarGrabacion()
    {
        grabando = !grabando;
        camara.fija = grabando;
        pelota.MostrarEstela(!grabando);
        if (grabando)
        {
            registro.Iniciar();
            mapa.Visible = false;
            foreach (var m in marcas) Destroy(m.Key);
            marcas.Clear();
        }
        else
        {
            rutaGuardada = registro.Guardar(EscenaGrabada());
            tGuardado = Time.time;
        }
    }

    void AlternarMapa()
    {
        if (grabando) return;
        if (!mapa.Visible) { mapaReal = false; mapa.Recalcular(recorrido); mapa.Visible = true; }
        else mapa.Visible = false;
    }

    void VerMapa(bool real)
    {
        mapaReal = real && datosRival != null;
        if (mapaReal) mapa.Recalcular(datosRival.posiciones);
        else mapa.Recalcular(recorrido);
        mapa.Visible = true;
    }

    void Marca(Vector3 p, bool dentro)
    {
        if (grabando) return;
        var m = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(m.GetComponent<Collider>());
        m.name = "Marca bote";
        m.transform.SetParent(raiz, false);
        m.transform.position = origen + new Vector3(p.x, 0.025f, p.z);
        m.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        m.transform.localScale = new Vector3(0.16f, 0.26f, 1f);
        m.GetComponent<Renderer>().sharedMaterial = dentro ? matDentro : matFuera;
        marcas.Add(new KeyValuePair<GameObject, float>(m, Time.time));
    }

    void ActualizarAyudas()
    {
        for (int i = marcas.Count - 1; i >= 0; i--)
            if (Time.time - marcas[i].Value > 3f) { Destroy(marcas[i].Key); marcas.RemoveAt(i); }

        // Dónde va a botar la pelota que viene hacia ti (desaparece al grabar)
        bool mostrar = Opciones.AyudaBote && !grabando && estado == Estado.Juego && (ultimoGolpe == RIVAL || dosJugadores) && botes == 0;
        ayudaBote.gameObject.SetActive(mostrar);
        if (mostrar)
        {
            Vector3 b = FisicaTenis.PrimerBote(PL, pelota.Velocidad);
            ayudaBote.position = origen + new Vector3(b.x, 0.024f, b.z);
        }
    }

    void Salir()
    {
        Time.timeScale = 1f;
        if (grabando) AlternarGrabacion();
        if (AlSalir != null) AlSalir();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        if (inspeccion != null) inspeccion.Terminar();
        if (registro.Activo) registro.Guardar(EscenaGrabada());
        if (mapa != null) mapa.Destruir();
        if (efectos != null) efectos.Destruir();
        if (dosJugadores) { QuitarPantallaDividida(); Mandos.Parar(); }
        foreach (var m in marcas) if (m.Key != null) Destroy(m.Key);
        // En el polideportivo la pista sigue existiendo: hay que llevarse los jugadores y la pelota
        foreach (var j in jug) if (j != null) Destroy(j.gameObject);
        if (pelota != null) Destroy(pelota.gameObject);
        if (ayudaBote != null) Destroy(ayudaBote.gameObject);
        if (recogepelotas != null) recogepelotas.Destruir();
        if (climaObj != null) climaObj.Destruir();
        foreach (var v in videomarcadores) v.Destruir();
    }

    // ------------------------------------------------------------------
    // Interfaz
    // ------------------------------------------------------------------
    void OnGUI()
    {
        if (jug[TU] == null) return;        // aún no ha empezado
        float E = Interfaz.E;
        if (grabando)
        {
            // Mínimo y quieto en una esquina, para no molestar al análisis de OpenCV
            Interfaz.Texto(Interfaz.R(16, 10, 700, 40), "<color=#ff4040>●</color> GRABANDO  ·  R para parar", 20);
            return;
        }

        if (dosJugadores && estado != Estado.FinPartida) InterfazDividida();
        else if (!dosJugadores) InterfazUnJugador(E);

        if (Time.time - tMensaje < 1.8f)
        {
            Interfaz.Panel(Interfaz.R(Screen.width / E / 2 - 300, 380, 600, 180));
            Interfaz.Texto(Interfaz.R(Screen.width / E / 2 - 300, 390, 600, 160), mensaje, 40, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
        if (pausa)
            Interfaz.Texto(Interfaz.R(0, 480, Screen.width / E, 80), "PAUSA", 60, TextAnchor.MiddleCenter, FontStyle.Bold);
        if (Time.time - tGuardado < 10f)
        {
            Interfaz.Panel(Interfaz.R(20, 230, 900, 80));
            Interfaz.Texto(Interfaz.R(35, 238, 880, 70), "Posiciones reales guardadas. Para el vídeo de OpenCV: Esc → menú → «Generar vídeo».\n" + rutaGuardada, 20);
        }

        // En pantalla dividida lo compartido va en el centro, debajo del marcador
        bool dividida = dosJugadores && estado != Estado.FinPartida;
        float W = Screen.width / E;
        // Cómo bota la pelota en esta superficie (al empezar)
        if (estado == Estado.Sorteo) InterfazSorteo(W);

        // Presentación de la gran final y frases del jefe
        if (jefeFinal && Time.time - tPresentacion < 6f)
        {
            Interfaz.Panel(Interfaz.R(W / 2 - 560, 330, 1120, 250), 0.9f);
            Interfaz.Texto(Interfaz.R(W / 2 - 560, 345, 1120, 50), "<color=#ffd23a>GRAN FINAL · ESTADIO CENTRAL</color>", 30, TextAnchor.MiddleCenter, FontStyle.Bold);
            Interfaz.Texto(Interfaz.R(W / 2 - 560, 400, 1120, 70), Estadio.JEFE_NOMBRE + "  «" + Estadio.JEFE_APODO + "»", 54, TextAnchor.MiddleCenter, FontStyle.Bold);
            Interfaz.Texto(Interfaz.R(W / 2 - 560, 475, 1120, 40), "20 Grand Slams · 310 semanas como número 1 · vuelve de la retirada para defender su corona", 24, TextAnchor.MiddleCenter);
            Interfaz.Texto(Interfaz.R(W / 2 - 560, 520, 1120, 40), "<i>«Has ganado a todos. Veamos qué tal contra mí.»</i>", 26, TextAnchor.MiddleCenter);
        }
        if (jefeFinal && Time.time - tFrase < 3f && jug[RIVAL] != null)
            Interfaz.TextoEn(camara.GetComponent<Camera>(), jug[RIVAL].transform.position + new Vector3(0f, 2.4f, 0f),
                             "<color=#ffd23a>«" + fraseJefe + "»</color>", 24);
        if (estado == Estado.Sorteo) tInfo = Time.time;      // la explicación de la pista, después del sorteo
        if (Time.time - tInfo < 7f && estado != Estado.Sorteo && !(jefeFinal && Time.time - tPresentacion < 6f))
        {
            float y = dividida ? 270 : 230;
            Interfaz.Panel(Interfaz.R(W / 2 - 620, y, 1240, 60));
            Interfaz.Texto(Interfaz.R(W / 2 - 620, y + 6, 1240, 50), Superficies.Descripcion(superficie), 24, TextAnchor.MiddleCenter);
        }
        // Radar de velocidad
        if (Time.time - tRadar < 2.5f && estado != Estado.FinPartida)
        {
            float x = dividida ? W / 2 - 240 : W - 500, y = dividida ? 200 : 150;
            Interfaz.Panel(Interfaz.R(x, y, 480, 56));
            Interfaz.Texto(Interfaz.R(x + 10, y + 6, 460, 46), radar, 24, TextAnchor.MiddleCenter);
        }
        // Ojo de halcón
        if (halcon && Time.unscaledTime - tHalcon < 3f)
        {
            float x = W / 2 - 300, y = dividida ? 270 : 120;
            Interfaz.Panel(Interfaz.R(x, y, 600, 320), 0.85f);
            Interfaz.Texto(Interfaz.R(x, y + 8, 600, 44), "OJO DE HALCÓN", 30, TextAnchor.MiddleCenter, FontStyle.Bold);
            OjoDeHalcon.Dibujar(Interfaz.R(x + 30, y + 60, 540, 190), margenHalcon, discoHalcon);
            Interfaz.Texto(Interfaz.R(x, y + 258, 600, 50), OjoDeHalcon.Veredicto(margenHalcon, lineaHalcon), 28, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
        else if (halcon && Time.unscaledTime - tHalcon >= 3f) halcon = false;

        // Juez de silla (avisos, lluvia)
        if (Time.time - tJuez < 3.5f && estado != Estado.FinPartida)
        {
            Interfaz.Panel(Interfaz.R(W / 2 - 520, dividida ? 420 : 330, 1040, 64), 0.85f);
            Interfaz.Texto(Interfaz.R(W / 2 - 510, (dividida ? 420 : 330) + 6, 1020, 54),
                "<color=#ffd23a>JUEZ DE SILLA:</color> «" + mensajeJuez + "»", 26, TextAnchor.MiddleCenter);
        }
        // Viento
        if (climaObj != null && climaObj.tipo != TipoClima.Despejado && estado != Estado.FinPartida)
        {
            float xv = dividida ? W / 2 - 160 : W - 340, yv = dividida ? 270 : 214;
            Interfaz.Panel(Interfaz.R(xv, yv, 320, 46));
            Interfaz.Texto(Interfaz.R(xv, yv + 4, 320, 40), (climaObj.Lloviendo ? "Lluvia · " : "") + climaObj.Texto(), 22, TextAnchor.MiddleCenter);
        }

        if (estado == Estado.FinPartida) { PantallaFinal(); return; }
        for (int j = 0; j < 2; j++) if (Humano(j)) BarraCarga(j);
        if (dosJugadores) return;

        // Ayuda de controles
        Interfaz.Panel(Interfaz.R(0, Screen.height / E - 66, Screen.width / E, 66), 0.5f);
        Interfaz.Texto(Interfaz.R(20, Screen.height / E - 62, Screen.width / E - 40, 60),
            "Golpes (mantén para cargar, suelta en la zona verde): ESPACIO plano  ·  J liftado  ·  K cortado  ·  L dejada  ·  I globo" +
            "   —   al golpear: ←/→ apuntas, ↑ profundo, ↓ corto\n" +
            "Mover: WASD/flechas   ·   G golpe automático: " + (golpeAutomatico ? "SÍ" : "NO") +
            "   ·   C cámara   ·   M mapa de calor   ·   R grabar para OpenCV   ·   P pausa   ·   Esc menú", 19,
            TextAnchor.MiddleCenter);
    }

    /// El jefe final provoca y, si vas por delante en juegos, entra en furia (una vez).
    void ReaccionJefe(int ganador)
    {
        if (Random.value < 0.35f)
        {
            var lista = ganador == RIVAL ? FrasesGana : FrasesSufre;
            fraseJefe = lista[Random.Range(0, lista.Length)];
            tFrase = Time.time;
        }
        if (!furia && marcador.juegos[TU] > marcador.juegos[RIVAL])
        {
            furia = true;
            velIA *= 1.08f;
            errorIA *= 0.7f;
            velBolaIA += 2f;
            falloIA = 0.005f;
            fraseJefe = "Muy bien. Ahora juego en serio.";
            tFrase = Time.time;
            Juez("¡Federer sube el nivel!");
            Sonido.Oooh();
            foreach (var v in videomarcadores) v.Aviso("¡FEDERER SUBE EL NIVEL!");
        }
    }

    void Juez(string texto)
    {
        mensajeJuez = texto;
        tJuez = Time.time;
    }

    // ------------------------------------------------------------------
    // Lluvia: el juez suspende, los recogepelotas cubren la pista con la lona y, al escampar,
    // la retiran. Línea de tiempo (s): 0 aviso · 0.5-2.5 los niños van al fondo · 2.5-7 lona ·
    // 7-13 llueve fuerte · 13 escampa · 13-17 se retira la lona · 17-19 cada uno a su sitio.
    // ------------------------------------------------------------------
    void EmpezarSuspension()
    {
        suspendido = true;
        estado = Estado.Lluvia;
        tEstado = 0f;
        climaObj.Llover(1f);
        Juez("Se suspende el partido por la lluvia. ¡Cubrid la pista!");
        foreach (var v in videomarcadores) v.Aviso("PARTIDO SUSPENDIDO · LLUVIA");
        pelota.gameObject.SetActive(false);
        for (int j = 0; j < 2; j++) { posAntesLluvia[j] = pos[j]; jug[j].Calmar(); }
    }

    void ActualizarSuspension(float dt)
    {
        float t = tEstado;
        // Los jugadores se apartan a un lado de la pista (al de la silla del juez) y luego vuelven
        for (int j = 0; j < 2; j++)
        {
            Vector3 aparte = new Vector3(PistaTenis.ANCHO / 2f + 3.2f, 0f, j == TU ? -2.5f : 2.5f);
            Vector3 destino = t < 17f ? aparte : posAntesLluvia[j];
            pos[j] = Vector3.MoveTowards(pos[j], destino, 3.5f * dt);
            jug[j].Mover(origen + pos[j], dt);
        }

        // Lona: se despliega de 2.5 a 7 s y se recoge de 13 a 17 s
        float progreso = t < 2.5f ? 0f : t < 7f ? (t - 2.5f) / 4.5f : t < 13f ? 1f : t < 17f ? 1f - (t - 13f) / 4f : 0f;
        float borde = climaObj.Lona(Mathf.SmoothStep(0f, 1f, progreso));
        int n = recogepelotas.Cuantos;
        for (int i = 0; i < n; i++)
        {
            float x = Mathf.Lerp(-PistaTenis.ANCHO / 2f, PistaTenis.ANCHO / 2f, (i + 0.5f) / n);
            if (t < 17f) recogepelotas.Forzar(i, new Vector3(x, 0f, t < 2.5f ? Clima.InicioLona - 0.6f : borde + 0.7f));
            else recogepelotas.Liberar();
        }

        if (t > 7f && t - dt <= 7f) Juez("Esperamos a que pare de llover...");
        if (t > 13f && t - dt <= 13f)
        {
            climaObj.Llover(0f);
            Juez("Ha parado de llover. ¡Retirad la lona!");
            foreach (var v in videomarcadores) v.Aviso("HA PARADO DE LLOVER");
        }
        if (t > 19f)
        {
            recogepelotas.Liberar();
            Juez("Se reanuda el partido.");
            NuevoPunto();
        }
    }

    /// Barra de carga junto al jugador mientras carga (y un momento después de golpear).
    void BarraCarga(int j)
    {
        CamaraTenis ct = j == TU ? camara : camara2;
        if (ct == null) return;
        bool activo = cargando[j] || ventanaGolpe[j] > 0f;
        bool mostrar = activo || Time.time - tGolpeHumano[j] < 0.5f;
        Golpes.DibujarBarra(ct.GetComponent<Camera>(), origen + pos[j], mostrar,
                            activo ? carga[j] : cargaUltima[j], activo ? tipoCarga[j] : tipoUltimo[j], tPerfecto[j]);
    }

    /// Marcador, energía y metros de la partida contra la máquina.
    void InterfazUnJugador(float E)
    {
        // Marcador
        Interfaz.Panel(Interfaz.R(20, 20, 470, 190));
        string saque = "<color=#d8ff4a>●</color> ";
        Interfaz.Texto(Interfaz.R(40, 30, 300, 40), (marcador.sacador == TU ? saque : "") + "Tú", 30, TextAnchor.UpperLeft, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(40, 72, 300, 40), (marcador.sacador == RIVAL ? saque : "") + NombreRival, 30, TextAnchor.UpperLeft, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(330, 30, 140, 40), marcador.juegos[TU].ToString(), 32, TextAnchor.UpperRight, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(330, 72, 140, 40), marcador.juegos[RIVAL].ToString(), 32, TextAnchor.UpperRight, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(40, 118, 430, 36), marcador.TextoJuego(NombreRival) + "   ·   a " + juegosParaGanar + " juegos", 24);
        Interfaz.Texto(Interfaz.R(40, 155, 120, 36), "Energía", 22);
        Interfaz.Barra(Interfaz.R(150, 163, 310, 18), energia[TU] / 100f,
                       energia[TU] > 30f ? new Color(0.35f, 0.85f, 0.4f) : new Color(0.95f, 0.35f, 0.25f));

        // Metros recorridos
        Interfaz.Panel(Interfaz.R(Screen.width / E - 380, 20, 360, 110));
        Interfaz.Texto(Interfaz.R(Screen.width / E - 360, 30, 330, 40), "Tú: " + distancia[TU].ToString("0") + " m recorridos", 24);
        Interfaz.Texto(Interfaz.R(Screen.width / E - 360, 72, 330, 40), NombreRival + ": " + distancia[RIVAL].ToString("0") + " m", 24);

        if (estado == Estado.Saque && marcador.sacador == TU && !saqueLanzado)
            Interfaz.Texto(Interfaz.R(0, 600, Screen.width / E, 50), "Pulsa ESPACIO para sacar", 34, TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    /// Pantalla dividida: marcador común arriba en el centro y, en cada mitad, la energía,
    /// los controles y el aviso de saque de ese jugador.
    void InterfazDividida()
    {
        float E = Interfaz.E, W = Screen.width / E, H = Screen.height / E;
        var antes = GUI.color;
        GUI.color = Color.black;                                       // línea que separa las dos mitades
        GUI.DrawTexture(new Rect(Screen.width / 2f - 3f, 0f, 6f, Screen.height), Texture2D.whiteTexture);
        GUI.color = antes;

        // Marcador común
        Interfaz.Panel(Interfaz.R(W / 2 - 330, 14, 660, 180), 0.8f);
        string saque = "<color=#d8ff4a>●</color> ";
        Interfaz.Texto(Interfaz.R(W / 2 - 310, 22, 440, 40), (marcador.sacador == TU ? saque : "") + "<color=#7fb0ff>Jugador 1</color>", 30, TextAnchor.UpperLeft, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(W / 2 - 310, 62, 440, 40), (marcador.sacador == RIVAL ? saque : "") + "<color=#ff7a70>Jugador 2</color>", 30, TextAnchor.UpperLeft, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(W / 2 + 150, 22, 160, 40), marcador.juegos[TU].ToString(), 32, TextAnchor.UpperRight, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(W / 2 + 150, 62, 160, 40), marcador.juegos[RIVAL].ToString(), 32, TextAnchor.UpperRight, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(W / 2 - 310, 106, 620, 36), marcador.TextoJuego(NombreDe(RIVAL), NombreDe(TU)) + "   ·   a " + juegosParaGanar + " juegos", 24, TextAnchor.MiddleCenter);
        Interfaz.Texto(Interfaz.R(W / 2 - 310, 148, 620, 36), "P / OPTIONS: pausa   ·   Esc: salir", 19, TextAnchor.MiddleCenter);

        for (int j = 0; j < 2; j++)
        {
            float x0 = j == TU ? 0f : W / 2f;
            bool uno = j == TU;
            Interfaz.Panel(Interfaz.R(x0 + 20, H - 118, W / 2 - 40, 100), 0.55f);
            Interfaz.Texto(Interfaz.R(x0 + 40, H - 112, 140, 36), "Energía", 22);
            Interfaz.Barra(Interfaz.R(x0 + 160, H - 102, 320, 18), energia[j] / 100f,
                           energia[j] > 30f ? new Color(0.35f, 0.85f, 0.4f) : new Color(0.95f, 0.35f, 0.25f));
            Interfaz.Texto(Interfaz.R(x0 + 500, H - 112, W / 2 - 540, 36), distancia[j].ToString("0") + " m", 22, TextAnchor.UpperRight);
            Interfaz.Texto(Interfaz.R(x0 + 40, H - 70, W / 2 - 80, 40),
                (uno ? "<b>Jugador 1</b>" : "<b>Jugador 2</b>") + " · " + Mandos.Nombre(Mando(j)) +
                "   ·   mover: stick o " + (uno ? "WASD" : "flechas") +
                "   ·   golpes (mantén para cargar): ✕ plano · ○ liftado · □ cortado · R1 dejada · △ globo" +
                (uno ? "  (teclado: Espacio/J/K/L/I)" : "  (teclado: Enter)"), 17);
            if (estado == Estado.Saque && marcador.sacador == j && !saqueLanzado)
                Interfaz.Texto(Interfaz.R(x0, 640, W / 2, 50), "Pulsa ✕ o " + (uno ? "ESPACIO" : "ENTER") + " para sacar", 30, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // Al empezar: qué mando lleva cada uno
        if (Time.time - tMandos < 6f)
        {
            Interfaz.Panel(Interfaz.R(W / 2 - 480, 345, 960, 70), 0.85f);
            Interfaz.Texto(Interfaz.R(W / 2 - 480, 350, 960, 60),
                "Mandos conectados: " + Mandos.Conectados + "   ·   Jugador 1: " + Mandos.Nombre(0) + "   ·   Jugador 2: " + Mandos.Nombre(1),
                22, TextAnchor.MiddleCenter);
        }
    }

    void PantallaFinal()
    {
        float E = Interfaz.E, x = Screen.width / E / 2 - 420;
        Interfaz.Panel(Interfaz.R(x, 150, 840, 780), 0.85f);
        bool ganas = marcador.ganador == TU;
        string titulo = dosJugadores ? "¡Gana el " + NombreDe(marcador.ganador) + "!" : ganas ? "¡Has ganado!" : "Gana " + NombreRival;
        Interfaz.Texto(Interfaz.R(x, 165, 840, 60), titulo, 48, TextAnchor.MiddleCenter, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(x, 225, 840, 40), "Juegos " + marcador.juegos[TU] + " - " + marcador.juegos[RIVAL] +
                       "   ·   " + Superficies.Nombre(superficie), 28, TextAnchor.MiddleCenter);

        string[] filas = { "Puntos ganados", "Golpes", "Aces", "Golpes ganadores", "Errores", "Faltas de saque",
                           "Bola más rápida", "Metros recorridos" };
        string[] tu = { marcador.puntosGanados[TU].ToString(), golpes[TU].ToString(), aces[TU].ToString(), ganadores[TU].ToString(),
                        errores[TU].ToString(), faltas[TU].ToString(), velocidadMaxima[TU].ToString("0") + " km/h", distancia[TU].ToString("0") + " m" };
        string[] riv = { marcador.puntosGanados[RIVAL].ToString(), golpes[RIVAL].ToString(), aces[RIVAL].ToString(), ganadores[RIVAL].ToString(),
                         errores[RIVAL].ToString(), faltas[RIVAL].ToString(), velocidadMaxima[RIVAL].ToString("0") + " km/h", distancia[RIVAL].ToString("0") + " m" };
        Interfaz.Texto(Interfaz.R(x + 420, 280, 180, 40), NombreDe(TU), 26, TextAnchor.MiddleCenter, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(x + 600, 280, 220, 40), NombreRival, 26, TextAnchor.MiddleCenter, FontStyle.Bold);
        for (int i = 0; i < filas.Length; i++)
        {
            float y = 322 + 38 * i;
            Interfaz.Texto(Interfaz.R(x + 50, y, 370, 38), filas[i], 24);
            Interfaz.Texto(Interfaz.R(x + 420, y, 180, 38), tu[i], 24, TextAnchor.MiddleCenter);
            Interfaz.Texto(Interfaz.R(x + 600, y, 220, 38), riv[i], 24, TextAnchor.MiddleCenter);
        }
        Interfaz.Texto(Interfaz.R(x + 40, 630, 760, 36), "Peloteo más largo: " + peloteoMasLargo + " golpes" +
            (dosJugadores ? "" : "   ·   <color=#ffd23a>●</color> +" + monedasGanadas + " monedas para la tienda"), 22, TextAnchor.MiddleCenter);

        Interfaz.Texto(Interfaz.R(x + 40, 690, 760, 40),
            mapaReal ? "Mapa de calor: el partido REAL (datos de OpenCV)" : "Mapa de calor: tu partida (azul tú, rojo el rival)",
            22, TextAnchor.MiddleCenter);
        if (datosRival != null && Interfaz.Boton(Interfaz.R(x + 120, 735, 600, 56),
                mapaReal ? "Ver el mapa de mi partida" : "Comparar con el partido real"))
            VerMapa(!mapaReal);
        if (AlTerminar != null)
        {
            if (Interfaz.Boton(Interfaz.R(x + 120, 805, 600, 60), "Continuar", 30)) AlTerminar(marcador.ganador);
            return;
        }
        if (Interfaz.Boton(Interfaz.R(x + 120, 805, 290, 60), "Jugar otra vez", 28))
        {
            var juego = FindAnyObjectByType<TenisJuego>();
            if (juego != null) juego.EmpezarPartida();
        }
        if (Interfaz.Boton(Interfaz.R(x + 430, 805, 290, 60), "Menú", 28)) Salir();
    }
}
