using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Se ejecuta solo al abrir el proyecto en el editor: si todavía no hay un pipeline URP
/// asignado, crea uno (Assets/TenisReplay/Graficos) con antialiasing, HDR y sombras suaves,
/// lo activa y reimporta los personajes para que sus materiales pasen a URP/Lit.
///
/// También está en el menú: Tenis > Configurar gráficos (URP).
/// </summary>
[InitializeOnLoad]
static class ConfigurarGraficos
{
    const string CARPETA = "Assets/TenisReplay/Graficos";

    static ConfigurarGraficos()
    {
        // Solo si todavía no existe el asset (mirando el disco: al entrar en Play la base de
        // datos de assets puede no estar lista y parecería que no hay nada configurado)
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(CARPETA + "/URP.asset")) Configurar();
            else Reparar();
        };
    }

    [MenuItem("Tenis/Configurar gráficos (URP)")]
    static void Configurar()
    {
        if (!AssetDatabase.IsValidFolder(CARPETA)) AssetDatabase.CreateFolder("Assets/TenisReplay", "Graficos");

        string rutaAsset = CARPETA + "/URP.asset", rutaDatos = CARPETA + "/Renderer.asset";
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rutaAsset);
        bool nuevo = asset == null;
        if (nuevo)
        {
            var datos = ScriptableObject.CreateInstance<UniversalRendererData>();
            datos.postProcessData = DatosPostprocesado();
            datos.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.ForwardPlus;    // sin límite de luces por objeto (focos de noche)
            AssetDatabase.CreateAsset(datos, rutaDatos);
            asset = UniversalRenderPipelineAsset.Create(datos);
            AssetDatabase.CreateAsset(asset, rutaAsset);
        }

        asset.supportsHDR = true;
        asset.msaaSampleCount = 4;
        asset.renderScale = 1f;
        asset.shadowDistance = 70f;
        asset.shadowCascadeCount = 2;

        // Opciones que no tienen propiedad pública: se cambian en el asset serializado
        var so = new SerializedObject(asset);
        Poner(so, "m_SoftShadowsSupported", true);
        Poner(so, "m_MainLightShadowmapResolution", 2048);
        Poner(so, "m_SupportsTerrainHoles", false);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);

        GraphicsSettings.defaultRenderPipeline = asset;
        int nivel = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
        }
        QualitySettings.SetQualityLevel(nivel, false);
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        AssetDatabase.SaveAssets();

        // Los materiales de los FBX se crean al importar: se reimportan para que sean de URP
        // (solo la primera vez: tarda un par de minutos)
        string personajes = "Assets/TenisReplay/Resources";
        if (nuevo && Directory.Exists(personajes))
            AssetDatabase.ImportAsset(personajes, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        Debug.Log("[Tenis] Gráficos configurados: URP con antialiasing, HDR y sombras suaves.");
    }

    /// Los shaders del postprocesado (bloom, tonemapping...) vienen en un asset del paquete URP.
    /// Al crear el renderer por código no se rellena solo, así que se busca aquí.
    static PostProcessData DatosPostprocesado()
    {
        var d = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        if (d == null)
            foreach (var guid in AssetDatabase.FindAssets("t:PostProcessData"))
            {
                d = AssetDatabase.LoadAssetAtPath<PostProcessData>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null) break;
            }
        if (d == null) Debug.LogWarning("[Tenis] No encuentro PostProcessData de URP: no habrá postprocesado.");
        return d;
    }

    /// Si el proyecto ya está configurado, solo comprueba que no falte nada (sin reimportar).
    static void Reparar()
    {
        var datos = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(CARPETA + "/Renderer.asset");
        if (datos != null && datos.postProcessData == null)
        {
            datos.postProcessData = DatosPostprocesado();
            EditorUtility.SetDirty(datos);
            AssetDatabase.SaveAssets();
        }
        // Modo noche: 16 focos + farolas. En Forward cada objeto solo recibe 4 luces extra
        // (se verían pistas a oscuras); Forward+ no tiene ese límite.
        if (datos != null && datos.renderingMode != UnityEngine.Rendering.Universal.RenderingMode.ForwardPlus)
        {
            datos.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(datos);
            AssetDatabase.SaveAssets();
        }
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(CARPETA + "/URP.asset");
        if (asset != null && GraphicsSettings.defaultRenderPipeline != asset) GraphicsSettings.defaultRenderPipeline = asset;
    }

    static void Poner(SerializedObject so, string nombre, bool valor)
    {
        var p = so.FindProperty(nombre);
        if (p != null) p.boolValue = valor;
    }

    static void Poner(SerializedObject so, string nombre, int valor)
    {
        var p = so.FindProperty(nombre);
        if (p != null) p.intValue = valor;
    }
}
