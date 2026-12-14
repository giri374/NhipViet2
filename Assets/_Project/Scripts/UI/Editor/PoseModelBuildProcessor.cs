using System.IO;
using UnityEditor.Build;
using UnityEngine;

namespace NhipViet.UI
{
    public sealed class PoseModelBuildProcessor : BuildPlayerProcessor
    {
        private const string ModelPath = "Packages/com.github.homuler.mediapipe/PackageResources/MediaPipe/pose_landmarker_full.bytes";

        public override void PrepareForBuild(BuildPlayerContext context)
        {
            string modelFile = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ModelPath));
            if (!File.Exists(modelFile))
                throw new BuildFailedException($"Cannot find the MediaPipe pose model at {modelFile}.");

            context.AddAdditionalPathToStreamingAssets(modelFile, Path.GetFileName(modelFile));
        }
    }
}
