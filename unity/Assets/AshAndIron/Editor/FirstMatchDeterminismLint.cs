using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class FirstMatchDeterminismLint
{
    [MenuItem("Ash & Iron/Check Simulation Determinism")]
    public static void Run()
    {
        string contents = EditorApplication.applicationContentsPath;
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string sdk = Path.Combine(contents, "DotNetSdk", Application.platform == RuntimePlatform.WindowsEditor ? "dotnet.exe" : "dotnet");
        string core = Path.Combine(contents, "Managed", "UnityEngine", "UnityEngine.CoreModule.dll");
        string tool = Path.Combine(project, "Tools", "DeterminismLint", "DeterminismLint.csproj");
        string source = Path.Combine(Application.dataPath, "AshAndIron", "Simulation");

        var start = new ProcessStartInfo
        {
            FileName = sdk,
            WorkingDirectory = project,
            // Build and run share the project's own bin/obj (gitignored). An ArtifactsPath override made
            // `dotnet run` look for the dll in the default bin path and fail on a fresh checkout.
            Arguments = $"run --project \"{tool}\" -- \"{source}\" \"{core}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.EnvironmentVariables["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false";
        using var process = Process.Start(start);
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException("Simulation determinism lint failed.\n" + output.Result + errors.Result);
        UnityEngine.Debug.Log(output.Result.TrimEnd());
    }
}
