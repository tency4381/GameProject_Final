using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ParryBuild
{
    [MenuItem("패링/Windows 프로토타입 빌드")]
    public static void Windows()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string path = Path.Combine(root, "Builds", "Windows", "ParryHero.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Windows 빌드 실패: " + report.summary.result);
        Debug.Log("Windows 빌드 완료: " + path);
    }
}
