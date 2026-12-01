using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Retos del entrenador (se eligen hablando con él en el polideportivo). Se juegan en la pista
/// de exhibición con los mismos golpes que en los partidos (Golpes.cs: carga y tipos de golpe):
///
///  - DIANAS: una máquina te lanza 15 bolas; dales a las dianas del otro campo
///    (centro 3 puntos, anillo 1). Hay dos en las esquinas del fondo y una corta para la dejada.
///  - MÁQUINA LANZAPELOTAS: cada vez más rápidas, más abiertas y con efecto. Devuélvelas dentro;
///    tienes 3 fallos. Puntuación: bolas devueltas.
///  - 20 GOLPES SEGUIDOS: peloteo con el entrenador. Cuenta tus golpes buenos seguidos; tienes
///    3 intentos. Llega a 20 para superar el reto.
///
/// Cada reto guarda su récord (PlayerPrefs) y da monedas para la tienda.
/// </summary>
public class Reto : MonoBehaviour
{
    public enum Tipo { Dianas, Maquina, Peloteo }

    public Tipo tipo;
    public CamaraTenis camara;
    public Transform raiz;
    public Vector3 origen;
    public Superficie superficie = Superficie.Dura;
    public System.Action AlSalir;

    public static readonly string[] Nombres = { "Dianas", "Máquina lanzapelotas", "20 golpes seguidos" };
    public static int Record(Tipo t) { return PlayerPrefs.GetInt("tenis_reto_" + t, 0); }
    public static string Descripcion(Tipo t)
    {
        switch (t)
        {
            case Tipo.Dianas: return "15 bolas: dale a las dianas (centro 3, anillo 1)";
            case Tipo.Maquina: return "Devuelve todas las que puedas; 3 fallos";
            default: return "Peloteo con el entrenador: llega a 20 sin fallar";
        }
    }

    enum Fase { Preparando, HaciaTi, Devuelta, Resultado, Fin }
    const int BOLAS_DIANAS = 15, OBJETIVO_PELOTEO = 20;
    const float L = PistaTenis.LARGO / 2f;

    Jugador yo, entrenador;
    Transform maquina;
    Pelota pelota;
    readonly List<Vector3> dianas = new List<Vector3>();
    readonly List<GameObject> objetos = new List<GameObject>();
    Fase fase;
    float tFase;
    Vector3 pos, vel, posRival;
    int ultimo = -1, botes;            // ultimo: 0 = máquina/entrenador, 1 = tú
    float tGolpe;
    // golpe cargado (igual que en Partida)
    bool cargando; float carga, ventana, cargaUltima, tGolpeYo = -10f, tPerfecto = -10f;
    TipoGolpe tipoCarga, tipoUltimo;
    // puntuación
    int puntos, bolas, vidas, racha, mejorRacha, intento;
    int monedasGanadas, recordAntes;
    bool nuevoRecord, superado;
    string resultado = "";
    float tResultado = -10f;
    float tPlanRival;
    Vector3 objetivoRival;

    Vector3 PL { get { return pelota.Posicion - origen; } }

    void Start()
    {
        FisicaTenis.Configurar(superficie);
        FisicaTenis.viento = Vector3.zero;
        yo = Jugador.Crear(raiz, "Tu", false, Color.white, true, false, Personajes.TU);
        pelota = Pelota.Crear(raiz);
        pelota.AlBotar = Bote;
        if (tipo == Tipo.Peloteo)
        {
            entrenador = Jugador.Crear(raiz, "Entrenador", true, Color.white, true, false, Personajes.ENTRENADOR);
        }
        else
        {
            ConstruirMaquina();
            if (tipo == Tipo.Dianas) ConstruirDianas();
        }
        camara.modo = CamaraTenis.Modo.Television;
        camara.centro = origen;
        camara.jugadorCerca = yo.transform;
        camara.jugadorFondo = entrenador != null ? entrenador.transform : maquina;
        Empezar();
    }

    void Empezar()
    {
        puntos = bolas = racha = mejorRacha = 0;
        vidas = 3;
        intento = 1;
        nuevoRecord = superado = false;
        monedasGanadas = 0;
        recordAntes = Record(tipo);
        pos = new Vector3(0f, 0f, -(L + 0.8f));
        posRival = new Vector3(0f, 0f, L + 1f);
        yo.Reiniciar();
        yo.Mover(origen + pos, 0f);
        if (entrenador != null) { entrenador.Reiniciar(); entrenador.Mover(origen + posRival, 0f); }
        camara.Saltar();
        NuevaBola(1.5f);
    }

    void NuevaBola(float espera)
    {
        fase = Fase.Preparando;
        tFase = -espera;
        ultimo = -1;
        botes = 0;
        cargando = false;
        ventana = 0f;
        pelota.gameObject.SetActive(true);
        SujetarEnLanzador();
    }

    void SujetarEnLanzador()
    {
        if (entrenador != null) pelota.Sujetar(origen + posRival + new Vector3(-0.3f, 1.1f, -0.3f));
        else pelota.Sujetar(maquina.position + new Vector3(0f, 1.05f, -0.8f));
    }

    // ------------------------------------------------------------------
    // Escenario
    // ------------------------------------------------------------------
    void ConstruirMaquina()
    {
        var go = new GameObject("Máquina lanzapelotas");
        go.transform.SetParent(raiz, false);
        go.transform.position = origen + new Vector3(0f, 0f, L + 0.8f);
        maquina = go.transform;
        objetos.Add(go);
        var azul = PistaTenis.MaterialOpaco(new Color(0.12f, 0.25f, 0.55f), 0.5f);
        var negro = PistaTenis.MaterialOpaco(new Color(0.08f, 0.08f, 0.09f), 0.4f);
        PistaTenis.Caja(maquina, "Cuerpo", new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 0.7f, 0.8f), azul);
        PistaTenis.Caja(maquina, "Tolva", new Vector3(0f, 1.25f, 0.1f), new Vector3(0.7f, 0.3f, 0.6f), negro);
        foreach (float x in new[] { -0.3f, 0.3f })
            foreach (float z in new[] { -0.3f, 0.3f })
                PistaTenis.Caja(maquina, "Pata", new Vector3(x, 0.2f, z), new Vector3(0.06f, 0.4f, 0.06f), negro);
        var tubo = PistaTenis.Primitiva(PrimitiveType.Cylinder, maquina, "Tubo", new Vector3(0f, 1.05f, -0.55f),
                                        new Vector3(0.18f, 0.3f, 0.18f), negro);
        tubo.transform.localRotation = Quaternion.Euler(-80f, 0f, 0f);        // apunta hacia ti (-Z)
        Texto3D.Crear(maquina, "MÁQUINA", new Vector3(0f, 0.8f, -0.42f), 0.025f, Color.white);
    }

    void ConstruirDianas()
    {
        float xMax = PistaTenis.ANCHO / 2f - PistaTenis.PASILLO;
        dianas.Add(new Vector3(-(xMax - 0.6f), 0f, L - 1f));     // esquinas del fondo: ←/→ con ↑
        dianas.Add(new Vector3(xMax - 0.6f, 0f, L - 1f));
        dianas.Add(new Vector3(0f, 0f, 2.4f));                   // corta: para la dejada (L)
        var rojo = PistaTenis.MaterialOpaco(new Color(0.9f, 0.15f, 0.12f), 0.3f);
        var blanco = PistaTenis.MaterialOpaco(Color.white, 0.3f);
        var amarillo = PistaTenis.MaterialOpaco(new Color(1f, 0.85f, 0.1f), 0.3f);
        foreach (var d in dianas)
        {
            var go = new GameObject("Diana");
            go.transform.SetParent(raiz, false);
            go.transform.position = origen + d;
            objetos.Add(go);
            PistaTenis.Primitiva(PrimitiveType.Cylinder, go.transform, "Anillo", new Vector3(0f, 0.012f, 0f), new Vector3(2.6f, 0.004f, 2.6f), rojo);
            PistaTenis.Primitiva(PrimitiveType.Cylinder, go.transform, "Borde", new Vector3(0f, 0.016f, 0f), new Vector3(1.5f, 0.004f, 1.5f), blanco);
            PistaTenis.Primitiva(PrimitiveType.Cylinder, go.transform, "Centro", new Vector3(0f, 0.02f, 0f), new Vector3(1.1f, 0.004f, 1.1f), amarillo);
        }
    }

    // ------------------------------------------------------------------
    // Bucle
    // ------------------------------------------------------------------
    void Update()
    {
        if (Entrada.Pulsada(Entrada.Tecla.Escape)) { Salir(); return; }
        float dt = Time.deltaTime;
        tFase += dt;

        if (fase == Fase.Fin)
        {
            if (Entrada.Pulsada(Entrada.Tecla.R) || Entrada.Pulsada(Entrada.Tecla.Enter)) Empezar();
            yo.Mover(origen + pos, dt);
            if (entrenador != null) entrenador.Mover(origen + posRival, dt);
            return;
        }

        MoverJugador(dt);
        MoverEntrenador(dt);

        switch (fase)
        {
            case Fase.Preparando:
                SujetarEnLanzador();
                if (tFase >= 0f) Lanzar();
                break;
            case Fase.HaciaTi:
                if (PL.y < -1f || Time.time - tGolpe > 5f) Fallo("¡No llegaste!");
                break;
            case Fase.Devuelta:
                if (PL.y < -1f || Time.time - tGolpe > 5f)
                {
                    if (botes == 0) Fallo("¡No pasó!");
                    else { fase = Fase.Resultado; tFase = 0f; }       // ya había entrado: no es culpa tuya
                }
                break;
            case Fase.Resultado:
                if (tFase > 1.1f) Siguiente();
                break;
        }
    }

    void MoverJugador(float dt)
    {
        Vector2 d = Mandos.Direccion(0, true);
        float factorCarga = cargando ? 0.7f : 1f;
        Vector3 deseada = Vector3.ClampMagnitude(new Vector3(d.x, 0f, d.y), 1f) * 6.2f * factorCarga;
        vel = Vector3.MoveTowards(vel, deseada, 45f * dt);
        Vector3 nueva = pos + vel * dt;
        nueva.x = Mathf.Clamp(nueva.x, -PistaTenis.ANCHO / 2f - 5f, PistaTenis.ANCHO / 2f + 5f);
        nueva.z = Mathf.Clamp(nueva.z, -L - 6f, -0.8f);
        pos = nueva;
        yo.Mover(origen + pos, dt);

        // Golpe cargado (igual que en el partido)
        TipoGolpe t;
        if (!cargando && ventana <= 0f && Mandos.EmpiezaGolpe(0, true, out t))
        {
            cargando = true;
            carga = 0f;
            tipoCarga = t;
        }
        if (cargando)
        {
            carga = Mathf.Min(1f, carga + dt / Golpes.TIEMPO_CARGA);
            if (PuedoGolpear()) { cargando = false; Golpear(tipoCarga, carga); }
            else if (!Mandos.MantieneGolpe(0, true, tipoCarga))
            {
                cargando = false;
                ventana = 0.35f;
                yo.Golpe(LadoGolpe(), 0.25f, 1.3f);
            }
        }
        else if (ventana > 0f)
        {
            ventana -= dt;
            if (PuedoGolpear()) { Golpear(tipoCarga, carga); ventana = 0f; }
        }
    }

    bool PuedoGolpear()
    {
        if (fase != Fase.HaciaTi || ultimo != 0 || botes >= 2) return false;
        Vector3 b = PL;
        if (b.z >= 0f || b.y > 2.6f || b.y < 0.03f) return false;
        return new Vector2(b.x - pos.x, b.z - pos.z).magnitude <= 1.9f;
    }

    string LadoGolpe() { return PL.x - pos.x >= 0f ? "Derecha" : "Reves"; }

    void Golpear(TipoGolpe t, float c)
    {
        float velocidad;
        Vector3 destino = Golpes.Destino(Mandos.Direccion(0, true), t, c, out velocidad);
        float gExtra = FisicaTenis.EfectoDe(t, superficie).gExtra;
        var v = FisicaTenis.Tiro(PL, destino, velocidad, Golpes.MargenRed(t), gExtra);
        yo.Golpe(LadoGolpe(), 0.3f, 1.3f);
        pelota.Lanzar(v, t);
        Sonido.Golpe();
        Mandos.Vibrar(0, Golpes.Perfecto(c) ? 0.9f : 0.5f, 0.15f);
        ultimo = 1;
        botes = 0;
        tGolpe = Time.time;
        tGolpeYo = Time.time;
        cargaUltima = c;
        tipoUltimo = t;
        if (Golpes.Perfecto(c)) tPerfecto = Time.time;
        fase = Fase.Devuelta;
    }

    /// La máquina (o el entrenador) manda una bola a tu campo.
    void Lanzar()
    {
        Vector3 desde = PL;
        float xMax = PistaTenis.ANCHO / 2f - PistaTenis.PASILLO;
        Vector3 destino;
        float velocidad;
        TipoGolpe t = TipoGolpe.Plano;
        if (tipo == Tipo.Maquina)
        {
            // cada vez más difícil: más rápida, más abierta y con efecto
            float nivel = Mathf.Clamp01(puntos / 25f);
            velocidad = Mathf.Lerp(14f, 24f, nivel);
            float ancho = Mathf.Lerp(2f, xMax - 0.4f, nivel);
            destino = new Vector3(Random.Range(-ancho, ancho), 0f, -Random.Range(L - 6f, L - 1.5f));
            if (puntos > 5 && Random.value < 0.5f) t = Random.value < 0.5f ? TipoGolpe.Liftado : TipoGolpe.Cortado;
        }
        else
        {
            velocidad = tipo == Tipo.Peloteo ? 14f : 15f;
            destino = new Vector3(Random.Range(-2.5f, 2.5f), 0f, -Random.Range(L - 5.5f, L - 2.5f));
        }
        float gExtra = FisicaTenis.EfectoDe(t, superficie).gExtra;
        pelota.Lanzar(FisicaTenis.Tiro(desde, destino, velocidad, Golpes.MargenRed(t), gExtra), t);
        if (entrenador != null) entrenador.Golpe("Derecha", 0.3f, 1.3f);
        Sonido.Golpe();
        ultimo = 0;
        botes = 0;
        tGolpe = Time.time;
        fase = Fase.HaciaTi;
    }

    /// El entrenador va a por tu bola y te la devuelve suave al centro (no intenta ganarte).
    void MoverEntrenador(float dt)
    {
        if (entrenador == null) return;
        Vector3 casa = new Vector3(0f, 0f, L + 1f);
        if (fase == Fase.Devuelta && ultimo == 1)
        {
            tPlanRival -= dt;
            if (tPlanRival <= 0f)
            {
                tPlanRival = 0.1f;
                Vector3 obj;
                FisicaTenis.PuntoDeGolpeo(PL, pelota.Velocidad, 1, posRival, 7.5f, 2.2f, out obj);
                objetivoRival = new Vector3(obj.x + 0.5f, 0f, Mathf.Max(obj.z, 1f));
            }
            // golpea cuando la bola ya ha botado bien en su campo
            Vector3 b = PL;
            if (botes == 1 && b.z > 0f && b.y <= 2.2f && b.y > 0.05f &&
                new Vector2(b.x - posRival.x, b.z - posRival.z).magnitude <= 2.2f)
            {
                Lanzar();
            }
        }
        else if (fase != Fase.Preparando) objetivoRival = casa;
        else objetivoRival = casa;
        posRival = Vector3.MoveTowards(posRival, objetivoRival, 7.5f * dt);
        entrenador.Mover(origen + posRival, dt);
    }

    void Bote(Vector3 p)
    {
        if (fase != Fase.HaciaTi && fase != Fase.Devuelta) return;
        p -= origen;
        Sonido.Bote();
        botes++;
        if (ultimo == 0)                                  // bola hacia ti
        {
            if (botes >= 2 || p.z > 0.2f) Fallo("¡No llegaste!");
            return;
        }
        // Tu golpe: ¿ha caído dentro?
        if (botes == 1)
        {
            if (p.z < 0f) { Fallo("¡Red!"); return; }
            if (!FisicaTenis.Dentro(p, 1, false, 0f)) { Fallo("¡Fuera!"); return; }
            Acierto(p);
        }
        else if (botes >= 2 && tipo == Tipo.Peloteo)
        {
            // el entrenador no ha llegado: no cuenta como fallo tuyo, te saca otra
            Resultado("¡Ni el entrenador llega a esa!", new Color(0.4f, 1f, 0.5f));
            fase = Fase.Resultado;
            tFase = 0f;
        }
    }

    void Acierto(Vector3 p)
    {
        switch (tipo)
        {
            case Tipo.Dianas:
                int mejor = 0;
                foreach (var d in dianas)
                {
                    float dist = new Vector2(p.x - d.x, p.z - d.z).magnitude;
                    if (dist < 0.6f) mejor = Mathf.Max(mejor, 3);
                    else if (dist < 1.35f) mejor = Mathf.Max(mejor, 1);
                }
                puntos += mejor;
                bolas++;
                if (mejor == 3) { Resultado("¡DIANA! +3", new Color(1f, 0.85f, 0.2f)); Sonido.Ovacion(0.6f); }
                else if (mejor == 1) { Resultado("¡Anillo! +1", new Color(0.4f, 1f, 0.5f)); Sonido.Aplauso(); }
                else Resultado("Dentro, pero sin diana", Color.white);
                fase = Fase.Resultado;
                tFase = 0f;
                break;
            case Tipo.Maquina:
                puntos++;
                Resultado("¡Devuelta! (" + puntos + ")", new Color(0.4f, 1f, 0.5f));
                if (puntos % 10 == 0) Sonido.Ovacion(0.7f);
                fase = Fase.Resultado;
                tFase = 0.4f;                         // la máquina no espera mucho
                break;
            case Tipo.Peloteo:
                racha++;
                mejorRacha = Mathf.Max(mejorRacha, racha);
                Resultado(racha + (racha == 1 ? " golpe" : " golpes"), new Color(0.4f, 1f, 0.5f));
                if (racha >= OBJETIVO_PELOTEO)
                {
                    superado = true;
                    yo.Celebrar(2f);
                    Sonido.Ovacion(1f);
                    Sonido.Grito();
                    Terminar();
                }
                // sigue el peloteo: la bola va hacia el entrenador (fase Devuelta)
                break;
        }
    }

    void Fallo(string texto)
    {
        if (fase == Fase.Resultado || fase == Fase.Fin) return;
        switch (tipo)
        {
            case Tipo.Dianas: bolas++; break;
            case Tipo.Maquina: vidas--; break;
            case Tipo.Peloteo:
                intento++;
                texto += racha > 0 ? "  (" + racha + " seguidos)" : "";
                racha = 0;
                break;
        }
        Resultado(texto, new Color(1f, 0.4f, 0.35f));
        fase = Fase.Resultado;
        tFase = 0f;
    }

    void Siguiente()
    {
        bool fin = (tipo == Tipo.Dianas && bolas >= BOLAS_DIANAS) ||
                   (tipo == Tipo.Maquina && vidas <= 0) ||
                   (tipo == Tipo.Peloteo && intento > 3);
        if (fin) Terminar();
        else NuevaBola(tipo == Tipo.Maquina ? Mathf.Lerp(0.9f, 0.4f, Mathf.Clamp01(puntos / 25f)) : 0.8f);
    }

    void Terminar()
    {
        fase = Fase.Fin;
        pelota.gameObject.SetActive(false);
        int nota = Puntuacion;
        nuevoRecord = nota > recordAntes;
        if (nuevoRecord) { PlayerPrefs.SetInt("tenis_reto_" + tipo, nota); PlayerPrefs.Save(); }
        monedasGanadas = nota + (nuevoRecord && nota > 0 ? 20 : 0) + (superado ? 30 : 0);
        Equipamiento.Ganar(monedasGanadas);
        if (nuevoRecord && !superado) Sonido.Fanfarria();
    }

    int Puntuacion { get { return tipo == Tipo.Peloteo ? mejorRacha : puntos; } }

    void Resultado(string s, Color c)
    {
        resultado = "<color=#" + Interfaz.Hex(c) + ">" + s + "</color>";
        tResultado = Time.time;
    }

    void Salir()
    {
        if (AlSalir != null) AlSalir();
    }

    void OnDestroy()
    {
        if (yo != null) Destroy(yo.gameObject);
        if (entrenador != null) Destroy(entrenador.gameObject);
        if (pelota != null) Destroy(pelota.gameObject);
        foreach (var o in objetos) if (o != null) Destroy(o);
    }

    // ------------------------------------------------------------------
    // Interfaz
    // ------------------------------------------------------------------
    void OnGUI()
    {
        if (yo == null) return;
        float E = Interfaz.E, W = Screen.width / E, H = Screen.height / E;

        Interfaz.Panel(Interfaz.R(20, 20, 560, 190));
        Interfaz.Texto(Interfaz.R(40, 28, 520, 44), "Reto: " + Nombres[(int)tipo], 30, TextAnchor.UpperLeft, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(40, 72, 520, 32), Descripcion(tipo), 20);
        string estado;
        switch (tipo)
        {
            case Tipo.Dianas: estado = "Puntos: <b>" + puntos + "</b>   ·   Bola " + Mathf.Min(bolas + 1, BOLAS_DIANAS) + " de " + BOLAS_DIANAS; break;
            case Tipo.Maquina: estado = "Devueltas: <b>" + puntos + "</b>   ·   Fallos que quedan: " + new string('●', Mathf.Max(0, vidas)); break;
            default: estado = "Seguidos: <b>" + racha + "</b> / " + OBJETIVO_PELOTEO + "   ·   Intento " + Mathf.Min(intento, 3) + " de 3   ·   Mejor: " + mejorRacha; break;
        }
        Interfaz.Texto(Interfaz.R(40, 110, 520, 40), estado, 26);
        Interfaz.Texto(Interfaz.R(40, 155, 520, 40), "Récord: " + Mathf.Max(recordAntes, nuevoRecord ? Puntuacion : 0), 22);

        if (Time.time - tResultado < 1.4f && fase != Fase.Fin)
            Interfaz.Texto(Interfaz.R(0, 260, W, 70), resultado, 46, TextAnchor.MiddleCenter, FontStyle.Bold);

        if (fase != Fase.Fin)
        {
            bool activo = cargando || ventana > 0f;
            Golpes.DibujarBarra(camara.GetComponent<Camera>(), origen + pos, activo || Time.time - tGolpeYo < 0.5f,
                                activo ? carga : cargaUltima, activo ? tipoCarga : tipoUltimo, tPerfecto);
        }
        else
        {
            Interfaz.Panel(Interfaz.R(W / 2 - 380, 260, 760, 380), 0.9f);
            Interfaz.Texto(Interfaz.R(W / 2 - 380, 280, 760, 60),
                superado ? "¡RETO SUPERADO!" : "Reto terminado", 44, TextAnchor.MiddleCenter, FontStyle.Bold);
            Interfaz.Texto(Interfaz.R(W / 2 - 380, 355, 760, 50), "Puntuación: " + Puntuacion, 34, TextAnchor.MiddleCenter);
            Interfaz.Texto(Interfaz.R(W / 2 - 380, 410, 760, 44),
                nuevoRecord ? "<color=#ffd23a>¡Nuevo récord! (antes: " + recordAntes + ")</color>" : "Récord: " + recordAntes, 28, TextAnchor.MiddleCenter);
            Interfaz.Texto(Interfaz.R(W / 2 - 380, 460, 760, 44), "<color=#ffd23a>●</color> +" + monedasGanadas + " monedas", 28, TextAnchor.MiddleCenter);
            if (Interfaz.Boton(Interfaz.R(W / 2 - 330, 540, 300, 64), "Repetir (R)", 28)) Empezar();
            if (Interfaz.Boton(Interfaz.R(W / 2 + 30, 540, 300, 64), "Salir (Esc)", 28)) Salir();
        }

        Interfaz.Panel(Interfaz.R(0, H - 50, W, 50), 0.5f);
        Interfaz.Texto(Interfaz.R(20, H - 44, W - 40, 40),
            "Mover: WASD/flechas   ·   Golpes (mantén para cargar): ESPACIO plano · J liftado · K cortado · L dejada · I globo   ·   ←/→ apuntas, ↑ profundo, ↓ corto   ·   Esc: salir",
            19, TextAnchor.MiddleCenter);
    }
}
