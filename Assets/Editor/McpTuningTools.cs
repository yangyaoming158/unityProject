#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.UI;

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

    // ------------------------- Mini Health Bar -----------------------------

    /// <summary>
    /// 在选中的实体根物体下，程序化搭建一条世界空间小血条（uGUI Slider）：
    /// Background 用 bar_background，Fill 用 health_bar，由 Entity_Health 通过
    /// GetComponentInChildren&lt;Slider&gt;() 自动接管驱动。可重复调用（会先删旧的）。
    /// 尺寸/位置默认值用于桥内截图后再微调。
    /// </summary>
    [MenuItem("Tools/MCP Tuning/Build Mini Health Bar (selected)")]
    public static void BuildMiniHealthBarSelected()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null)
        {
            Debug.LogError("[MCP] 请先在 Hierarchy 选中实体根物体（Player / Enemy_Skeleton）。");
            return;
        }
        BuildBarUnder(root);
        Transform bar = root.transform.Find("HealthBar");
        if (bar != null) Selection.activeGameObject = bar.gameObject;
    }

    /// <summary>为场景里所有带 Entity_Health 的实体批量创建/重建小血条（不依赖当前选中，避免桥选择竞态）。</summary>
    [MenuItem("Tools/MCP Tuning/Build Mini Health Bars (all entities)")]
    public static void BuildMiniHealthBarsAll()
    {
        var healths = Object.FindObjectsByType<Entity_Health>(FindObjectsSortMode.None);
        if (healths.Length == 0)
        {
            Debug.LogError("[MCP] 场景中没有 Entity_Health 实体。");
            return;
        }
        foreach (var h in healths)
            BuildBarUnder(h.gameObject);
        Debug.Log($"[MCP] 已为 {healths.Length} 个实体创建/重建 Mini Health Bar。");
    }

    private static void BuildBarUnder(GameObject root)
    {
        Sprite bgSprite = FindSprite("bar_background");
        Sprite fillSprite = FindSprite("health_bar");

        // 移除已存在的同名血条，便于重复重建
        Transform old = root.transform.Find("HealthBar");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        // 世界空间 Canvas（挂保持正向的 UI_MiniHealthBar）
        var canvasGo = new GameObject("HealthBar", typeof(Canvas), typeof(UI_MiniHealthBar));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Build Mini Health Bar");
        canvasGo.transform.SetParent(root.transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 20;
        var canvasRt = canvasGo.GetComponent<RectTransform>();
        canvasRt.sizeDelta = new Vector2(150f, 20f);
        canvasRt.localScale = Vector3.one * 0.01f;
        canvasRt.localPosition = new Vector3(0f, 1.0f, 0f);

        // Slider（不可交互、无手柄、左到右填充）
        var sliderGo = new GameObject("Slider", typeof(Slider));
        sliderGo.transform.SetParent(canvasGo.transform, false);
        StretchFull(sliderGo.GetComponent<RectTransform>());
        var slider = sliderGo.GetComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.interactable = false;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 1f;

        // Background
        var bgGo = new GameObject("Background", typeof(Image));
        bgGo.transform.SetParent(sliderGo.transform, false);
        StretchFull(bgGo.GetComponent<RectTransform>());
        var bgImage = bgGo.GetComponent<Image>();
        bgImage.sprite = bgSprite;
        if (bgSprite != null) bgImage.type = Image.Type.Sliced;

        // Fill Area -> Fill（Slider 会按 value 改写 Fill 的锚点实现填充）
        var fillAreaGo = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaGo.transform.SetParent(sliderGo.transform, false);
        StretchFull(fillAreaGo.GetComponent<RectTransform>());

        var fillGo = new GameObject("Fill", typeof(Image));
        fillGo.transform.SetParent(fillAreaGo.transform, false);
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        var fillImage = fillGo.GetComponent<Image>();
        fillImage.sprite = fillSprite;
        if (fillSprite != null) fillImage.type = Image.Type.Sliced;
        fillImage.color = new Color(0.85f, 0.15f, 0.15f, 1f);

        slider.fillRect = fillRt;
        slider.targetGraphic = fillImage;

        EditorUtility.SetDirty(root);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log($"[MCP] 已在 '{root.name}' 下创建 Mini Health Bar。bg={(bgSprite != null)} fill={(fillSprite != null)}");
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>按资产名查找其中的 Sprite 子资源（先精确匹配名字，再回退到第一个 Sprite）。</summary>
    private static Sprite FindSprite(string assetName)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Sprite " + assetName))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                if (obj is Sprite s && s.name == assetName) return s;
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Sprite " + assetName))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                if (obj is Sprite s) return s;
        }
        Debug.LogWarning($"[MCP] 未找到 Sprite '{assetName}'，对应图像将留空。");
        return null;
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
