using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PUNTO DE ENTRADA. Añade este componente a un GameObject vacío de la escena y pulsa Play:
/// crea la cámara, la luz y la pista, y muestra el menú. (Si se te olvida, se añade solo:
/// ver Arrancar() más abajo.)
///
///  - Partida rápida: tú contra la máquina, eligiendo rival, pista, hora, clima y dificultad.
///    El rival se comporta como el jugador real de su vídeo (datos sacados con OpenCV).
///  - Polideportivo: el torneo contra los tres profesionales, la final del estadio, el club
///    (entrenador, retos, tienda, sala de trofeos) y el 1 contra 1 con un amigo.
///
/// Los partidos son los CSV de Assets/TenisReplay/Resources/Partidos (copias de
/// salida/&lt;video&gt;/posiciones.csv del proyecto de OpenCV). Para añadir uno, copia su
/// posiciones.csv ahí con el nombre del vídeo (por ejemplo, mi_partido.csv).
/// </summary>
public class TenisJuego : MonoBehaviour
{
    enum Pantalla { Menu, Partida, Polideportivo, Generando }

    Pantalla pantalla = Pantalla.Menu;
    List<DatosPartido> partidos = new List<DatosPartido>();
    int rival, dificultad = 1, juegos = 2;
    CamaraTenis camara;
    Transform raiz;
    Component modo;
    Polideportivo polideportivo;
    Publico.Gradas gradas;                               // público de la partida rápida
    Paseo paseo;

    static readonly string[] Dificultades = { "Fácil", "Normal", "Difícil" };

    // Partida rápida: rivales (uno por jugador real, aunque tenga varios partidos) y pista
    readonly List<int> rivales = new List<int>();        // índices de 'partidos'
    Superficie pistaRapida = Superficie.Dura;
    int climaRapida;                                     // Clima.Opciones: despejado, viento, lluvia, aleatorio
    static readonly Superficie[] Pistas = { Superficie.Dura, Superficie.Tierra, Superficie.Cesped };
    static readonly string[] NombresPistas = { "Rápida", "Tierra batida", "Césped" };
    string avisoMenu = "";
    float tAvisoMenu = -100f;

    /// Si al darle a Play no hay ningún TenisJuego en la escena, se crea uno: así el juego
    /// arranca en cualquier escena sin tener que preparar nada.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (FindAnyObjectByType<TenisJuego>() == null)
            new GameObject("Juego").AddComponent<TenisJuego>();
    }

    void Start()
    {
        CargarPartidos();
        PrepararCamaraYLuz();
        // Se empieza directamente en el polideportivo (modo principal). Con Esc se va al
        // menú, desde donde están la partida rápida y el vídeo para OpenCV.
        EntrarPolideportivo();
    }

    void CargarPartidos()
    {
        foreach (var csv in Resources.LoadAll<TextAsset>("Partidos"))
        {
            var d = DatosPartido.DesdeCsv(csv.name, csv.text);
            if (d == null) continue;
            d.titulo = DatosPartido.TituloDe(csv.name);
            partidos.Add(d);
        }
        partidos.Sort((a, b) => string.CompareOrdinal(a.archivo, b.archivo));
        // Un botón por rival: "Djokovic" sale en dos partidos pero se elige una sola vez
        var vistos = new HashSet<string>();
        for (int i = 0; i < partidos.Count; i++)
            if (vistos.Add(Rival(partidos[i]))) rivales.Add(i);
        if (partidos.Count == 0)
            Debug.LogWarning("[Tenis] No hay partidos en Resources/Partidos: el rival no usará datos reales.");
    }

    void PrepararCamaraYLuz()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        camara = cam.GetComponent<CamaraTenis>();
        if (camara == null) camara = cam.gameObject.AddComponent<CamaraTenis>();
        camara.modo = CamaraTenis.Modo.Libre;

        Light sol = null;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { sol = l; break; }
        if (sol == null)
        {
            sol = new GameObject("Sol").AddComponent<Light>();
            sol.type = LightType.Directional;
        }
        Graficos.Preparar(cam, sol);      // cielo, luz ambiente y postprocesado (Graficos.cs)
    }

    /// "Djokovic - Sonego (Viena)" -> "Djokovic": el jugador de arriba del vídeo es el rival.
    static string Rival(DatosPartido d)
    {
        int i = d.titulo.IndexOf(" - ");
        return i > 0 ? d.titulo.Substring(0, i) : d.titulo;
    }

    void ConstruirPista(string archivoColores)
    {
        if (raiz != null) Destroy(raiz.gameObject);
        raiz = new GameObject("Pista").transform;
        Color pista, exterior;
        DatosPartido.ColoresDe(archivoColores, out pista, out exterior);
        PistaTenis.Construir(raiz, pista, exterior);
        PistaTenis.ConstruirFisica(raiz);
    }

    // ------------------------------------------------------------------
    // Cambios de pantalla
    // ------------------------------------------------------------------
    public void EmpezarPartida()
    {
        Limpiar();
        if (pistaRapida == Superficie.Dura)
            ConstruirPista("partido_prueba");  // pista dura azul (donde mejor funciona OpenCV)
        else
        {
            if (raiz != null) Destroy(raiz.gameObject);
            raiz = new GameObject("Pista").transform;
            PistaTenis.Construir(raiz, pistaRapida);     // tierra o césped (con sus franjas)
            PistaTenis.ConstruirFisica(raiz);
        }
        // Gradas con público a los dos lados, como en el polideportivo (aplauden en cada punto)
        Color asiento = pistaRapida == Superficie.Tierra ? new Color(0.55f, 0.3f, 0.2f)
                      : pistaRapida == Superficie.Cesped ? new Color(0.2f, 0.42f, 0.25f) : new Color(0.2f, 0.32f, 0.55f);
        gradas = Publico.CrearGradas(raiz, asiento, 26, 7, false);
        Graficos.AplicarHora(Opciones.Noche);              // enciende los focos si es de noche
        var p = gameObject.AddComponent<Partida>();
        p.datosRival = rivales.Count > 0 ? partidos[rivales[rival]] : null;
        p.superficie = pistaRapida;                        // bote, rozamiento y efectos de esa pista
        p.clima = Clima.DeOpcion(climaRapida);             // viento o lluvia
        if (p.datosRival != null)
        {
            p.nombreRival = Rival(p.datosRival);
            // Si es uno de los rivales del polideportivo, con su mismo cuerpo y su ropa
            foreach (var c in Polideportivo.Configuracion)
                if (c.rival == p.nombreRival)
                {
                    p.modeloRival = c.modelo;
                    p.tinteRival = c.tenir ? c.color : Color.white;
                    p.colorRival = c.color;
                }
        }
        p.dificultad = dificultad;
        p.juegosParaGanar = juegos;
        p.camara = camara;
        p.raiz = raiz;
        p.AlSalir = VolverAlMenu;
        p.AlPunto = g => { if (gradas != null) gradas.Aplaudir(g == Partida.TU ? 2.5f : 1.2f); };
        modo = p;
        pantalla = Pantalla.Partida;
    }

    /// Modo torneo: el polideportivo con las tres pistas.
    void EntrarPolideportivo()
    {
        Limpiar();
        if (raiz != null) Destroy(raiz.gameObject);
        raiz = null;
        polideportivo = gameObject.AddComponent<Polideportivo>();
        paseo = gameObject.AddComponent<Paseo>();
        paseo.polideportivo = polideportivo;
        paseo.camara = camara;
        paseo.AlSalir = VolverAlMenu;
        pantalla = Pantalla.Polideportivo;
    }

    /// Vuelve a rodar la última partida grabada (tecla R) y saca su vídeo para OpenCV.
    void GenerarVideo()
    {
        string csv = GeneradorVideo.UltimaGrabacion();
        if (csv == null) { AvisoMenu("No hay ninguna grabación: en un partido pulsa R para empezar y R para terminar."); return; }
        Limpiar();
        if (raiz != null) Destroy(raiz.gameObject);
        raiz = null;
        var g = gameObject.AddComponent<GeneradorVideo>();
        g.rutaCsv = csv;
        g.camara = camara;
        g.AlAcabar = mensaje => { VolverAlMenu(); AvisoMenu(mensaje); };
        modo = g;
        pantalla = Pantalla.Generando;
    }

    void AvisoMenu(string s) { avisoMenu = s; tAvisoMenu = Time.time; }

    void VolverAlMenu()
    {
        Limpiar();
        ConstruirPista("partido_prueba");
        camara.modo = CamaraTenis.Modo.Libre;
        pantalla = Pantalla.Menu;
    }

    void Limpiar()
    {
        if (modo != null) Destroy(modo);
        if (paseo != null) Destroy(paseo);
        if (polideportivo != null) Destroy(polideportivo);
        modo = null; paseo = null; polideportivo = null;
        camara.fija = false;
        camara.centro = Vector3.zero;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (gradas != null)
        {
            if (pantalla == Pantalla.Partida) gradas.Actualizar(Time.deltaTime);
            else gradas = null;                    // la pista (y su público) ya se ha destruido
        }
        if (pantalla == Pantalla.Menu)
        {
            // la cámara libre gira despacio alrededor de la pista detrás del menú
            camara.modo = CamaraTenis.Modo.Libre;
            camara.giro += Time.deltaTime * 6f;
            camara.inclinacion = 28f;
            camara.distancia = 32f;
        }
    }

    // ------------------------------------------------------------------
    // Menú
    // ------------------------------------------------------------------
    void OnGUI()
    {
        if (pantalla != Pantalla.Menu) return;
        float E = Interfaz.E, W = Screen.width / E;
        float x = W / 2 - 430;
        Interfaz.Panel(Interfaz.R(x, 40, 860, 960), 0.8f);
        Interfaz.Texto(Interfaz.R(x, 80, 860, 70), "Tenis 3D", 64, TextAnchor.MiddleCenter, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(x, 150, 860, 40), "Del vídeo a los datos con OpenCV, y de los datos a un partido con Unity", 22, TextAnchor.MiddleCenter);

        // --- Modo torneo ---
        Interfaz.Texto(Interfaz.R(x + 60, 210, 740, 40), "<b>Torneo en el polideportivo</b>", 32);
        Interfaz.Texto(Interfaz.R(x + 60, 252, 740, 60), "Pasea por el club y reta a los profesionales en tierra, pista dura y césped. Gánales dos veces para llevarte el trofeo.", 22);
        if (Interfaz.Boton(Interfaz.R(x + 60, 318, 740, 70), "ENTRAR AL POLIDEPORTIVO", 34)) EntrarPolideportivo();

        Opciones.Panel(x + 880, 60);

        // --- Partida rápida ---
        Interfaz.Texto(Interfaz.R(x + 60, 406, 740, 40), "<b>Partida rápida</b>", 30);
        string nombreRival = rivales.Count > 0 ? Rival(partidos[rivales[rival]]) : "(sin datos reales)";
        Interfaz.Texto(Interfaz.R(x + 60, 454, 200, 44), "Jugar contra:", 26);
        if (Interfaz.Boton(Interfaz.R(x + 240, 450, 560, 50), nombreRival, 26) && rivales.Count > 0)
            rival = (rival + 1) % rivales.Count;
        int ip = System.Array.IndexOf(Pistas, pistaRapida);
        Interfaz.Texto(Interfaz.R(x + 60, 510, 200, 44), "Pista:", 26);
        if (Interfaz.Boton(Interfaz.R(x + 240, 506, 270, 50), NombresPistas[ip])) pistaRapida = Pistas[(ip + 1) % Pistas.Length];
        Interfaz.Texto(Interfaz.R(x + 530, 510, 160, 44), "Hora:", 26);
        if (Interfaz.Boton(Interfaz.R(x + 670, 506, 130, 50), Opciones.Noche ? "Noche" : "Día")) Opciones.Noche = !Opciones.Noche;
        Interfaz.Texto(Interfaz.R(x + 60, 566, 200, 44), "Clima:", 26);
        if (Interfaz.Boton(Interfaz.R(x + 240, 562, 270, 50), Clima.Opciones[climaRapida])) climaRapida = (climaRapida + 1) % Clima.Opciones.Length;
        Interfaz.Texto(Interfaz.R(x + 60, 622, 200, 44), "Dificultad:", 26);
        if (Interfaz.Boton(Interfaz.R(x + 240, 618, 270, 50), Dificultades[dificultad])) dificultad = (dificultad + 1) % 3;
        Interfaz.Texto(Interfaz.R(x + 530, 622, 160, 44), "Juegos:", 26);
        if (Interfaz.Boton(Interfaz.R(x + 670, 618, 130, 50), juegos.ToString())) juegos = juegos % 4 + 1;
        if (Interfaz.Boton(Interfaz.R(x + 60, 676, 740, 56), "JUGAR", 30)) EmpezarPartida();

        // --- Vídeo para OpenCV ---
        Interfaz.Texto(Interfaz.R(x + 60, 750, 740, 40), "<b>Vídeo para OpenCV</b>", 30);
        string ultima = GeneradorVideo.UltimaGrabacion();
        Interfaz.Texto(Interfaz.R(x + 60, 792, 440, 52),
            ultima == null ? "Graba jugando con la tecla R" : "Última: " + System.IO.Path.GetFileName(ultima), 20);
#if UNITY_EDITOR
        if (Interfaz.Boton(Interfaz.R(x + 510, 792, 290, 52), "GENERAR VÍDEO", 26)) GenerarVideo();
#else
        Interfaz.Texto(Interfaz.R(x + 510, 792, 290, 52), "(solo en el editor)", 20);
#endif
        if (Time.time - tAvisoMenu < 15f)
        {
            Interfaz.Panel(Interfaz.R(x, 1004, 860, 70), 0.9f);
            Interfaz.Texto(Interfaz.R(x + 20, 1006, 820, 66), avisoMenu, 20, TextAnchor.MiddleCenter);
        }

        Interfaz.Texto(Interfaz.R(x + 30, 852, 800, 146),
            "<b>Controles en partido</b>\n" +
            "Mover: WASD o flechas  ·  Golpes (mantén para cargar): ESPACIO plano · J liftado · K cortado · L dejada · I globo\n" +
            "Al golpear: ←/→ apunta, ↑ profundo, ↓ corto  ·  " +
            "G golpe automático  ·  C cámara  ·  M mapa de calor  ·  R graba para OpenCV  ·  P pausa  ·  Esc salir", 19);
    }
}
