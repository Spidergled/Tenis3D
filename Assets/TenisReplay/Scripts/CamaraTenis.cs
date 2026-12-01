using UnityEngine;

/// <summary>
/// Cámaras del juego. En los partidos se cambia con la tecla C y
/// la cámara se desplaza suavemente hasta la nueva posición. 'centro' es el centro de la pista
/// donde se juega (en el polideportivo hay tres pistas en sitios distintos).
///
/// La de televisión (TV) es la que hay que usar para grabar el vídeo que luego se analiza
/// con OpenCV: está detrás del fondo cercano y en alto, como en las retransmisiones.
/// Con 'fija = true' (modo grabación) no se mueve nada, para que el fondo del vídeo sea estático.
///
/// El modo Paseo es una cámara en tercera persona que sigue al jugador por el polideportivo.
/// </summary>
public class CamaraTenis : MonoBehaviour
{
    public enum Modo { Television, Cenital, DetrasCerca, DetrasFondo, Juez, Libre, Paseo }

    public static readonly string[] Nombres =
        { "TV", "Cenital", "Detrás (cerca)", "Detrás (fondo)", "Juez de silla", "Libre" };

    // Con esta posición, en las pruebas, OpenCV midió al jugador cercano con ~14 cm de error
    // y al del fondo con ~54 cm, sin que ninguno se saliera de la imagen.
    public static float TvAltura = 11f, TvDistancia = 14f, TvCampoVision = 45f;

    public Modo modo = Modo.Television;
    public bool fija;                         // modo grabación: TV, sin movimientos
    public Vector3 centro;                    // centro de la pista actual
    public Transform jugadorFondo, jugadorCerca, objetivoPaseo;

    public float giro = 25f, inclinacion = 35f, distancia = 30f;   // cámara libre (gira alrededor de 'centro')
    public float giroPaseo, distanciaPaseo = 5.5f;                 // cámara de paseo
    // Cámaras "detrás del jugador" (en pantalla dividida se alejan y suben para ver la pista)
    public float alturaDetras = 2.6f, distanciaDetras = 5f, campoDetras = 50f;
    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;
        Colocar(true);
    }

    public void Siguiente(params Modo[] opciones)
    {
        int i = System.Array.IndexOf(opciones, modo);
        modo = opciones[(i + 1) % opciones.Length];
    }

    void LateUpdate()
    {
        if (fija) modo = Modo.Television;
        if (modo == Modo.Libre || modo == Modo.Paseo)
        {
            if (Entrada.BotonDerecho())
            {
                Vector2 d = Entrada.MovimientoRaton();
                if (modo == Modo.Libre) { giro += d.x * 3f; inclinacion = Mathf.Clamp(inclinacion - d.y * 3f, 5f, 85f); }
                else giroPaseo += d.x * 3f;
            }
            if (modo == Modo.Libre) distancia = Mathf.Clamp(distancia - Entrada.Rueda() * 2f, 3f, 90f);
            else distanciaPaseo = Mathf.Clamp(distanciaPaseo - Entrada.Rueda() * 0.8f, 2.5f, 14f);
        }
        Colocar(fija);
    }

    /// Coloca la cámara en su sitio al momento, sin el desplazamiento suave.
    public void Saltar() { Colocar(true); }

    /// Hacia dónde mira la cámara de paseo en el suelo (para moverse "hacia delante").
    public Vector3 Adelante { get { return Quaternion.Euler(0f, giroPaseo, 0f) * Vector3.forward; } }

    void Colocar(bool inmediato)
    {
        Vector3 pos; Quaternion rot;
        float fov = 50f;
        float L = PistaTenis.LARGO, W = PistaTenis.ANCHO;
        switch (modo)
        {
            case Modo.Cenital:
                pos = centro + new Vector3(0f, 33f, 0f);
                rot = Quaternion.Euler(90f, 0f, 0f);
                break;
            case Modo.DetrasCerca:
                pos = Seguir(jugadorCerca, new Vector3(0f, alturaDetras, -distanciaDetras), new Vector3(0f, 1f, 9f), out rot);
                fov = campoDetras;
                break;
            case Modo.DetrasFondo:
                pos = Seguir(jugadorFondo, new Vector3(0f, alturaDetras, distanciaDetras), new Vector3(0f, 1f, -9f), out rot);
                fov = campoDetras;
                break;
            case Modo.Juez:
                pos = centro + new Vector3(PistaTenis.X_SILLA - 0.55f, 2.95f, 0f);    // los ojos del juez
                rot = Quaternion.LookRotation(new Vector3(-1f, -0.12f, 0f));
                break;
            case Modo.Libre:
                rot = Quaternion.Euler(inclinacion, giro, 0f);
                pos = centro + rot * new Vector3(0f, 0f, -distancia);
                break;
            case Modo.Paseo:
                Vector3 obj = (objetivoPaseo != null ? objetivoPaseo.position : centro) + new Vector3(0f, 1.5f, 0f);
                rot = Quaternion.Euler(16f, giroPaseo, 0f);
                pos = obj + rot * new Vector3(0f, 0f, -distanciaPaseo) + new Vector3(0f, 0.6f, 0f);
                fov = 60f;
                break;
            default: // Televisión
                pos = centro + new Vector3(0f, TvAltura, -(L / 2f + TvDistancia));
                rot = Quaternion.LookRotation(centro + new Vector3(0f, 0f, 1f) - pos);
                fov = TvCampoVision;
                break;
        }

        if (inmediato)
        {
            transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
        }
        else
        {
            float k = 1f - Mathf.Exp((modo == Modo.Paseo ? -12f : -6f) * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, pos, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, k);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, k);
        }
    }

    Vector3 Seguir(Transform objetivo, Vector3 desplazamiento, Vector3 mirarA, out Quaternion rot)
    {
        Vector3 c = objetivo != null ? objetivo.position : centro;
        c.y = 0f;
        c.x = Mathf.Lerp(centro.x, c.x, 0.7f);      // sigue al jugador sin perder de vista la pista
        Vector3 pos = c + desplazamiento;
        rot = Quaternion.LookRotation(c + mirarA - pos);
        return pos;
    }
}
