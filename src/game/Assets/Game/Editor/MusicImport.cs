using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>Music is read from the disk while it plays (almost no memory) and packed as Vorbis. Files: Resources/Audio/music_*, made by tools/get-music.py.</summary>
    public sealed class MusicImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/music_")) return; var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.4f; s.preloadAudioData = false; a.defaultSampleSettings = s; a.forceToMono = false; a.loadInBackground = true;
        }
    }
}
