using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MyFirst3D.WordSentenceClickPrototype.Editor
{
    internal sealed class RouteVideoBuildProcessor : IPostprocessBuildWithReport
    {
        private const string SourceDirectory = "Assets/video";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows &&
                report.summary.platform != BuildTarget.StandaloneWindows64 &&
                report.summary.platform != BuildTarget.WebGL)
            {
                return;
            }

            if (!Directory.Exists(SourceDirectory))
            {
                throw new BuildFailedException($"빌드 영상 폴더를 찾을 수 없습니다: {SourceDirectory}");
            }

            var videoFiles = Directory.GetFiles(SourceDirectory, "*.mp4");
            Debug.Assert(videoFiles.Length > 0, $"{SourceDirectory}: 빌드할 영상이 없습니다.");

            var playerDataDirectory =
                Path.GetFileNameWithoutExtension(report.summary.outputPath) + "_Data";
            var destinationDirectory = report.summary.platform == BuildTarget.WebGL
                ? Path.Combine(report.summary.outputPath, "StreamingAssets", "video")
                : Path.Combine(
                    Path.GetDirectoryName(report.summary.outputPath) ?? string.Empty,
                    playerDataDirectory,
                    "video");
            Directory.CreateDirectory(destinationDirectory);

            for (var i = 0; i < videoFiles.Length; i++)
            {
                File.Copy(
                    videoFiles[i],
                    Path.Combine(destinationDirectory, Path.GetFileName(videoFiles[i])),
                    true);
            }

            Debug.Log($"빌드 영상 {videoFiles.Length}개를 복사했습니다: {destinationDirectory}");
        }
    }
}
