using UnityEditor;
using UnityEngine;

public class AudioImportRules : AssetPostprocessor {
    private void OnPreprocessAudio() {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/Audio/")) return;
        var importer = (AudioImporter)assetImporter;
        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool music = file.StartsWith("music_") || file.StartsWith("amb_") || file.StartsWith("sting_");

        AudioImporterSampleSettings s = importer.defaultSampleSettings;
        if (music) {
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.75f;
            importer.loadInBackground = false;
            importer.forceToMono = false;
        } else {
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.ADPCM;
            importer.forceToMono = false;
        }
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        s.preloadAudioData = true;
        importer.defaultSampleSettings = s;
    }
}
