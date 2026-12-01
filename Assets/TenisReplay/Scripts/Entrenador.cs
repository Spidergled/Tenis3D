using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// El entrenador del club (tema "NPC con ChatGPT"). Analiza los datos REALES de cada rival
/// (medidos con OpenCV a partir de vídeos) y te da consejos para ganarle. También propone
/// los retos (Reto.cs: dianas, máquina lanzapelotas y 20 golpes seguidos).
///
///  - Sin conexión (IA interna): entiende la pregunta por intenciones (palabras clave con
///    sinónimos, sin importar tildes ni mayúsculas), recuerda de qué rival y de qué tema se
///    hablaba ("¿y en tierra?", "¿y él?") y responde con los datos reales: estadísticas de
///    OpenCV de cada rival, tu progreso, tu historial de partidos, tus récords y tus monedas.
///  - Con una clave de OpenAI: puedes preguntarle lo que quieras y responde ChatGPT,
///    que recibe esas mismas estadísticas para que sus consejos se basen en datos reales.
///
/// La clave se pone en el archivo "openai_key.txt" en la carpeta del proyecto (junto a Assets),
/// en la primera línea. En la segunda línea se puede poner el modelo (por defecto gpt-4o-mini).
/// ¡No subáis ese archivo a GitHub!
/// </summary>
public class Entrenador : MonoBehaviour
{
    public Polideportivo polideportivo;
    public bool Abierto { get; private set; }
    public System.Action<Reto.Tipo> AlReto;          // empezar un reto (Paseo.cs)

    [System.Serializable] class Mensaje { public string role; public string content; }
    [System.Serializable] class Peticion { public string model; public Mensaje[] messages; }
    [System.Serializable] class Opcion { public Mensaje message; }
    [System.Serializable] class Respuesta { public Opcion[] choices; }

    readonly List<string> historial = new List<string>();
    readonly List<Mensaje> conversacion = new List<Mensaje>();
    string pregunta = "", clave, modelo = "gpt-4o-mini";
    bool esperando;
    Vector2 scroll;

    // ------------------------------------------------------------------
    // Estadísticas de cada rival a partir de su posiciones.csv
    // ------------------------------------------------------------------
    struct Estadisticas { public float detras, anchura, velMax, metrosPorSegundo; public bool valida; }

    static Estadisticas Calcular(DatosPartido d)
    {
        var e = new Estadisticas();
        if (d == null) return e;
        float sumaY = 0f, minX = float.MaxValue, maxX = float.MinValue; int n = 0;
        foreach (var p in d.posiciones[DatosPartido.FONDO])
        {
            if (!DatosPartido.EsValida(p)) continue;
            sumaY += p.y; n++;
            minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
        }
        if (n == 0) return e;
        e.detras = -sumaY / n;                                  // y = 0 es su línea de fondo; negativo = detrás
        e.anchura = maxX - minX;
        foreach (float v in d.velocidad[DatosPartido.FONDO]) e.velMax = Mathf.Max(e.velMax, v * 3.6f);
        e.metrosPorSegundo = d.distancia[DatosPartido.FONDO][d.Fotogramas - 1] / Mathf.Max(0.1f, d.Duracion);
        e.valida = true;
        return e;
    }

    static string DatosTexto(Polideportivo.Pista p)
    {
        var e = Calcular(p.datos);
        if (!e.valida) return p.rival + " (" + Superficies.Nombre(p.superficie) + "): sin datos.";
        return string.Format("{0} (pista de {1}): de media juega a {2:0.0} m {3} de su línea de fondo; cubre {4:0.0} m de lado a lado; " +
                             "velocidad máxima {5:0} km/h; recorre {6:0.0} m por segundo de punto.",
            p.rival, Superficies.Nombre(p.superficie), Mathf.Abs(e.detras), e.detras >= 0 ? "por detrás" : "por delante",
            e.anchura, e.velMax, e.metrosPorSegundo);
    }

    /// Consejos calculados con reglas (funcionan sin internet).
    static string Consejos(Polideportivo.Pista p)
    {
        var e = Calcular(p.datos);
        var sb = new StringBuilder();
        sb.Append("Contra " + p.rival + ": ");
        if (!e.valida) return sb.Append("no tengo datos suyos, ¡juega a abrir ángulos!").ToString();
        if (e.detras > 1.0f) sb.AppendFormat("juega muy atrás ({0:0.0} m detrás de la línea), así que las dejadas (↓ al golpear) le cuestan mucho. ", e.detras);
        else if (e.detras < 0.3f) sb.Append("se pega mucho a la línea: tus golpes profundos (↑) le incomodan. ");
        else sb.Append("se coloca justo detrás de la línea, sin puntos débiles claros en profundidad. ");
        if (e.anchura < 4f) sb.AppendFormat("Se mueve poco a los lados (solo {0:0.0} m): abre ángulo con ←/→. ", e.anchura);
        else sb.AppendFormat("Cubre mucha pista a lo ancho ({0:0.0} m): mueve la bola de un lado a otro varias veces antes de buscar el ángulo. ", e.anchura);
        sb.AppendFormat("Llega a correr a {0:0} km/h. ", e.velMax);
        switch (p.superficie)
        {
            case Superficie.Tierra: sb.Append("En tierra la bola bota alta y lenta: ten paciencia, los puntos son largos."); break;
            case Superficie.Cesped: sb.Append("En césped la bola bota baja y rápida: colócate pronto y busca golpes ganadores."); break;
            default: sb.Append("En pista dura el bote es regular: es la superficie más equilibrada."); break;
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------
    // Conversación
    // ------------------------------------------------------------------
    public void Abrir()
    {
        Abierto = true;
        if (historial.Count > 0) return;
        LeerClave();
        historial.Add("<b>Entrenador:</b> ¡Hola! He analizado con visión por computador los vídeos de los tres profesionales. Esto es lo que sé:");
        foreach (var p in polideportivo.pistas) historial.Add("• " + Consejos(p));
        historial.Add(clave != null
            ? "<b>Entrenador:</b> Pregúntame lo que quieras sobre ellos."
            : "<i>(Sin clave de OpenAI: para hablar libremente con el entrenador, pon tu clave en openai_key.txt, en la carpeta del proyecto.)</i>");

        var sistema = new StringBuilder();
        sistema.Append("Eres el entrenador de tenis del club en un videojuego hecho en Unity por estudiantes de Ingeniería Informática. ");
        sistema.Append("Hablas en español, de tú, con frases cortas (2-3 frases como máximo) y con buen humor. ");
        sistema.Append("Tus consejos se basan en datos REALES medidos con visión por computador (OpenCV) en vídeos de estos jugadores:\n");
        foreach (var p in polideportivo.pistas) sistema.Append("- ").Append(DatosTexto(p)).Append('\n');
        sistema.Append("Controles: WASD o flechas para moverse. Golpes (se cargan manteniendo la tecla; soltar en la zona verde de la barra = golpe perfecto, pasarse = se va fuera): ");
        sistema.Append("Espacio plano, J liftado, K cortado, L dejada, I globo. Al golpear, ←/→ apunta a un lado, ↑ profundo, ↓ corto. ");
        sistema.Append("En tierra la bola bota alta y lenta y el liftado salta muchísimo; en césped bota baja y rápida y el cortado y la dejada son letales. ");
        sistema.Append("Puede haber viento (desvía la bola: hay que apuntar compensando; las banderas marcan la dirección) o lluvia (el juez suspende el partido y se pone la lona). ");
        sistema.Append("Cada rival se gana primero en nivel normal y luego en difícil para conseguir el trofeo. Con monedas (puntos, aces, victorias y retos) se compra ropa, zapatillas y raquetas en la tienda (solo estética). ");
        sistema.Append("Tú propones tres retos: dianas, máquina lanzapelotas y 20 golpes seguidos.\n");
        sistema.Append("Datos del jugador ahora mismo: ").Append(ResumenJugador()).Append('\n');
        conversacion.Add(new Mensaje { role = "system", content = sistema.ToString() });
    }

    public void Cerrar() { Abierto = false; }

    void LeerClave()
    {
        clave = System.Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        string ruta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "openai_key.txt"));
        if (File.Exists(ruta))
        {
            string[] lineas = File.ReadAllLines(ruta);
            if (lineas.Length > 0 && lineas[0].Trim().Length > 0) clave = lineas[0].Trim();
            if (lineas.Length > 1 && lineas[1].Trim().Length > 0) modelo = lineas[1].Trim();
        }
        if (string.IsNullOrEmpty(clave)) clave = null;
    }

    void Enviar()
    {
        string texto = pregunta.Trim();
        pregunta = "";
        if (texto.Length == 0 || esperando) return;
        historial.Add("<b>Tú:</b> " + texto);
        if (clave == null) { historial.Add("<b>Entrenador:</b> " + RespuestaSinConexion(texto)); return; }
        conversacion.Add(new Mensaje { role = "user", content = texto });
        StartCoroutine(PreguntarChatGPT());
    }

    IEnumerator PreguntarChatGPT()
    {
        esperando = true;
        var peticion = new Peticion { model = modelo, messages = conversacion.ToArray() };
        byte[] cuerpo = Encoding.UTF8.GetBytes(JsonUtility.ToJson(peticion));
        using (var req = new UnityWebRequest("https://api.openai.com/v1/chat/completions", "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(cuerpo);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Authorization", "Bearer " + clave);
            req.timeout = 20;
            yield return req.SendWebRequest();

            string respuesta = null;
            if (req.result == UnityWebRequest.Result.Success)
            {
                var r = JsonUtility.FromJson<Respuesta>(req.downloadHandler.text);
                if (r != null && r.choices != null && r.choices.Length > 0) respuesta = r.choices[0].message.content;
            }
            if (respuesta != null)
            {
                conversacion.Add(new Mensaje { role = "assistant", content = respuesta });
                historial.Add("<b>Entrenador:</b> " + respuesta);
            }
            else
            {
                Debug.LogWarning("[Tenis] ChatGPT no ha respondido: " + req.error + " " + req.downloadHandler.text);
                conversacion.RemoveAt(conversacion.Count - 1);
                historial.Add("<i>(No he podido hablar con ChatGPT: " + req.error + ". Te respondo con mis datos.)</i>");
                historial.Add("<b>Entrenador:</b> " + RespuestaSinConexion(historial[historial.Count - 2]));
            }
        }
        esperando = false;
    }

    // ------------------------------------------------------------------
    // IA interna (sin conexión)
    // ------------------------------------------------------------------
    Polideportivo.Pista rivalContexto;       // el último rival del que se habló
    string temaContexto;                     // el último tema ("dejada", "viento"...)
    readonly System.Random azar = new System.Random();

    /// Quita tildes, signos y mayúsculas para comparar palabras.
    static string Normalizar(string t)
    {
        var sb = new StringBuilder();
        foreach (char c0 in t.ToLowerInvariant())
        {
            char c = c0;
            switch (c)
            {
                case 'á': case 'à': case 'ä': c = 'a'; break;
                case 'é': case 'è': case 'ë': c = 'e'; break;
                case 'í': case 'ì': case 'ï': c = 'i'; break;
                case 'ó': case 'ò': case 'ö': c = 'o'; break;
                case 'ú': case 'ù': case 'ü': c = 'u'; break;
            }
            sb.Append(char.IsLetterOrDigit(c) || c == 'ñ' ? c : ' ');
        }
        return " " + System.Text.RegularExpressions.Regex.Replace(sb.ToString(), " +", " ").Trim() + " ";
    }

    static bool Hay(string t, params string[] palabras)
    {
        foreach (var p in palabras) if (t.Contains(p)) return true;
        return false;
    }

    string Elegir(params string[] opciones) { return opciones[azar.Next(opciones.Length)]; }

    /// Intenciones: cada una con sus palabras clave. Gana la que más coincide.
    class Intencion { public string nombre; public string[] claves; }
    static readonly Intencion[] Intenciones =
    {
        new Intencion { nombre = "saludo", claves = new[] { " hola", " buenas", " hey ", " que tal", " buenos dias", " ey " } },
        new Intencion { nombre = "despedida", claves = new[] { " adios", " chao", " hasta luego", " nos vemos", " me voy" } },
        new Intencion { nombre = "gracias", claves = new[] { " gracias", " genial", " perfecto ", " vale ", " ok ", " guay" } },
        new Intencion { nombre = "quien", claves = new[] { " quien eres", " como te llamas", " tu nombre", " eres una ia", " eres un bot" } },
        new Intencion { nombre = "liftado", claves = new[] { " liftad", " top spin", " topspin", " efecto arriba", " tecla j " } },
        new Intencion { nombre = "cortado", claves = new[] { " cortad", " slice", " efecto abajo", " tecla k " } },
        new Intencion { nombre = "dejada", claves = new[] { " dejada", " corta ", " cortita", " drop", " tecla l " } },
        new Intencion { nombre = "globo", claves = new[] { " globo", " lob", " por encima", " tecla i " } },
        new Intencion { nombre = "carga", claves = new[] { " carg", " barra", " zona verde", " perfecto", " potencia", " fuerte", " mantener", " mantengo" } },
        new Intencion { nombre = "apuntar", claves = new[] { " apunt", " angulo", " cruzad", " paralel", " lado", " esquina", " profund" } },
        new Intencion { nombre = "saque", claves = new[] { " saque", " sacar", " saco ", " ace" } },
        new Intencion { nombre = "viento", claves = new[] { " viento", " bandera", " racha", " sopla" } },
        new Intencion { nombre = "lluvia", claves = new[] { " lluvia", " llueve", " lona", " suspend", " mojad" } },
        new Intencion { nombre = "tienda", claves = new[] { " tienda", " moneda", " comprar", " compro", " ropa", " camiseta", " zapatilla", " raqueta", " pantalon", " equipacion" } },
        new Intencion { nombre = "retos", claves = new[] { " reto", " minijuego", " diana", " maquina", " lanzapelotas", " 20 golpes", " entren", " practicar", " record" } },
        new Intencion { nombre = "progreso", claves = new[] { " como voy", " progreso", " trofeo", " torneo", " nivel", " campeon", " me falta", " que me queda" } },
        new Intencion { nombre = "historial", claves = new[] { " historial", " mis partidos", " estadistica", " he ganado", " he perdido", " cuantos partidos", " mis datos" } },
        new Intencion { nombre = "comparar", claves = new[] { " mas dificil", " mas facil", " mas rapido", " el mejor", " el peor", " compar", " cual", " por cual empiezo", " empiezo" } },
        new Intencion { nombre = "estrategia", claves = new[] { " como gano", " como le gano", " ganarle", " consejo", " tactica", " estrategia", " ayuda", " que hago", " como juego" } },
        new Intencion { nombre = "energia", claves = new[] { " cans", " energia", " agotad", " correr" } },
        new Intencion { nombre = "datos", claves = new[] { " opencv", " vision", " como sabes", " de donde", " datos", " video", " csv" } },
        new Intencion { nombre = "controles", claves = new[] { " control", " tecla", " mando", " como se juega", " como muevo", " ps5" } },
        new Intencion { nombre = "chiste", claves = new[] { " chiste", " broma", " gracioso", " aburr" } },
        new Intencion { nombre = "superficie", claves = new[] { " tierra", " cesped", " hierba", " pista dura", " superficie", " bota" } },
        new Intencion { nombre = "final", claves = new[] { " final", " estadio", " federer", " roger", " majestad", " jefe", " boss" } },
        new Intencion { nombre = "juez", claves = new[] { " juez", " aviso", " tirar la raqueta", " conducta" } },
    };

    /// Respuesta de la IA interna: intención + contexto + datos reales.
    string RespuestaSinConexion(string texto)
    {
        string t = Normalizar(texto);

        // ¿Habla de un rival? Por su nombre o por su pista ("el de tierra")
        Polideportivo.Pista rival = null;
        foreach (var p in polideportivo.pistas)
            if (t.Contains(Normalizar(p.rival).Trim())) rival = p;
        if (rival == null && Hay(t, " el de ", " la de ", " rival", " contra ", " le gano", " ganarle", " juega", " ese ", " el ", " el?"))
            foreach (var p in polideportivo.pistas)
                if ((p.superficie == Superficie.Tierra && Hay(t, " tierra")) || (p.superficie == Superficie.Cesped && Hay(t, " cesped", " hierba")) ||
                    (p.superficie == Superficie.Dura && Hay(t, " pista dura", " dura ")))
                    if (Hay(t, " el de ", " la de ", " rival", " contra ", " le ", " ganar")) rival = p;
        // "¿y él?", "¿y a ese?": el rival del que se hablaba
        if (rival == null && rivalContexto != null && Hay(t, " el ", " ese ", " le ", " lo ", " su ", " y ")) rival = rivalContexto;

        // Intención con más palabras clave
        Intencion mejor = null;
        int puntos = 0;
        foreach (var i in Intenciones)
        {
            int n = 0;
            foreach (var c in i.claves) if (t.Contains(c)) n++;
            if (n > puntos) { puntos = n; mejor = i; }
        }
        string intencion = mejor != null ? mejor.nombre : null;
        // Pregunta corta de seguimiento ("¿y en césped?"): mismo tema que antes
        if (intencion == "superficie" && temaContexto != null && t.Length < 22 && temaContexto != "superficie" && temaContexto != "saludo")
            intencion = temaContexto;
        if (intencion == null && rival != null) intencion = "rival";

        string respuesta = Responder(intencion, rival, t);
        if (rival != null) rivalContexto = rival;
        if (intencion != null && intencion != "gracias") temaContexto = intencion;
        return respuesta;
    }

    Superficie? SuperficieDe(string t)
    {
        if (Hay(t, " tierra")) return Superficie.Tierra;
        if (Hay(t, " cesped", " hierba")) return Superficie.Cesped;
        if (Hay(t, " dura ", " pista dura", " rapida")) return Superficie.Dura;
        return null;
    }

    string Responder(string intencion, Polideportivo.Pista rival, string t)
    {
        var sup = SuperficieDe(t) ?? (rival != null ? rival.superficie : (Superficie?)null);
        switch (intencion)
        {
            case "saludo":
                return Elegir("¡Hola, campeón! ", "¡Buenas! ", "¡Qué pasa! ") + "Pregúntame por un rival, por los golpes, o elige un reto de arriba para entrenar. " + ResumenCorto();
            case "despedida":
                return Elegir("¡Hasta luego! Y recuerda: carga el golpe hasta la zona verde.", "¡Nos vemos en la pista!", "¡Suerte! Si pierdes, vuelve y lo analizamos.");
            case "gracias":
                return Elegir("¡De nada! ", "¡A mandar! ", "Para eso estoy. ") + "¿Algo más? Puedo hablarte de cualquier rival o de un golpe concreto.";
            case "quien":
                return "Soy el entrenador del club. Sin internet funciono con mi IA interna: entiendo lo que preguntas por palabras clave y uso los datos reales de OpenCV de cada rival y tus estadísticas. Con una clave de OpenAI hablo como ChatGPT.";
            case "rival":
            case "estrategia":
                if (rival != null) return Consejos(rival) + " " + ConsejoGolpes(rival.superficie);
                return "Dime contra quién juegas (" + ListaRivales() + ") y te digo cómo ganarle. En general: mueve la bola de lado a lado, carga los golpes hasta la zona verde y usa el golpe que mejor funciona en cada pista.";
            case "liftado":
                return "El liftado (J, ○ en el mando) pasa alto por encima de la red, cae de golpe y salta al botar. " +
                       (sup == Superficie.Tierra ? "En tierra es tu mejor arma: salta altísimo y saca al rival de la pista." :
                        sup == Superficie.Cesped ? "En césped salta menos, pero sigue siendo el golpe más seguro." :
                        "Es el golpe más seguro para pelotear: pasa con mucho margen la red. En tierra salta muchísimo.");
            case "cortado":
                return "El cortado (K, □) flota, bota bajo y se frena. " +
                       (sup == Superficie.Cesped ? "En césped casi no levanta: el rival tiene que agacharse muchísimo." :
                        sup == Superficie.Tierra ? "En tierra se nota menos; úsalo para cambiar el ritmo." :
                        "Va genial para defender y para que el rival no pueda pegar fuerte. En césped es letal.");
            case "dejada":
                string dejada = "La dejada (L, R1) cae junto a la red y se muere. ";
                if (rival != null)
                {
                    var e = Calcular(rival.datos);
                    if (e.valida && e.detras > 1f) dejada += rival.rival + " juega " + e.detras.ToString("0.0") + " m por detrás de su línea: ¡la dejada le mata! ";
                    else if (e.valida) dejada += rival.rival + " está bastante cerca de la línea, así que úsala por sorpresa. ";
                }
                return dejada + (sup == Superficie.Cesped ? "En césped casi no bota: es imparable." : "Mejor contra rivales que juegan lejos de la red; en césped es letal.");
            case "globo":
                return "El globo (I, △) va muy alto y profundo. Úsalo cuando el rival suba a la red o para ganar tiempo si te ha abierto la pista. Cuidado con el viento: un globo vuela mucho rato.";
            case "carga":
                return "Mantén la tecla del golpe mientras llega la bola: la barra se llena. Amarilla = suave y segura; verde = golpe perfecto (el más fuerte y preciso); roja = te has pasado y casi seguro se va fuera. Mientras cargas corres un 30 % más lento: colócate antes.";
            case "apuntar":
                return "Al golpear: ←/→ manda la bola a ese lado (más rápida, pero puede irse fuera), ↑ profunda al fondo y ↓ corta. Lo que va al centro te lo devuelven siempre: abre ángulos." +
                       (rival != null ? " " + Consejos(rival) : "");
            case "saque":
                return "Pulsa Espacio (✕) para sacar: lanzas la bola y golpeas arriba. El saque va al cuadro en diagonal. Si el resto te llega rápido, ten preparado un golpe cargado." +
                       (EstadisticasHistorial(out int partidos, out int ganados, out int aces) && partidos > 0 ? " Llevas " + aces + " aces en " + partidos + " partidos." : "");
            case "viento":
                return "Con viento, las banderas de las esquinas marcan hacia dónde sopla y arriba ves los km/h. La bola se desvía de verdad: si sopla hacia la derecha, apunta un poco a la izquierda. Los globos y las bolas lentas se desvían más.";
            case "lluvia":
                return "Si llueve fuerte, el juez suspende el partido: los recogepelotas cubren la pista con la lona y, cuando escampa, la quitan y se sigue con el mismo marcador. Aprovecha para descansar.";
            case "final":
                if (Progreso.FinalesGanadas > 0)
                    return "¡Le ganaste la final a " + Estadio.JEFE_NOMBRE + "! Eres el campeón absoluto. Puedes volver al estadio central a defender el título cuando quieras.";
                if (!Progreso.FinalDesbloqueada)
                    return "El estadio central está al norte, pero sigue cerrado: tienes que ser campeón de las tres pistas, en normal y en difícil. Ahí te espera " +
                           Estadio.JEFE_NOMBRE + ", «" + Estadio.JEFE_APODO + "», que vuelve de la retirada para defender su corona: 20 Grand Slams y 310 semanas como número 1.";
                return "Contra " + Estadio.JEFE_NOMBRE + " no valen los trucos de siempre: corre más que nadie, casi no falla y te tira globos si subes y dejadas si te quedas atrás. " +
                       "Quédate cerca de la línea de fondo, carga hasta la zona verde y abre ángulos con liftado. Y ojo: si le ganas un juego, sube el nivel y juega aún mejor. Es a 3 juegos y de noche.";
            case "juez":
                return "El juez de silla avisa por conducta si tiras la raqueta tras varios errores seguidos. Respira hondo entre puntos... ¡que a todos nos ha pasado!";
            case "tienda":
                return "Tienes " + Equipamiento.Monedas + " monedas. La tienda está en el quiosco de la plaza, junto al club: camisetas, pantalones, zapatillas y raquetas (solo estética). Ganas 1 moneda por punto, 2 por ace, 25 por victoria y más con los retos.";
            case "retos":
                return "Tengo tres retos (botones de arriba): Dianas (récord " + Reto.Record(Reto.Tipo.Dianas) + "), Máquina lanzapelotas (récord " + Reto.Record(Reto.Tipo.Maquina) +
                       ") y 20 golpes seguidos (récord " + Reto.Record(Reto.Tipo.Peloteo) + "). " + ConsejoReto();
            case "progreso":
                return ResumenProgreso();
            case "historial":
                return ResumenHistorial();
            case "comparar":
                return Comparar();
            case "energia":
                return "Si se te acaba la energía corres más despacio. Se recupera un poco después de cada punto. Cargar el golpe también te frena: no corras de más y espera la bola colocado.";
            case "datos":
                return "Mis datos salen de vídeos reales de partidos: el proyecto de OpenCV detecta a los jugadores y la bola, y de ahí saco dónde se colocan, cuánto cubren y lo rápido que corren. Por eso cada rival juega como el de verdad.";
            case "controles":
                return "Teclado: WASD para moverte; Espacio plano, J liftado, K cortado, L dejada, I globo (mantén para cargar). Mando de PS5: stick, ✕ plano, ○ liftado, □ cortado, R1 dejada, △ globo. C cambia la cámara y P pausa.";
            case "chiste":
                return Elegir("¿Por qué el tenista no se casa? Porque el amor para él es cero.", "¿Qué le dijo la raqueta a la pelota? Nos vemos en el siguiente golpe.",
                              "Mi tenista favorito es el de la red: siempre está en medio de todo.");
            case "superficie":
                if (sup == Superficie.Tierra) return "Tierra batida: bota alta y lenta, puntos largos. Usa mucho el liftado (J) y ten paciencia." + RivalDe(Superficie.Tierra);
                if (sup == Superficie.Cesped) return "Césped: bota baja y rápida. El cortado (K) y la dejada (L) casi no levantan: letales." + RivalDe(Superficie.Cesped);
                return "Pista dura: bote regular, todos los golpes funcionan. Es la mejor para empezar." + RivalDe(Superficie.Dura);
        }
        // No ha entendido
        if (rival != null) return Consejos(rival);
        return Elegir("No te he entendido del todo. ", "Hmm, eso no lo pillo. ", "Repítemelo de otra forma. ") +
               "Puedes preguntarme por un rival (" + ListaRivales() + "), por un golpe (liftado, cortado, dejada, globo, la carga), por el viento o la lluvia, por la tienda, por los retos o por cómo vas.";
    }

    string ListaRivales()
    {
        var nombres = new List<string>();
        foreach (var p in polideportivo.pistas) nombres.Add(p.rival);
        return string.Join(", ", nombres.ToArray());
    }

    string RivalDe(Superficie s)
    {
        foreach (var p in polideportivo.pistas) if (p.superficie == s) return " Ahí te espera " + p.rival + ".";
        return "";
    }

    static string ConsejoGolpes(Superficie s)
    {
        switch (s)
        {
            case Superficie.Tierra: return "En su pista, liftado (J) para que la bola le salte por encima del hombro.";
            case Superficie.Cesped: return "En su pista, cortados (K) y dejadas (L): la bola casi no levanta.";
            default: return "En pista dura carga bien los golpes: la zona verde marca la diferencia.";
        }
    }

    string ConsejoReto()
    {
        int d = Reto.Record(Reto.Tipo.Dianas), m = Reto.Record(Reto.Tipo.Maquina), pe = Reto.Record(Reto.Tipo.Peloteo);
        if (pe < 20) return "Te recomiendo empezar por los 20 golpes seguidos: usa el liftado, que pasa con margen la red.";
        if (d < 20) return "Para las dianas: ←/→ con ↑ va a las esquinas del fondo y la dejada (L) a la diana corta.";
        if (m < 25) return "En la máquina, colócate pronto y no te pases de carga: un fallo menos vale más que un golpe fuerte.";
        return "¡Tienes récords de crack! Intenta superarlos en difícil... o en la vida real.";
    }

    bool EstadisticasHistorial(out int partidos, out int ganados, out int aces)
    {
        partidos = ganados = aces = 0;
        foreach (var p in Historial.Partidos) { partidos++; if (p.ganado) ganados++; aces += p.aces; }
        return true;
    }

    string ResumenHistorial()
    {
        var lista = Historial.Partidos;
        if (lista.Count == 0) return "Todavía no has jugado ningún partido. ¡Ve a una pista y pulsa E!";
        int ganados = 0, aces = 0, errores = 0, golpes = 0;
        float vmax = 0f;
        foreach (var p in lista) { if (p.ganado) ganados++; aces += p.aces; errores += p.errores; golpes += p.golpes; vmax = Mathf.Max(vmax, p.velocidadMaxima); }
        string s = "Has jugado " + lista.Count + " partidos y has ganado " + ganados + " (" + Mathf.RoundToInt(100f * ganados / lista.Count) + " %). " +
                   aces + " aces, " + errores + " errores y tu bola más rápida fue de " + vmax.ToString("0") + " km/h. ";
        if (golpes > 0 && errores > golpes * 0.25f) s += "Fallas bastante: carga menos y apunta menos a las líneas.";
        else if (ganados < lista.Count / 2) s += "Te falta rematar los puntos: busca más ángulos y usa la dejada.";
        else s += "¡Vas muy bien! Sigue así.";
        return s;
    }

    string ResumenProgreso()
    {
        var sb = new StringBuilder();
        Polideportivo.Pista siguiente = null;
        for (int i = 0; i < polideportivo.pistas.Count; i++)
        {
            var p = polideportivo.pistas[i];
            int n = Progreso.Nivel(i);
            sb.Append(p.rival).Append(": ").Append(n == 0 ? "sin ganar" : n == 1 ? "ganado en normal" : "¡campeón!").Append(". ");
            if (n < 2 && siguiente == null) siguiente = p;
        }
        if (siguiente == null) return sb.Append("¡Ya eres campeón de todo! Ahora a por los récords de los retos.").ToString();
        return sb.Append("Te aconsejo ir a por ").Append(siguiente.rival).Append(": ").Append(Consejos(siguiente)).ToString();
    }

    string ResumenCorto()
    {
        int campeon = 0;
        for (int i = 0; i < polideportivo.pistas.Count; i++) if (Progreso.Nivel(i) >= 2) campeon++;
        return "Llevas " + campeon + " de " + polideportivo.pistas.Count + " trofeos y tienes " + Equipamiento.Monedas + " monedas.";
    }

    /// Para ChatGPT: lo que sabemos del jugador ahora mismo.
    string ResumenJugador()
    {
        return ResumenProgreso() + " " + ResumenHistorial() + " Récords de retos: dianas " + Reto.Record(Reto.Tipo.Dianas) +
               ", máquina " + Reto.Record(Reto.Tipo.Maquina) + ", golpes seguidos " + Reto.Record(Reto.Tipo.Peloteo) +
               ". Monedas: " + Equipamiento.Monedas + ".";
    }

    /// Ordena a los rivales por lo difíciles que son según los datos (velocidad y lo que cubren).
    string Comparar()
    {
        Polideportivo.Pista facil = null, dificil = null;
        float min = float.MaxValue, max = float.MinValue;
        foreach (var p in polideportivo.pistas)
        {
            var e = Calcular(p.datos);
            if (!e.valida) continue;
            float nota = e.velMax / 10f + e.anchura;
            if (nota < min) { min = nota; facil = p; }
            if (nota > max) { max = nota; dificil = p; }
        }
        if (facil == null) return "No tengo datos suficientes para compararlos.";
        rivalContexto = facil;
        return "Según los datos de OpenCV, el más asequible es " + facil.rival + " (" + Superficies.Nombre(facil.superficie) + ") y el más duro, " +
               dificil.rival + " (" + Superficies.Nombre(dificil.superficie) + "), que corre más y cubre más pista. Empieza por " + facil.rival + ".";
    }

    // ------------------------------------------------------------------
    // Interfaz
    // ------------------------------------------------------------------
    void OnGUI()
    {
        if (!Abierto) return;
        float E = Interfaz.E, W = Screen.width / E;
        var marco = Interfaz.R(W / 2 - 520, 120, 1040, 760);
        Interfaz.Panel(marco, 0.88f);
        Interfaz.Texto(Interfaz.R(W / 2 - 500, 135, 1000, 50), "Entrenador del club", 36, TextAnchor.UpperLeft, FontStyle.Bold);

        // Retos (cada uno con su récord)
        for (int i = 0; i < 3; i++)
        {
            var tipo = (Reto.Tipo)i;
            if (Interfaz.Boton(Interfaz.R(W / 2 - 500 + i * 336, 190, 328, 62),
                    "<b>Reto: " + Reto.Nombres[i] + "</b>\nrécord: " + Reto.Record(tipo), 20) && AlReto != null)
                AlReto(tipo);
        }

        // Historial
        var area = Interfaz.R(W / 2 - 500, 265, 1000, 495);
        GUILayout.BeginArea(area);
        scroll = GUILayout.BeginScrollView(scroll);
        var estilo = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, fontSize = Mathf.RoundToInt(24 * E) };
        foreach (string linea in historial) GUILayout.Label(linea, estilo);
        if (esperando) GUILayout.Label("<i>El entrenador está pensando...</i>", estilo);
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // Pregunta (Enter para enviar)
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return)
        {
            Enviar();
            Event.current.Use();
        }
        var estiloCampo = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(24 * E) };
        GUI.SetNextControlName("Pregunta");
        pregunta = GUI.TextField(Interfaz.R(W / 2 - 500, 775, 790, 50), pregunta, 300, estiloCampo);
        GUI.FocusControl("Pregunta");
        if (Interfaz.Boton(Interfaz.R(W / 2 + 305, 775, 195, 50), "Enviar")) Enviar();
        Interfaz.Texto(Interfaz.R(W / 2 - 500, 830, 1000, 40), "Escribe y pulsa Enter  ·  Esc para cerrar", 20);
    }

    void Update()
    {
        // con el scroll siempre abajo para ver el último mensaje
        if (Abierto) scroll.y = float.MaxValue;
    }
}
