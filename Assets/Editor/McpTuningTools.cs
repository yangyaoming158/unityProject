#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Bridge utilities invoked by Claude through mcp-unity's `execute_menu_item`.
/// They cover the two things mcp-unity cannot do natively:
///   1. "Vision" — capture the game image to a PNG that Claude can Read.
///   2. Structured Animator state-machine dumps (params/states/transitions).
/// All output is written to "<project>/McpCaptures/" (outside Assets, so Unity
/// never imports it) for Claude to Read back.
/// </summary>
public static class McpTuningTools
{
    private const string OutDirName = "McpCaptures";

    private static string OutDir()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutDirName));
        Directory.CreateDirectory(dir);
        return dir;
    }

    // ----------------------------- Screenshots -----------------------------

    /// <summary>Synchronous capture of the main camera; works in Edit and Play mode.</summary>
    [MenuItem("Tools/MCP Tuning/Capture Main Camera")]
    public static void CaptureMainCamera()
    {
        const int width = 960;
        const int height = 540;

        Camera cam = Camera.main;
        if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
        if (cam == null)
        {
            Debug.LogError("[MCP] Capture failed: no Camera found in the active scene.");
            return;
        }

        RenderTexture rt = new RenderTexture(width, height, 24);
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            string path = Path.Combine(OutDir(), "latest_camera.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[MCP] Captured main camera -> {path}");
        }
        finally
        {
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }

    /// <summary>Captures the actual Game View backbuffer. Most reliable in Play mode
    /// (written asynchronously on the next frame).</summary>
    [MenuItem("Tools/MCP Tuning/Capture Game View (Play Mode)")]
    public static void CaptureGameView()
    {
        string path = Path.Combine(OutDir(), "latest_gameview.png");
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log($"[MCP] Requested game-view screenshot (written next frame) -> {path}");
    }

    // --------------------------- Animator dumps ----------------------------

    [MenuItem("Tools/MCP Tuning/Dump Animator (Player)")]
    public static void DumpPlayer() => DumpController("Assets/animations/Player.controller");

    [MenuItem("Tools/MCP Tuning/Dump Animator (Skeleton)")]
    public static void DumpSkeleton() => DumpController("Assets/animations/EnemyAnimations/Skeleton.controller");

    private static void DumpController(string assetPath)
    {
        // NOTE: fully qualified on purpose — this project defines its own global
        // `AnimatorController` MonoBehaviour (Assets/Code/AnimatorController.cs) that
        // would otherwise shadow Unity's editor type and break .parameters/.layers.
        var ac = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(assetPath);
        if (ac == null)
        {
            Debug.LogError($"[MCP] Animator controller not found at {assetPath}");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"AnimatorController: {assetPath}");
        sb.AppendLine($"Parameters ({ac.parameters.Length}):");
        foreach (var p in ac.parameters)
        {
            string def = p.type switch
            {
                AnimatorControllerParameterType.Bool => p.defaultBool.ToString(),
                AnimatorControllerParameterType.Int => p.defaultInt.ToString(),
                AnimatorControllerParameterType.Float => p.defaultFloat.ToString(),
                _ => "-"
            };
            sb.AppendLine($"  - {p.name} : {p.type} (default {def})");
        }

        for (int i = 0; i < ac.layers.Length; i++)
        {
            var layer = ac.layers[i];
            sb.AppendLine($"Layer {i}: {layer.name} (weight {layer.defaultWeight})");
            DumpStateMachine(layer.stateMachine, sb, "  ");
        }

        string outPath = Path.Combine(OutDir(), $"animator_{Path.GetFileNameWithoutExtension(assetPath)}.txt");
        File.WriteAllText(outPath, sb.ToString());
        Debug.Log($"[MCP] Dumped animator '{assetPath}' -> {outPath}\n{sb}");
    }

    private static void DumpStateMachine(AnimatorStateMachine sm, StringBuilder sb, string indent)
    {
        string defName = sm.defaultState != null ? sm.defaultState.name : "<none>";
        sb.AppendLine($"{indent}States ({sm.states.Length}), default = {defName}");
        foreach (var cs in sm.states)
        {
            var st = cs.state;
            string motion = st.motion != null ? st.motion.name : "<none>";
            sb.AppendLine($"{indent}  [{st.name}] speed={st.speed} motion={motion} transitions={st.transitions.Length}");
            foreach (var tr in st.transitions)
                DumpTransition(tr, sb, indent + "    ");
        }
        if (sm.anyStateTransitions.Length > 0)
        {
            sb.AppendLine($"{indent}AnyState transitions ({sm.anyStateTransitions.Length}):");
            foreach (var tr in sm.anyStateTransitions)
                DumpTransition(tr, sb, indent + "  ");
        }
    }

    private static void DumpTransition(AnimatorStateTransition tr, StringBuilder sb, string indent)
    {
        string dest = tr.destinationState != null ? tr.destinationState.name
            : (tr.destinationStateMachine != null ? "(sm)" + tr.destinationStateMachine.name : "<exit>");
        sb.AppendLine($"{indent}-> {dest} | hasExitTime={tr.hasExitTime} exitTime={tr.exitTime:F3} dur={tr.duration:F3} fixedDur={tr.hasFixedDuration}");
        foreach (var c in tr.conditions)
            sb.AppendLine($"{indent}   cond: {c.parameter} {c.mode} {c.threshold}");
    }
}
#endif
