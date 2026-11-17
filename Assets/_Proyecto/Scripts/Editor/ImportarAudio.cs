using UnityEditor;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Ajustes de importación automáticos para el pack de audio (Assets/_Proyecto/Audio/Resources/Audio):
    /// música y ambientes en streaming comprimido (poca memoria); efectos cortos descomprimidos al cargar
    /// (sin retraso al sonar). Se aplica solo al importar; para reaplicar: clic derecho → Reimport.
    /// </summary>
    public class ImportarAudio : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            string ruta = assetPath.Replace('\\', '/');
            if (!ruta.Contains("/_Proyecto/Audio/Resources/Audio/")) return;
            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;
            if (ruta.Contains("/Musica/") || ruta.Contains("/Ambiente/"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                imp.loadInBackground = true;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                imp.forceToMono = true;
            }
            s.preloadAudioData = !ruta.Contains("/Musica/");
            imp.defaultSampleSettings = s;
        }
    }
}
