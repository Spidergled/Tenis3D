using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Fotos de tus victorias para la sala de trofeos (Sala.cs).
/// Al ganar un partido se renderiza la cámara de televisión en una textura (sin la interfaz),
/// se guarda como JPG en Application.persistentDataPath/fotos junto con un .txt con el pie
/// de foto ("Victoria contra Djokovic · 2-1 · ..."), y la sala carga las últimas.
/// </summary>
public static class Fotos
{
    const int ANCHO = 640, ALTO = 360, MAXIMO = 12;

    static string Carpeta { get { return Path.Combine(Application.persistentDataPath, "fotos"); } }

    public struct Foto { public Texture2D imagen; public string pie; }

    /// Hace la foto con esa cámara y la guarda con su pie.
    public static void Hacer(Camera cam, string pie)
    {
        if (cam == null) return;
        try
        {
            var rt = RenderTexture.GetTemporary(ANCHO, ALTO, 24);
            var destinoAntes = cam.targetTexture;
            var rectAntes = cam.rect;
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = destinoAntes;
            cam.rect = rectAntes;

            var activaAntes = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(ANCHO, ALTO, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ANCHO, ALTO), 0, 0);
            tex.Apply();
            RenderTexture.active = activaAntes;
            RenderTexture.ReleaseTemporary(rt);

            Directory.CreateDirectory(Carpeta);
            string sello = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            File.WriteAllBytes(Path.Combine(Carpeta, sello + ".jpg"), tex.EncodeToJPG(85));
            File.WriteAllText(Path.Combine(Carpeta, sello + ".txt"), pie);
            Object.Destroy(tex);
            Limpiar();
        }
        catch (System.Exception e) { Debug.LogWarning("No se pudo guardar la foto: " + e.Message); }
    }

    /// Las últimas fotos, de la más nueva a la más antigua.
    public static List<Foto> Ultimas(int cuantas)
    {
        var lista = new List<Foto>();
        if (!Directory.Exists(Carpeta)) return lista;
        var ficheros = Directory.GetFiles(Carpeta, "*.jpg");
        System.Array.Sort(ficheros);
        System.Array.Reverse(ficheros);
        for (int i = 0; i < ficheros.Length && lista.Count < cuantas; i++)
        {
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(File.ReadAllBytes(ficheros[i]))) continue;
            string txt = Path.ChangeExtension(ficheros[i], ".txt");
            lista.Add(new Foto { imagen = tex, pie = File.Exists(txt) ? File.ReadAllText(txt) : "" });
        }
        return lista;
    }

    /// Solo se guardan las últimas MAXIMO fotos.
    static void Limpiar()
    {
        var ficheros = Directory.GetFiles(Carpeta, "*.jpg");
        if (ficheros.Length <= MAXIMO) return;
        System.Array.Sort(ficheros);
        for (int i = 0; i < ficheros.Length - MAXIMO; i++)
        {
            File.Delete(ficheros[i]);
            string txt = Path.ChangeExtension(ficheros[i], ".txt");
            if (File.Exists(txt)) File.Delete(txt);
        }
    }
}
