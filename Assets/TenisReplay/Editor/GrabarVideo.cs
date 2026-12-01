using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

/// <summary>
/// Graba con el Recorder de Unity el vídeo que genera GeneradorVideo.cs (menú →
/// «Generar vídeo para OpenCV») a partir de una partida grabada con la tecla R:
///     Grabaciones/verdad_20261130_170000.csv    ← posiciones exactas (tecla R jugando)
///     Grabaciones/partida_20261130_170000.mp4   ← este vídeo, lo que analiza main.py
///
/// MP4 a 1280×720 y 30 fps constantes (OpenCV trabaja a 960 px de ancho, más no hace falta).
/// Se graba lo que ve la cámara principal, no la pantalla: así no sale ningún texto encima.
/// </summary>
[InitializeOnLoad]
static class GrabarVideo
{
    static RecorderController controlador;

    static GrabarVideo()
    {
        GeneradorVideo.AlEmpezar += Empezar;
        GeneradorVideo.AlTerminar += Parar;
        EditorApplication.playModeStateChanged += cambio =>
        {
            if (cambio == PlayModeStateChange.ExitingPlayMode) Parar();
        };
    }

    static void Empezar(string rutaSinExtension)
    {
        Parar();
        var ajustes = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var video = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        video.name = "Partida para OpenCV";
        video.Enabled = true;
        video.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
        };
        video.ImageInputSettings = new CameraInputSettings
        {
            Source = ImageSource.MainCamera,
            OutputWidth = 1280,
            OutputHeight = 720,
            CaptureUI = false,
        };
        video.AudioInputSettings.PreserveAudio = false;
        video.OutputFile = rutaSinExtension.Replace('\\', '/');

        ajustes.AddRecorderSettings(video);
        ajustes.SetRecordModeToManual();
        ajustes.FrameRatePlayback = FrameRatePlayback.Constant;
        ajustes.FrameRate = GeneradorVideo.FPS;
        ajustes.CapFrameRate = false;          // sin nadie jugando, que vaya todo lo rápido que pueda

        controlador = new RecorderController(ajustes);
        controlador.PrepareRecording();
        if (controlador.StartRecording())
            Debug.Log("[Tenis] Generando vídeo en " + rutaSinExtension + ".mp4");
        else
            Debug.LogWarning("[Tenis] El Recorder no ha podido empezar a grabar el vídeo.");
    }

    static void Parar()
    {
        if (controlador == null) return;
        if (controlador.IsRecording())
        {
            controlador.StopRecording();
            Debug.Log("[Tenis] Vídeo guardado.");
        }
        controlador = null;
    }
}
