using System.IO;
using UnityEditor;
using UnityEngine;

/// Herramienta del editor: F9 (o menú Tenis → Captura de pantalla) guarda lo que se ve en la
/// vista Game como PNG en la carpeta Capturas/ del proyecto (para la presentación y la memoria).
static class Capturas
{
    [MenuItem("Tenis/Captura de pantalla _F9")]
    static void Capturar()
    {
        string carpeta = Path.Combine(Directory.GetCurrentDirectory(), "Capturas");
        Directory.CreateDirectory(carpeta);
        string ruta = Path.Combine(carpeta, "captura_" + System.DateTime.Now.ToString("HHmmss_fff") + ".png");
        ScreenCapture.CaptureScreenshot(ruta);
        Debug.Log("[Tenis] Captura guardada en " + ruta);
    }
}
