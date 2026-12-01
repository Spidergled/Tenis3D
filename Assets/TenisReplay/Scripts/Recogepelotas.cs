using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Recogepelotas: cuatro niños con uniforme morado, dos junto a la red y dos detrás de los fondos.
/// Cuando acaba un punto, el que está más cerca de la bola corre a por ella, la coge
/// (la bola desaparece de la pista y la lleva en la mano) y vuelve corriendo a su sitio.
///
/// Son "Jugador" normales (con sus animaciones de correr) a escala de niño, sin raqueta.
/// Todo está en coordenadas locales a la pista (origen = centro de la red).
/// </summary>
public class Recogepelotas
{
    class Chico
    {
        public Jugador j;
        public Vector3 puesto, pos;     // sitio donde espera y posición actual (locales a la pista)
        public float mira;              // hacia dónde mira cuando espera (grados)
        public int fase;                // 0 = esperando, 1 = va a por la bola, 2 = vuelve
        public GameObject bolaEnMano;
        public bool forzado;            // lo dirige la partida (por ejemplo, al poner la lona)
        public Vector3 destinoForzado;
    }

    const float VELOCIDAD = 5.2f;       // m/s: corren bastante
    readonly List<Chico> chicos = new List<Chico>();
    readonly Vector3 origen;
    readonly Pelota pelota;
    readonly GameObject grupo;
    Chico activo;
    bool bolaMuerta;                    // el punto acabó y la bola sigue en la pista

    public Recogepelotas(Transform raiz, Vector3 origen, Pelota pelota)
    {
        this.origen = origen;
        this.pelota = pelota;
        grupo = new GameObject("Recogepelotas");
        grupo.transform.SetParent(raiz, true);

        float xRed = -(PistaTenis.ANCHO / 2f + 1.4f);          // al otro lado de la silla del juez
        float zFondo = PistaTenis.LARGO / 2f + 5.6f, xFondo = PistaTenis.ANCHO / 2f - 0.6f;
        Nuevo(new Vector3(xRed, 0f, 0.9f), 90f, "Personajes/Sophie");
        Nuevo(new Vector3(xRed, 0f, -0.9f), 90f, "Personajes/Remy");
        Nuevo(new Vector3(xFondo, 0f, zFondo), 180f, "Personajes/Bryce");
        Nuevo(new Vector3(-xFondo, 0f, -zFondo), 0f, "Personajes/Megan");
    }

    void Nuevo(Vector3 puesto, float mira, string modelo)
    {
        var uniforme = new Color(0.45f, 0.2f, 0.6f);          // morado, como en los torneos
        var j = Jugador.Crear(grupo.transform, "Recogepelotas", false, uniforme, false, true, modelo);
        j.mirarAlMoverse = true;
        j.transform.localScale = Vector3.one * 0.74f;          // son niños
        var c = new Chico { j = j, puesto = puesto, pos = puesto, mira = mira };
        j.Mover(origen + puesto, 0f);
        j.Mirar(mira);

        // Bola que lleva en la mano al volver (la de verdad desaparece de la pista)
        var mat = PistaTenis.MaterialOpaco(new Color(0.85f, 0.95f, 0.2f), 0.2f);
        c.bolaEnMano = PistaTenis.Primitiva(PrimitiveType.Sphere, j.transform, "Bola", new Vector3(0.32f, 1.05f, 0.25f),
                                            Vector3.one * 0.067f / 0.74f, mat);
        c.bolaEnMano.SetActive(false);
        chicos.Add(c);
    }

    public int Cuantos { get { return chicos.Count; } }

    /// La partida le dice a un niño a dónde ir (lona de la lluvia). Liberar() los devuelve a su sitio.
    public void Forzar(int i, Vector3 destinoLocal)
    {
        var c = chicos[i];
        c.forzado = true;
        c.destinoForzado = destinoLocal;
        c.fase = 0;
        c.bolaEnMano.SetActive(false);
        if (activo == c) activo = null;
    }

    public void Liberar()
    {
        foreach (var c in chicos)
            if (c.forzado) { c.forzado = false; c.fase = 2; }        // vuelven corriendo a su sitio
    }

    /// Acaba de terminar un punto: el más cercano sale a por la bola.
    public void PuntoTerminado()
    {
        if (pelota == null || !pelota.gameObject.activeSelf) return;
        Vector3 b = pelota.Posicion - origen;
        // Si la bola se ha ido fuera del recinto (por encima del muro), no se puede recoger
        if (b.y < -0.5f || Mathf.Abs(b.x) > PistaTenis.ANCHO / 2f + 6.8f || Mathf.Abs(b.z) > PistaTenis.LARGO / 2f + 8.6f) return;

        Chico mejor = null;
        float dmin = float.MaxValue;
        foreach (var c in chicos)
        {
            if (c.fase != 0) continue;
            float d = Vector3.Distance(c.pos, new Vector3(b.x, 0f, b.z));
            if (d < dmin) { dmin = d; mejor = c; }
        }
        if (mejor == null) return;
        activo = mejor;
        activo.fase = 1;
        bolaMuerta = true;
    }

    /// Empieza el punto siguiente: la bola vuelve al sacador. Si el niño no ha llegado, se vuelve.
    public void NuevoPunto()
    {
        bolaMuerta = false;
        if (activo != null && activo.fase == 1) activo.fase = 2;
    }

    public void Actualizar(float dt)
    {
        foreach (var c in chicos)
        {
            Vector3 destino = c.puesto;
            if (c.forzado)
            {
                c.pos = Vector3.MoveTowards(c.pos, c.destinoForzado, VELOCIDAD * 0.8f * dt);
                c.j.Mover(origen + c.pos, dt);
                continue;
            }
            if (c.fase == 1)
            {
                Vector3 b = pelota.Posicion - origen;          // la bola puede seguir rodando
                destino = new Vector3(Mathf.Clamp(b.x, -(PistaTenis.ANCHO / 2f + 6.5f), PistaTenis.ANCHO / 2f + 6.5f), 0f,
                                      Mathf.Clamp(b.z, -(PistaTenis.LARGO / 2f + 8.3f), PistaTenis.LARGO / 2f + 8.3f));
            }
            c.pos = Vector3.MoveTowards(c.pos, destino, VELOCIDAD * dt);
            c.j.Mover(origen + c.pos, dt);

            if (c.fase == 1 && Vector3.Distance(c.pos, destino) < 0.45f)
            {
                // La coge: desaparece de la pista y la lleva en la mano
                if (bolaMuerta && pelota.gameObject.activeSelf) pelota.gameObject.SetActive(false);
                c.bolaEnMano.SetActive(true);
                c.fase = 2;
            }
            else if (c.fase == 2 && Vector3.Distance(c.pos, c.puesto) < 0.05f)
            {
                c.fase = 0;
                c.bolaEnMano.SetActive(false);
                c.j.Mirar(c.mira);
                if (activo == c) activo = null;
            }
        }
    }

    public void Destruir()
    {
        if (grupo != null) Object.Destroy(grupo);
    }
}
