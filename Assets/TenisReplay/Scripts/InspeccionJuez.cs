using UnityEngine;

/// <summary>
/// El juez de silla baja a revisar la marca (solo en TIERRA BATIDA).
///
/// En tierra batida la pelota deja una marca en el suelo y, en los torneos de verdad, el juez
/// de silla baja de la silla a mirarla para confirmar una bola dudosa. Aquí, cuando el ojo de
/// halcón da una bola FUERA en tierra, el juez:
///   1. baja la escalera de la silla,
///   2. camina hasta la marca del bote (la deja Efectos.cs),
///   3. se agacha a mirarla (cabeza gacha, Jugador.Lamentar) y canta «Fuera»,
///   4. vuelve a la silla y sube.
/// El juez sentado de la silla es público "horneado" (Publico.cs, una malla fija): mientras dura
/// la revisión se oculta y en su lugar camina un Jugador normal con el mismo modelo (Joe).
/// El punto siguiente espera a que el juez llegue al pie de la silla (Liberada).
/// Todo en coordenadas locales a la pista (origen = centro de la red).
/// </summary>
public class InspeccionJuez
{
    enum Fase { Bajando, Andando, Mirando, Volviendo, Subiendo, Hecho }

    const float ALTURA_SILLA = 1.9f;       // la plataforma de la silla (PistaTenis.ALTURA_ASIENTO)
    const float T_ESCALERA = 1.6f;         // segundos en bajar o subir la escalera
    const float VEL_IDA = 2.6f, VEL_VUELTA = 3.2f;   // m/s: anda deprisa para no parar el partido
    const float T_MIRAR = 2.6f;

    readonly Jugador juez;
    readonly GameObject sentado;
    readonly Vector3 origen, marca, junto;
    readonly System.Action<string> decir;
    Fase fase = Fase.Bajando;
    float t;
    bool dicho;

    /// Ya ha vuelto al pie de la silla: el partido puede seguir.
    public bool Liberada { get { return fase >= Fase.Subiendo; } }
    public bool Terminada { get { return fase == Fase.Hecho; } }
    /// Dónde está la marca (mundo), para encuadrar la cámara.
    public Vector3 Marca { get { return origen + marca; } }

    // La escalera está en el lado de fuera de la silla (+X)
    static Vector3 Arriba { get { return new Vector3(PistaTenis.X_SILLA + 0.1f, ALTURA_SILLA, 0f); } }
    static Vector3 Pie { get { return new Vector3(PistaTenis.X_SILLA + 0.85f, 0f, 0f); } }

    /// silla: el objeto "Juez de silla" de la pista. marcaLocal: el bote, relativo a la red.
    public InspeccionJuez(Transform padre, Transform silla, Vector3 origenPista, Vector3 marcaLocal, System.Action<string> decir)
    {
        origen = origenPista;
        marca = new Vector3(marcaLocal.x, 0f, marcaLocal.z);
        this.decir = decir;
        // Se queda de pie al lado de la marca, del lado de la silla
        Vector3 haciaSilla = new Vector3(PistaTenis.X_SILLA, 0f, 0f) - marca;
        junto = marca + haciaSilla.normalized * 0.6f;

        var t_ = silla != null ? silla.Find("Juez") : null;
        sentado = t_ != null ? t_.gameObject : null;
        if (sentado != null) sentado.SetActive(false);

        juez = Jugador.Crear(padre, "Juez revisando la marca", false, Color.white, false, false, Personajes.ENTRENADOR);
        juez.mirarAlMoverse = true;
        juez.Mover(origen + Arriba, 0f);
        juez.Mirar(90f);
    }

    public void Actualizar(float dt)
    {
        if (fase == Fase.Hecho) return;
        t += dt;
        switch (fase)
        {
            case Fase.Bajando:                       // baja la escalera hasta el suelo
                Colocar(Vector3.Lerp(Arriba, Pie, Mathf.SmoothStep(0f, 1f, t / T_ESCALERA)), dt);
                if (t >= T_ESCALERA) Siguiente(Fase.Andando);
                break;
            case Fase.Andando:                       // camina hasta la marca
                if (Caminar(junto, VEL_IDA, dt)) { Siguiente(Fase.Mirando); MirarMarca(); juez.Lamentar(T_MIRAR - 0.4f); }
                break;
            case Fase.Mirando:                       // se inclina a mirar la marca y canta la bola
                Colocar(junto, dt);
                if (!dicho && t > 1.3f)
                {
                    dicho = true;
                    if (decir != null) decir("Fuera. La marca no toca la línea.");
                    Sonido.Oooh();
                }
                if (t >= T_MIRAR) { juez.Calmar(); Siguiente(Fase.Volviendo); }
                break;
            case Fase.Volviendo:                     // vuelve a la silla
                if (Caminar(Pie, VEL_VUELTA, dt)) Siguiente(Fase.Subiendo);
                break;
            case Fase.Subiendo:                      // sube y se vuelve a sentar
                Colocar(Vector3.Lerp(Pie, Arriba, Mathf.SmoothStep(0f, 1f, t / T_ESCALERA)), dt);
                if (t >= T_ESCALERA) Terminar();
                break;
        }
    }

    /// Si se sale del partido a mitad de la revisión, el juez vuelve a su silla al momento.
    public void Terminar()
    {
        if (fase == Fase.Hecho) return;
        fase = Fase.Hecho;
        if (juez != null) Object.Destroy(juez.gameObject);
        if (sentado != null) sentado.SetActive(true);
    }

    void Siguiente(Fase f) { fase = f; t = 0f; }

    void Colocar(Vector3 local, float dt) { juez.Mover(origen + local, dt); }

    /// Avanza hacia 'destino' (local). true al llegar.
    bool Caminar(Vector3 destino, float vel, float dt)
    {
        Vector3 actual = juez.transform.position - origen;
        actual.y = 0f;
        Vector3 siguiente = Vector3.MoveTowards(actual, destino, vel * dt);
        Colocar(siguiente, dt);
        return (siguiente - destino).sqrMagnitude < 0.0025f;
    }

    void MirarMarca()
    {
        Vector3 d = marca - junto;
        juez.Mirar(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
    }
}
