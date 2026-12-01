using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Historial de partidos jugados, guardado en un archivo JSON
/// (Application.persistentDataPath/historial.json). Se ve en el tablero del club.
/// </summary>
public static class Historial
{
    [Serializable]
    public class Partido
    {
        public string fecha;
        public string rival;
        public string superficie;
        public int juegosTu, juegosRival;
        public bool ganado;
        public int golpes, aces, ganadores, errores, faltas, pelotaMasLarga;
        public float velocidadMaxima;          // km/h
        public float metros;
    }

    [Serializable]
    class Archivo { public List<Partido> partidos = new List<Partido>(); }

    const int MAXIMO = 50;
    static Archivo datos;

    public static string Ruta { get { return Path.Combine(Application.persistentDataPath, "historial.json"); } }

    public static List<Partido> Partidos { get { Cargar(); return datos.partidos; } }

    static void Cargar()
    {
        if (datos != null) return;
        datos = new Archivo();
        try
        {
            if (File.Exists(Ruta)) datos = JsonUtility.FromJson<Archivo>(File.ReadAllText(Ruta)) ?? new Archivo();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Tenis] No se pudo leer el historial (" + e.Message + "): se empieza uno nuevo.");
            datos = new Archivo();
        }
    }

    public static void Anadir(Partido p)
    {
        Cargar();
        p.fecha = DateTime.Now.ToString("dd/MM HH:mm");
        datos.partidos.Insert(0, p);
        if (datos.partidos.Count > MAXIMO) datos.partidos.RemoveRange(MAXIMO, datos.partidos.Count - MAXIMO);
        try { File.WriteAllText(Ruta, JsonUtility.ToJson(datos, true)); }
        catch (Exception e) { Debug.LogWarning("[Tenis] No se pudo guardar el historial: " + e.Message); }
    }

    /// Una línea resumida para el tablero: "27/11 21:40  ✔ Tsitsipas (tierra batida) 2-1".
    public static string Linea(Partido p)
    {
        string res = p.ganado ? "<color=#6dff7a>Victoria</color>" : "<color=#ff8070>Derrota</color>";
        return p.fecha + "   " + res + "  vs " + p.rival + " (" + p.superficie + ")  " + p.juegosTu + "-" + p.juegosRival +
               "   · " + p.aces + " aces · " + p.ganadores + " ganadores · máx " + p.velocidadMaxima.ToString("0") + " km/h";
    }
}
