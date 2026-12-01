using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Guarda la posición EXACTA de los jugadores y la pelota en cada fotograma (verdad.csv),
/// con el mismo formato que el posiciones.csv del programa de OpenCV. Luego, comparar.py
/// compara los dos ficheros para medir cuánto se equivoca el sistema de visión.
///
/// Columnas: fotograma, segundo, fondo_x_m, fondo_y_m, cerca_x_m, cerca_y_m, pelota_u, pelota_v,
///           pelota_x_m, pelota_y_m, pelota_h_m, golpe_fondo, golpe_cerca
///   - posiciones en metros con el sistema de la pista (x a lo ancho, y desde el fondo lejano)
///   - pelota_u / pelota_v: posición de la pelota en la pantalla, de 0 a 1 (0,0 = arriba izquierda)
///   - pelota_x/y/h_m: la pelota en 3D (h = altura) y golpe_*: animación de golpe que empieza en
///     ese fotograma (0 nada, 1 derecha, 2 revés, 3 saque). Sirven para que GeneradorVideo.cs
///     vuelva a "rodar" el partido desde la cámara de TV y saque el vídeo para OpenCV.
///
/// Mientras se juega solo se apuntan números (no cuesta nada): el vídeo se genera después,
/// así el juego no va a tirones.
/// </summary>
public class Registro
{
    readonly StringBuilder texto = new StringBuilder();
    int fotogramas;
    float inicio;
    string sello;                         // fecha y hora: el vídeo y el CSV comparten nombre

    /// Carpeta "Grabaciones" (junto a Assets en el editor, o junto al ejecutable).
    public static string Carpeta { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Grabaciones")); } }

    public bool Activo { get; private set; }
    public float Segundos { get { return Activo ? Time.time - inicio : 0f; } }

    public void Iniciar()
    {
        texto.Clear();
        texto.Append("fotograma,segundo,fondo_x_m,fondo_y_m,cerca_x_m,cerca_y_m,pelota_u,pelota_v,pelota_x_m,pelota_y_m,pelota_h_m,golpe_fondo,golpe_cerca\n");
        fotogramas = 0;
        inicio = Time.time;
        Activo = true;
        sello = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
    }

    /// fondo y cerca: posiciones de los jugadores respecto al centro de la pista; origen: ese
    /// centro en el mundo; golpeFondo/golpeCerca: animación de golpe que empieza ahora (0 = ninguna).
    public void Anotar(Vector3 fondo, Vector3 cerca, Pelota pelota, Camera cam, Vector3 origen, int golpeFondo, int golpeCerca)
    {
        if (!Activo) return;
        var ci = CultureInfo.InvariantCulture;
        texto.Append(fotogramas++).Append(',').Append((Time.time - inicio).ToString("0.0000", ci));
        foreach (var p in new[] { fondo, cerca })
        {
            texto.Append(',').Append((p.x + PistaTenis.ANCHO / 2f).ToString("0.0000", ci));
            texto.Append(',').Append((PistaTenis.LARGO / 2f - p.z).ToString("0.0000", ci));
        }
        if (pelota != null && pelota.gameObject.activeInHierarchy && cam != null)
        {
            Vector3 v = cam.WorldToViewportPoint(pelota.Posicion);
            if (v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f)
                texto.Append(',').Append(v.x.ToString("0.00000", ci)).Append(',').Append((1f - v.y).ToString("0.00000", ci));
            else texto.Append(",,");
        }
        else texto.Append(",,");
        if (pelota != null && pelota.gameObject.activeInHierarchy)
        {
            Vector3 b = pelota.Posicion - origen;
            texto.Append(',').Append((b.x + PistaTenis.ANCHO / 2f).ToString("0.0000", ci));
            texto.Append(',').Append((PistaTenis.LARGO / 2f - b.z).ToString("0.0000", ci));
            texto.Append(',').Append(b.y.ToString("0.0000", ci));
        }
        else texto.Append(",,,");
        texto.Append(',').Append(golpeFondo).Append(',').Append(golpeCerca);
        texto.Append('\n');
    }

    /// Escribe el fichero en la carpeta "Grabaciones" (junto a Assets en el editor,
    /// o junto al ejecutable) y devuelve su ruta.
    /// 'escena' (JSON): superficie y aspecto del rival, para poder volver a rodar el partido.
    public string Guardar(string escena = null)
    {
        Activo = false;
        string carpeta = Carpeta;
        Directory.CreateDirectory(carpeta);
        string ruta = Path.Combine(carpeta, "verdad_" + sello + ".csv");
        File.WriteAllText(ruta, texto.ToString());
        if (escena != null) File.WriteAllText(Path.Combine(carpeta, "escena_" + sello + ".json"), escena);
        Debug.Log("[Tenis] Posiciones reales guardadas en " + ruta + " (" + fotogramas + " fotogramas)");
        return ruta;
    }
}
