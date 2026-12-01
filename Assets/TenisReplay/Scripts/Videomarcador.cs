using UnityEngine;

/// <summary>
/// Videomarcador gigante detrás del fondo de la pista, como en los torneos: nombres, juegos,
/// tanteo del juego (15, 30, 40, AD), quién saca, la velocidad del último saque y avisos
/// grandes ("¡ACE!", "¡JUEGO!") al acabar los puntos.
///
/// Es una pantalla oscura con textos 3D (Texto3D) encima. Los textos no dependen de la luz,
/// así que de noche "brillan" como una pantalla de verdad. Solo se reescribe un texto
/// cuando cambia, para no gastar nada por fotograma.
/// </summary>
public class Videomarcador
{
    readonly GameObject raiz;
    readonly TextMesh[] nombre = new TextMesh[2], juegos = new TextMesh[2], puntos = new TextMesh[2], saca = new TextMesh[2];
    readonly TextMesh pie, titulo;
    string aviso;
    float tAviso = -100f;

    const float ANCHO = 8f, ALTO = 3.8f, ALTURA = 3.5f;   // tamaño de la pantalla y altura de su centro

    /// lado = +1: detrás del fondo de arriba, mirando a la cámara de televisión.
    /// lado = -1: detrás del fondo de abajo (para el segundo jugador en pantalla dividida).
    public Videomarcador(Transform padre, Vector3 origen, string nombrePista, int lado)
    {
        raiz = new GameObject("Videomarcador");
        raiz.transform.SetParent(padre, true);
        raiz.transform.position = origen + new Vector3(0f, 0f, lado * (PistaTenis.LARGO / 2f + 9.4f));
        raiz.transform.rotation = Quaternion.Euler(0f, lado > 0 ? 0f : 180f, 0f);
        raiz.transform.localScale = Vector3.one * 1.6f;     // grande: se ve bien desde la cámara de televisión
        Transform t = raiz.transform;

        Material estructura = PistaTenis.MaterialOpaco(new Color(0.12f, 0.13f, 0.15f), 0.4f);
        Material pantalla = PistaTenis.MaterialOpaco(new Color(0.02f, 0.04f, 0.09f), 0.6f);
        pantalla.EnableKeyword("_EMISSION");
        pantalla.SetColor("_EmissionColor", new Color(0.02f, 0.05f, 0.14f));   // un poco de brillo azulado
        Material franja = PistaTenis.MaterialOpaco(new Color(0.1f, 0.35f, 0.6f), 0.4f);

        // Patas, marco y pantalla (la cara visible mira hacia -Z local, hacia la pista)
        foreach (float x in new[] { -ANCHO / 2f + 0.6f, ANCHO / 2f - 0.6f })
            PistaTenis.Caja(t, "Pata", new Vector3(x, (ALTURA - ALTO / 2f) / 2f, 0.1f), new Vector3(0.3f, ALTURA - ALTO / 2f, 0.3f), estructura);
        PistaTenis.Caja(t, "Marco", new Vector3(0f, ALTURA, 0.12f), new Vector3(ANCHO + 0.4f, ALTO + 0.4f, 0.3f), estructura);
        PistaTenis.Caja(t, "Pantalla", new Vector3(0f, ALTURA, -0.05f), new Vector3(ANCHO, ALTO, 0.04f), pantalla);
        PistaTenis.Caja(t, "Franja", new Vector3(0f, ALTURA + ALTO / 2f - 0.42f, -0.08f), new Vector3(ANCHO, 0.62f, 0.02f), franja);

        // Textos (un poco por delante de la pantalla, giro 0 = se leen desde la pista)
        float z = -0.12f;
        titulo = Texto(t, "TENIS 3D  ·  " + nombrePista, new Vector3(0f, ALTURA + ALTO / 2f - 0.42f, z), 0.05f, Color.white, TextAnchor.MiddleCenter);
        for (int fila = 0; fila < 2; fila++)
        {
            float y = ALTURA + 0.65f - fila * 0.95f;
            saca[fila] = Texto(t, "", new Vector3(-ANCHO / 2f + 0.35f, y, z), 0.07f, new Color(0.85f, 0.95f, 0.2f), TextAnchor.MiddleCenter);
            nombre[fila] = Texto(t, "", new Vector3(-ANCHO / 2f + 0.7f, y, z), 0.075f, Color.white, TextAnchor.MiddleLeft);
            juegos[fila] = Texto(t, "", new Vector3(ANCHO / 2f - 2.1f, y, z), 0.085f, Color.white, TextAnchor.MiddleCenter);
            puntos[fila] = Texto(t, "", new Vector3(ANCHO / 2f - 0.8f, y, z), 0.085f, new Color(1f, 0.82f, 0.2f), TextAnchor.MiddleCenter);
        }
        pie = Texto(t, "", new Vector3(0f, ALTURA - ALTO / 2f + 0.55f, z), 0.065f, new Color(0.55f, 0.85f, 1f), TextAnchor.MiddleCenter);
    }

    static TextMesh Texto(Transform padre, string s, Vector3 pos, float tam, Color color, TextAnchor ancla)
    {
        var tm = Texto3D.Crear(padre, s, pos, tam, color);
        tm.anchor = ancla;
        return tm;
    }

    static void Poner(TextMesh tm, string s) { if (tm.text != s) tm.text = s; }

    /// Aviso grande durante unos segundos en la línea de abajo ("¡ACE!", "¡JUEGO!"...).
    public void Aviso(string texto)
    {
        aviso = texto;
        tAviso = Time.time;
    }

    /// fila 0 = el jugador de arriba (rival), fila 1 = el de abajo (tú).
    public void Actualizar(Marcador m, string nombreArriba, string nombreAbajo, float ultimoSaque, string quienSaco)
    {
        if (raiz == null) return;
        string[] nombres = { nombreArriba.ToUpper(), nombreAbajo.ToUpper() };
        for (int fila = 0; fila < 2; fila++)
        {
            Poner(nombre[fila], nombres[fila]);
            Poner(juegos[fila], m.juegos[fila].ToString());
            Poner(puntos[fila], m.ganador >= 0 ? "" : Tanteo(m.puntos[fila], m.puntos[1 - fila]));
            Poner(saca[fila], m.ganador < 0 && m.sacador == fila ? "●" : "");
        }

        string abajo;
        if (Time.time - tAviso < 2.5f) abajo = aviso;
        else if (m.ganador >= 0) abajo = "¡GANA " + nombres[m.ganador] + "!";
        else if (ultimoSaque > 0f) abajo = "ÚLTIMO SAQUE  " + quienSaco.ToUpper() + ":  " + ultimoSaque.ToString("0") + " km/h";
        else abajo = "";
        Poner(pie, abajo);
        // los avisos parpadean un poco, como en las pantallas de los estadios
        pie.color = Time.time - tAviso < 2.5f
            ? Color.Lerp(Color.white, new Color(1f, 0.82f, 0.2f), Mathf.PingPong(Time.time * 4f, 1f))
            : new Color(0.55f, 0.85f, 1f);
    }

    /// Tanteo de un jugador dentro del juego, como en la tele: 0, 15, 30, 40 y AD.
    static string Tanteo(int mios, int suyos)
    {
        if (mios >= 3 && suyos >= 3) return mios > suyos ? "AD" : "40";
        string[] t = { "0", "15", "30", "40" };
        return t[Mathf.Min(mios, 3)];
    }

    public void Destruir()
    {
        if (raiz != null) Object.Destroy(raiz);
    }
}
