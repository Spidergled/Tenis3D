using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El polideportivo: un mundo abierto pequeño y cerrado por colinas, con tres pistas
/// (tierra batida, pista dura y césped), gradas con público, gente paseando, el club con
/// el tablero del torneo y el entrenador. En cada pista espera un tenista profesional
/// que juega con el estilo de los datos REALES sacados con OpenCV.
///
/// Este script solo CONSTRUYE el mundo y anima a la gente; lo que hace el jugador
/// (caminar, entrar a jugar, hablar con el entrenador) está en Paseo.cs.
/// </summary>
public class Polideportivo : MonoBehaviour
{
    /// Una pista del polideportivo.
    public class Pista
    {
        public int indice;
        public Superficie superficie;
        public string rival;                 // nombre del tenista que espera en esta pista
        public string csv;                   // partido real del que salen sus datos (Resources/Partidos)
        public Color colorRival;
        public string modeloRival;           // su modelo 3D (Personajes.cs)
        public Color tinteRival;             // color de su ropa (blanco = la original)
        public Vector3 origen;               // centro de la pista (la red)
        public Transform raiz;
        public DatosPartido datos;
        public Jugador rivalEsperando;
        public Vector3 puerta;               // donde hay que ir para jugar
        public readonly List<Publico.Espectador> publico = new List<Publico.Espectador>();
        public float tAplauso;
        public Renderer[] luces = new Renderer[2];   // las dos luces de su fila en el tablero
        public string Titulo { get { return Superficies.Nombre(superficie).ToUpper(); } }
    }

    // ------------------------------------------------------------------
    // Configuración: quién juega en cada pista y con qué datos.
    // El de césped usa provisionalmente los datos de Monfils-Paire (pista dura verde):
    // cuando analicéis un partido de césped con OpenCV, poned aquí su CSV.
    // ------------------------------------------------------------------
    // Cada rival tiene su propio cuerpo; 'tenir' tiñe su ropa con su color (solo queda bien
    // en ropa blanca, como la del tenista de Hugo).
    public class Config
    {
        public Superficie sup; public string rival, csv, modelo; public Color color; public bool tenir;
        public Config(Superficie s, string r, string c, Color col, string m, bool t)
        { sup = s; rival = r; csv = c; color = col; modelo = m; tenir = t; }
    }
    public static readonly Config[] Configuracion =
    {
        new Config(Superficie.Tierra, "Tsitsipas", "video_input8", new Color(0.9f, 0.22f, 0.22f), Personajes.HUGO, true),
        new Config(Superficie.Dura, "Djokovic", "video_input2", new Color(0.25f, 0.8f, 0.35f), "Personajes/Bryce", false),
        new Config(Superficie.Cesped, "Monfils", "video_input4", new Color(0.98f, 0.82f, 0.2f), "Personajes/Remy", false),
    };
    public const float SEPARACION = 40f;                 // distancia entre pistas (m)
    public static readonly Vector3 SALIDA = new Vector3(0f, 0.1f, -46f);
    public static readonly Vector3 TABLERO = new Vector3(-8f, 0f, -40f);
    public static readonly Vector3 ENTRENADOR = new Vector3(8f, 0f, -40f);
    public static readonly Vector3 TIENDA = new Vector3(9.4f, 0f, -47.5f);   // delante del mostrador
    public static readonly Vector3 PUERTA_CLUB = new Vector3(0f, 0f, -50.6f); // entrada a la sala de trofeos (Sala.cs)
    const float X_MIN = -72f, X_MAX = 112f, Z_MIN = -66f, Z_MAX = 120f; // límites del mundo (al norte, el estadio)
    // Pista de exhibición (1 contra 1 con un amigo, pantalla dividida): al este, sin gradas
    public static readonly Vector3 EXHIBICION = new Vector3(84f, 0f, 0f);

    public int publicoPorGrada = 26;
    public readonly List<Pista> pistas = new List<Pista>();
    public Pista exhibicion;                             // no cuenta para el torneo
    public Pista estadio;                                // la gran final (Estadio.cs)
    public Jugador entrenador;
    Transform mundo;
    readonly List<Paseante> paseantes = new List<Paseante>();
    Material bombillaApagada, bombillaVerde, bombillaOro;
    bool nieblaAntes;
    float sombrasAntes;
    int cascadasAntes;

    void Awake()
    {
        mundo = new GameObject("Polideportivo").transform;

        // Sombras más cortas: con la distancia por defecto (~150 m y 4 cascadas) Unity pinta
        // todo el polideportivo varias veces más solo para las sombras.
        sombrasAntes = QualitySettings.shadowDistance;
        cascadasAntes = QualitySettings.shadowCascades;
        QualitySettings.shadowDistance = 60f;
        QualitySettings.shadowCascades = 2;

        nieblaAntes = RenderSettings.fog;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.88f);
        RenderSettings.fogStartDistance = 120f;
        RenderSettings.fogEndDistance = 420f;

        Terreno.Crear(mundo, X_MIN, X_MAX, Z_MIN, Z_MAX);
        ConstruirCaminos();
        for (int i = 0; i < Configuracion.Length; i++) ConstruirPista(i);
        ConstruirExhibicion();
        estadio = Estadio.Construir(mundo);
        ConstruirClub();
        ConstruirArboles();
        ConstruirLimites();
        ConstruirPaseantes(16);
        ActualizarTablero();
        Graficos.AplicarHora(Opciones.Noche);         // de día o de noche (con focos y farolas)
    }

    void OnDestroy()
    {
        RenderSettings.fog = nieblaAntes;
        QualitySettings.shadowDistance = sombrasAntes;
        QualitySettings.shadowCascades = cascadasAntes;
        if (mundo != null) Destroy(mundo.gameObject);
    }

    // ------------------------------------------------------------------
    // Pistas, gradas y público
    // ------------------------------------------------------------------
    void ConstruirPista(int i)
    {
        var c = Configuracion[i];
        var p = new Pista
        {
            indice = i, superficie = c.sup, rival = c.rival, csv = c.csv, colorRival = c.color,
            modeloRival = c.modelo, tinteRival = c.tenir ? c.color : Color.white,
            origen = new Vector3((i - 1) * SEPARACION, 0f, 0f),
        };
        p.raiz = new GameObject("Pista " + p.Titulo).transform;
        p.raiz.SetParent(mundo, false);
        p.raiz.position = p.origen;
        PistaTenis.Construir(p.raiz, p.superficie);
        PistaTenis.ConstruirFisica(p.raiz);
        p.puerta = p.origen + new Vector3(0f, 0f, -(PistaTenis.LARGO / 2f + 10.5f));

        var texto = Resources.Load<TextAsset>("Partidos/" + p.csv);
        if (texto != null)
        {
            p.datos = DatosPartido.DesdeCsv(p.csv, texto.text);
            if (p.datos != null) p.datos.titulo = DatosPartido.TituloDe(p.csv);
        }

        // Valla metálica alrededor (se ve a través) y arco de entrada con el cartel
        Material valla = PistaTenis.MaterialTransparente(new Color(0.15f, 0.18f, 0.2f, 0.35f));
        float vx = PistaTenis.ANCHO / 2f + 7f, vz = PistaTenis.LARGO / 2f + 8.5f;
        PistaTenis.Caja(p.raiz, "Valla", new Vector3(0f, 1.75f, vz), new Vector3(2 * vx, 3.5f, 0.05f), valla);
        PistaTenis.Caja(p.raiz, "Valla", new Vector3(-vx, 1.75f, 0f), new Vector3(0.05f, 3.5f, 2 * vz), valla);
        PistaTenis.Caja(p.raiz, "Valla", new Vector3(vx, 1.75f, 0f), new Vector3(0.05f, 3.5f, 2 * vz), valla);
        Material arco = PistaTenis.MaterialOpaco(new Color(0.12f, 0.14f, 0.18f));
        PistaTenis.Caja(p.raiz, "Arco", new Vector3(-2.2f, 1.6f, -vz - 0.2f), new Vector3(0.25f, 3.2f, 0.25f), arco);
        PistaTenis.Caja(p.raiz, "Arco", new Vector3(2.2f, 1.6f, -vz - 0.2f), new Vector3(0.25f, 3.2f, 0.25f), arco);
        PistaTenis.Caja(p.raiz, "Cartel", new Vector3(0f, 3.5f, -vz - 0.2f), new Vector3(5.2f, 1.2f, 0.2f), arco);
        Texto3D.Crear(p.raiz, p.Titulo + "\n" + p.rival, new Vector3(0f, 3.5f, -vz - 0.32f), 0.09f, Color.white);

        // Gradas a los dos lados, con público sentado mirando a la pista (Publico.cs)
        var gradas = Publico.CrearGradas(p.raiz, c.color * 0.7f + Color.white * 0.1f, publicoPorGrada, 10 + i, true);
        p.publico.AddRange(gradas.gente);

        // El profesional espera en su pista, peloteando en el aire de vez en cuando
        p.rivalEsperando = Jugador.Crear(p.raiz, p.rival, true, p.tinteRival, true, false, p.modeloRival);
        p.rivalEsperando.Mover(p.origen + new Vector3(0f, 0f, PistaTenis.LARGO / 2f + 1f), 0f);
        pistas.Add(p);
    }

    /// Pista aparte para jugar contra un amigo en pantalla dividida. Como se pinta dos veces
    /// (una por jugador), no lleva gradas ni público: así va fluida.
    void ConstruirExhibicion()
    {
        var p = new Pista
        {
            indice = -1, superficie = Superficie.Dura, rival = "Jugador 2",
            colorRival = new Color(1f, 0.3f, 0.25f), modeloRival = Personajes.TU,
            tinteRival = new Color(0.85f, 0.12f, 0.12f),            // el mismo tenista, con camiseta roja
            origen = EXHIBICION,
        };
        p.raiz = new GameObject("Pista de exhibición").transform;
        p.raiz.SetParent(mundo, false);
        p.raiz.position = p.origen;
        // Morada, para distinguirla de las del torneo (bota como una pista dura)
        PistaTenis.Construir(p.raiz, new Color(0.36f, 0.25f, 0.56f), new Color(0.2f, 0.17f, 0.32f));
        PistaTenis.ConstruirFisica(p.raiz);
        p.puerta = p.origen + new Vector3(0f, 0f, -(PistaTenis.LARGO / 2f + 10.5f));

        Material valla = PistaTenis.MaterialTransparente(new Color(0.15f, 0.18f, 0.2f, 0.35f));
        float vx = PistaTenis.ANCHO / 2f + 7f, vz = PistaTenis.LARGO / 2f + 8.5f;
        PistaTenis.Caja(p.raiz, "Valla", new Vector3(0f, 1.75f, vz), new Vector3(2 * vx, 3.5f, 0.05f), valla);
        PistaTenis.Caja(p.raiz, "Valla", new Vector3(-vx, 1.75f, 0f), new Vector3(0.05f, 3.5f, 2 * vz), valla);
        PistaTenis.Caja(p.raiz, "Valla", new Vector3(vx, 1.75f, 0f), new Vector3(0.05f, 3.5f, 2 * vz), valla);
        Material arco = PistaTenis.MaterialOpaco(new Color(0.2f, 0.12f, 0.3f));
        PistaTenis.Caja(p.raiz, "Arco", new Vector3(-2.8f, 1.6f, -vz - 0.2f), new Vector3(0.25f, 3.2f, 0.25f), arco);
        PistaTenis.Caja(p.raiz, "Arco", new Vector3(2.8f, 1.6f, -vz - 0.2f), new Vector3(0.25f, 3.2f, 0.25f), arco);
        PistaTenis.Caja(p.raiz, "Cartel", new Vector3(0f, 3.6f, -vz - 0.2f), new Vector3(6.4f, 1.4f, 0.2f), arco);
        Texto3D.Crear(p.raiz, "JUEGA CONTRA\nTU AMIGO", new Vector3(0f, 3.6f, -vz - 0.32f), 0.09f, new Color(1f, 0.85f, 0.35f));

        exhibicion = p;
    }

    /// El público de una pista aplaude durante unos segundos.
    public void Aplaudir(Pista p, float segundos)
    {
        foreach (var persona in p.publico) if (Random.value < 0.85f) persona.Aplaudir(true);
        p.tAplauso = Time.time + segundos;
    }

    // ------------------------------------------------------------------
    // Club, tablero del torneo y entrenador
    // ------------------------------------------------------------------
    void ConstruirClub()
    {
        Material pared = PistaTenis.MaterialOpaco(new Color(0.88f, 0.86f, 0.8f));
        Material tejado = PistaTenis.MaterialOpaco(new Color(0.55f, 0.22f, 0.18f));
        Material cristal = PistaTenis.MaterialOpaco(new Color(0.35f, 0.5f, 0.62f), 0.9f);
        Material oscuro = PistaTenis.MaterialOpaco(new Color(0.15f, 0.16f, 0.18f));
        Bloque(mundo, "Club", new Vector3(0f, 2.5f, -57f), new Vector3(24f, 5f, 10f), pared);
        Bloque(mundo, "Tejado", new Vector3(0f, 5.2f, -57f), new Vector3(25f, 0.4f, 11f), tejado);
        PistaTenis.Caja(mundo, "Puerta", new Vector3(0f, 1.3f, -51.95f), new Vector3(2.4f, 2.6f, 0.1f), oscuro);
        for (int k = -1; k <= 1; k += 2)
            for (int v = 1; v <= 3; v++)
                PistaTenis.Caja(mundo, "Ventana", new Vector3(k * (2.5f + v * 2.6f), 2.6f, -51.95f), new Vector3(1.8f, 1.6f, 0.1f), cristal);
        Texto3D.Crear(mundo, "CLUB DE TENIS", new Vector3(0f, 4.2f, -51.85f), 0.14f, new Color(0.15f, 0.2f, 0.3f), 180f);

        // Tablero del torneo: una fila por pista con dos luces (nivel 1 y nivel 2)
        Material panel = PistaTenis.MaterialOpaco(new Color(0.1f, 0.14f, 0.22f));
        Bloque(mundo, "Tablero", TABLERO + new Vector3(0f, 2.1f, 0f), new Vector3(4.4f, 3.0f, 0.2f), panel);
        PistaTenis.Caja(mundo, "Poste", TABLERO + new Vector3(-1.8f, 0.4f, 0f), new Vector3(0.15f, 0.8f, 0.15f), oscuro);
        PistaTenis.Caja(mundo, "Poste", TABLERO + new Vector3(1.8f, 0.4f, 0f), new Vector3(0.15f, 0.8f, 0.15f), oscuro);
        Texto3D.Crear(mundo, "TORNEO", TABLERO + new Vector3(0f, 3.3f, -0.12f), 0.09f, Color.white);
        bombillaApagada = PistaTenis.MaterialOpaco(new Color(0.25f, 0.27f, 0.3f));
        bombillaVerde = PistaTenis.MaterialOpaco(new Color(0.3f, 1f, 0.4f), 0.9f);
        bombillaOro = PistaTenis.MaterialOpaco(new Color(1f, 0.8f, 0.15f), 0.9f);
        for (int i = 0; i < pistas.Count; i++)
        {
            float y = 2.75f - 0.75f * i;
            Texto3D.Crear(mundo, pistas[i].rival, TABLERO + new Vector3(-0.6f, y, -0.12f), 0.06f, Color.white);
            for (int n = 0; n < 2; n++)
                pistas[i].luces[n] = PistaTenis.Primitiva(PrimitiveType.Sphere, mundo, "Luz",
                    TABLERO + new Vector3(1.0f + 0.6f * n, y, -0.12f), Vector3.one * 0.35f, bombillaApagada).GetComponent<Renderer>();
        }

        // Entrenador
        entrenador = Jugador.Crear(mundo, "Entrenador", true, Color.white, false, false, Personajes.ENTRENADOR);   // mira hacia la salida (-Z)
        entrenador.Mover(ENTRENADOR, 0f);
        Texto3D.Crear(mundo, "ENTRENADOR", ENTRENADOR + new Vector3(0f, 2.3f, 0f), 0.05f, new Color(1f, 0.85f, 0.4f));
        ConstruirTienda();
    }

    /// Quiosco de la tienda de equipación (Tienda.cs), en la plaza del club, mirando a la plaza (-X).
    void ConstruirTienda()
    {
        Vector3 c = TIENDA + new Vector3(1.6f, 0f, 0f);
        Material madera = PistaTenis.MaterialOpaco(new Color(0.55f, 0.38f, 0.24f), 0.3f);
        Material blanco = PistaTenis.MaterialOpaco(new Color(0.95f, 0.95f, 0.95f), 0.3f);
        Material rojo = PistaTenis.MaterialOpaco(new Color(0.78f, 0.15f, 0.15f), 0.3f);
        Bloque(mundo, "Mostrador", c + new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.1f, 3.4f), madera);
        Bloque(mundo, "Pared tienda", c + new Vector3(1.1f, 1.4f, 0f), new Vector3(0.15f, 2.8f, 3.6f), blanco);
        foreach (float z in new[] { -1.7f, 1.7f })
            PistaTenis.Caja(mundo, "Poste tienda", c + new Vector3(-0.5f, 1.45f, z), new Vector3(0.1f, 2.9f, 0.1f), madera);
        // Toldo a rayas
        for (int i = 0; i < 8; i++)
        {
            var raya = PistaTenis.Caja(mundo, "Toldo", c + new Vector3(0.2f, 2.95f, -1.75f + i * 0.5f + 0.25f),
                                       new Vector3(1.9f, 0.05f, 0.5f), i % 2 == 0 ? rojo : blanco);
            raya.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        }
        // Lo que se vende: camisetas de colores y raquetas sobre el mostrador
        Color[] colores = { new Color(0.8f, 0.12f, 0.12f), new Color(0.15f, 0.55f, 0.25f), new Color(0.98f, 0.82f, 0.15f), new Color(0.45f, 0.22f, 0.65f) };
        for (int i = 0; i < colores.Length; i++)
            PistaTenis.Caja(mundo, "Camiseta", c + new Vector3(1.0f, 1.9f, -1.2f + i * 0.8f), new Vector3(0.05f, 0.6f, 0.55f),
                            PistaTenis.MaterialOpaco(colores[i], 0.2f));
        var negro = PistaTenis.MaterialOpaco(new Color(0.1f, 0.1f, 0.12f), 0.4f);
        foreach (float z in new[] { -0.8f, 0.6f })
        {
            var cabeza = PistaTenis.Primitiva(PrimitiveType.Sphere, mundo, "Raqueta", c + new Vector3(0f, 1.13f, z), new Vector3(0.3f, 0.03f, 0.38f), negro);
            PistaTenis.Caja(mundo, "Mango", c + new Vector3(0f, 1.13f, z + 0.32f), new Vector3(0.04f, 0.04f, 0.3f), negro);
        }
        Texto3D.Crear(mundo, "TIENDA", c + new Vector3(-0.75f, 3.3f, 0f), 0.06f, new Color(1f, 0.85f, 0.4f), 90f);
    }

    /// Enciende las luces del tablero según el progreso (verde = nivel 1 ganado, oro = campeón).
    public void ActualizarTablero()
    {
        foreach (var p in pistas)
        {
            int nivel = Progreso.Nivel(p.indice);
            p.luces[0].sharedMaterial = nivel >= 1 ? bombillaVerde : bombillaApagada;
            p.luces[1].sharedMaterial = nivel >= 2 ? bombillaOro : bombillaApagada;
        }
        Estadio.Actualizar();                       // la reja del estadio se abre al ser campeón de todo
    }

    // ------------------------------------------------------------------
    // Caminos, árboles, farolas y límites
    // ------------------------------------------------------------------
    void ConstruirCaminos()
    {
        Material suelo = PistaTenis.MaterialOpaco(new Color(0.58f, 0.56f, 0.52f));
        Camino(suelo, -64f, -34f, 104f, -26f);      // paseo principal delante de las pistas
        Camino(suelo, -14f, -52f, 14f, -34f);       // plaza del club
        Camino(suelo, -22.5f, -26f, -17.5f, 30f);   // pasillos entre pistas
        Camino(suelo, 17.5f, -26f, 22.5f, 30f);
        Camino(suelo, -64f, 26f, 104f, 30.5f);      // paseo de atrás
        Camino(suelo, -64.5f, -26f, -59.5f, 26f);   // laterales
        Camino(suelo, 59.5f, -26f, 64.5f, 26f);
        Camino(suelo, 101f, -26f, 106f, 26f);       // lateral de la pista de exhibición
        Camino(suelo, -3f, 30.5f, 3f, 44f);         // camino al estadio central
        Camino(suelo, -14f, 44f, 14f, 50f);         // explanada de la entrada del estadio

        Material farola = PistaTenis.MaterialOpaco(new Color(0.18f, 0.2f, 0.22f), 0.6f);
        Material bombilla = PistaTenis.MaterialOpaco(new Color(1f, 0.95f, 0.75f), 0.9f);
        for (float x = -56f; x <= 104f; x += 16f)
        {
            Bloque(mundo, "Farola", new Vector3(x, 2f, -35f), new Vector3(0.15f, 4f, 0.15f), farola);
            var bola = PistaTenis.Primitiva(PrimitiveType.Sphere, mundo, "Bombilla", new Vector3(x, 4.1f, -35f), Vector3.one * 0.45f, bombilla);
            // De noche la farola se enciende (luz cálida sin sombras)
            var luz = new GameObject("Luz farola").AddComponent<Light>();
            luz.transform.SetParent(mundo, false);
            luz.transform.localPosition = new Vector3(x, 3.7f, -35f);
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.82f, 0.55f);
            luz.intensity = 9f;
            luz.range = 14f;
            luz.shadows = LightShadows.None;
            Graficos.RegistrarLuzNocturna(luz, bola.GetComponent<Renderer>(), new Color(1f, 0.85f, 0.6f));
        }
        Material banco = PistaTenis.MaterialOpaco(new Color(0.45f, 0.3f, 0.18f));
        for (float x = -48f; x <= 96f; x += 16f) Bloque(mundo, "Banco", new Vector3(x, 0.25f, -35.5f), new Vector3(2f, 0.5f, 0.6f), banco);
    }

    Texture2D adoquines;

    /// Camino de adoquines (textura generada en Graficos.cs, baldosas de unos 75 cm).
    void Camino(Material suelo, float x0, float z0, float x1, float z1)
    {
        if (adoquines == null) adoquines = Graficos.Adoquines();
        float ancho = Mathf.Abs(x1 - x0), largo = Mathf.Abs(z1 - z0);
        var mat = Graficos.ConTextura(suelo.color, adoquines, new Vector2(ancho / 3f, largo / 3f), 0.1f);
        PistaTenis.Caja(mundo, "Camino", new Vector3((x0 + x1) / 2f, 0.002f, (z0 + z1) / 2f),
                        new Vector3(ancho, 0.02f, largo), mat);
    }

    void ConstruirArboles()
    {
        var rnd = new System.Random(4);
        Material tronco = PistaTenis.MaterialOpaco(new Color(0.36f, 0.24f, 0.14f));
        Material[] hojas =
        {
            PistaTenis.MaterialOpaco(new Color(0.18f, 0.42f, 0.16f)),
            PistaTenis.MaterialOpaco(new Color(0.24f, 0.5f, 0.2f)),
            PistaTenis.MaterialOpaco(new Color(0.15f, 0.36f, 0.2f)),
        };
        var puntos = new List<Vector3>();
        for (float x = X_MIN + 3f; x <= X_MAX - 3f; x += 7f) { puntos.Add(new Vector3(x, 0f, Z_MIN + 3f)); puntos.Add(new Vector3(x, 0f, Z_MAX - 3f)); }
        for (float z = Z_MIN + 10f; z <= Z_MAX - 10f; z += 7f) { puntos.Add(new Vector3(X_MIN + 3f, 0f, z)); puntos.Add(new Vector3(X_MAX - 3f, 0f, z)); }
        foreach (var p0 in puntos)
        {
            if (Mathf.Abs(p0.x) < 16f && p0.z < -50f) continue;      // no tapar el club
            var p = p0 + new Vector3((float)rnd.NextDouble() * 2f - 1f, 0f, (float)rnd.NextDouble() * 2f - 1f);
            float h = 3f + 2.5f * (float)rnd.NextDouble();
            // Tronco cilíndrico y copa hecha con varias esferas de verdes distintos (más natural)
            PistaTenis.Primitiva(PrimitiveType.Cylinder, mundo, "Tronco", p + new Vector3(0f, h / 2f, 0f),
                new Vector3(0.35f, h / 2f, 0.35f), tronco);
            float copa = 2.8f + 1.8f * (float)rnd.NextDouble();
            Vector3 centro = p + new Vector3(0f, h + copa * 0.3f, 0f);
            PistaTenis.Primitiva(PrimitiveType.Sphere, mundo, "Copa", centro,
                new Vector3(copa, copa * 0.95f, copa), hojas[rnd.Next(hojas.Length)]);
            for (int k = 0; k < 3; k++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, r = copa * 0.38f;
                var desp = new Vector3(Mathf.Cos(ang) * r, copa * (0.1f + 0.25f * (float)rnd.NextDouble()), Mathf.Sin(ang) * r);
                float t = copa * (0.55f + 0.2f * (float)rnd.NextDouble());
                PistaTenis.Primitiva(PrimitiveType.Sphere, mundo, "Copa", centro + desp, Vector3.one * t, hojas[rnd.Next(hojas.Length)]);
            }
        }
    }

    void ConstruirLimites()
    {
        // Paredes invisibles: el mundo está "cerrado" por las colinas y por estos muros
        float xc = (X_MIN + X_MAX) / 2f, ancho = X_MAX - X_MIN;
        Muro(new Vector3(X_MIN, 5f, (Z_MIN + Z_MAX) / 2f), new Vector3(1f, 10f, Z_MAX - Z_MIN));
        Muro(new Vector3(X_MAX, 5f, (Z_MIN + Z_MAX) / 2f), new Vector3(1f, 10f, Z_MAX - Z_MIN));
        Muro(new Vector3(xc, 5f, Z_MIN), new Vector3(ancho, 10f, 1f));
        Muro(new Vector3(xc, 5f, Z_MAX), new Vector3(ancho, 10f, 1f));
    }

    void Muro(Vector3 c, Vector3 t)
    {
        var g = new GameObject("Limite");
        g.transform.SetParent(mundo, false);
        g.transform.position = c;
        g.AddComponent<BoxCollider>().size = t;
    }

    /// Caja CON colisionador (para que el jugador no la atraviese).
    static void Bloque(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = tam;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // ------------------------------------------------------------------
    // Gente paseando (no se puede interactuar con ellos)
    // ------------------------------------------------------------------
    class Paseante
    {
        public Jugador persona;
        public Vector3[] ruta;
        public int siguiente;
        public float velocidad;
        public Vector3 pos;
    }

    void ConstruirPaseantes(int cuantos)
    {
        Vector3[] exterior = { new Vector3(-62, 0, -30), new Vector3(62, 0, -30), new Vector3(62, 0, 28), new Vector3(-62, 0, 28) };
        Vector3[] pasillos = { new Vector3(-20, 0, -30), new Vector3(-20, 0, 28), new Vector3(20, 0, 28), new Vector3(20, 0, -30) };
        var rnd = new System.Random(21);
        for (int i = 0; i < cuantos; i++)
        {
            var ruta = (Vector3[])(i % 3 == 0 ? pasillos : exterior).Clone();
            if (i % 2 == 1) System.Array.Reverse(ruta);
            // cada uno va un poco desplazado dentro del camino, para que no vayan en fila
            var desvio = new Vector3((float)rnd.NextDouble() * 2.4f - 1.2f, 0f, (float)rnd.NextDouble() * 2.4f - 1.2f);
            for (int k = 0; k < ruta.Length; k++) ruta[k] += desvio;
            int tramo = rnd.Next(ruta.Length);
            float f = (float)rnd.NextDouble();
            var color = Color.HSVToRGB((float)rnd.NextDouble(), 0.3f + 0.5f * (float)rnd.NextDouble(), 0.45f + 0.5f * (float)rnd.NextDouble());
            var persona = Jugador.Crear(mundo, "Paseante", false, color, false, true, Personajes.Gente[i % Personajes.Gente.Length]);
            persona.mirarAlMoverse = true;
            foreach (var t in persona.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Publico.CAPA_GENTE;
            var pa = new Paseante
            {
                persona = persona, ruta = ruta, siguiente = (tramo + 1) % ruta.Length,
                velocidad = 1.1f + 0.5f * (float)rnd.NextDouble(),
                pos = Vector3.Lerp(ruta[tramo], ruta[(tramo + 1) % ruta.Length], f),
            };
            persona.Mover(pa.pos, 0f);
            paseantes.Add(pa);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        foreach (var pa in paseantes)
        {
            Vector3 destino = pa.ruta[pa.siguiente];
            pa.pos = Vector3.MoveTowards(pa.pos, destino, pa.velocidad * dt);
            if (Vector3.Distance(pa.pos, destino) < 0.05f) pa.siguiente = (pa.siguiente + 1) % pa.ruta.Length;
            pa.persona.Mover(pa.pos, dt);
        }
        foreach (var p in pistas)
        {
            foreach (var persona in p.publico) persona.Actualizar(dt);
            if (p.tAplauso > 0f && Time.time > p.tAplauso)
            {
                foreach (var persona in p.publico) persona.Aplaudir(false);
                p.tAplauso = 0f;
            }
            // El profesional que espera hace algún golpe al aire de vez en cuando
            var r = p.rivalEsperando;
            if (r != null && r.gameObject.activeSelf)
            {
                r.Mover(r.transform.position, dt);
                if (Random.value < dt / 3.5f) r.Golpe(Random.value < 0.5f ? "Derecha" : "Reves");
            }
        }
        if (estadio != null)
        {
            foreach (var persona in estadio.publico) persona.Actualizar(dt);
            if (estadio.tAplauso > 0f && Time.time > estadio.tAplauso)
            {
                foreach (var persona in estadio.publico) persona.Aplaudir(false);
                estadio.tAplauso = 0f;
            }
        }
        if (entrenador != null) entrenador.Animar(dt);
    }
}
