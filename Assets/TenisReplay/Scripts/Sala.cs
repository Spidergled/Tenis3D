using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Sala de trofeos del club (se entra con E por la puerta del club). Se construye al entrar,
/// con lo que llevas conseguido hasta ese momento, y se destruye al salir:
///  - Pared oeste: vitrinas de las tres pistas (trofeo si eres campeón, placa si la ganaste en
///    normal, vacía si no) y, encima, las fotos de tus últimas victorias (Fotos.cs).
///  - Centro: la vitrina de la gran final (trofeo gigante si has ganado a Federer).
///  - Pared sur: paneles con tus récords (Historial.cs) y con los retos y premios.
///  - Paredes norte y este: la galería del club, con fotos simuladas de campeones, entrenadores
///    y socios: cada una se "hace" en un plató 3D con los personajes del juego posando.
/// Está construida "en el aire" (y = 40) sobre el club: al entrar, el jugador se teletransporta.
/// </summary>
public class Sala : MonoBehaviour
{
    public static readonly Vector3 ORIGEN = new Vector3(0f, 40f, -57f);
    const float HX = 11f, HZ = 13f, ALTO = 6.5f;

    /// Dónde aparece el jugador al entrar y dónde está la salida (en el mundo).
    public static Vector3 Entrada { get { return ORIGEN + new Vector3(0f, 0.1f, -HZ + 4.5f); } }
    public static Vector3 Salida { get { return ORIGEN + new Vector3(0f, 0f, -HZ + 0.8f); } }

    Transform raiz;
    readonly List<Object> creados = new List<Object>();

    public static Sala Crear(Transform padre)
    {
        var go = new GameObject("Sala de trofeos");
        go.transform.SetParent(padre, false);
        go.transform.position = ORIGEN;
        var s = go.AddComponent<Sala>();
        s.raiz = go.transform;
        s.Construir();
        return s;
    }

    void Construir()
    {
        Habitacion();
        Vitrinas();
        Fotografias();
        Records();
        Galeria();
    }

    // ------------------------------------------------------------------
    // Habitación
    // ------------------------------------------------------------------
    void Habitacion()
    {
        Material suelo = Graficos.ConTextura(new Color(0.5f, 0.34f, 0.22f), Graficos.Grano(0.25f, 6f, 9), new Vector2(6f, 7f), 0.35f);
        Material pared = PistaTenis.MaterialOpaco(new Color(0.9f, 0.88f, 0.82f), 0.1f);
        Material zocalo = PistaTenis.MaterialOpaco(new Color(0.16f, 0.2f, 0.3f), 0.3f);
        Bloque("Suelo", new Vector3(0f, -0.1f, 0f), new Vector3(2f * HX, 0.2f, 2f * HZ), suelo);
        Bloque("Techo", new Vector3(0f, ALTO + 0.1f, 0f), new Vector3(2f * HX, 0.2f, 2f * HZ), pared);
        Bloque("Pared norte", new Vector3(0f, ALTO / 2f, HZ + 0.15f), new Vector3(2f * HX, ALTO, 0.3f), pared);
        Bloque("Pared sur", new Vector3(0f, ALTO / 2f, -HZ - 0.15f), new Vector3(2f * HX, ALTO, 0.3f), pared);
        Bloque("Pared este", new Vector3(HX + 0.15f, ALTO / 2f, 0f), new Vector3(0.3f, ALTO, 2f * HZ), pared);
        Bloque("Pared oeste", new Vector3(-HX - 0.15f, ALTO / 2f, 0f), new Vector3(0.3f, ALTO, 2f * HZ), pared);
        // Zócalo azul del club
        PistaTenis.Caja(raiz, "Zócalo", new Vector3(0f, 0.4f, HZ - 0.01f), new Vector3(2f * HX, 0.8f, 0.04f), zocalo);
        PistaTenis.Caja(raiz, "Zócalo", new Vector3(0f, 0.4f, -HZ + 0.01f), new Vector3(2f * HX, 0.8f, 0.04f), zocalo);
        PistaTenis.Caja(raiz, "Zócalo", new Vector3(HX - 0.01f, 0.4f, 0f), new Vector3(0.04f, 0.8f, 2f * HZ), zocalo);
        PistaTenis.Caja(raiz, "Zócalo", new Vector3(-HX + 0.01f, 0.4f, 0f), new Vector3(0.04f, 0.8f, 2f * HZ), zocalo);

        // Puerta de salida
        PistaTenis.Caja(raiz, "Puerta", new Vector3(0f, 1.4f, -HZ + 0.05f), new Vector3(2.4f, 2.8f, 0.1f), PistaTenis.MaterialOpaco(new Color(0.3f, 0.2f, 0.12f), 0.3f));
        Texto("SALIDA (E)", new Vector3(0f, 3.15f, -HZ + 0.12f), 0.035f, new Color(0.2f, 0.25f, 0.35f), 180f);

        // Luces (siempre encendidas) con lámparas en el techo
        Material lampara = PistaTenis.MaterialOpaco(new Color(1f, 0.96f, 0.85f), 0.5f);
        lampara.EnableKeyword("_EMISSION");
        lampara.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.85f) * 2f);
        foreach (float x in new[] { -6f, 0f, 6f })
            foreach (float z in new[] { -7f, 0f, 7f })
            {
                PistaTenis.Caja(raiz, "Lámpara", new Vector3(x, ALTO - 0.05f, z), new Vector3(1.4f, 0.08f, 1.4f), lampara);
                var luz = new GameObject("Luz sala").AddComponent<Light>();
                luz.transform.SetParent(raiz, false);
                luz.transform.localPosition = new Vector3(x, ALTO - 0.4f, z);
                luz.type = LightType.Point;
                luz.color = new Color(1f, 0.95f, 0.88f);
                luz.intensity = 3.2f;
                luz.range = 11f;
                luz.shadows = LightShadows.None;
            }
        Texto("SALA DE TROFEOS", new Vector3(0f, ALTO - 0.55f, -HZ + 0.12f), 0.07f, new Color(0.16f, 0.2f, 0.3f), 180f);
    }

    // ------------------------------------------------------------------
    // Vitrinas: una por pista y la de la gran final en el centro
    // ------------------------------------------------------------------
    void Vitrinas()
    {
        var pd = FindFirstObjectByType<Polideportivo>();
        Material peana = PistaTenis.MaterialOpaco(new Color(0.12f, 0.1f, 0.09f), 0.6f);
        Material cristal = PistaTenis.MaterialTransparente(new Color(0.75f, 0.85f, 0.95f, 0.18f));
        Material plata = PistaTenis.MaterialOpaco(new Color(0.8f, 0.82f, 0.86f), 0.85f);
        if (plata.HasProperty("_Metallic")) plata.SetFloat("_Metallic", 1f);

        string[] superficies = { "Tierra batida", "Pista dura", "Césped" };
        string[] rivales = { "Tsitsipas", "Djokovic", "Monfils" };
        if (pd != null)
            for (int i = 0; i < pd.pistas.Count && i < 3; i++) { superficies[i] = Superficies.Nombre(pd.pistas[i].superficie); rivales[i] = pd.pistas[i].rival; }

        for (int i = 0; i < 3; i++)
        {
            Vector3 p = new Vector3(-HX + 1.6f, 0f, 7f - 7f * i);
            Bloque("Peana", p + new Vector3(0f, 0.6f, 0f), new Vector3(1.4f, 1.2f, 1.4f), peana);
            Bloque("Vitrina", p + new Vector3(0f, 2.0f, 0f), new Vector3(1.3f, 1.6f, 1.3f), cristal);
            int nivel = Progreso.Nivel(i);
            string estado;
            if (nivel >= 2)
            {
                Trofeo(p + new Vector3(0f, 1.2f, 0f), 2.4f);
                estado = "¡CAMPEÓN!";
            }
            else if (nivel == 1)
            {
                var placa = PistaTenis.Primitiva(PrimitiveType.Cylinder, raiz, "Medalla", p + new Vector3(0f, 1.75f, 0f), new Vector3(0.5f, 0.03f, 0.5f), plata);
                placa.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                estado = "Ganado en normal\nfalta el difícil";
            }
            else estado = "Vacía\ngana a " + rivales[i];
            Texto(superficies[i].ToUpper() + "\n" + rivales[i] + "\n" + estado, p + new Vector3(0.72f, 0.75f, 0f), 0.018f,
                  nivel >= 2 ? new Color(1f, 0.85f, 0.35f) : Color.white, -90f);
        }

        // Gran final, en el centro, con cordón alrededor y un foco
        Vector3 c = new Vector3(0f, 0f, 1f);
        Bloque("Peana final", c + new Vector3(0f, 0.7f, 0f), new Vector3(1.8f, 1.4f, 1.8f), peana);
        Bloque("Vitrina final", c + new Vector3(0f, 2.4f, 0f), new Vector3(1.7f, 2f, 1.7f), cristal);
        bool final = Progreso.FinalesGanadas > 0;
        if (final) Trofeo(c + new Vector3(0f, 1.4f, 0f), 3.6f);
        Texto("GRAN FINAL\n" + Estadio.JEFE_NOMBRE + "\n" + (final ? "¡CAMPEÓN ABSOLUTO!" : Progreso.FinalDesbloqueada ? "te espera en el estadio" : "aún sin jugar"),
              c + new Vector3(0f, 0.85f, -0.92f), 0.026f, final ? new Color(1f, 0.85f, 0.35f) : Color.white, 0f);
        Material poste = PistaTenis.MaterialOpaco(new Color(0.85f, 0.7f, 0.3f), 0.8f);
        Material cordon = PistaTenis.MaterialOpaco(new Color(0.6f, 0.08f, 0.1f), 0.3f);
        foreach (float sx in new[] { -1.8f, 1.8f })
            foreach (float sz in new[] { -1.8f, 1.8f })
                Bloque("Poste", c + new Vector3(sx, 0.5f, sz), new Vector3(0.08f, 1f, 0.08f), poste);
        foreach (float s in new[] { -1.8f, 1.8f })
        {
            PistaTenis.Caja(raiz, "Cordón", c + new Vector3(0f, 0.85f, s), new Vector3(3.6f, 0.05f, 0.05f), cordon);
            PistaTenis.Caja(raiz, "Cordón", c + new Vector3(s, 0.85f, 0f), new Vector3(0.05f, 0.05f, 3.6f), cordon);
        }
        var foco = new GameObject("Foco trofeo").AddComponent<Light>();
        foco.transform.SetParent(raiz, false);
        foco.transform.localPosition = c + new Vector3(0f, ALTO - 0.3f, 0f);
        foco.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        foco.type = LightType.Spot;
        foco.spotAngle = 35f;
        foco.intensity = final ? 30f : 8f;
        foco.range = 9f;
        foco.color = new Color(1f, 0.92f, 0.75f);
    }

    void Trofeo(Vector3 base_, float escala)
    {
        var t = Ceremonia.CrearTrofeo(raiz);
        t.localScale = Vector3.one * escala;
        t.localPosition = base_ + new Vector3(0f, 0.24f * escala, 0f);    // la peana del trofeo está 0,2 por debajo
        // Dentro de la sala no hay cielo que reflejar: el oro 100 % metálico se veía casi negro.
        // Menos metálico y con un poco de brillo propio, se ve dorado.
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            var m = r.material;
            creados.Add(m);
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            if (c.r < 0.7f || c.b > 0.5f) continue;                            // la peana oscura se queda igual
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.35f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.75f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 0.35f);
        }
    }

    // ------------------------------------------------------------------
    // Fotos de tus victorias (pared oeste, encima de las vitrinas)
    // ------------------------------------------------------------------
    void Fotografias()
    {
        Texto("TUS VICTORIAS", new Vector3(-HX + 0.12f, ALTO - 0.6f, 0f), 0.05f, new Color(0.16f, 0.2f, 0.3f), -90f);
        var fotos = Fotos.Ultimas(6);
        Material marco = PistaTenis.MaterialOpaco(new Color(0.15f, 0.12f, 0.1f), 0.4f);
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = new Vector3(-HX + 0.1f, 4.3f, 10.5f - 4.2f * i);
            PistaTenis.Caja(raiz, "Marco", p, new Vector3(0.06f, 1.25f, 2.05f), marco);
            if (i < fotos.Count)
            {
                creados.Add(fotos[i].imagen);
                Pantalla(p + new Vector3(0.05f, 0f, 0f), new Vector2(1.9f, 1.07f), fotos[i].imagen, -90f);
                Texto(fotos[i].pie, p + new Vector3(0.1f, -0.85f, 0f), 0.012f, new Color(0.15f, 0.15f, 0.2f), -90f);
            }
            else
            {
                Pantalla(p + new Vector3(0.05f, 0f, 0f), new Vector2(1.9f, 1.07f), null, -90f);
                Texto(i == fotos.Count ? "Gana un partido\ny aquí saldrá tu foto" : "", p + new Vector3(0.1f, 0f, 0f), 0.015f, new Color(0.6f, 0.6f, 0.65f), -90f);
            }
        }
    }

    // ------------------------------------------------------------------
    // Récords (pared sur, a los lados de la puerta)
    // ------------------------------------------------------------------
    void Records()
    {
        var lista = Historial.Partidos;
        int jugados = lista.Count, ganados = 0, aces = 0, ganadores = 0, peloteo = 0;
        float vmax = 0f, metros = 0f;
        foreach (var p in lista)
        {
            if (p.ganado) ganados++;
            aces += p.aces; ganadores += p.ganadores;
            peloteo = Mathf.Max(peloteo, p.pelotaMasLarga);
            vmax = Mathf.Max(vmax, p.velocidadMaxima);
            metros += p.metros;
        }
        string tus = "TUS RÉCORDS\n\n" +
                     "Partidos jugados: " + jugados + "\n" +
                     "Victorias: " + ganados + (jugados > 0 ? "  (" + Mathf.RoundToInt(100f * ganados / jugados) + " %)" : "") + "\n" +
                     "Aces: " + aces + "   ·   Golpes ganadores: " + ganadores + "\n" +
                     "Golpe más rápido: " + vmax.ToString("0") + " km/h\n" +
                     "Peloteo más largo: " + peloteo + " golpes\n" +
                     "Metros corridos: " + metros.ToString("0") + " m";
        int trofeos = 0;
        for (int i = 0; i < 3; i++) if (Progreso.Nivel(i) >= 2) trofeos++;
        string premios = "RETOS Y PREMIOS\n\n" +
                         "Trofeos del torneo: " + trofeos + " de 3\n" +
                         "Gran final: " + (Progreso.FinalesGanadas > 0 ? "ganada " + Progreso.FinalesGanadas + " vez/veces" : "pendiente") + "\n" +
                         "Reto dianas: " + Reto.Record(Reto.Tipo.Dianas) + " puntos\n" +
                         "Reto máquina: " + Reto.Record(Reto.Tipo.Maquina) + " bolas\n" +
                         "Reto 20 golpes: " + Reto.Record(Reto.Tipo.Peloteo) + " seguidos\n" +
                         "Monedas: " + Equipamiento.Monedas;
        Material panel = PistaTenis.MaterialOpaco(new Color(0.08f, 0.12f, 0.22f), 0.4f);
        foreach (float x in new[] { -6.3f, 6.3f })
        {
            PistaTenis.Caja(raiz, "Panel récords", new Vector3(x, 3.1f, -HZ + 0.06f), new Vector3(7f, 3.8f, 0.08f), panel);
            Texto(x < 0f ? premios : tus, new Vector3(x, 3.1f, -HZ + 0.12f), 0.028f, Color.white, 180f);
        }
    }

    // ------------------------------------------------------------------
    // Galería del club: fotos "simuladas" de tenistas, entrenadores y campeones.
    // Cada foto es un pequeño plató 3D (suelo de pista, fondo, luces y personajes del juego
    // posando) que una cámara renderiza en una textura durante un instante; luego el plató se destruye.
    // ------------------------------------------------------------------
    class Plato
    {
        public Transform raiz;
        public Camera cam;
        public RenderTexture rt;
        public readonly List<Jugador> gente = new List<Jugador>();
    }
    readonly List<Plato> platos = new List<Plato>();
    float tPlatos;
    const int FW = 800, FH = 500;

    void Galeria()
    {
        Color titulo = new Color(0.16f, 0.2f, 0.3f);
        Texto("GALERÍA DEL CLUB  ·  CAMPEONES, LEYENDAS Y ENTRENADORES", new Vector3(0f, ALTO - 0.45f, HZ - 0.12f), 0.045f, titulo, 0f);
        Texto("GALERÍA DEL CLUB", new Vector3(HX - 0.12f, ALTO - 0.45f, 0f), 0.045f, titulo, 90f);

        Color azul = new Color(0.2f, 0.35f, 0.62f), tierra = new Color(0.72f, 0.38f, 0.22f), cesped = new Color(0.3f, 0.55f, 0.25f);
        Color lona = new Color(0.1f, 0.22f, 0.16f), noche = new Color(0.08f, 0.1f, 0.2f), granate = new Color(0.35f, 0.08f, 0.1f);

        // Pared norte (de izquierda a derecha mirando al norte)
        float[] xs = { -8.1f, -2.7f, 2.7f, 8.1f };
        var t = Foto(0, azul, noche, true);
        Persona(t, Personajes.Gente[0], new Vector3(-0.35f, 0f, 0f), 180f, Color.white).Base("Trofeo");
        var copa = Ceremonia.CrearTrofeo(t.raiz);
        copa.localPosition = new Vector3(0.55f, 1.02f, -0.2f);
        copa.localScale = Vector3.one * 1.6f;
        foreach (var r in copa.GetComponentsInChildren<Renderer>())     // oro que se vea dorado (como en las vitrinas)
        {
            var m = r.material;
            creados.Add(m);
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            if (c.r < 0.7f) continue;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.3f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 0.4f);
        }
        PistaTenis.Caja(t.raiz, "Pedestal", new Vector3(0.55f, 0.35f, -0.2f), new Vector3(0.5f, 0.7f, 0.5f), PistaTenis.MaterialOpaco(new Color(0.9f, 0.9f, 0.92f), 0.3f));
        Paso(new Vector3(xs[0], 3.8f, HZ - 0.08f), 0f, new Vector2(4.4f, 2.75f), t.rt,
             "LUCÍA FERRÁN", "Campeona del Open del Club 2025.\nGanó la final en tres sets\ny sin perder el saque.");

        t = Foto(1, tierra, lona, true);
        var alumno = Persona(t, "Personajes/Remy", new Vector3(0.55f, 0f, 0.2f), 215f, Color.white, true);
        alumno.Golpe("Derecha", 0.42f, 0f);
        Persona(t, Personajes.ENTRENADOR, new Vector3(-0.75f, 0f, 0f), 120f, Color.white);
        Paso(new Vector3(xs[1], 3.8f, HZ - 0.08f), 0f, new Vector2(4.4f, 2.75f), t.rt,
             "JOE MARTÍNEZ · ENTRENADOR", "Treinta años enseñando en el club.\nAquí corrige la derecha de Remy,\nuno de sus alumnos de competición.");

        t = Foto(2, cesped, lona, true);
        Persona(t, "Personajes/Bryce", new Vector3(0f, 0f, 0f), 200f, Color.white, true).Golpe("Saque", 0.5f, 0f);
        Paso(new Vector3(xs[2], 3.8f, HZ - 0.08f), 0f, new Vector2(4.4f, 2.75f), t.rt,
             "BRYCE NAVARRO", "Récord del club: saque a 196 km/h\nen el torneo de hierba de 2024.\nTres títulos seguidos.");

        t = Foto(3, tierra, granate, true);
        Persona(t, "Personajes/Megan", new Vector3(0f, 0f, 0f), 150f, Color.white, true).Golpe("Reves", 0.45f, 0f);
        Paso(new Vector3(xs[3], 3.8f, HZ - 0.08f), 0f, new Vector2(4.4f, 2.75f), t.rt,
             "MEGAN ORTIZ", "Revés a una mano en la final\njuvenil. Hoy entrena a los\nalevines los sábados por la mañana.");

        // Pared este (de izquierda a derecha mirando al este)
        t = Foto(4, azul, noche, false);
        string[] equipo = { "Personajes/Sophie", "Personajes/Remy", Personajes.ENTRENADOR, "Personajes/Megan", "Personajes/Bryce" };
        for (int i = 0; i < equipo.Length; i++)
            Persona(t, equipo[i], new Vector3((i - 2) * 0.72f, 0f, Mathf.Abs(i - 2) * 0.15f), 180f, Color.white).Base(i == 2 ? null : "Aplaudir");
        Paso(new Vector3(HX - 0.08f, 3.8f, 8f), 90f, new Vector2(4f, 2.5f), t.rt,
             "EL EQUIPO 2026", "Primer puesto en la liga provincial\npor equipos. En el centro, Joe,\nel entrenador de siempre.");

        t = Foto(5, cesped, lona, false);
        Color morado = new Color(0.45f, 0.2f, 0.6f);
        string[] chicos = { "Personajes/Sophie", "Personajes/Remy", "Personajes/Megan" };
        for (int i = 0; i < chicos.Length; i++)
        {
            var c = Persona(t, chicos[i], new Vector3((i - 1) * 0.6f, 0f, 0f), 180f, morado);
            c.transform.localScale = Vector3.one * 0.74f;
            c.Base("Aplaudir");
        }
        Paso(new Vector3(HX - 0.08f, 3.8f, 0f), 90f, new Vector2(4f, 2.5f), t.rt,
             "LOS RECOGEPELOTAS", "La cantera del club: cada verano\nayudan en el torneo y aprenden\nde los mejores desde la pista.");

        t = Foto(6, azul, granate, true);
        Persona(t, Personajes.HUGO, new Vector3(0f, 0f, 0f), 160f, Color.white, true).Golpe("Derecha", 0.5f, 0f);
        Paso(new Vector3(HX - 0.08f, 3.8f, -8f), 90f, new Vector2(4f, 2.5f), t.rt,
             "EL PRIMER SOCIO", "El tenista con el que empezó\ntodo: el primer modelo del juego.\nSigue entrenando cada mañana.");
    }

    /// Plató de una foto: suelo de pista con sus líneas, fondo de lona, luces y cámara.
    Plato Foto(int n, Color suelo, Color fondo, bool red)
    {
        var p = new Plato();
        p.raiz = new GameObject("Plató " + n).transform;
        p.raiz.SetParent(raiz, false);
        p.raiz.localPosition = new Vector3(-60f + 20f * n, 40f, 0f);   // lejos de la sala y entre sí
        PistaTenis.Caja(p.raiz, "Suelo", new Vector3(0f, -0.05f, 0f), new Vector3(14f, 0.1f, 14f), PistaTenis.MaterialOpaco(suelo, 0.2f));
        Material blanco = PistaTenis.MaterialOpaco(new Color(0.95f, 0.95f, 0.95f), 0.2f);
        PistaTenis.Caja(p.raiz, "Línea", new Vector3(0f, 0.005f, 0.9f), new Vector3(14f, 0.01f, 0.06f), blanco);
        PistaTenis.Caja(p.raiz, "Línea", new Vector3(1.6f, 0.005f, -2f), new Vector3(0.06f, 0.01f, 6f), blanco);
        PistaTenis.Caja(p.raiz, "Lona", new Vector3(0f, 2.5f, 3.2f), new Vector3(14f, 5f, 0.1f), PistaTenis.MaterialOpaco(fondo, 0.1f));
        if (red)
        {
            Material negro = PistaTenis.MaterialOpaco(new Color(0.06f, 0.06f, 0.07f), 0.3f);
            PistaTenis.Caja(p.raiz, "Red", new Vector3(0f, 0.5f, 1.9f), new Vector3(14f, 0.9f, 0.03f), PistaTenis.MaterialOpaco(new Color(0.12f, 0.12f, 0.13f), 0.1f));
            PistaTenis.Caja(p.raiz, "Cinta", new Vector3(0f, 0.97f, 1.9f), new Vector3(14f, 0.07f, 0.05f), blanco);
            PistaTenis.Caja(p.raiz, "Poste", new Vector3(-2.6f, 0.53f, 1.9f), new Vector3(0.08f, 1.06f, 0.08f), negro);
        }
        foreach (var l in new[] { new Vector3(-2.2f, 3.2f, -3f), new Vector3(2.4f, 2.6f, -2.4f), new Vector3(0f, 3.5f, 2f) })
        {
            var luz = new GameObject("Foco").AddComponent<Light>();
            luz.transform.SetParent(p.raiz, false);
            luz.transform.localPosition = l;
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.97f, 0.92f);
            luz.intensity = l.z > 0f ? 2.5f : 5f;
            luz.range = 9f;
            luz.shadows = LightShadows.None;
        }
        var go = new GameObject("Cámara de fotos");
        go.transform.SetParent(p.raiz, false);
        go.transform.localPosition = new Vector3(0f, 1.2f, -3.9f);
        go.transform.LookAt(p.raiz.TransformPoint(new Vector3(0f, 1.0f, 0f)));
        p.cam = go.AddComponent<Camera>();
        p.cam.depth = -20f;                          // renderiza a su textura, nunca a la pantalla
        p.cam.fieldOfView = 34f;
        p.cam.nearClipPlane = 0.1f;
        p.cam.farClipPlane = 12f;
        p.cam.clearFlags = CameraClearFlags.SolidColor;
        p.cam.backgroundColor = fondo;
        p.rt = new RenderTexture(FW, FH, 24);
        creados.Add(p.rt);
        p.cam.targetTexture = p.rt;
        platos.Add(p);
        return p;
    }

    Jugador Persona(Plato p, string modelo, Vector3 pos, float mira, Color tinte, bool raqueta = false)
    {
        var j = Jugador.Crear(p.raiz, "Modelo foto", true, tinte, raqueta, false, modelo);
        j.transform.localPosition = pos;
        j.transform.localRotation = Quaternion.Euler(0f, mira, 0f);
        p.gente.Add(j);
        return j;
    }

    void Paso(Vector3 centro, float giro, Vector2 tam, Texture tex, string titulo, string explicacion)
    {
        Quaternion q = Quaternion.Euler(0f, giro, 0f);
        Vector3 haciaSala = q * new Vector3(0f, 0f, -1f);
        // Marco de madera y paspartú blanco
        PistaTenis.Caja(raiz, "Marco foto", centro, Girado(new Vector3(tam.x + 0.36f, tam.y + 0.36f, 0.06f), giro),
                        PistaTenis.MaterialOpaco(new Color(0.28f, 0.18f, 0.1f), 0.45f));
        PistaTenis.Caja(raiz, "Paspartú", centro + haciaSala * 0.035f, Girado(new Vector3(tam.x + 0.16f, tam.y + 0.16f, 0.01f), giro),
                        PistaTenis.MaterialOpaco(new Color(0.96f, 0.95f, 0.92f), 0.1f));
        Pantalla(centro + haciaSala * 0.045f, tam, tex, giro);
        Texto(titulo, centro + haciaSala * 0.06f + new Vector3(0f, tam.y / 2f + 0.35f, 0f), 0.04f, new Color(0.1f, 0.14f, 0.28f), giro);
        Texto(explicacion, centro + haciaSala * 0.06f + new Vector3(0f, -tam.y / 2f - 0.6f, 0f), 0.021f, new Color(0.08f, 0.08f, 0.12f), giro);
    }

    static Vector3 Girado(Vector3 tam, float giro)
    {
        return Mathf.Abs(Mathf.DeltaAngle(giro, 0f)) < 45f || Mathf.Abs(Mathf.DeltaAngle(giro, 180f)) < 45f ? tam : new Vector3(tam.z, tam.y, tam.x);
    }

    /// Los modelos posan unos instantes (para que la pose se asiente) y se hace la foto;
    /// después se destruye el plató y queda solo la imagen colgada en la pared.
    void Update()
    {
        if (platos.Count == 0) return;
        tPlatos += Time.deltaTime;
        foreach (var p in platos) foreach (var j in p.gente) if (j != null) j.Animar(Time.deltaTime);
        if (tPlatos < 0.6f) return;
        foreach (var p in platos)
        {
            p.cam.enabled = false;                   // la textura se queda con la última imagen
            p.cam.targetTexture = null;
            Destroy(p.raiz.gameObject);
        }
        platos.Clear();
    }

    // ------------------------------------------------------------------
    // Ayudas
    // ------------------------------------------------------------------
    /// Pantalla plana (sin sombras ni luz: se ve como una pantalla encendida).
    void Pantalla(Vector3 centro, Vector2 tam, Texture tex, float giro)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
        var mat = new Material(shader);
        creados.Add(mat);
        Color fondo = tex == null ? new Color(0.82f, 0.82f, 0.84f) : Color.white;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fondo);
        mat.color = fondo;
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
        }
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = "Pantalla";
        go.transform.SetParent(raiz, false);
        go.transform.localPosition = centro;
        // El quad se ve por su cara -Z: lo giramos para que mire hacia dentro de la sala
        go.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
        go.transform.localScale = new Vector3(tam.x, tam.y, 1f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Texto(string s, Vector3 pos, float tam, Color color, float giro)
    {
        if (string.IsNullOrEmpty(s)) return;
        Texto3D.Crear(raiz, s, pos, tam, color, giro);
    }

    GameObject Bloque(string nombre, Vector3 pos, Vector3 tam, Material mat)
    {
        var go = PistaTenis.Caja(raiz, nombre, pos, tam, mat);
        go.AddComponent<BoxCollider>();
        return go;
    }

    void OnDestroy()
    {
        foreach (var o in creados) if (o != null) Destroy(o);
    }
}
