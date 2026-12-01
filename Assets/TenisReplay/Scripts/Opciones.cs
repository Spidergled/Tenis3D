using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Opciones del juego, guardadas con PlayerPrefs (se recuerdan entre partidas).
/// Se cambian desde el menú (Esc) y se aplican al momento.
/// </summary>
public static class Opciones
{
    const string P = "tenis_opcion_";

    public static int Volumen          // 0..10
    {
        get { return PlayerPrefs.GetInt(P + "volumen", 8); }
        set { PlayerPrefs.SetInt(P + "volumen", Mathf.Clamp(value, 0, 10)); Aplicar(); }
    }
    public static bool Postprocesado { get { return Leer("post", true); } set { Escribir("post", value); } }
    public static bool Sombras { get { return Leer("sombras", true); } set { Escribir("sombras", value); } }
    public static bool MostrarFps { get { return Leer("fps", true); } set { Escribir("fps", value); } }
    public static bool AyudaBote { get { return Leer("ayuda", true); } set { Escribir("ayuda", value); } }
    public static bool OjoDeHalcon { get { return Leer("halcon", true); } set { Escribir("halcon", value); } }
    /// Jugar de noche, con los focos de las pistas encendidos (Graficos.AplicarHora).
    public static bool Noche { get { return Leer("noche", false); } set { Escribir("noche", value); } }

    static bool Leer(string k, bool def) { return PlayerPrefs.GetInt(P + k, def ? 1 : 0) == 1; }
    static void Escribir(string k, bool v) { PlayerPrefs.SetInt(P + k, v ? 1 : 0); PlayerPrefs.Save(); Aplicar(); }

    /// Aplica las opciones a la cámara principal y al audio.
    public static void Aplicar()
    {
        AudioListener.volume = Volumen / 10f;
        if (Noche != Graficos.EsDeNoche) Graficos.AplicarHora(Noche);
        var cam = Camera.main;
        if (cam == null) return;
        var datos = cam.GetUniversalAdditionalCameraData();
        if (datos == null) return;
        datos.renderPostProcessing = Postprocesado;
        datos.renderShadows = Sombras;
    }

    /// Dibuja el panel de opciones (lo usa el menú de TenisJuego).
    public static void Panel(float x, float y)
    {
        Interfaz.Panel(Interfaz.R(x, y, 420, 530), 0.8f);
        Interfaz.Texto(Interfaz.R(x, y + 15, 420, 50), "Opciones", 34, TextAnchor.MiddleCenter, FontStyle.Bold);
        float f = y + 80;
        Interfaz.Texto(Interfaz.R(x + 30, f, 200, 44), "Volumen", 24);
        if (Interfaz.Boton(Interfaz.R(x + 220, f, 50, 44), "-", 26)) Volumen--;
        Interfaz.Texto(Interfaz.R(x + 270, f, 80, 44), (Volumen * 10) + "%", 24, TextAnchor.MiddleCenter);
        if (Interfaz.Boton(Interfaz.R(x + 350, f, 50, 44), "+", 26)) Volumen++;
        f += 60; if (Interruptor(x, f, "Postprocesado", Postprocesado)) Postprocesado = !Postprocesado;
        f += 60; if (Interruptor(x, f, "Sombras", Sombras)) Sombras = !Sombras;
        f += 60; if (Interruptor(x, f, "Contador de FPS", MostrarFps)) MostrarFps = !MostrarFps;
        f += 60; if (Interruptor(x, f, "Ayuda del bote", AyudaBote)) AyudaBote = !AyudaBote;
        f += 60; if (Interruptor(x, f, "Ojo de halcón", OjoDeHalcon)) OjoDeHalcon = !OjoDeHalcon;
        f += 60; if (Interruptor(x, f, "Modo noche", Noche)) Noche = !Noche;
    }

    static bool Interruptor(float x, float y, string nombre, bool valor)
    {
        Interfaz.Texto(Interfaz.R(x + 30, y, 260, 44), nombre, 24);
        return Interfaz.Boton(Interfaz.R(x + 280, y, 120, 44), valor ? "<color=#6dff7a>SÍ</color>" : "<color=#ff8070>NO</color>", 22);
    }
}
