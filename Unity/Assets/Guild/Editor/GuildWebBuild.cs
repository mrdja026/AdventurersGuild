using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class GuildWebBuild
{
    public static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new InvalidOperationException("Select WebGL with -buildTarget WebGL.");
        var compression = PlayerSettings.WebGL.compressionFormat;
        try
        {
            // Package the generated files separately for hosts without custom headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/Scenes/GuildWeek.unity" },
                locationPathName = "Logs/WebPlaytest/Guild",
                target = BuildTarget.WebGL
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(report.summary.result.ToString());
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = compression;
        }
    }
}
