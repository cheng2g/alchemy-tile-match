using UnityEditor;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Thiết lập import cho nhạc nền trong Assets/Resources/Audio/BGM: nén Vorbis và giữ nén trong bộ nhớ
    /// (mặc định "Decompress On Load" giải nén cả bài ra RAM, tốn bộ nhớ trên điện thoại).
    /// </summary>
    public sealed class AudioImportSettings : AssetPostprocessor
    {
        private const string BgmFolder = "Assets/Resources/Audio/BGM/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(BgmFolder)) return;
            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
        }
    }
}
