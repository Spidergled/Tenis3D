using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// Genera el VÍDEO de una partida grabada con la tecla R, para analizarlo con OpenCV.
///
/// Grabar vídeo mientras se juega hacía que el juego fuera a tirones (Unity tiene que guardar
/// cada fotograma antes de seguir). Por eso se hace en dos pasos:
///   1. Jugando, la tecla R solo apunta las posiciones exactas en verdad_XXXX.csv (gratis).
///   2. Aquí, sin nadie jugando, se vuelve a "rodar" el partido fotograma a fotograma desde
///      la cámara de TV: jugadores, animaciones de golpe y pelota salen del CSV. El Recorder
///      (Editor/GrabarVideo.cs) guarda partida_XXXX.mp4 a 30 fps. Puede tardar lo que haga
///      falta: el vídeo sale siempre fluido y sincronizado con el CSV.
///
/// El Recorder solo existe en el editor de Unity: en un ejecutable este modo no está.
/// </summary>
public class GeneradorVideo : MonoBehaviour
{
    public const float FPS = 30f;

    /// Superficie y aspecto del rival (escena_XXXX.json, lo escribe Partida al grabar).
    [System.Serializable]
    public class Escena
    {
        public int superficie = (int)Superficie.Dura;
        public string modeloRival = Personajes.HUGO;
        public Color tinteRival = new Color(0.95f, 0.3f, 0.28f);
    }

    /// El editor escucha estos avisos para empezar y parar el Recorder.
    public static event System.Action<string> AlEmpezar;
    public static event System.Action AlTerminar;

    public string rutaCsv;
    public CamaraTenis camara;
    public System.Action<string> AlAcabar;           // mensaje para el menú

    struct Fila { public float t; public Vector2 fondo, cerca; public Vector3 pelota; public bool hayPelota; public int golpeF, golpeC; }
    readonly List<Fila> filas = new List<Fila>();
    Transform raiz;
    Jugador fondo, cerca;
    Pelota pelota;
    int fotograma = -2, siguienteFila;
    float duracion;
    bool grabando;
    string rutaVideo;

    /// La última grabación (verdad_*.csv más reciente), o null si no hay ninguna.
    public static string UltimaGrabacion()
    {
        if (!Directory.Exists(Registro.Carpeta)) return null;
        string ultima = null;
        foreach (var f in Directory.GetFiles(Registro.Carpeta, "verdad_*.csv"))
            if (ultima == null || string.CompareOrdinal(f, ultima) > 0) ultima = f;
        return ultima;
    }

    void Start()
    {
        if (!Leer()) { Acabar("La grabación está vacía o no se puede leer."); return; }
        string sello = Path.GetFileNameWithoutExtension(rutaCsv).Replace("verdad_", "");
        rutaVideo = Path.Combine(Path.GetDirectoryName(rutaCsv), "partida_" + sello);

        var escena = new Escena();
        string rutaEscena = Path.Combine(Path.GetDirectoryName(rutaCsv), "escena_" + sello + ".json");
        if (File.Exists(rutaEscena)) JsonUtility.FromJsonOverwrite(File.ReadAllText(rutaEscena), escena);

        // La misma pista, con el centro en el origen, y la misma cámara de TV que al grabar
        raiz = new GameObject("Rodaje para OpenCV").transform;
        PistaTenis.Construir(raiz, (Superficie)escena.superficie);
        fondo = Jugador.Crear(raiz, "Rival", true, escena.tinteRival, true, false, escena.modeloRival);
        cerca = Jugador.Crear(raiz, "Tú", false, Color.white, true, false, Personajes.TU);
        pelota = Pelota.Crear(raiz);
        pelota.MostrarEstela(false);
        camara.centro = Vector3.zero;
        camara.modo = CamaraTenis.Modo.Television;
        camara.fija = true;
        camara.Saltar();
        Graficos.ModoGrabacion(camara.GetComponent<Camera>(), true);
    }

    void Update()
    {
        if (filas.Count == 0) return;
        fotograma++;
        // Dos fotogramas de margen para que todo esté colocado antes de empezar a grabar
        if (fotograma == 0)
        {
            grabando = AlEmpezar != null;
            if (!grabando) { Acabar("Para generar el vídeo hace falta el editor de Unity con el paquete Recorder."); return; }
            AlEmpezar(rutaVideo);
        }
        float t = Mathf.Max(0, fotograma) / FPS;
        Colocar(t, fotograma <= 0 ? 0f : 1f / FPS);
        if (t > duracion) Acabar("Vídeo listo: " + rutaVideo + ".mp4\nAhora haz doble clic en analizar_partida_unity.bat (carpeta de OpenCV).");
    }

    void Colocar(float t, float dt)
    {
        // fila anterior y siguiente a t, interpolando entre ellas
        while (siguienteFila < filas.Count - 1 && filas[siguienteFila + 1].t <= t)
        {
            siguienteFila++;
            var f = filas[siguienteFila];
            if (f.golpeF > 0) fondo.Golpe(Tipo(f.golpeF), 0f, f.golpeF == 3 ? 1f : 1.3f);
            if (f.golpeC > 0) cerca.Golpe(Tipo(f.golpeC), 0f, f.golpeC == 3 ? 1f : 1.3f);
        }
        var a = filas[siguienteFila];
        var b = filas[Mathf.Min(siguienteFila + 1, filas.Count - 1)];
        float k = b.t > a.t ? Mathf.Clamp01((t - a.t) / (b.t - a.t)) : 0f;

        Vector2 pf = Vector2.Lerp(a.fondo, b.fondo, k), pc = Vector2.Lerp(a.cerca, b.cerca, k);
        fondo.Mover(PistaTenis.AUnity(pf.x, pf.y), dt);
        cerca.Mover(PistaTenis.AUnity(pc.x, pc.y), dt);

        bool hay = a.hayPelota && b.hayPelota;
        pelota.gameObject.SetActive(hay || a.hayPelota);
        if (hay || a.hayPelota)
        {
            Vector3 p = hay ? Vector3.Lerp(a.pelota, b.pelota, k) : a.pelota;
            pelota.Sujetar(PistaTenis.AUnity(p.x, p.y, p.z));
        }
    }

    static string Tipo(int g) { return g == 3 ? "Saque" : g == 2 ? "Reves" : "Derecha"; }

    bool Leer()
    {
        if (string.IsNullOrEmpty(rutaCsv) || !File.Exists(rutaCsv)) return false;
        var lineas = File.ReadAllLines(rutaCsv);
        if (lineas.Length < 3) return false;
        var cab = new List<string>(lineas[0].Trim().Split(','));
        int iT = cab.IndexOf("segundo"), iFx = cab.IndexOf("fondo_x_m"), iFy = cab.IndexOf("fondo_y_m");
        int iCx = cab.IndexOf("cerca_x_m"), iCy = cab.IndexOf("cerca_y_m");
        int iBx = cab.IndexOf("pelota_x_m"), iBy = cab.IndexOf("pelota_y_m"), iBh = cab.IndexOf("pelota_h_m");
        int iGf = cab.IndexOf("golpe_fondo"), iGc = cab.IndexOf("golpe_cerca");
        for (int i = 1; i < lineas.Length; i++)
        {
            var c = lineas[i].Trim().Split(',');
            if (c.Length < 6) continue;
            var f = new Fila
            {
                t = Num(c, iT),
                fondo = new Vector2(Num(c, iFx), Num(c, iFy)),
                cerca = new Vector2(Num(c, iCx), Num(c, iCy)),
                golpeF = (int)Num(c, iGf, 0f),
                golpeC = (int)Num(c, iGc, 0f),
            };
            f.pelota = new Vector3(Num(c, iBx), Num(c, iBy), Num(c, iBh));
            f.hayPelota = !float.IsNaN(f.pelota.x) && !float.IsNaN(f.pelota.z);
            if (float.IsNaN(f.t)) continue;
            filas.Add(f);
        }
        if (filas.Count < 2) return false;
        duracion = filas[filas.Count - 1].t;
        return true;
    }

    static float Num(string[] c, int i, float siNo = float.NaN)
    {
        float v;
        if (i < 0 || i >= c.Length) return siNo;
        return float.TryParse(c[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : siNo;
    }

    void Acabar(string mensaje)
    {
        if (grabando && AlTerminar != null) AlTerminar();
        grabando = false;
        filas.Clear();
        if (AlAcabar != null) { var a = AlAcabar; AlAcabar = null; a(mensaje); }
    }

    void OnDestroy()
    {
        if (grabando && AlTerminar != null) AlTerminar();
        grabando = false;
        if (raiz != null) Destroy(raiz.gameObject);
        if (camara != null)
        {
            camara.fija = false;
            Graficos.ModoGrabacion(camara.GetComponent<Camera>(), false);
        }
    }

    void OnGUI()
    {
        // No sale en el vídeo: el Recorder graba lo que ve la cámara, no la pantalla
        if (filas.Count == 0) return;
        float E = Interfaz.E, W = Screen.width / E;
        float avance = Mathf.Clamp01(Mathf.Max(0, fotograma) / FPS / Mathf.Max(duracion, 0.01f));
        Interfaz.Panel(Interfaz.R(W / 2 - 420, 30, 840, 130), 0.85f);
        Interfaz.Texto(Interfaz.R(W / 2 - 420, 40, 840, 44), "Generando el vídeo para OpenCV… " + Mathf.RoundToInt(avance * 100) + " %", 30, TextAnchor.MiddleCenter, FontStyle.Bold);
        Interfaz.Barra(Interfaz.R(W / 2 - 380, 92, 760, 18), avance, new Color(0.35f, 0.85f, 0.4f));
        Interfaz.Texto(Interfaz.R(W / 2 - 420, 116, 840, 36), "No hace falta tocar nada. Puede ir lento: el vídeo saldrá fluido.", 20, TextAnchor.MiddleCenter);
    }
}
