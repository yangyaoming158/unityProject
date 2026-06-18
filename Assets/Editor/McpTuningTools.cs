#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Game.Core;
using Game.UI;
using Game.Skills;
using Game.Interact;
using TMPro;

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

    // ----------------------------- Stats setup -----------------------------
    // §09 A 期：生成默认属性资产、给实体挂 Entity_Stats、并在编辑模式自检派生属性。

    private const string StatsAssetDir = "Assets/Data"; // Phase1：游戏数值 SO 统一收拢于 Assets/Data（与 URP 渲染设置分开）
    private const string PlayerStatsAssetPath = StatsAssetDir + "/DefaultStats_Player.asset";
    private const string SkeletonStatsAssetPath = StatsAssetDir + "/DefaultStats_Skeleton.asset";

    /// <summary>
    /// 仅为【缺失】的 DefaultStatSetupSO 资产写入默认值（§09 A 期初始属性）。
    /// 非破坏式：已存在的资产保留你的手动数值——这才是手动调数值的单一入口，别怕被这个菜单清空。
    /// 想把某个资产重置回默认：删掉它再跑本菜单。
    /// </summary>
    [MenuItem("Tools/MCP Tuning/Build Default Stat Assets")]
    public static void BuildDefaultStatAssets()
    {
        EnsureFolder(StatsAssetDir);
        bool madePlayer = SeedPlayerStatsIfMissing();
        bool madeSkel = SeedSkeletonStatsIfMissing();
        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] DefaultStatSetupSO：玩家 {(madePlayer ? "已新建默认值" : "已存在·保留手动数值")}；骷髅 {(madeSkel ? "已新建默认值" : "已存在·保留手动数值")}。");
    }

    // 玩家：基础攻 15，暴击 10%/175%，无护甲无闪避（自检数值可预期）；元素基线全 0（元素来源 = 拾取 buff）
    private static bool SeedPlayerStatsIfMissing()
    {
        if (AssetDatabase.LoadAssetAtPath<DefaultStatSetupSO>(PlayerStatsAssetPath) != null) return false;
        var player = LoadOrCreate<DefaultStatSetupSO>(PlayerStatsAssetPath);
        player.strength = 0; player.agility = 0; player.intelligence = 0; player.vitality = 0;
        player.damage = 15; player.critChance = 10; player.critPower = 175; player.attackSpeed = 1;
        player.fireDamage = 0; player.iceDamage = 0; player.lightningDamage = 0;
        player.maxHealth = 100; player.healthRegen = 1; player.armor = 0; player.evasion = 0;
        player.fireResistance = 0; player.iceResistance = 0; player.lightningResistance = 0;
        EditorUtility.SetDirty(player);
        return true;
    }

    // 骷髅：攻 10，护甲 20（玩家命中约减 16.7%），闪避 5%（偶尔躲开）
    private static bool SeedSkeletonStatsIfMissing()
    {
        if (AssetDatabase.LoadAssetAtPath<DefaultStatSetupSO>(SkeletonStatsAssetPath) != null) return false;
        var skel = LoadOrCreate<DefaultStatSetupSO>(SkeletonStatsAssetPath);
        skel.strength = 0; skel.agility = 0; skel.intelligence = 0; skel.vitality = 0;
        skel.damage = 10; skel.critChance = 0; skel.critPower = 150; skel.attackSpeed = 1;
        skel.fireDamage = 0; skel.iceDamage = 0; skel.lightningDamage = 0;
        skel.maxHealth = 100; skel.healthRegen = 0; skel.armor = 20; skel.evasion = 5;
        skel.fireResistance = 0; skel.iceResistance = 0; skel.lightningResistance = 0;
        EditorUtility.SetDirty(skel);
        return true;
    }

    /// <summary>给场景里所有带 Entity_Health 的实体挂 Entity_Stats，并指派对应默认属性资产（按 "Player" 标签区分玩家/敌人）。</summary>
    [MenuItem("Tools/MCP Tuning/Attach Entity Stats (all entities)")]
    public static void AttachEntityStatsAll()
    {
        var playerAsset = AssetDatabase.LoadAssetAtPath<DefaultStatSetupSO>(PlayerStatsAssetPath);
        var skelAsset = AssetDatabase.LoadAssetAtPath<DefaultStatSetupSO>(SkeletonStatsAssetPath);
        if (playerAsset == null || skelAsset == null)
        {
            Debug.LogError("[MCP] 缺少默认属性资产，请先运行 'Build Default Stat Assets'。");
            return;
        }

        var healths = Object.FindObjectsByType<Entity_Health>(FindObjectsSortMode.None);
        if (healths.Length == 0)
        {
            Debug.LogError("[MCP] 场景中没有 Entity_Health 实体。");
            return;
        }

        int count = 0;
        foreach (var h in healths)
        {
            var go = h.gameObject;
            var stats = go.GetComponent<Entity_Stats>();
            if (stats == null) stats = go.AddComponent<Entity_Stats>();

            // 异常状态驱动（冰冻/灼烧/感电），无则补挂
            if (go.GetComponent<Entity_StatusHandler>() == null)
                go.AddComponent<Entity_StatusHandler>();

            var asset = go.CompareTag("Player") ? playerAsset : skelAsset;

            // 指派私有序列化字段 defaultStatSetup
            var so = new SerializedObject(stats);
            so.FindProperty("defaultStatSetup").objectReferenceValue = asset;
            so.ApplyModifiedProperties();

            // 编辑期预烘焙基础值到组件（运行时 Awake 会再幂等应用一次）
            asset.ApplyTo(stats);
            EditorUtility.SetDirty(stats);
            count++;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(healths[0].gameObject.scene);
        Debug.Log($"[MCP] 已为 {count} 个实体挂载并配置 Entity_Stats。");
    }

    /// <summary>不进 Play，在编辑模式打印每个 Entity_Stats 的派生属性（验证公式）。</summary>
    [MenuItem("Tools/MCP Tuning/Stat Self-Test")]
    public static void StatSelfTest()
    {
        var all = Object.FindObjectsByType<Entity_Stats>(FindObjectsSortMode.None);
        if (all.Length == 0)
        {
            Debug.LogWarning("[MCP] 场景中没有 Entity_Stats，请先运行 'Attach Entity Stats (all entities)'。");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"[MCP] Stat Self-Test —— {all.Length} 个实体：");
        foreach (var s in all)
        {
            float min = float.MaxValue, max = float.MinValue;
            int crits = 0;
            const int samples = 12;
            for (int i = 0; i < samples; i++)
            {
                float d = s.GetPhysicalDamage(out bool c);
                if (c) crits++;
                if (d < min) min = d;
                if (d > max) max = d;
            }
            sb.AppendLine(
                $"  · {s.name}: MaxHP={s.GetMaxHealth():0.#}  " +
                $"物理[{min:0.#}~{max:0.#}] 暴击{crits}/{samples}  " +
                $"护甲减免={s.GetArmorMitigation() * 100f:0.#}%  闪避={s.GetEvasion() * 100f:0.#}%");
        }

        // B 期：元素抗性公式验证（临时改第一个实体的火抗，算完即还原，纯内存不落盘）
        var probe = all[0];
        float savedFireRes = probe.fireResistance.GetBaseValue();
        probe.fireResistance.SetBaseValue(50f);
        float taken = 100f * (1f - probe.GetResistance(ElementType.Fire));
        probe.fireResistance.SetBaseValue(savedFireRes);
        sb.AppendLine($"  · 元素抗性验证({probe.name})：火抗设 50% → 100 火伤实扣 {taken:0.#}（期望 50）");

        Debug.Log(sb.ToString());
    }

    // 临时演示用：切换玩家普攻附带的元素，便于逐个体验 冰冻/灼烧/感电（§13 装备接管后由武器决定）。
    [MenuItem("Tools/MCP Tuning/Demo Element/Fire (Burn)")]
    public static void SetDemoFire() => SetPlayerDemoElement(ElementType.Fire);

    [MenuItem("Tools/MCP Tuning/Demo Element/Ice (Chill)")]
    public static void SetDemoIce() => SetPlayerDemoElement(ElementType.Ice);

    [MenuItem("Tools/MCP Tuning/Demo Element/Lightning (Shock)")]
    public static void SetDemoLightning() => SetPlayerDemoElement(ElementType.Lightning);

    [MenuItem("Tools/MCP Tuning/Demo Element/None (clear)")]
    public static void SetDemoNone() => SetPlayerDemoElement(ElementType.None);

    private static void SetPlayerDemoElement(ElementType element)
    {
        var playerAsset = AssetDatabase.LoadAssetAtPath<DefaultStatSetupSO>(PlayerStatsAssetPath);
        if (playerAsset == null)
        {
            Debug.LogError("[MCP] 缺少玩家属性资产，请先运行 'Build Default Stat Assets'。");
            return;
        }

        const float demoValue = 8f;
        playerAsset.fireDamage = element == ElementType.Fire ? demoValue : 0f;
        playerAsset.iceDamage = element == ElementType.Ice ? demoValue : 0f;
        playerAsset.lightningDamage = element == ElementType.Lightning ? demoValue : 0f;
        EditorUtility.SetDirty(playerAsset);
        AssetDatabase.SaveAssets();

        // 同步到场景里玩家的 Entity_Stats（编辑期预烘焙；运行时 Awake 也会再应用一次）
        foreach (var stats in Object.FindObjectsByType<Entity_Stats>(FindObjectsSortMode.None))
        {
            if (!stats.CompareTag("Player")) continue;
            playerAsset.ApplyTo(stats);
            EditorUtility.SetDirty(stats);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(stats.gameObject.scene);
        }

        Debug.Log($"[MCP] 玩家演示元素已设为 {element}（对应元素伤害=8，其余清零）。");
    }

    // §09 D-2：把 attackSpeedMultiplier 参数加到 Player.controller 并递归绑定到所有"attack"状态的速度倍率。
    // 默认值 1 → 不改变现有动画速度；攻速属性 >1 时（如 Buff 提速）攻击动画随之加快。
    [MenuItem("Tools/MCP Tuning/Bind Attack Speed Param (Player)")]
    public static void BindAttackSpeedParam()
    {
        const string path = "Assets/animations/Player.controller";
        const string paramName = "attackSpeedMultiplier";

        var ac = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
        if (ac == null) { Debug.LogError($"[MCP] 未找到 {path}"); return; }

        bool hasParam = false;
        foreach (var p in ac.parameters) if (p.name == paramName) { hasParam = true; break; }
        if (!hasParam)
            ac.AddParameter(new AnimatorControllerParameter
            {
                name = paramName,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            });

        int bound = 0;
        foreach (var layer in ac.layers)
            bound += BindSpeedParamRecursive(layer.stateMachine, paramName);

        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] Player.controller 已加 {paramName}(默认1) 并绑定到 {bound} 个攻击状态的速度倍率。");
    }

    private static int BindSpeedParamRecursive(AnimatorStateMachine sm, string paramName)
    {
        int count = 0;
        foreach (var cs in sm.states)
        {
            if (cs.state.name.ToLower().Contains("attack"))
            {
                cs.state.speedParameterActive = true;
                cs.state.speedParameter = paramName;
                count++;
            }
        }
        foreach (var child in sm.stateMachines)
            count += BindSpeedParamRecursive(child.stateMachine, paramName);
        return count;
    }

    // §09 D-2：在玩家右侧生成一个可触碰的演示 Buff（+1 攻速/5 秒），实战演示 StatModifier。
    [MenuItem("Tools/MCP Tuning/Build Demo Buff (attack speed)")]
    public static void BuildDemoBuff()
    {
        GameObject player = null;
        foreach (var es in Object.FindObjectsByType<Entity_Stats>(FindObjectsSortMode.None))
            if (es.CompareTag("Player")) { player = es.gameObject; break; }

        Vector3 pos = player != null ? player.transform.position + new Vector3(3f, 0.5f, 0f) : Vector3.zero;

        var old = GameObject.Find("Buff_AttackSpeed");
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject("Buff_AttackSpeed", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Game.Object_Buff));
        Undo.RegisterCreatedObjectUndo(go, "Build Demo Buff");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.8f;

        var sr = go.GetComponent<SpriteRenderer>();
        Sprite s = FindSprite("weapon_icon");
        if (s == null) s = FindSprite("health_bar");
        sr.sprite = s;
        sr.color = new Color(.4f, .8f, 1f, 1f); // 蓝色提示
        sr.sortingOrder = 10;

        var col = go.GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 1.4f);

        var buff = go.GetComponent<Game.Object_Buff>();
        var so = new SerializedObject(buff);
        so.FindProperty("buffName").stringValue = "demo_attackspeed";
        so.FindProperty("buffDuration").floatValue = 5f;
        var arr = so.FindProperty("buffs");
        arr.arraySize = 1;
        var e0 = arr.GetArrayElementAtIndex(0);
        e0.FindPropertyRelative("type").enumValueIndex = (int)StatType.AttackSpeed;
        e0.FindPropertyRelative("value").floatValue = 1f; // 攻速 1 → 2（双倍）
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(go);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log($"[MCP] 已在玩家右侧 {pos} 创建 Buff_AttackSpeed(+1 攻速/5s)。sprite={(s != null)}");
    }

    // --------------------------- VFX：落雷（感电链击） ---------------------------
    // 把导入的落雷序列帧（Assets/Art/VFX/LightingStrike.png，已切 14 帧）打包成
    // 一次性 VFX 预制体，并自动接到场景里所有 Entity_StatusHandler 的 _lightningStrikeVfx。

    private const string LightningStrikeTexPath = "Assets/Art/VFX/LightingStrike.png"; // Phase1：美术迁出 Resources → Art
    private const string VfxPrefabDir = "Assets/Prefabs/VFX";
    private const string LightningStrikePrefabPath = VfxPrefabDir + "/VFX_LightningStrike.prefab";

    [MenuItem("Tools/MCP Tuning/Build Lightning Strike VFX")]
    public static void BuildLightningStrikeVfx()
    {
        // 1. 取图集全部子精灵，按横向位置（rect.x）排成播放帧序（避免字符串排序把 _10 排到 _1 后）
        var frames = new System.Collections.Generic.List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(LightningStrikeTexPath))
            if (a is Sprite sp) frames.Add(sp);
        if (frames.Count == 0)
        {
            Debug.LogError($"[MCP] 落雷图集无子精灵：{LightningStrikeTexPath}（确认已 Refresh、且 Sprite Mode 为 Multiple）");
            return;
        }
        frames.Sort((x, y) => x.rect.x.CompareTo(y.rect.x));

        // 2. 组装 GameObject：SpriteRenderer + 一次性序列帧播放器
        var go = new GameObject("VFX_LightningStrike", typeof(SpriteRenderer), typeof(VFX_SpriteSheetPlayer));
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = 50; // 盖在角色之上
        go.GetComponent<VFX_SpriteSheetPlayer>().SetFrames(frames.ToArray());

        // 3. 存成预制体
        EnsureFolder(VfxPrefabDir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, LightningStrikePrefabPath);
        Object.DestroyImmediate(go);

        // 4. 自动接到场景里所有挂 Entity_StatusHandler 的实体（落雷在被感电目标自身位置生成）
        int wired = 0;
        foreach (var h in Object.FindObjectsByType<Entity_StatusHandler>(FindObjectsSortMode.None))
        {
            var so = new SerializedObject(h);
            var p = so.FindProperty("_lightningStrikeVfx");
            if (p != null)
            {
                p.objectReferenceValue = prefab;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(h);
                wired++;
            }
        }
        if (wired > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[MCP] 落雷 VFX 预制体已生成（{frames.Count} 帧）：{LightningStrikePrefabPath}；已接线 {wired} 个 Entity_StatusHandler。");
    }

    // --------------------------- 元素拾取 buff（火/冰/雷） ---------------------------
    // 仿 Build Demo Buff：把三个元素做成可拾取 Object_Buff（复用药水精灵 + 染色区分）。
    // 拾取后给玩家 Entity_Stats 加元素伤害修饰器 → 普攻附带元素 → 命中触发 灼烧/冰冻/感电。

    [MenuItem("Tools/MCP Tuning/Build Elemental Buffs")]
    public static void BuildElementalBuffs()
    {
        GameObject player = null;
        foreach (var es in Object.FindObjectsByType<Entity_Stats>(FindObjectsSortMode.None))
            if (es.CompareTag("Player")) { player = es.gameObject; break; }
        Vector3 basePos = player != null ? player.transform.position + new Vector3(2f, 0.5f, 0f) : Vector3.zero;

        // 确保玩家挂有中央增益管理器（运行时 Object_Buff 也会懒挂载，这里只为进场景、可在 Inspector 查看）
        if (player != null && player.GetComponent<Entity_BuffHandler>() == null)
        {
            Undo.AddComponent<Entity_BuffHandler>(player);
            EditorUtility.SetDirty(player);
        }

        SpawnElementalBuff("Buff_Fire", "potion_1", new Color(1f, .35f, .2f), StatType.FireDamage, basePos);
        SpawnElementalBuff("Buff_Ice", "potion_2", new Color(.4f, .8f, 1f), StatType.IceDamage, basePos + new Vector3(1.2f, 0f, 0f));
        SpawnElementalBuff("Buff_Lightning", "potion_3", new Color(1f, .9f, .2f), StatType.LightningDamage, basePos + new Vector3(2.4f, 0f, 0f));

        // 元素来源 = 拾取的 buff：把玩家元素基线清零（复用现成逻辑）
        SetPlayerDemoElement(ElementType.None);

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] 已生成 火/冰/雷 三个元素拾取 buff（各 +8 元素伤害 / 8s，同组互斥），" +
                  "已确保玩家挂 Entity_BuffHandler，并清零玩家元素基线。");
    }

    private static void SpawnElementalBuff(string name, string spriteName, Color tint, StatType type, Vector3 pos)
    {
        var old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Game.Object_Buff));
        Undo.RegisterCreatedObjectUndo(go, "Build Elemental Buff");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one;

        var sr = go.GetComponent<SpriteRenderer>();
        Sprite s = FindSprite(spriteName);
        if (s == null) s = FindSprite("potion_1");
        sr.sprite = s;
        sr.color = tint;          // 染色保证区分（不依赖药水本身颜色）
        sr.sortingOrder = 10;

        var col = go.GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.2f, 1.2f);

        var buff = go.GetComponent<Game.Object_Buff>();
        var so = new SerializedObject(buff);
        so.FindProperty("buffName").stringValue = name;
        so.FindProperty("buffDuration").floatValue = 8f;
        so.FindProperty("buffGroup").stringValue = "Element"; // 火/冰/雷同组 → 互相覆盖（拾新即时替旧）
        var arr = so.FindProperty("buffs");
        arr.arraySize = 1;
        var e0 = arr.GetArrayElementAtIndex(0);
        e0.FindPropertyRelative("type").enumValueIndex = (int)type;
        e0.FindPropertyRelative("value").floatValue = 8f;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(go);
    }

    // --------------------------- Phase 1：资产重组（一次性） ---------------------------
    // 1) 全部美术从 Assets/Resources/ 迁出到 Assets/Art/（消除 Resources 全量打包反模式；本项目 0 处 Resources.Load）。
    // 2) 4 个游戏数值 SO 收拢到 Assets/Data/。
    // 用 AssetDatabase.MoveAsset：保 GUID、保切片导入设置、自动改所有引用。运行一次即可；已迁移后再跑为空操作。
    [MenuItem("Tools/MCP Tuning/Phase1 - Reorg Assets (Resources->Art, SO->Data)")]
    public static void Phase1ReorgAssets()
    {
        EnsureFolder("Assets/Art");
        EnsureFolder("Assets/Data");

        int moved = 0, failed = 0;

        // 1) 美术：Resources/* → Art/*
        string[,] artMoves =
        {
            { "Assets/Resources/Background",          "Assets/Art/Background" },
            { "Assets/Resources/Decorations",         "Assets/Art/Decorations" },
            { "Assets/Resources/HUD",                 "Assets/Art/HUD" },
            { "Assets/Resources/Skeleton",            "Assets/Art/Skeleton" },
            { "Assets/Resources/Tiles",               "Assets/Art/Tiles" },
            { "Assets/Resources/VFX",                 "Assets/Art/VFX" },
            { "Assets/Resources/Player_Graphics.png", "Assets/Art/Player_Graphics.png" },
        };
        for (int i = 0; i < artMoves.GetLength(0); i++)
            MoveOneAsset(artMoves[i, 0], artMoves[i, 1], ref moved, ref failed);

        // 2) 数值 SO → Data/（玩家/敌人移动数值 + 玩家/骷髅战斗数值）
        string[,] dataMoves =
        {
            { "Assets/New Player Stats.asset",               "Assets/Data/New Player Stats.asset" },
            { "Assets/Enemy Skeleton Stats.asset",           "Assets/Data/Enemy Skeleton Stats.asset" },
            { "Assets/Settings/DefaultStats_Player.asset",   "Assets/Data/DefaultStats_Player.asset" },
            { "Assets/Settings/DefaultStats_Skeleton.asset", "Assets/Data/DefaultStats_Skeleton.asset" },
        };
        for (int i = 0; i < dataMoves.GetLength(0); i++)
            MoveOneAsset(dataMoves[i, 0], dataMoves[i, 1], ref moved, ref failed);

        // 3) 删掉已空的 Resources（仅当其下无任何非 .meta 文件时）
        if (AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            string abs = Path.GetFullPath("Assets/Resources");
            bool empty = true;
            if (Directory.Exists(abs))
                foreach (var f in Directory.GetFiles(abs, "*", SearchOption.AllDirectories))
                    if (!f.EndsWith(".meta")) { empty = false; break; }

            if (empty) { AssetDatabase.DeleteAsset("Assets/Resources"); Debug.Log("[MCP] 已删除空的 Assets/Resources。"); }
            else Debug.LogWarning("[MCP] Assets/Resources 仍有未迁移文件，保留该文件夹。");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[MCP] Phase1 资产重组完成：成功 {moved} 项，失败 {failed} 项。");
    }

    // 源不存在（已迁过/本就没有）→ 跳过、不计失败；MoveAsset 返回空串=成功，否则为错误信息。
    private static void MoveOneAsset(string src, string dst, ref int moved, ref int failed)
    {
        bool exists = AssetDatabase.IsValidFolder(src) || AssetDatabase.LoadAssetAtPath<Object>(src) != null;
        if (!exists) { Debug.Log($"[MCP] 跳过（源不存在）：{src}"); return; }

        string err = AssetDatabase.MoveAsset(src, dst);
        if (string.IsNullOrEmpty(err)) { moved++; Debug.Log($"[MCP] 移动：{src} → {dst}"); }
        else { failed++; Debug.LogError($"[MCP] 移动失败：{src} → {dst}：{err}"); }
    }

    // --------------------------- Phase 2：场景核心对象 → (连接的)预制体 ---------------------------
    // PrefabUtility.SaveAsPrefabAssetAndConnect：把场景实例存成预制体资产，并把该实例反向"连接"到预制体
    // （实例保留在场景、外部对它的引用不丢；内部子物体引用如 _targetCheck 自动重映射到预制体内部）。
    // 幂等：已是预制体实例 / 目标文件已存在 / 场景根未找到 → 跳过。运行后请手动试玩验收
    // （从预制体新拖一个进场景，确认能正常移动/受击/死亡）。
    [MenuItem("Tools/MCP Tuning/Phase2 - Prefab-ize Scene Actors")]
    public static void Phase2PrefabizeActors()
    {
        EnsureFolder("Assets/Prefabs/Actors");
        EnsureFolder("Assets/Prefabs/Items");

        int made = 0, skipped = 0, failed = 0;
        PrefabizeOne("Player",           "Assets/Prefabs/Actors/Player.prefab",          ref made, ref skipped, ref failed);
        PrefabizeOne("Enemy_Skeleton",   "Assets/Prefabs/Actors/Enemy_Skeleton.prefab",  ref made, ref skipped, ref failed);
        PrefabizeOne("Chest",            "Assets/Prefabs/Items/Chest.prefab",            ref made, ref skipped, ref failed);
        PrefabizeOne("Buff_Fire",        "Assets/Prefabs/Items/Buff_Fire.prefab",        ref made, ref skipped, ref failed);
        PrefabizeOne("Buff_Ice",         "Assets/Prefabs/Items/Buff_Ice.prefab",         ref made, ref skipped, ref failed);
        PrefabizeOne("Buff_Lightning",   "Assets/Prefabs/Items/Buff_Lightning.prefab",   ref made, ref skipped, ref failed);
        PrefabizeOne("Buff_AttackSpeed", "Assets/Prefabs/Items/Buff_AttackSpeed.prefab", ref made, ref skipped, ref failed);

        if (made > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[MCP] Phase2 预制化完成：新建 {made}，跳过 {skipped}，失败 {failed}。请手动试玩验收（从预制体新拖一个验证）。");
    }

    private static void PrefabizeOne(string goName, string prefabPath, ref int made, ref int skipped, ref int failed)
    {
        // 仅在已加载场景的【根对象】中按名查找（避免误抓同名子物体）
        GameObject go = null;
        for (int s = 0; s < UnityEditor.SceneManagement.EditorSceneManager.sceneCount && go == null; s++)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetSceneAt(s);
            if (!scene.isLoaded) continue;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == goName) { go = root; break; }
        }

        if (go == null) { skipped++; Debug.LogWarning($"[MCP] 跳过（场景根未找到）：{goName}"); return; }
        if (PrefabUtility.IsPartOfAnyPrefab(go)) { skipped++; Debug.Log($"[MCP] 跳过（已是预制体实例）：{goName}"); return; }
        if (System.IO.File.Exists(prefabPath)) { skipped++; Debug.LogWarning($"[MCP] 跳过（预制体已存在）：{prefabPath}"); return; }

        var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(go, prefabPath, InteractionMode.AutomatedAction, out bool success);
        if (success && prefab != null) { made++; Debug.Log($"[MCP] 预制化：{goName} → {prefabPath}"); }
        else { failed++; Debug.LogError($"[MCP] 预制化失败：{goName} → {prefabPath}"); }
    }

    // --------------------------- VFX：命中特效（CritHit / Hit） ---------------------------
    // 把两套"文件夹装单图帧"打成一次性序列帧预制体，自动接到玩家预制体。
    // 映射（用户修订后）：玩家被击中 → CritHit(固定单个)；敌人被击中 → Hit(≥N 随机偏移动态爆发，由玩家攻击命中触发)。
    private const string CritHitFramesDir   = "Assets/Art/VFX/CritHit_01";
    private const string PlayerHitFramesDir = "Assets/Art/VFX/Hit_01";
    private const string PlayerPrefabPath   = "Assets/Prefabs/Actors/Player.prefab";

    [MenuItem("Tools/MCP Tuning/Build Hit VFX (CritHit + Hit)")]
    public static void BuildHitVfx()
    {
        var critPrefab = BuildSpriteSheetVfxPrefab(CritHitFramesDir,   "VFX_CritHit"); // CritHit 图（FX024，6 帧）
        var hitPrefab  = BuildSpriteSheetVfxPrefab(PlayerHitFramesDir, "VFX_Hit");     // Hit 图（SP103，4 帧）
        if (critPrefab == null || hitPrefab == null) return;

        // 清理旧命名的孤立预制体（早期版本叫 VFX_PlayerHit）
        const string oldHitPath = VfxPrefabDir + "/VFX_PlayerHit.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(oldHitPath) != null) AssetDatabase.DeleteAsset(oldHitPath);

        // 自动接到玩家预制体资产（Phase 2 后核心对象已预制化）：用 LoadPrefabContents 改可编辑副本再存回。
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (root == null) { Debug.LogError($"[MCP] 找不到玩家预制体：{PlayerPrefabPath}"); return; }

        int wired = 0;
        wired += SetObjectRef(root, "Entity_VFX",    "_onHitVfx",       critPrefab) ? 1 : 0; // 玩家被击中 → CritHit（固定）
        wired += SetObjectRef(root, "Player_Combat", "_onHitTargetVfx", hitPrefab)  ? 1 : 0; // 敌人被击中 → Hit（动态爆发）
        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);

        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] Build Hit VFX 完成：玩家被击中→CritHit(固定) / 敌人被击中→Hit(动态)，玩家预制体接线 {wired}/2。请手动试玩验收。");
    }

    // 文件夹装单图帧 → 一次性序列帧预制体（按文件名尾部数字排序；对齐落雷但源是文件夹而非图集）。
    private static GameObject BuildSpriteSheetVfxPrefab(string framesDir, string prefabName)
    {
        if (!AssetDatabase.IsValidFolder(framesDir))
        {
            Debug.LogError($"[MCP] 帧文件夹不存在：{framesDir}（确认已拷入并 Refresh）");
            return null;
        }

        // 收集该文件夹下每张 PNG 的精灵子资产，按【文件名尾部数字】升序（兼容 _1..6 与 _01..04）
        var entries = new System.Collections.Generic.List<(int order, Sprite sprite)>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { framesDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            Sprite sp = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                if (a is Sprite s) { sp = s; break; }
            if (sp != null) entries.Add((TrailingNumber(Path.GetFileNameWithoutExtension(path)), sp));
        }
        if (entries.Count == 0) { Debug.LogError($"[MCP] {framesDir} 下无精灵帧（确认 Sprite Mode 正确并已 Refresh）。"); return null; }
        entries.Sort((a, b) => a.order.CompareTo(b.order));

        var frames = new Sprite[entries.Count];
        for (int i = 0; i < entries.Count; i++) frames[i] = entries[i].sprite;

        var go = new GameObject(prefabName, typeof(SpriteRenderer), typeof(VFX_SpriteSheetPlayer));
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = 45; // 盖在角色之上
        go.GetComponent<VFX_SpriteSheetPlayer>().SetFrames(frames);

        EnsureFolder(VfxPrefabDir);
        string prefabPath = VfxPrefabDir + "/" + prefabName + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
        Debug.Log($"[MCP] 已建 {prefabName}（{frames.Length} 帧）→ {prefabPath}");
        return prefab;
    }

    // 取字符串尾部连续数字（无则 0）。用于帧序排序。
    private static int TrailingNumber(string s)
    {
        int i = s.Length;
        while (i > 0 && char.IsDigit(s[i - 1])) i--;
        return (i < s.Length && int.TryParse(s.Substring(i), out int n)) ? n : 0;
    }

    // 给(已加载的预制体副本)上某组件的对象引用字段赋值（按组件类型名 + 序列化字段名）。
    private static bool SetObjectRef(GameObject root, string componentTypeName, string fieldName, Object value)
    {
        foreach (var comp in root.GetComponentsInChildren<Component>(true))
        {
            if (comp == null || comp.GetType().Name != componentTypeName) continue;
            var so = new SerializedObject(comp);
            var p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogWarning($"[MCP] {componentTypeName} 无序列化字段 {fieldName}"); return false; }
            p.objectReferenceValue = value;
            so.ApplyModifiedProperties();
            return true;
        }
        Debug.LogWarning($"[MCP] 预制体上未找到组件 {componentTypeName}");
        return false;
    }

    // --------------------------- §10 C1：技能树脚手架（数据 + Canvas + 节点） ---------------------------
    private const string SkillDataDir   = "Assets/Data/Skills";
    private const string SkillIconsPath = "Assets/Art/UI/Icons/SkillIcons.png";

    [MenuItem("Tools/MCP Tuning/Build Skill Tree (Scaffold + Nodes)")]
    public static void BuildSkillTreeScaffold()
    {
        // 1) 取图标子精灵
        var icons = new System.Collections.Generic.List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(SkillIconsPath))
            if (a is Sprite sp) icons.Add(sp);
        if (icons.Count == 0) { Debug.LogError($"[MCP] 无图标子精灵：{SkillIconsPath}（确认 Multiple 切片并 Refresh）"); return; }
        icons.Sort((x, y) => string.CompareOrdinal(x.name, y.name));

        // 2) 种 5 个示例技能 SO（非破坏式：已存在则更新文案/图标）
        string[] names = { "Healing Wisp", "Cleanse", "Quick Thinking", "Time Echo", "Timeless Attack" };
        string[] descs =
        {
            "Summon a wisp that heals you over time.",
            "Removes negative ailments from you.",
            "Reduces your skill cooldowns.",
            "Leave a time echo that repeats your actions.",
            "Your attacks briefly ignore the flow of time.",
        };
        EnsureFolder(SkillDataDir);
        var skills = new SkillDataSO[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            string path = $"{SkillDataDir}/Skill data - {names[i]}.asset";
            var so = AssetDatabase.LoadAssetAtPath<SkillDataSO>(path);
            if (so == null) { so = ScriptableObject.CreateInstance<SkillDataSO>(); AssetDatabase.CreateAsset(so, path); }
            so.displayName = names[i];
            so.description = descs[i];
            so.cost = 1;
            so.icon = icons[Mathf.Min(i * 9, icons.Count - 1)];
            EditorUtility.SetDirty(so);
            skills[i] = so;
        }
        AssetDatabase.SaveAssets();

        // 3) Canvas（Overlay + Scaler + Raycaster + UI_Root） + EventSystem
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null)
        {
            canvasGO = new GameObject("UI_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UI_Root));
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // 4) 技能树面板（全屏暗底）+ UI_SkillTree
        var panel = NewUIChild("SkillTreePanel", canvasGO.transform);
        panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one;
        panel.offsetMin = Vector2.zero; panel.offsetMax = Vector2.zero;
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.color = new Color(0.05f, 0.05f, 0.08f, 0.9f);
        var tree = panel.gameObject.AddComponent<UI_SkillTree>();

        // 5) 5 个节点（简单一行，C2 再接连线/树形）
        for (int i = 0; i < skills.Length; i++)
        {
            var node = CreateTreeNode(panel, skills[i]);
            node.anchoredPosition = new Vector2(-400 + i * 200, 80);
        }

        // 6) 接 UI_Root.skillTree
        var root = canvasGO.GetComponent<UI_Root>();
        var soRoot = new SerializedObject(root);
        soRoot.FindProperty("skillTree").objectReferenceValue = tree;
        soRoot.ApplyModifiedProperties();

        EditorUtility.SetDirty(canvasGO);
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[MCP] 技能树脚手架完成：{skills.Length} 个技能 SO + Canvas/EventSystem/面板/{skills.Length} 节点（图标子精灵 {icons.Count} 个）。");
    }

    private static RectTransform NewUIChild(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static RectTransform CreateTreeNode(RectTransform parent, SkillDataSO skill)
    {
        var node = NewUIChild("UI_TreeNode - " + skill.displayName, parent);
        node.anchorMin = node.anchorMax = new Vector2(0.5f, 0.5f);
        node.sizeDelta = new Vector2(80, 80);
        var frame = node.gameObject.AddComponent<Image>();
        frame.color = new Color(0.15f, 0.15f, 0.18f, 1f);

        var icon = NewUIChild("Icon", node);
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.sizeDelta = new Vector2(64, 64);
        icon.anchoredPosition = Vector2.zero;
        var iconImg = icon.gameObject.AddComponent<Image>();
        iconImg.sprite = skill.icon;
        iconImg.preserveAspect = true;

        node.gameObject.AddComponent<UI_TreeConnectHandler>();
        var treeNode = node.gameObject.AddComponent<UI_TreeNode>();
        treeNode.skillData = skill;

        var soNode = new SerializedObject(treeNode);
        soNode.FindProperty("skillIcon").objectReferenceValue = iconImg;
        soNode.ApplyModifiedProperties();

        return node;
    }

    // --------------------------- §10 C2：技能提示框（ToolTip） ---------------------------
    [MenuItem("Tools/MCP Tuning/Build Skill ToolTip")]
    public static void BuildSkillToolTip()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 先运行 Build Skill Tree (Scaffold + Nodes)"); return; }
        if (canvasGO.GetComponentInChildren<UI_SkillToolTip>(true) != null)
        { Debug.LogWarning("[MCP] SkillToolTip 已存在，跳过"); return; }

        var tip = NewUIChild("SkillToolTip", canvasGO.transform);
        tip.anchorMin = tip.anchorMax = tip.pivot = new Vector2(0.5f, 0.5f);
        tip.sizeDelta = new Vector2(420, 280);
        var bg = tip.gameObject.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.10f, 0.96f);

        var nameTmp = AddTMP(tip, "Name", 30, FontStyles.Bold, new Vector2(0, 110), new Vector2(400, 44));
        var descTmp = AddTMP(tip, "Description", 20, FontStyles.Normal, new Vector2(0, 20), new Vector2(400, 110));
        var reqTmp  = AddTMP(tip, "Requirements", 18, FontStyles.Normal, new Vector2(0, -95), new Vector2(400, 90));

        var skillTip = tip.gameObject.AddComponent<UI_SkillToolTip>();
        var so = new SerializedObject(skillTip);
        so.FindProperty("skillName").objectReferenceValue = nameTmp;
        so.FindProperty("skillDescription").objectReferenceValue = descTmp;
        so.FindProperty("skillRequirements").objectReferenceValue = reqTmp;
        so.ApplyModifiedProperties();

        tip.SetAsLastSibling(); // 渲染在最上层

        var root = canvasGO.GetComponent<UI_Root>();
        var soRoot = new SerializedObject(root);
        soRoot.FindProperty("skillToolTip").objectReferenceValue = skillTip;
        soRoot.ApplyModifiedProperties();

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] SkillToolTip 已建并接线（编辑器内可见，运行时默认隐藏）。");
    }

    private static TextMeshProUGUI AddTMP(RectTransform parent, string name, float size, FontStyles style, Vector2 pos, Vector2 sd)
    {
        var rt = NewUIChild(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sd;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.fontStyle = style;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Top;
        t.richText = true;
        t.raycastTarget = false;
        t.text = name;
        return t;
    }

    // --------------------------- §10 C2：节点连线（树形布局） ---------------------------
    [MenuItem("Tools/MCP Tuning/Build Tree Connections")]
    public static void BuildTreeConnections()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 先运行脚手架"); return; }
        var tree = canvasGO.GetComponentInChildren<UI_SkillTree>(true);
        if (tree == null) { Debug.LogError("[MCP] 无 UI_SkillTree"); return; }

        var nodes = tree.GetComponentsInChildren<UI_TreeNode>(true);
        if (nodes.Length < 5) { Debug.LogError($"[MCP] 节点不足 5（当前 {nodes.Length}）"); return; }

        // 树：0 →(1 左下, 2 右下)；1 →(3 下)；2 →(4 下)
        LinkParent(nodes[0], new[] { (nodes[1], NodeDirectionType.DownLeft), (nodes[2], NodeDirectionType.DownRight) });
        LinkParent(nodes[1], new[] { (nodes[3], NodeDirectionType.Down) });
        LinkParent(nodes[2], new[] { (nodes[4], NodeDirectionType.Down) });

        // 根节点位置 + 注册为 parentNodes + 布线
        nodes[0].GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 300);

        var soTree = new SerializedObject(tree);
        var p = soTree.FindProperty("parentNodes");
        p.arraySize = 1;
        p.GetArrayElementAtIndex(0).objectReferenceValue = nodes[0].GetComponent<UI_TreeConnectHandler>();
        soTree.ApplyModifiedProperties();

        Canvas.ForceUpdateCanvases();
        nodes[0].GetComponent<UI_TreeConnectHandler>().UpdateAllConnections();

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] 连线已建并布局（根→2 子→各 1 孙）。如位置/长度需微调，可在节点 UI_TreeConnectHandler 上改 direction/length（[ExecuteAlways] 实时）。");
    }

    private static void LinkParent(UI_TreeNode parent, (UI_TreeNode child, NodeDirectionType dir)[] links)
    {
        var details = new UI_TreeConnectDetails[links.Length];
        var conns = new UI_TreeConnection[links.Length];
        for (int i = 0; i < links.Length; i++)
        {
            conns[i] = CreateConnection(parent.GetComponent<RectTransform>());
            details[i] = new UI_TreeConnectDetails
            {
                childNode = links[i].child.GetComponent<UI_TreeConnectHandler>(),
                direction = links[i].dir,
                length = 180f,
                rotation = 0f,
            };
        }
        parent.GetComponent<UI_TreeConnectHandler>().Configure(details, conns);
    }

    private static UI_TreeConnection CreateConnection(RectTransform parentNode)
    {
        var connRT = NewUIChild("Connection", parentNode);
        connRT.anchorMin = connRT.anchorMax = connRT.pivot = new Vector2(0.5f, 0.5f);
        connRT.anchoredPosition = Vector2.zero; connRT.sizeDelta = Vector2.zero;
        connRT.SetAsFirstSibling(); // 线在图标下层
        var conn = connRT.gameObject.AddComponent<UI_TreeConnection>();

        var rot = NewUIChild("RotationPoint", connRT);
        rot.anchorMin = rot.anchorMax = rot.pivot = new Vector2(0.5f, 0.5f);
        rot.anchoredPosition = Vector2.zero; rot.sizeDelta = Vector2.zero;

        var len = NewUIChild("ConnectionLength", rot);
        len.anchorMin = len.anchorMax = new Vector2(0.5f, 0.5f);
        len.pivot = new Vector2(0f, 0.5f);              // 左端为枢轴，向右延伸
        len.anchoredPosition = Vector2.zero;
        len.sizeDelta = new Vector2(180f, 8f);
        var lineImg = len.gameObject.AddComponent<Image>();
        lineImg.color = new Color(0.4f, 0.4f, 0.45f, 1f);
        lineImg.raycastTarget = false;

        var cp = NewUIChild("ChildNodeConnectionPoint", len);
        cp.anchorMin = cp.anchorMax = new Vector2(1f, 0.5f); // 线的右端
        cp.pivot = new Vector2(0.5f, 0.5f);
        cp.anchoredPosition = Vector2.zero; cp.sizeDelta = Vector2.zero;

        conn.Configure(rot, len, cp);
        return conn;
    }

    // --------------------------- §10：解锁规则（前置 + 分支互斥） ---------------------------
    // 给脚手架那 5 个节点接上 neededNodes（前置）与 conflictNodes（互斥）：
    // 根 → 选一支(左右互斥) → 该支孙节点；必须按 根→子→孙 顺序解锁。按 displayName 定位（不怕子物体被重排）。
    [MenuItem("Tools/MCP Tuning/Wire Skill Unlock Rules")]
    public static void WireSkillUnlockRules()
    {
        var tree = Object.FindFirstObjectByType<UI_SkillTree>();
        if (tree == null) { Debug.LogError("[MCP] 无 UI_SkillTree，先跑脚手架"); return; }
        var nodes = tree.GetComponentsInChildren<UI_TreeNode>(true);

        UI_TreeNode Find(string display)
        {
            foreach (var n in nodes)
                if (n.skillData != null && n.skillData.displayName == display) return n;
            return null;
        }

        var root   = Find("Healing Wisp");    // 根
        var left   = Find("Cleanse");         // 左子
        var right  = Find("Quick Thinking");  // 右子
        var leftG  = Find("Time Echo");       // 左孙
        var rightG = Find("Timeless Attack"); // 右孙
        if (root == null || left == null || right == null || leftG == null || rightG == null)
        { Debug.LogError("[MCP] 缺节点，请先跑 Build Skill Tree (Scaffold + Nodes)"); return; }

        var empty = new UI_TreeNode[0];
        root.neededNodes = empty;            root.conflictNodes = empty;
        left.neededNodes = new[] { root };   left.conflictNodes = new[] { right };  // 左支需根、与右支互斥
        right.neededNodes = new[] { root };  right.conflictNodes = new[] { left };  // 右支需根、与左支互斥
        leftG.neededNodes = new[] { left };  leftG.conflictNodes = empty;           // 左孙需左子
        rightG.neededNodes = new[] { right };rightG.conflictNodes = empty;          // 右孙需右子

        foreach (var n in nodes) EditorUtility.SetDirty(n);
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] 解锁规则已接：根→选一支(左右互斥)→该支孙；强制 根→子→孙 顺序。");
    }

    // 静默导入 TMP Essentials（内置菜单会弹交互窗口，桥无法点击；这里用非交互 ImportPackage）。
    [MenuItem("Tools/MCP Tuning/Import TMP Essentials (silent)")]
    public static void ImportTmpEssentialsSilent()
    {
        string full = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
        if (!File.Exists(full)) { Debug.LogError($"[MCP] 找不到 TMP Essentials 包：{full}"); return; }
        AssetDatabase.ImportPackage(full, false); // false = 非交互，无弹窗（异步，完成后会自动刷新）
        Debug.Log($"[MCP] 正在导入 TMP Essentials：{full}");
    }

    // --------------------------- §10：提示框美化（art-deco 9-slice 边框） ---------------------------
    [MenuItem("Tools/MCP Tuning/Apply Skill ToolTip Skin")]
    public static void ApplySkillToolTipSkin()
    {
        var frame = LoadSubSprite("Assets/Art/UI/artdecoUI_PIPO_tr.png", "artdecoUI_PIPO_tr_14");
        if (frame == null) { Debug.LogError("[MCP] 找不到 artdecoUI_PIPO_tr_14（确认已导入并 Refresh）"); return; }

        var canvasGO = GameObject.Find("UI_Canvas");
        var tip = canvasGO != null ? canvasGO.GetComponentInChildren<UI_SkillToolTip>(true) : null;
        if (tip == null) { Debug.LogError("[MCP] 无 SkillToolTip，先跑 Build Skill ToolTip"); return; }

        // 暗底略调暖以配 art-deco（保留实心填充，保证文字清晰）
        var bg = tip.GetComponent<Image>();
        if (bg != null) bg.color = new Color(0.10f, 0.085f, 0.07f, 0.97f);

        // 叠一层 9-slice 装饰边框（已存在则复用，幂等）
        var tipRT = tip.GetComponent<RectTransform>();
        var found = tipRT.Find("Frame") as RectTransform;
        var frameRT = found != null ? found : NewUIChild("Frame", tipRT);
        frameRT.anchorMin = Vector2.zero; frameRT.anchorMax = Vector2.one;
        frameRT.offsetMin = Vector2.zero; frameRT.offsetMax = Vector2.zero;
        var fimg = frameRT.GetComponent<Image>();
        if (fimg == null) fimg = frameRT.gameObject.AddComponent<Image>();
        fimg.sprite = frame;
        fimg.type = Image.Type.Sliced;
        fimg.color = Color.white;
        fimg.raycastTarget = false;
        fimg.pixelsPerUnitMultiplier = 1f;
        frameRT.SetAsFirstSibling(); // 在文字下层，仅作边框

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] 提示框已套 art-deco 9-slice 边框（artdecoUI_PIPO_tr_14）。");
    }

    private static Sprite LoadSubSprite(string path, string spriteName)
    {
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
            if (a is Sprite s && s.name == spriteName) return s;
        return null;
    }

    // 把提示框改成竖版 + 三段文字重排（标题上/描述中/需求左下），对齐目标参考图。
    [MenuItem("Tools/MCP Tuning/Relayout Skill ToolTip")]
    public static void RelayoutSkillToolTip()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        var tip = canvasGO != null ? canvasGO.GetComponentInChildren<UI_SkillToolTip>(true) : null;
        if (tip == null) { Debug.LogError("[MCP] 无 SkillToolTip"); return; }

        var tipRT = tip.GetComponent<RectTransform>();
        tipRT.sizeDelta = new Vector2(380, 460); // 竖版

        // 三段从上往下顺排（都顶对齐）：标题 → 描述 → 需求紧跟其后；底部留装饰余白，避免短描述时中间空洞、需求贴底边
        SetTMP(tipRT, "Name",         new Vector2(0, 175), new Vector2(320, 55),  32, FontStyles.Bold,   TextAlignmentOptions.Top);
        SetTMP(tipRT, "Description",  new Vector2(0, 110), new Vector2(320, 70),  21, FontStyles.Normal, TextAlignmentOptions.Top);
        SetTMP(tipRT, "Requirements", new Vector2(0, -35), new Vector2(320, 210), 19, FontStyles.Normal, TextAlignmentOptions.TopLeft);

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] 提示框已改竖版布局（标题上/描述中/需求左下）。");
    }

    private static void SetTMP(RectTransform parent, string name, Vector2 pos, Vector2 size, float fontSize, FontStyles style, TextAlignmentOptions align)
    {
        var rt = parent.Find(name) as RectTransform;
        if (rt == null) { Debug.LogWarning($"[MCP] 找不到子文本 {name}"); return; }
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = rt.GetComponent<TextMeshProUGUI>();
        if (t != null) { t.fontSize = fontSize; t.fontStyle = style; t.alignment = align; }
    }

    // §10 C3：面板顶部加"剩余技能点"标签并接到 UI_SkillTree.pointsText。
    [MenuItem("Tools/MCP Tuning/Build Skill Points Label")]
    public static void BuildSkillPointsLabel()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        var tree = canvasGO != null ? canvasGO.GetComponentInChildren<UI_SkillTree>(true) : null;
        if (tree == null) { Debug.LogError("[MCP] 无 UI_SkillTree，先跑脚手架"); return; }
        var panel = tree.GetComponent<RectTransform>();

        var found = panel.Find("SkillPointsLabel") as RectTransform;
        var rt = found != null ? found : NewUIChild("SkillPointsLabel", panel);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f); // 顶部居中
        rt.anchoredPosition = new Vector2(0, -40);
        rt.sizeDelta = new Vector2(600, 60);
        var t = rt.GetComponent<TextMeshProUGUI>();
        if (t == null) t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = 32;
        t.fontStyle = FontStyles.Bold;
        t.color = new Color(1f, 0.9f, 0.4f);
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.text = "Skill Points: " + tree.SkillPoints;

        var so = new SerializedObject(tree);
        so.FindProperty("pointsText").objectReferenceValue = t;
        so.ApplyModifiedProperties();

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] 技能点标签已建并接线（面板顶部居中）。");
    }

    // ===================== §11 P2：核心技能系统（VFX / 预制体 / 数据 / 树分支） =====================
    private const string SkillsPrefabDir       = "Assets/Prefabs/Skills";
    private const string ShardExplosionTexPath = "Assets/Art/VFX/ShardExplosion.png";
    private const string SkillShardTexPath     = "Assets/Art/VFX/SkillShard.png";
    private const string ShardExplosionPrefabPath = VfxPrefabDir + "/VFX_ShardExplosion.prefab";
    private const string ShardObjectPrefabPath    = SkillsPrefabDir + "/SkillObject_Shard.prefab";

    // 建 爆炸序列帧 VFX + 碎片实体预制体（碎片静态用 SkillShard 图集首帧；爆炸用 ShardExplosion 图集）。
    [MenuItem("Tools/MCP Tuning/§11 - Build Shard VFX + Object Prefab")]
    public static void BuildShardVfxAndObject()
    {
        // 1) 爆炸 VFX：图集子精灵按名字尾数排序 → 一次性序列帧预制体（仿落雷）
        var ex = new System.Collections.Generic.List<(int order, Sprite sp)>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(ShardExplosionTexPath))
            if (a is Sprite sp) ex.Add((TrailingNumber(sp.name), sp));
        if (ex.Count == 0) { Debug.LogError($"[MCP] 爆炸图集无子精灵：{ShardExplosionTexPath}（确认 Multiple 切片并 Refresh）"); return; }
        ex.Sort((x, y) => x.order.CompareTo(y.order));
        var frames = new Sprite[ex.Count];
        for (int i = 0; i < ex.Count; i++) frames[i] = ex[i].sp;

        var vfxGo = new GameObject("VFX_ShardExplosion", typeof(SpriteRenderer), typeof(VFX_SpriteSheetPlayer));
        var vsr = vfxGo.GetComponent<SpriteRenderer>();
        vsr.sprite = frames[0];
        vsr.sortingOrder = 50;
        vfxGo.GetComponent<VFX_SpriteSheetPlayer>().SetFrames(frames);
        EnsureFolder(VfxPrefabDir);
        var vfxPrefab = PrefabUtility.SaveAsPrefabAsset(vfxGo, ShardExplosionPrefabPath);
        Object.DestroyImmediate(vfxGo);

        // 2) 碎片外观：取 SkillShard 图集全部子精灵（Crystal_0..5）作循环 idle 动画帧
        var crystalFrames = new System.Collections.Generic.List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(SkillShardTexPath))
            if (a is Sprite sp) crystalFrames.Add(sp);
        crystalFrames.Sort((x, y) => TrailingNumber(x.name).CompareTo(TrailingNumber(y.name)));
        if (crystalFrames.Count == 0) { Debug.LogError($"[MCP] shard 精灵缺失：{SkillShardTexPath}"); return; }

        // 3) 敌人层掩码：优先场景敌人的层；退路玩家 Entity_Combat._targetLayer
        LayerMask enemyMask = ResolveEnemyLayerMask();

        // 4) SkillObject_Shard 预制体（trigger 触发碰敌爆炸；kinematic 刚体保证触发回调稳定）
        var shardGo = new GameObject("SkillObject_Shard",
            typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D),
            typeof(VFX_SpriteSheetPlayer), typeof(SkillObject_Shard));
        var ssr = shardGo.GetComponent<SpriteRenderer>();
        ssr.sprite = crystalFrames[0];
        ssr.sortingOrder = 40;

        // 水晶 idle 循环动画：复用序列帧播放器（loop + 不自毁；碎片由爆炸逻辑销毁）
        var anim = shardGo.GetComponent<VFX_SpriteSheetPlayer>();
        anim.SetFrames(crystalFrames.ToArray());
        var soAnim = new SerializedObject(anim);
        soAnim.FindProperty("destroyOnFinish").boolValue = false;
        soAnim.FindProperty("loop").boolValue = true;
        soAnim.FindProperty("frameRate").floatValue = 10f;
        soAnim.ApplyModifiedProperties();

        var col = shardGo.GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.3f;
        var rb = shardGo.GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        var soShard = new SerializedObject(shardGo.GetComponent<SkillObject_Shard>());
        soShard.FindProperty("whatIsEnemy").intValue = enemyMask.value;
        soShard.FindProperty("checkRadius").floatValue = 1.5f;
        soShard.FindProperty("vfxPrefab").objectReferenceValue = vfxPrefab;
        soShard.ApplyModifiedProperties();

        EnsureFolder(SkillsPrefabDir);
        PrefabUtility.SaveAsPrefabAsset(shardGo, ShardObjectPrefabPath);
        Object.DestroyImmediate(shardGo);

        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] 已建 VFX_ShardExplosion({frames.Length} 帧) + SkillObject_Shard 预制体（enemyMask={enemyMask.value}）。");
    }

    private static LayerMask ResolveEnemyLayerMask()
    {
        var enemy = Object.FindFirstObjectByType<Game.Enemy.Enemy>();
        if (enemy != null) return (LayerMask)(1 << enemy.gameObject.layer);
        foreach (var c in Object.FindObjectsByType<Entity_Combat>(FindObjectsSortMode.None))
            if (c.CompareTag("Player"))
            {
                var p = new SerializedObject(c).FindProperty("_targetLayer");
                if (p != null) return (LayerMask)p.intValue;
            }
        return LayerMask.GetMask("Enemy");
    }

    // 把 Player_SkillManager + Skill_Dash/Skill_Shard 子物体挂到 Player 预制体，并接 shardPrefab。
    [MenuItem("Tools/MCP Tuning/§11 - Attach Skill Manager (Player)")]
    public static void AttachSkillManager()
    {
        var shardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShardObjectPrefabPath);
        if (shardPrefab == null)
            Debug.LogWarning("[MCP] 未找到 SkillObject_Shard 预制体，请先跑 Build Shard VFX + Object Prefab（shardPrefab 字段将留空）。");

        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (root == null) { Debug.LogError($"[MCP] 找不到玩家预制体：{PlayerPrefabPath}"); return; }

        if (root.GetComponent<Game.Player.Player_SkillManager>() == null)
            root.AddComponent<Game.Player.Player_SkillManager>();

        var dashGo = FindChildByName(root.transform, "Skill_Dash");
        if (dashGo == null)
        {
            dashGo = new GameObject("Skill_Dash");
            dashGo.transform.SetParent(root.transform, false);
            dashGo.AddComponent<Skill_Dash>();
        }

        var shardGo = FindChildByName(root.transform, "Skill_Shard");
        if (shardGo == null)
        {
            shardGo = new GameObject("Skill_Shard");
            shardGo.transform.SetParent(root.transform, false);
            shardGo.AddComponent<Skill_Shard>();
        }
        if (shardPrefab != null)
        {
            var so = new SerializedObject(shardGo.GetComponent<Skill_Shard>());
            var p = so.FindProperty("shardPrefab");
            if (p != null) { p.objectReferenceValue = shardPrefab; so.ApplyModifiedProperties(); }
        }

        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[MCP] Player 预制体已挂 Player_SkillManager + Skill_Dash/Skill_Shard 子物体（shardPrefab 已接）。请手动试玩验收。");
    }

    private static GameObject FindChildByName(Transform parent, string name)
    {
        foreach (Transform t in parent) if (t.name == name) return t.gameObject;
        return null;
    }

    private const string ImageEchoPrefabPath = VfxPrefabDir + "/VFX_ImageEcho.prefab";

    // 建冲刺残影预制体（VFX_ImageEcho）并接到 Player 的 Entity_VFX._imageEchoPrefab。
    [MenuItem("Tools/MCP Tuning/§11 - Build Dash Image Echo VFX")]
    public static void BuildDashImageEcho()
    {
        var go = new GameObject("VFX_ImageEcho", typeof(SpriteRenderer), typeof(VFX_ImageEcho));
        go.GetComponent<SpriteRenderer>().sortingOrder = 5;
        EnsureFolder(VfxPrefabDir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, ImageEchoPrefabPath);
        Object.DestroyImmediate(go);

        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (root == null) { Debug.LogError($"[MCP] 找不到玩家预制体：{PlayerPrefabPath}"); return; }
        int wired = SetObjectRef(root, "Entity_VFX", "_imageEchoPrefab", prefab) ? 1 : 0;
        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] VFX_ImageEcho 预制体已建并接到 Player.Entity_VFX（{wired}/1）。请手动试玩验收冲刺拖影。");
    }

    // 种 Dash + TimeShard 两条分支的技能数据，并在技能树上建节点 + 连线 + 前置/互斥。
    [MenuItem("Tools/MCP Tuning/§11 - Build Skill Branches (Dash + TimeShard)")]
    public static void BuildSkillBranches()
    {
        var tree = Object.FindFirstObjectByType<UI_SkillTree>();
        if (tree == null) { Debug.LogError("[MCP] 无 UI_SkillTree，先跑 Build Skill Tree (Scaffold + Nodes)"); return; }

        // 判重用新分支独有的名字（不能用 skillType：§10 旧资产 skillType 默认值恰为 Dash）
        foreach (var n in tree.GetComponentsInChildren<UI_TreeNode>(true))
            if (n.skillData != null && (n.skillData.displayName == "Moving Shard" || n.skillData.displayName == "Shard on Dash"))
            { Debug.LogWarning("[MCP] Dash/TimeShard 分支似乎已存在，跳过以免重复（删掉旧节点再跑）。"); return; }

        // 归正 §10 Time Echo 分支资产的 skillType（字段后加，旧资产默认成了 Dash）→ TimeEcho（留 §12）
        string[] echoNames = { "Healing Wisp", "Cleanse", "Quick Thinking", "Time Echo", "Timeless Attack" };
        foreach (var n in tree.GetComponentsInChildren<UI_TreeNode>(true))
            if (n.skillData != null && System.Array.IndexOf(echoNames, n.skillData.displayName) >= 0
                && n.skillData.skillType != SkillType.TimeEcho)
            { n.skillData.skillType = SkillType.TimeEcho; EditorUtility.SetDirty(n.skillData); }

        var panel = tree.GetComponent<RectTransform>();

        var icons = new System.Collections.Generic.List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(SkillIconsPath))
            if (a is Sprite sp) icons.Add(sp);
        icons.Sort((x, y) => string.CompareOrdinal(x.name, y.name));

        // 顺序均为 [root, 左子, 右子, 左孙(挂左子下), 右孙(挂右子下)]
        var dashDefs = new (string name, string desc, SkillUpgradeType up, bool def, int cost)[]
        {
            ("Dash",              "Quick dash to avoid damage.",                       SkillUpgradeType.Dash,                        true,  0),
            ("Shard on Dash",     "Dashing spawns a time shard on start.",             SkillUpgradeType.Dash_ShardOnStart,           false, 1),
            ("Echo on Dash",      "Dashing spawns a time echo on start (§12).",        SkillUpgradeType.Dash_CloneOnStart,           false, 1),
            ("Shard on Dash+",    "Spawn a shard on dash start AND arrival.",          SkillUpgradeType.Dash_ShardOnStartAndArrival, false, 1),
            ("Echo on Dash+",     "Spawn an echo on dash start AND arrival (§12).",    SkillUpgradeType.Dash_CloneOnStartAndArrival, false, 1),
        };
        var shardDefs = new (string name, string desc, SkillUpgradeType up, bool def, int cost)[]
        {
            ("Shard",         "Cast a time shard that explodes on contact or timeout.", SkillUpgradeType.Shard,                 false, 1),
            ("Moving Shard",  "The shard flies toward the nearest enemy.",              SkillUpgradeType.Shard_MoveToEnemy,     false, 1),
            ("Teleport Shard","Cast once to place, again to swap places with it.",      SkillUpgradeType.Shard_Teleport,        false, 1),
            ("Multicast",     "Store multiple shard charges and cast in a row.",        SkillUpgradeType.Shard_Multicast,       false, 1),
            ("HP Rewind",     "Swapping restores HP% to when the shard was cast.",      SkillUpgradeType.Shard_TeleportHpRewind,false, 1),
        };

        var dashSkills  = SeedBranchAssets("Dash",      SkillType.Dash,      dashDefs,  icons);
        var shardSkills = SeedBranchAssets("TimeShard", SkillType.TimeShard, shardDefs, icons);

        var dashNodes  = BuildBranch(panel, dashSkills,  new Vector2(-620, 300));
        var shardNodes = BuildBranch(panel, shardSkills, new Vector2( 620, 300));

        // 追加两条分支的根到 parentNodes（保留已有 TimeEcho 根）
        var soTree = new SerializedObject(tree);
        var p = soTree.FindProperty("parentNodes");
        var roots = new System.Collections.Generic.List<Object>();
        for (int i = 0; i < p.arraySize; i++) roots.Add(p.GetArrayElementAtIndex(i).objectReferenceValue);
        void AddRoot(UI_TreeNode n) { var h = n.GetComponent<UI_TreeConnectHandler>(); if (!roots.Contains(h)) roots.Add(h); }
        AddRoot(dashNodes[0]); AddRoot(shardNodes[0]);
        p.arraySize = roots.Count;
        for (int i = 0; i < roots.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = roots[i];
        soTree.ApplyModifiedProperties();

        Canvas.ForceUpdateCanvases();
        dashNodes[0].GetComponent<UI_TreeConnectHandler>().UpdateAllConnections();
        shardNodes[0].GetComponent<UI_TreeConnectHandler>().UpdateAllConnections();

        EditorUtility.SetDirty(tree);
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] Dash + TimeShard 两条分支已建（各 5 节点 + 连线 + 前置/互斥）。Dash 根默认解锁。");
    }

    // 种一条分支的 5 个 SkillDataSO（非破坏式），返回与 BuildBranch 同序的数组。
    private static SkillDataSO[] SeedBranchAssets(string sub, SkillType type,
        (string name, string desc, SkillUpgradeType up, bool def, int cost)[] defs,
        System.Collections.Generic.List<Sprite> icons)
    {
        EnsureFolder(SkillDataDir + "/" + sub);
        var res = new SkillDataSO[defs.Length];
        for (int i = 0; i < defs.Length; i++)
        {
            string path = $"{SkillDataDir}/{sub}/Skill data - {defs[i].name}.asset";
            var so = LoadOrCreate<SkillDataSO>(path);
            so.displayName = defs[i].name;
            so.description = defs[i].desc;
            so.cost = defs[i].cost;
            so.unlockedByDefault = defs[i].def;
            so.skillType = type;
            so.upgradeData = new UpgradeData { upgradeType = defs[i].up, cooldown = 1f, damageScaleData = new DamageScaleData() };
            so.icon = icons.Count > 0 ? icons[(i * 7) % icons.Count] : null;
            EditorUtility.SetDirty(so);
            res[i] = so;
        }
        AssetDatabase.SaveAssets();
        return res;
    }

    // 在面板上建一条标准 5 节点分支（根→左/右子→各 1 孙），含连线与前置/互斥，返回节点数组。
    private static UI_TreeNode[] BuildBranch(RectTransform panel, SkillDataSO[] s, Vector2 rootPos)
    {
        var nodes = new UI_TreeNode[5];
        for (int i = 0; i < 5; i++)
            nodes[i] = CreateTreeNode(panel, s[i]).GetComponent<UI_TreeNode>();

        LinkParent(nodes[0], new[] { (nodes[1], NodeDirectionType.DownLeft), (nodes[2], NodeDirectionType.DownRight) });
        LinkParent(nodes[1], new[] { (nodes[3], NodeDirectionType.Down) });
        LinkParent(nodes[2], new[] { (nodes[4], NodeDirectionType.Down) });

        nodes[0].GetComponent<RectTransform>().anchoredPosition = rootPos;

        var empty = new UI_TreeNode[0];
        nodes[0].neededNodes = empty;             nodes[0].conflictNodes = empty;
        nodes[1].neededNodes = new[] { nodes[0] };nodes[1].conflictNodes = new[] { nodes[2] };
        nodes[2].neededNodes = new[] { nodes[0] };nodes[2].conflictNodes = new[] { nodes[1] };
        nodes[3].neededNodes = new[] { nodes[1] };nodes[3].conflictNodes = empty;
        nodes[4].neededNodes = new[] { nodes[2] };nodes[4].conflictNodes = empty;
        foreach (var n in nodes) EditorUtility.SetDirty(n);
        return nodes;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        string leaf = Path.GetFileName(folder);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    private static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    // ============================ §12 投剑 SwordThrow ============================
    private const string Sword1TexPath           = "Assets/Art/VFX/sword_1.png";
    private const string Sword2TexPath           = "Assets/Art/VFX/sword_2.png";
    private const string SwordControllerPath     = "Assets/animations/Skills/SkillObject_Sword.controller";
    private const string SwordIdleAnimPath       = "Assets/animations/Skills/skillObjectSwordIdle.anim";
    private const string SwordRegularPrefabPath  = SkillsPrefabDir + "/SkillObject_SwordRegular.prefab";
    private const string SwordPiercePrefabPath   = SkillsPrefabDir + "/SkillObject_SwordPierce.prefab";
    private const string SwordSpinPrefabPath      = SkillsPrefabDir + "/SkillObject_SwordSpin.prefab";
    private const string SwordBouncePrefabPath    = SkillsPrefabDir + "/SkillObject_SwordBounce.prefab";
    private const string TrajectoryDotPrefabPath = SkillsPrefabDir + "/SkillObject_TrajectoryDot.prefab";

    // 建 4 个投剑实体预制体（常规/穿刺/旋转/弹跳）+ 轨迹预测点预制体。
    [MenuItem("Tools/MCP Tuning/§12 - Build Sword Prefabs + Trajectory Dot")]
    public static void BuildSwordPrefabsAndDot()
    {
        // 用教程的剑模型 + 旋转动画控制器（idle 静态剑 / spin 旋转剑，源自 Player_Graphics_Edited）
        var swordCtrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(SwordControllerPath);
        if (swordCtrl == null)
            Debug.LogWarning($"[MCP] 未找到剑动画控制器 {SwordControllerPath}（先导入 Player_Graphics_Edited + 剑动画/控制器）；剑将无模型/旋转动画。");

        LayerMask enemyMask = ResolveEnemyLayerMask();
        EnsureFolder(SkillsPrefabDir);

        BuildOneSword<SkillObject_Sword>("SkillObject_SwordRegular", SwordRegularPrefabPath, swordCtrl, enemyMask);
        BuildOneSword<SkillObject_SwordPierce>("SkillObject_SwordPierce", SwordPiercePrefabPath, swordCtrl, enemyMask);
        BuildOneSword<SkillObject_SwordSpin>("SkillObject_SwordSpin", SwordSpinPrefabPath, swordCtrl, enemyMask);
        BuildOneSword<SkillObject_SwordBounce>("SkillObject_SwordBounce", SwordBouncePrefabPath, swordCtrl, enemyMask);

        BuildTrajectoryDot();

        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] 已用教程剑模型 + 旋转动画控制器重建 4 个剑预制体 + 轨迹点（enemyMask={enemyMask.value}）。再跑 §12 - Attach Sword Skill (Player)。");
    }

    private static void BuildOneSword<T>(string name, string path, UnityEditor.Animations.AnimatorController swordCtrl, LayerMask enemyMask) where T : SkillObject_Base
    {
        var go = new GameObject(name, typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(T));
        var rb = go.GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3.5f;

        var col = go.GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.3f;

        // 图形/动画子物体：旋转 135° 使刀锋朝 transform.right（飞行方向）；自带 Animator
        // （idle 静态剑 / spin 旋转剑），由 SkillObject_SwordSpin/Bounce 的 anim?.SetTrigger("spin") 驱动。对齐教程剑预制体。
        var gfx = new GameObject("Animator", typeof(SpriteRenderer), typeof(Animator));
        gfx.transform.SetParent(go.transform, false);
        gfx.transform.localEulerAngles = new Vector3(0, 0, 135f);
        var sr = gfx.GetComponent<SpriteRenderer>();
        sr.sortingOrder = 35;
        sr.sprite = FirstSpriteOf(SwordIdleAnimPath);   // 编辑期预览（运行时由动画驱动）
        gfx.GetComponent<Animator>().runtimeAnimatorController = swordCtrl;

        var so = new SerializedObject(go.GetComponent<T>());
        so.FindProperty("whatIsEnemy").intValue = enemyMask.value;
        so.FindProperty("checkRadius").floatValue = 1f;
        so.ApplyModifiedProperties();

        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    // 取某序列帧动画的首帧 Sprite（给剑预制体一个编辑期预览图；运行时由 Animator 驱动）。
    private static Sprite FirstSpriteOf(string clipPath)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null) return null;
        foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            if (b.propertyName == "m_Sprite")
            {
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, b);
                if (keys != null && keys.Length > 0) return keys[0].value as Sprite;
            }
        return null;
    }

    private static void BuildTrajectoryDot()
    {
        var go = new GameObject("SkillObject_TrajectoryDot", typeof(SpriteRenderer));
        go.transform.localScale = Vector3.one * 0.2f;
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        sr.color = new Color(0.85f, 0.8f, 0.8f, 0.7f);
        sr.sortingOrder = 30;
        PrefabUtility.SaveAsPrefabAsset(go, TrajectoryDotPrefabPath);
        Object.DestroyImmediate(go);
    }

    // 给 Player 预制体加 Skill_SwordThrow 子物体并接好 4 剑 + 轨迹点预制体。
    [MenuItem("Tools/MCP Tuning/§12 - Attach Sword Skill (Player)")]
    public static void AttachSwordSkill()
    {
        var swordRegular = AssetDatabase.LoadAssetAtPath<GameObject>(SwordRegularPrefabPath);
        var swordPierce  = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPiercePrefabPath);
        var swordSpin    = AssetDatabase.LoadAssetAtPath<GameObject>(SwordSpinPrefabPath);
        var swordBounce  = AssetDatabase.LoadAssetAtPath<GameObject>(SwordBouncePrefabPath);
        var dot          = AssetDatabase.LoadAssetAtPath<GameObject>(TrajectoryDotPrefabPath);
        if (swordRegular == null || dot == null)
            Debug.LogWarning("[MCP] 剑/轨迹点预制体缺失，请先跑 §12 - Build Sword Prefabs + Trajectory Dot（缺的字段将留空）。");

        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (root == null) { Debug.LogError($"[MCP] 找不到玩家预制体：{PlayerPrefabPath}"); return; }

        if (root.GetComponent<Game.Player.Player_SkillManager>() == null)
            root.AddComponent<Game.Player.Player_SkillManager>();

        var swordGo = FindChildByName(root.transform, "Skill_SwordThrow");
        if (swordGo == null)
        {
            swordGo = new GameObject("Skill_SwordThrow");
            swordGo.transform.SetParent(root.transform, false);
            swordGo.AddComponent<Skill_SwordThrow>();
        }

        var so = new SerializedObject(swordGo.GetComponent<Skill_SwordThrow>());
        void Set(string field, Object val) { var p = so.FindProperty(field); if (p != null) p.objectReferenceValue = val; }
        Set("swordPrefab", swordRegular);
        Set("pierceSwordPrefab", swordPierce);
        Set("spinSwordPrefab", swordSpin);
        Set("bounceSwordPrefab", swordBounce);
        Set("predictionDot", dot);
        so.ApplyModifiedProperties();

        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[MCP] Player 预制体已挂 Skill_SwordThrow 子物体并接好 4 剑 + 轨迹点预制体。请手动试玩验收。");
    }

    // 种 SwordThrow 分支（基础 + 穿刺/旋转/弹跳 三互斥变体）并在技能树上建节点 + 连线 + 前置/互斥。
    [MenuItem("Tools/MCP Tuning/§12 - Build Sword Branch")]
    public static void BuildSwordBranch()
    {
        var tree = Object.FindFirstObjectByType<UI_SkillTree>();
        if (tree == null) { Debug.LogError("[MCP] 无 UI_SkillTree，先跑 Build Skill Tree (Scaffold + Nodes)"); return; }

        // 幂等：先删掉已存在的 SwordThrow 分支节点（便于重跑），其在 parentNodes 中的句柄随后按 null 过滤
        string[] swordNames = { "Sword Throw", "Pierce Sword", "Spin Sword", "Bounce Sword" };
        foreach (var n in tree.GetComponentsInChildren<UI_TreeNode>(true))
            if (n.skillData != null && System.Array.IndexOf(swordNames, n.skillData.displayName) >= 0)
                Object.DestroyImmediate(n.gameObject);

        var panel = tree.GetComponent<RectTransform>();

        var icons = new System.Collections.Generic.List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(SkillIconsPath))
            if (a is Sprite sp) icons.Add(sp);
        icons.Sort((x, y) => string.CompareOrdinal(x.name, y.name));

        var defs = new (string name, string desc, SkillUpgradeType up, bool def, int cost)[]
        {
            ("Sword Throw",  "Aim and throw a sword to damage enemies from range.", SkillUpgradeType.SwordThrow,        false, 1),
            ("Pierce Sword", "The sword pierces through several enemies.",          SkillUpgradeType.SwordThrow_Pierce, false, 1),
            ("Spin Sword",   "The sword spins at range like a chainsaw.",           SkillUpgradeType.SwordThrow_Spin,   false, 1),
            ("Bounce Sword", "The sword bounces between nearby enemies.",           SkillUpgradeType.SwordThrow_Bounce, false, 1),
        };

        var skills = SeedBranchAssets("SwordThrow", SkillType.SwordThrow, defs, icons);
        var nodes  = BuildVariantBranch(panel, skills, new Vector2(-620, -240));

        var soTree = new SerializedObject(tree);
        var p = soTree.FindProperty("parentNodes");
        var roots = new System.Collections.Generic.List<Object>();
        for (int i = 0; i < p.arraySize; i++)
        {
            var r = p.GetArrayElementAtIndex(i).objectReferenceValue;
            if (r != null) roots.Add(r);   // 过滤被删节点留下的空句柄
        }
        var h = nodes[0].GetComponent<UI_TreeConnectHandler>();
        if (!roots.Contains(h)) roots.Add(h);
        p.arraySize = roots.Count;
        for (int i = 0; i < roots.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = roots[i];
        soTree.ApplyModifiedProperties();

        Canvas.ForceUpdateCanvases();
        nodes[0].GetComponent<UI_TreeConnectHandler>().UpdateAllConnections();

        EditorUtility.SetDirty(tree);
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] SwordThrow 分支已建（基础 + 穿刺/旋转/弹跳 三互斥变体）。如与其他分支重叠，可在编辑器拖动根节点。");
    }

    // 一根 + N-1 互斥子节点的分支（基础技能 → 多个升级变体，全部需要根且互相互斥）。
    private static UI_TreeNode[] BuildVariantBranch(RectTransform panel, SkillDataSO[] s, Vector2 rootPos)
    {
        int count = s.Length;
        var nodes = new UI_TreeNode[count];
        for (int i = 0; i < count; i++)
            nodes[i] = CreateTreeNode(panel, s[i]).GetComponent<UI_TreeNode>();

        var dirs = new[] { NodeDirectionType.DownLeft, NodeDirectionType.Down, NodeDirectionType.DownRight };
        var links = new System.Collections.Generic.List<(UI_TreeNode, NodeDirectionType)>();
        for (int i = 1; i < count; i++) links.Add((nodes[i], dirs[(i - 1) % dirs.Length]));
        LinkParent(nodes[0], links.ToArray());

        nodes[0].GetComponent<RectTransform>().anchoredPosition = rootPos;

        var empty = new UI_TreeNode[0];
        nodes[0].neededNodes = empty; nodes[0].conflictNodes = empty;
        for (int i = 1; i < count; i++)
        {
            nodes[i].neededNodes = new[] { nodes[0] };
            var conflicts = new System.Collections.Generic.List<UI_TreeNode>();
            for (int j = 1; j < count; j++) if (j != i) conflicts.Add(nodes[j]);
            nodes[i].conflictNodes = conflicts.ToArray();
        }
        foreach (var nd in nodes) EditorUtility.SetDirty(nd);
        return nodes;
    }

    // 用普攻第一段的前摇帧建「投掷剑」动画，并在 Player.controller 加 SwordThrow 状态/参数/转换。
    // 只取 windup 帧（不含挥砍/命中），对齐用户要的"投掷前摇"。
    [MenuItem("Tools/MCP Tuning/§12 - Build SwordThrow Animation (Player)")]
    public static void BuildSwordThrowAnimation()
    {
        const string srcPath  = "Assets/animations/PlayerAnimations/PlayerBasicAttack_1.anim";
        const string clipPath = "Assets/animations/PlayerAnimations/PlayerThrowSword.anim";
        const string ctrlPath = "Assets/animations/Player.controller";
        const int windupFrames = 4;   // 普攻1的前 4 帧 = 抬剑前摇（命中事件在第 5 帧）

        var src = AssetDatabase.LoadAssetAtPath<AnimationClip>(srcPath);
        if (src == null) { Debug.LogError($"[MCP] 找不到 {srcPath}"); return; }

        // 取 basicAttack_1 的 m_Sprite PPtr 曲线，截前 windupFrames 帧
        var bindings = AnimationUtility.GetObjectReferenceCurveBindings(src);
        EditorCurveBinding spriteBinding = default;
        bool found = false;
        foreach (var b in bindings)
            if (b.propertyName == "m_Sprite") { spriteBinding = b; found = true; break; }
        if (!found) { Debug.LogError("[MCP] basicAttack_1 无 m_Sprite 曲线"); return; }

        var keys = AnimationUtility.GetObjectReferenceCurve(src, spriteBinding);
        int n = Mathf.Min(windupFrames, keys.Length);
        var newKeys = new ObjectReferenceKeyframe[n];
        for (int i = 0; i < n; i++)
            newKeys[i] = new ObjectReferenceKeyframe { time = i / 16f, value = keys[i].value };

        var clip = new AnimationClip { frameRate = 16 };
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, newKeys);
        var cs = AnimationUtility.GetAnimationClipSettings(clip);
        cs.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, cs);

        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null) AssetDatabase.DeleteAsset(clipPath);
        AssetDatabase.CreateAsset(clip, clipPath);

        // 写入 Player.controller（全限定，避免被项目自身的 AnimatorController MonoBehaviour 遮蔽）
        var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(ctrlPath);
        if (ctrl == null) { Debug.LogError($"[MCP] 找不到 {ctrlPath}"); return; }

        bool hasParam = false;
        foreach (var pr in ctrl.parameters) if (pr.name == AnimParam.SwordThrow) hasParam = true;
        if (!hasParam) ctrl.AddParameter(AnimParam.SwordThrow, AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;
        UnityEditor.Animations.AnimatorState state = null;
        foreach (var s in sm.states) if (s.state.name == "SwordThrow") state = s.state;
        if (state == null) state = sm.AddState("SwordThrow");
        state.motion = clip;

        // 幂等：清掉旧的 AnyState→SwordThrow 与 SwordThrow 出向转换
        foreach (var t in new System.Collections.Generic.List<UnityEditor.Animations.AnimatorStateTransition>(sm.anyStateTransitions))
            if (t.destinationState == state) sm.RemoveAnyStateTransition(t);
        foreach (var t in new System.Collections.Generic.List<UnityEditor.Animations.AnimatorStateTransition>(state.transitions))
            state.RemoveTransition(t);

        // AnyState → SwordThrow（SwordThrow==true）
        var toThrow = sm.AddAnyStateTransition(state);
        toThrow.AddCondition(AnimatorConditionMode.If, 0, AnimParam.SwordThrow);
        toThrow.hasExitTime = false; toThrow.duration = 0.05f; toThrow.canTransitionToSelf = false;

        // SwordThrow → Exit（SwordThrow==false）→ 回默认态
        var toExit = state.AddExitTransition();
        toExit.AddCondition(AnimatorConditionMode.IfNot, 0, AnimParam.SwordThrow);
        toExit.hasExitTime = false; toExit.duration = 0.05f;

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] PlayerThrowSword（{n} 帧前摇）+ SwordThrow 状态/参数/转换 已加入 Player.controller。请手动试玩验收投掷动作。");
    }

    // ============================ §12 时间残影 TimeEcho ============================
    private const string EchoAnimDir        = "Assets/animations/EchoAnimations";
    private const string EchoControllerPath = EchoAnimDir + "/SkillObject_TimeEcho.controller";
    private const string EchoPrefabPath     = SkillsPrefabDir + "/SkillObject_TimeEcho.prefab";

    // 建时间残影：克隆 Animator（idle + 3 段攻击链）+ 残影预制体 + 死亡 VFX（复用碎片爆炸）。
    // 残影攻击 clip 由玩家 3 段普攻的精灵序列复制而来（加 AttackTrigger/TryTerminate 事件，不污染玩家共享 clip）。
    [MenuItem("Tools/MCP Tuning/§12 - Build Time Echo Clone")]
    public static void BuildTimeEchoClone()
    {
        LayerMask enemyMask = ResolveEnemyLayerMask();
        EnsureFolder(EchoAnimDir);

        // 1) 残影攻击动画：复制玩家 3 段普攻的 m_Sprite 曲线 → 残影专属 clip + 攻击/终结事件
        var attackClips = new AnimationClip[3];
        for (int i = 0; i < 3; i++)
            attackClips[i] = BuildEchoAttackClip(
                $"Assets/animations/PlayerAnimations/PlayerBasicAttack_{i + 1}.anim",
                $"{EchoAnimDir}/EchoAttack_{i + 1}.anim", i + 1);

        var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/animations/PlayerAnimations/Idle.anim");
        if (idleClip == null) { Debug.LogError("[MCP] 缺 Idle.anim"); return; }

        // 2) 克隆 Animator：idle(默认) + 3 段攻击链（canAttack 进链，TryTerminate 末帧定生死）
        var ctrl = BuildEchoController(idleClip, attackClips);

        // 3) 死亡 VFX：复用碎片爆炸序列帧爆发
        var deathVfx = AssetDatabase.LoadAssetAtPath<GameObject>(ShardExplosionPrefabPath);
        if (deathVfx == null) Debug.LogWarning("[MCP] 缺 VFX_ShardExplosion，残影死亡无特效（先跑 §11 - Build Shard VFX + Object Prefab）。");

        // 4) 残影预制体
        BuildEchoPrefab(ctrl, idleClip, deathVfx, enemyMask);

        AssetDatabase.SaveAssets();
        Debug.Log("[MCP] 时间残影已建：克隆 Animator(idle + 3 段攻击链) + 残影预制体 + 死亡VFX。再跑 §12 - Wire Time Echo Upgrades 与 §12 - Attach Time Echo Skill (Player)。");
    }

    // 复制某玩家普攻 clip 的精灵序列到残影 clip，并加 AttackTrigger(命中帧) + TryTerminate(index)(末帧) 动画事件。
    private static AnimationClip BuildEchoAttackClip(string srcPath, string dstPath, int index)
    {
        var src = AssetDatabase.LoadAssetAtPath<AnimationClip>(srcPath);
        if (src == null) { Debug.LogError($"[MCP] 找不到 {srcPath}"); return null; }

        EditorCurveBinding spriteBinding = default; bool found = false;
        foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(src))
            if (b.propertyName == "m_Sprite") { spriteBinding = b; found = true; break; }
        if (!found) { Debug.LogError($"[MCP] {srcPath} 无 m_Sprite 曲线"); return null; }

        var keys = AnimationUtility.GetObjectReferenceCurve(src, spriteBinding);
        const float fps = 16f;
        var newKeys = new ObjectReferenceKeyframe[keys.Length];
        for (int i = 0; i < keys.Length; i++)
            newKeys[i] = new ObjectReferenceKeyframe { time = i / fps, value = keys[i].value };

        var clip = new AnimationClip { frameRate = fps };
        // 残影的 Animator 与 SpriteRenderer 同在"Animator"子物体上 → 绑定路径为空（指向 Animator 自身的 GameObject）
        var binding = new EditorCurveBinding { path = "", type = typeof(SpriteRenderer), propertyName = "m_Sprite" };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, newKeys);

        float clipLen = keys.Length / fps;
        float hitTime = Mathf.Max(0f, clipLen * 0.55f);                 // 命中事件 ≈ 挥砍中段
        float endTime = Mathf.Max(hitTime + 0.01f, clipLen - 1f / fps); // 终结事件落在末帧
        AnimationUtility.SetAnimationEvents(clip, new[]
        {
            new AnimationEvent { functionName = "AttackTrigger", time = hitTime },
            new AnimationEvent { functionName = "TryTerminate", time = endTime, intParameter = index },
        });

        var cs = AnimationUtility.GetAnimationClipSettings(clip);
        cs.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, cs);

        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(dstPath) != null) AssetDatabase.DeleteAsset(dstPath);
        AssetDatabase.CreateAsset(clip, dstPath);
        return clip;
    }

    private static UnityEditor.Animations.AnimatorController BuildEchoController(AnimationClip idleClip, AnimationClip[] attackClips)
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(EchoControllerPath) != null)
            AssetDatabase.DeleteAsset(EchoControllerPath);
        var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(EchoControllerPath);

        ctrl.AddParameter(AnimParam.CanAttack, AnimatorControllerParameterType.Bool);
        ctrl.AddParameter(AnimParam.EchoYVelocity, AnimatorControllerParameterType.Float);

        var sm = ctrl.layers[0].stateMachine;

        var idle = sm.AddState("idle");
        idle.motion = idleClip;
        sm.defaultState = idle;

        var a1 = sm.AddState("echoAttack_1"); a1.motion = attackClips[0];
        var a2 = sm.AddState("echoAttack_2"); a2.motion = attackClips[1];
        var a3 = sm.AddState("echoAttack_3"); a3.motion = attackClips[2];

        // idle → attack_1（canAttack==true 才进攻击链；不会攻击的残影/精灵恒在 idle 直到计时死亡）
        var toA1 = idle.AddTransition(a1);
        toA1.AddCondition(AnimatorConditionMode.If, 0, AnimParam.CanAttack);
        toA1.hasExitTime = false; toA1.duration = 0.05f;

        // 攻击链自动推进：1→2→3→idle（多重攻击档 TryTerminate(3) 会在 attack_3 末帧先一步结束残影）
        LinkOnExit(a1, a2);
        LinkOnExit(a2, a3);
        LinkOnExit(a3, idle);

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    private static void LinkOnExit(UnityEditor.Animations.AnimatorState from, UnityEditor.Animations.AnimatorState to)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = true; t.exitTime = 0.95f; t.duration = 0.05f;
    }

    private static void BuildEchoPrefab(UnityEditor.Animations.AnimatorController ctrl, AnimationClip idleClip, GameObject deathVfx, LayerMask enemyMask)
    {
        var root = new GameObject("SkillObject_TimeEcho",
            typeof(Rigidbody2D), typeof(CapsuleCollider2D),
            typeof(SkillObject_TimeEcho), typeof(SkillObject_Health));

        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) root.layer = playerLayer;   // 同 Player 层 → 敌人能侦测/攻击残影（与玩家本体碰撞在代码里 IgnoreCollision）
        root.tag = "Player";                              // Player 是内置 Tag，恒存在

        var rb = root.GetComponent<Rigidbody2D>();
        rb.gravityScale = 3.5f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        var col = root.GetComponent<CapsuleCollider2D>();

        // 图形子物体：Animator + SpriteRenderer + 攻击事件桥（残影做成淡蓝半透明）
        var gfx = new GameObject("Animator", typeof(SpriteRenderer), typeof(Animator), typeof(SkillObject_AnimationTriggers));
        gfx.transform.SetParent(root.transform, false);
        var sr = gfx.GetComponent<SpriteRenderer>();
        sr.color = new Color(0.6f, 0.8f, 1f, 0.65f);
        sr.sprite = FirstSpriteOf("Assets/animations/PlayerAnimations/Idle.anim");
        gfx.GetComponent<Animator>().runtimeAnimatorController = ctrl;

        // 直接照搬玩家本体的碰撞体(size/offset/direction) + 图形子物体偏移，避免残影穿地/错位
        // （残影与玩家共用 Player_Graphics 精灵，对齐同一套站位参数最稳）。
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        var pCol = playerPrefab != null ? playerPrefab.GetComponent<CapsuleCollider2D>() : null;
        if (pCol != null) { col.size = pCol.size; col.offset = pCol.offset; col.direction = pCol.direction; }
        else { col.size = new Vector2(1f, 1.95f); col.offset = new Vector2(0f, -0.32f); }

        var pSr = playerPrefab != null ? playerPrefab.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (pSr != null)
        {
            gfx.transform.localPosition = pSr.transform.localPosition;
            gfx.transform.localScale = pSr.transform.localScale;
            sr.sortingOrder = pSr.sortingOrder - 1; // 略在玩家之下
        }
        else sr.sortingOrder = 9;

        // wisp 拖尾：独立子物体（化精灵时开），不在 Animator 子物体下（那个会被关掉）
        var trailGo = new GameObject("WispTrail", typeof(TrailRenderer));
        trailGo.transform.SetParent(root.transform, false);
        var trail = trailGo.GetComponent<TrailRenderer>();
        trail.time = 0.4f; trail.startWidth = 0.4f; trail.endWidth = 0f;
        trail.sortingOrder = 8;
        trail.material = new Material(Shader.Find("Sprites/Default"));
        trail.startColor = new Color(0.6f, 0.85f, 1f, 0.85f);
        trail.endColor = new Color(0.6f, 0.85f, 1f, 0f);

        // 攻击检测原点（残影面朝目标，前方 0.6）
        var tc = new GameObject("TargetCheck");
        tc.transform.SetParent(root.transform, false);
        tc.transform.localPosition = new Vector3(0.6f, 0f, 0f);

        var soEcho = new SerializedObject(root.GetComponent<SkillObject_TimeEcho>());
        soEcho.FindProperty("whatIsEnemy").intValue = enemyMask.value;
        soEcho.FindProperty("targetCheck").objectReferenceValue = tc.transform;
        soEcho.FindProperty("checkRadius").floatValue = 1.2f;
        soEcho.FindProperty("onDeathVfx").objectReferenceValue = deathVfx;
        soEcho.FindProperty("whatIsGround").intValue = ResolveGroundMask().value;
        soEcho.ApplyModifiedProperties();

        var soHp = new SerializedObject(root.GetComponent<SkillObject_Health>());
        var mh = soHp.FindProperty("maxHealth"); if (mh != null) mh.floatValue = 100f;
        soHp.ApplyModifiedProperties();

        EnsureFolder(SkillsPrefabDir);
        PrefabUtility.SaveAsPrefabAsset(root, EchoPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static LayerMask ResolveGroundMask()
    {
        var pc = Object.FindFirstObjectByType<Game.Player.PlayerController>();
        if (pc != null)
        {
            var p = new SerializedObject(pc).FindProperty("groundLayer");
            if (p != null) return (LayerMask)p.intValue;
        }
        int g = LayerMask.NameToLayer("Ground");
        return g >= 0 ? (LayerMask)(1 << g) : (LayerMask)0;
    }

    // --------------------------- §12 残影消失烟雾 VFX ---------------------------
    // 把导入的 12 帧烟雾（Assets/Art/VFX/SmokeCloud/Smoke VFX B1..B12）打包成一次性序列帧 VFX 预制体
    // （VFX_SpriteSheetPlayer 播完自毁），并接到残影预制体的 onDeathVfx —— 取代原先复用的碎片爆炸，
    // 让残影消失为"一团烟雾"。残影"被打第一下即消失"由代码 SkillObject_Health.TakeDamage 负责。
    private const string SmokeCloudDir = "Assets/Art/VFX/SmokeCloud";
    private const string EchoVanishVfxPrefabPath = VfxPrefabDir + "/VFX_TimeEchoVanish.prefab";

    [MenuItem("Tools/MCP Tuning/§12 - Build Time Echo Vanish VFX")]
    public static void BuildTimeEchoVanishVfx()
    {
        // 1. 收集 12 帧烟雾（每帧独立 PNG），按文件名尾部数字排序 B1..B12（防字符串排序把 B10 排到 B1 后）
        var entries = new System.Collections.Generic.List<(int order, Sprite sprite)>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SmokeCloudDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Sprite sp = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a is Sprite s) { sp = s; break; }
            if (sp == null) continue;
            entries.Add((ExtractTrailingInt(System.IO.Path.GetFileNameWithoutExtension(path)), sp));
        }
        if (entries.Count == 0)
        {
            Debug.LogError($"[MCP] 烟雾帧缺失：{SmokeCloudDir}（确认 12 张 Smoke VFX B*.png 已拷入并 Refresh）");
            return;
        }
        entries.Sort((a, b) => a.order.CompareTo(b.order));
        var frames = entries.ConvertAll(e => e.sprite).ToArray();

        // 2. 组装 GameObject：SpriteRenderer + 一次性序列帧播放器（播完自毁）
        var go = new GameObject("VFX_TimeEchoVanish", typeof(SpriteRenderer), typeof(VFX_SpriteSheetPlayer));
        go.transform.localScale = Vector3.one * 1.5f;      // 对齐教程 VFX_SmokeCloud 根缩放（烟雾 PPU 32）
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = 50;                              // 盖在角色/残影之上
        sr.color = new Color(0.75f, 0.9f, 1f, 1f);         // 微染时间残影的青蓝调，与分身呼应
        var player = go.GetComponent<VFX_SpriteSheetPlayer>();
        player.SetFrames(frames);
        var soP = new SerializedObject(player);
        var fr = soP.FindProperty("frameRate"); if (fr != null) fr.floatValue = 15f; // 对齐教程 anim 采样率
        soP.ApplyModifiedProperties();

        // 3. 存成预制体
        EnsureFolder(VfxPrefabDir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, EchoVanishVfxPrefabPath);
        Object.DestroyImmediate(go);

        // 4. 接到残影预制体的 onDeathVfx（改预制体资产：LoadPrefabContents→改→SaveAsPrefabAsset；
        //    切勿对预制体实例用 update_component，会新增重复组件，见 CLAUDE.md §12 踩坑）
        var contents = PrefabUtility.LoadPrefabContents(EchoPrefabPath);
        var echo = contents != null ? contents.GetComponent<SkillObject_TimeEcho>() : null;
        if (echo != null)
        {
            var soEcho = new SerializedObject(echo);
            var p = soEcho.FindProperty("onDeathVfx");
            if (p != null) { p.objectReferenceValue = prefab; soEcho.ApplyModifiedProperties(); }
            PrefabUtility.SaveAsPrefabAsset(contents, EchoPrefabPath);
        }
        if (contents != null) PrefabUtility.UnloadPrefabContents(contents);

        Debug.Log($"[MCP] 残影消失烟雾 VFX 已生成（{frames.Length} 帧）：{EchoVanishVfxPrefabPath}；已接到残影 onDeathVfx（取代碎片爆炸）。");
    }

    // 取文件名尾部连续数字（"Smoke VFX B12" → 12），把分帧 PNG 排成正确播放序。
    private static int ExtractTrailingInt(string s)
    {
        int i = s.Length;
        while (i > 0 && char.IsDigit(s[i - 1])) i--;
        return i < s.Length && int.TryParse(s.Substring(i), out int n) ? n : 0;
    }

    // --------------------------- §12 领域刷屏档减速调参 ---------------------------
    // 把 EchoSpam/ShardSpam 对域内敌人的减速从教程的 100%(完全定身，animator.speed→0 连死亡动画都冻住) 降到 80%，
    // 让敌人仍能缓慢移动/攻击（用户取向）。改 Player 预制体上 Skill_DomainExpansion 的两个序列化值（运行时取此值）。
    [MenuItem("Tools/MCP Tuning/§12 - Set Domain Spam Slow 80%")]
    public static void SetDomainSpamSlow()
    {
        var contents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        var domain = contents != null ? contents.GetComponentInChildren<Skill_DomainExpansion>(true) : null;
        if (domain == null)
        {
            if (contents != null) PrefabUtility.UnloadPrefabContents(contents);
            Debug.LogError("[MCP] Player 预制体下找不到 Skill_DomainExpansion，请先跑 §12 - Attach Domain Skill (Player)。");
            return;
        }
        var so = new SerializedObject(domain);
        var echo = so.FindProperty("echoCastDomainSlow");
        var shard = so.FindProperty("shardCastDomainSlow");
        if (echo != null) echo.floatValue = 0.8f;
        if (shard != null) shard.floatValue = 0.8f;
        so.ApplyModifiedProperties();
        PrefabUtility.SaveAsPrefabAsset(contents, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
        Debug.Log("[MCP] 领域刷屏档（Echo/Shard Spam）减速已设为 80%：域内敌人不再完全定身，仍可缓慢移动/攻击。");
    }

    // 把 §10 的 5 个 Time Echo 节点 SkillDataSO 的 upgradeData 重映射到对应升级档（之前全是 None=空操作）。
    [MenuItem("Tools/MCP Tuning/§12 - Wire Time Echo Upgrades")]
    public static void WireTimeEchoUpgrades()
    {
        var map = new (string name, SkillUpgradeType up)[]
        {
            ("Time Echo",       SkillUpgradeType.TimeEcho),              // 基础召唤（不攻击的诱饵）
            ("Timeless Attack", SkillUpgradeType.TimeEcho_MultiAttack),  // 多段攻击
            ("Quick Thinking",  SkillUpgradeType.TimeEcho_CooldownWisp), // 化精灵减全技能 CD
            ("Healing Wisp",    SkillUpgradeType.TimeEcho_HealWisp),     // 化精灵按承伤回血
            ("Cleanse",         SkillUpgradeType.TimeEcho_CleanseWisp),  // 化精灵额外清负面状态
        };
        int n = 0;
        foreach (var (name, up) in map)
        {
            string path = $"{SkillDataDir}/Skill data - {name}.asset";
            var so = AssetDatabase.LoadAssetAtPath<SkillDataSO>(path);
            if (so == null) { Debug.LogWarning($"[MCP] 缺 {path}"); continue; }
            so.skillType = SkillType.TimeEcho;
            if (so.upgradeData == null) so.upgradeData = new UpgradeData();
            so.upgradeData.upgradeType = up;
            if (so.upgradeData.cooldown <= 0f) so.upgradeData.cooldown = 8f;
            if (so.upgradeData.damageScaleData == null) so.upgradeData.damageScaleData = new DamageScaleData();
            EditorUtility.SetDirty(so);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] 已重映射 {n}/5 个 Time Echo 节点 upgradeData（点树节点即生效，不再空操作）。");
    }

    // §12 修复：§10 的占位脚手架把 Time Echo 树接反了——根成了 Healing Wisp(治疗)，基础 Time Echo 诱饵反被埋成
    // 叶子(前置链 Healing Wisp→Cleanse→Time Echo)，导致"想放普通 E 诱饵必须先点治疗"。这里把这棵树重接成
    // 正常顺序：基础召唤当根 → 左攻击 / 右精灵分支；重设前置(neededNodes)/互斥(conflictNodes) + 重排节点位 +
    // 重连线，并把 parentNodes 的本树根从 Healing Wisp 换成 Time Echo。目标拓扑：
    //            Time Echo (根)
    //           /          \
    //   Timeless Attack   Healing Wisp
    //                      /          \
    //                 Cleanse     Quick Thinking   (末端两精灵互斥)
    [MenuItem("Tools/MCP Tuning/§12 - Fix Time Echo Tree Order")]
    public static void FixTimeEchoTreeOrder()
    {
        if (EditorApplication.isPlaying)
        { Debug.LogWarning("[MCP] 请先退出 Play 模式再执行——运行时对场景的改动不会保存。"); return; }

        var tree = Object.FindFirstObjectByType<UI_SkillTree>();
        if (tree == null) { Debug.LogError("[MCP] 无 UI_SkillTree，先跑脚手架"); return; }
        var nodes = tree.GetComponentsInChildren<UI_TreeNode>(true);

        UI_TreeNode Find(string display)
        {
            foreach (var n in nodes)
                if (n.skillData != null && n.skillData.displayName == display) return n;
            return null;
        }

        var timeEcho    = Find("Time Echo");       // 基础诱饵 → 新根
        var timelessAtk = Find("Timeless Attack"); // 攻击
        var healWisp    = Find("Healing Wisp");    // 回血精灵（精灵分支入口）
        var cleanse     = Find("Cleanse");         // 净化精灵
        var quickThink  = Find("Quick Thinking");  // 减CD精灵
        if (timeEcho == null || timelessAtk == null || healWisp == null || cleanse == null || quickThink == null)
        { Debug.LogError("[MCP] 缺 Time Echo 树节点，请先跑 Build Skill Tree + §11/§12 接线"); return; }

        var echoNodes = new[] { timeEcho, timelessAtk, healWisp, cleanse, quickThink };

        // 1) 清掉这 5 个节点上的旧连线（"Connection" 子物体 + 句柄数组），避免残留/错位的线
        foreach (var n in echoNodes) ClearTreeConnections(n);

        // 2) 重设前置/互斥：基础召唤当根；攻击与精灵分支各只需根；末端两精灵(净化/减CD)互斥
        var empty = new UI_TreeNode[0];
        timeEcho.neededNodes    = empty;              timeEcho.conflictNodes    = empty;
        timelessAtk.neededNodes = new[] { timeEcho }; timelessAtk.conflictNodes = empty;
        healWisp.neededNodes    = new[] { timeEcho }; healWisp.conflictNodes    = empty;
        cleanse.neededNodes     = new[] { healWisp }; cleanse.conflictNodes     = new[] { quickThink };
        quickThink.neededNodes  = new[] { healWisp }; quickThink.conflictNodes  = new[] { cleanse };

        // 3) 节点位置 + 重连线（子位置由父连线方向/长度自动推导，只需定根位）
        timeEcho.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 300);
        LinkParent(timeEcho, new[] { (timelessAtk, NodeDirectionType.DownLeft), (healWisp, NodeDirectionType.DownRight) });
        LinkParent(healWisp, new[] { (cleanse, NodeDirectionType.DownLeft), (quickThink, NodeDirectionType.DownRight) });

        // 4) parentNodes：保留别树根(Dash/Shard/Sword)，把本树根从 Healing Wisp 换成 Time Echo
        var echoHandlers = new System.Collections.Generic.HashSet<Object>();
        foreach (var n in echoNodes) echoHandlers.Add(n.GetComponent<UI_TreeConnectHandler>());
        var soTree = new SerializedObject(tree);
        var p = soTree.FindProperty("parentNodes");
        var kept = new System.Collections.Generic.List<Object>();
        for (int i = 0; i < p.arraySize; i++)
        {
            var v = p.GetArrayElementAtIndex(i).objectReferenceValue;
            if (v != null && !echoHandlers.Contains(v)) kept.Add(v);   // 别树的根照留
        }
        kept.Add(timeEcho.GetComponent<UI_TreeConnectHandler>());       // 本树新根
        p.arraySize = kept.Count;
        for (int i = 0; i < kept.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = kept[i];
        soTree.ApplyModifiedProperties();

        // 5) 刷新布局
        Canvas.ForceUpdateCanvases();
        timeEcho.GetComponent<UI_TreeConnectHandler>().UpdateAllConnections();

        foreach (var n in nodes) EditorUtility.SetDirty(n);
        EditorUtility.SetDirty(tree);
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] Time Echo 树已正序：根=Time Echo(基础诱饵) → 左 Timeless Attack(攻击) / 右 Healing Wisp → (Cleanse 净化 ⟷ Quick Thinking 减CD 互斥)。点第一颗即可放普通 E 诱饵。");
    }

    // 清掉某节点上挂着的连线（"Connection" 子物体）并复位句柄数组，供重接树时去除旧线。
    private static void ClearTreeConnections(UI_TreeNode node)
    {
        var rt = node.GetComponent<RectTransform>();
        for (int i = rt.childCount - 1; i >= 0; i--)
        {
            var ch = rt.GetChild(i);
            if (ch.name == "Connection") Object.DestroyImmediate(ch.gameObject);
        }
        node.GetComponent<UI_TreeConnectHandler>().Configure(new UI_TreeConnectDetails[0], new UI_TreeConnection[0]);
    }

    // 给 Player 预制体加 Skill_TimeEcho 子物体并接好残影预制体。
    [MenuItem("Tools/MCP Tuning/§12 - Attach Time Echo Skill (Player)")]
    public static void AttachTimeEchoSkill()
    {
        var echoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EchoPrefabPath);
        if (echoPrefab == null)
            Debug.LogWarning("[MCP] 残影预制体缺失，请先跑 §12 - Build Time Echo Clone（timeEchoPrefab 留空）。");

        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (root == null) { Debug.LogError($"[MCP] 找不到玩家预制体：{PlayerPrefabPath}"); return; }

        if (root.GetComponent<Game.Player.Player_SkillManager>() == null)
            root.AddComponent<Game.Player.Player_SkillManager>();

        var echoGo = FindChildByName(root.transform, "Skill_TimeEcho");
        if (echoGo == null)
        {
            echoGo = new GameObject("Skill_TimeEcho");
            echoGo.transform.SetParent(root.transform, false);
            echoGo.AddComponent<Skill_TimeEcho>();
        }
        if (echoPrefab != null)
        {
            var so = new SerializedObject(echoGo.GetComponent<Skill_TimeEcho>());
            var p = so.FindProperty("timeEchoPrefab");
            if (p != null) { p.objectReferenceValue = echoPrefab; so.ApplyModifiedProperties(); }
        }

        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[MCP] Player 预制体已挂 Skill_TimeEcho 子物体并接好残影预制体。请手动试玩验收。");
    }

    // ============================ §12 领域展开 ============================
    private const string DomainPrefabPath = SkillsPrefabDir + "/SkillObject_DomainExpansion.prefab";
    private const string DomainCircleTexPath = "Assets/Art/VFX/DomainCircle.png";
    private const string DomainMatPath = "Assets/Art/VFX/DomainDark.mat";

    // 无光 sprite 材质：直接渲染 颜色×透明度，绕开 URP 2D 灯光（Chest 排序层可能没有 2D 灯照到→Sprite-Lit 会渲染成全黑/不可见）。
    private static Material EnsureDomainMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(DomainMatPath);
        if (existing != null) return existing;

        var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var mat = new Material(sh);
        EnsureFolder("Assets/Art/VFX");
        AssetDatabase.CreateAsset(mat, DomainMatPath);
        return mat;
    }

    // 生成（或复用）一张柔边实心白圆贴图，1 单位直径，供领域黑穹顶染色用（白底→tint 成近黑）。
    private static Sprite EnsureDomainCircleSprite()
    {
        // 每次重建都重新生成（覆盖同路径→GUID 不变），确保修正后的 alpha 生效
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color32[size * size];
        float rad = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - rad, dy = y + 0.5f - rad;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / rad;  // 0 中心 → 1 边缘
                // 内部实心(α1)，仅外 7% 羽化到 0。手写 smoothstep——
                // 注意 Unity 的 Mathf.SmoothStep(from,to,t) 返回 from~to 间的值，不能当 GLSL smoothstep 用！
                float tt = Mathf.Clamp01((d - 0.93f) / 0.07f);
                float a = 1f - (tt * tt * (3f - 2f * tt));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();

        EnsureFolder("Assets/Art/VFX");
        System.IO.File.WriteAllBytes(DomainCircleTexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(DomainCircleTexPath);

        var imp = (TextureImporter)AssetImporter.GetAtPath(DomainCircleTexPath);
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spritePixelsPerUnit = size;   // 256px / 256 PPU = 1 单位直径
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(DomainCircleTexPath);
    }

    // 建领域圈预制体：CircleCollider2D(trigger) + SkillObject_DomainExpansion + 半透明圆子物体（占位）。
    // 本体不造伤害，只进出触发器减速并随 localScale 从 0 扩张到 maxDomainSize；无 Rb（靠敌人刚体触发）。
    [MenuItem("Tools/MCP Tuning/§12 - Build Domain Prefab")]
    public static void BuildDomainPrefab()
    {
        LayerMask enemyMask = ResolveEnemyLayerMask();
        EnsureFolder(SkillsPrefabDir);

        var root = new GameObject("SkillObject_DomainExpansion",
            typeof(CircleCollider2D), typeof(SkillObject_DomainExpansion));

        var col = root.GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f; // 与 1 单位直径的圆图对齐（maxDomainSize 10 → 直径约 10 的穹顶）

        // 子物体：黑穹顶圆（柔边实心圆，随父 localScale 从 0 扩张）
        var circle = new GameObject("Circle", typeof(SpriteRenderer));
        circle.transform.SetParent(root.transform, false);
        var sr = circle.GetComponent<SpriteRenderer>();
        sr.sprite = EnsureDomainCircleSprite();
        sr.sharedMaterial = EnsureDomainMaterial(); // 无光材质：保证它直接出色、不被 URP 2D 灯光吃掉
        // 近黑、高不透明：罩住域内背景/地面；角色/敌人/血条/伤害数字渲染在其上（教程那种黑穹顶）
        sr.color = new Color(0.02f, 0.01f, 0.04f, 0.93f);
        // 排序层 BackGround<Ground<Chest<Enemy<Player<Default → 放 Chest 层：背景/地面之上、敌人/玩家之下
        sr.sortingLayerName = "Chest";
        sr.sortingOrder = 100;

        // 脚本字段（whatIsEnemy / targetCheck / checkRadius 在 SkillObject_Base 为 protected，经 SerializedObject 写）
        var so = new SerializedObject(root.GetComponent<SkillObject_DomainExpansion>());
        var wp = so.FindProperty("whatIsEnemy"); if (wp != null) wp.intValue = enemyMask.value;
        var tp = so.FindProperty("targetCheck"); if (tp != null) tp.objectReferenceValue = root.transform;
        var cp = so.FindProperty("checkRadius");  if (cp != null) cp.floatValue = 1f;
        so.ApplyModifiedProperties();

        PrefabUtility.SaveAsPrefabAsset(root, DomainPrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"[MCP] 已建领域圈预制体（占位半透明紫圆 + CircleCollider2D trigger，enemyMask={enemyMask.value}）。再跑 §12 - Build Domain Branch 与 Attach Domain Skill (Player)。");
    }

    // 种 Domain 分支（SlowingDown 基础 + Echo/Shard Spam 两互斥变体）并在技能树上建节点 + 连线 + 前置/互斥。
    [MenuItem("Tools/MCP Tuning/§12 - Build Domain Branch")]
    public static void BuildDomainBranch()
    {
        var tree = Object.FindFirstObjectByType<UI_SkillTree>();
        if (tree == null) { Debug.LogError("[MCP] 无 UI_SkillTree，先跑 Build Skill Tree (Scaffold + Nodes)"); return; }

        // 幂等：先删掉已存在的 Domain 分支节点（便于重跑），其在 parentNodes 中的句柄随后按 null 过滤
        string[] domainNames = { "Domain Expansion", "Echo Domain", "Shard Domain" };
        foreach (var n in tree.GetComponentsInChildren<UI_TreeNode>(true))
            if (n.skillData != null && System.Array.IndexOf(domainNames, n.skillData.displayName) >= 0)
                Object.DestroyImmediate(n.gameObject);

        var panel = tree.GetComponent<RectTransform>();

        var icons = new System.Collections.Generic.List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(SkillIconsPath))
            if (a is Sprite sp) icons.Add(sp);
        icons.Sort((x, y) => string.CompareOrdinal(x.name, y.name));

        var defs = new (string name, string desc, SkillUpgradeType up, bool def, int cost)[]
        {
            ("Domain Expansion", "Trap enemies in a slowing domain. You stay free to act.", SkillUpgradeType.Domain_SlowingDown, false, 1),
            ("Echo Domain",      "Levitate and flood the domain with time echoes.",          SkillUpgradeType.Domain_EchoSpam,    false, 1),
            ("Shard Domain",     "Levitate and rain time shards across the domain.",          SkillUpgradeType.Domain_ShardSpam,   false, 1),
        };

        var skills = SeedBranchAssets("Domain", SkillType.DomainExpansion, defs, icons);

        // 终极技：拉长冷却（SeedBranchAssets 默认 1s 太短）
        foreach (var s in skills) { s.upgradeData.cooldown = 20f; EditorUtility.SetDirty(s); }
        AssetDatabase.SaveAssets();

        var nodes = BuildVariantBranch(panel, skills, new Vector2(620, -240));

        var soTree = new SerializedObject(tree);
        var p = soTree.FindProperty("parentNodes");
        var roots = new System.Collections.Generic.List<Object>();
        for (int i = 0; i < p.arraySize; i++)
        {
            var r = p.GetArrayElementAtIndex(i).objectReferenceValue;
            if (r != null) roots.Add(r); // 过滤被删节点留下的空句柄
        }
        var h = nodes[0].GetComponent<UI_TreeConnectHandler>();
        if (!roots.Contains(h)) roots.Add(h);
        p.arraySize = roots.Count;
        for (int i = 0; i < roots.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = roots[i];
        soTree.ApplyModifiedProperties();

        Canvas.ForceUpdateCanvases();
        nodes[0].GetComponent<UI_TreeConnectHandler>().UpdateAllConnections();

        EditorUtility.SetDirty(tree);
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] Domain 分支已建（Slowing Down 根 + Echo/Shard Spam 两互斥变体，cooldown 20s）。如与其他分支重叠，可在编辑器拖动根节点。");
    }

    // 给 Player 预制体加 Skill_DomainExpansion 子物体并接好领域预制体。
    [MenuItem("Tools/MCP Tuning/§12 - Attach Domain Skill (Player)")]
    public static void AttachDomainSkill()
    {
        var domainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DomainPrefabPath);
        if (domainPrefab == null)
            Debug.LogWarning("[MCP] 领域预制体缺失，请先跑 §12 - Build Domain Prefab（domainPrefab 留空）。");

        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (root == null) { Debug.LogError($"[MCP] 找不到玩家预制体：{PlayerPrefabPath}"); return; }

        if (root.GetComponent<Game.Player.Player_SkillManager>() == null)
            root.AddComponent<Game.Player.Player_SkillManager>();

        var go = FindChildByName(root.transform, "Skill_DomainExpansion");
        if (go == null)
        {
            go = new GameObject("Skill_DomainExpansion");
            go.transform.SetParent(root.transform, false);
            go.AddComponent<Skill_DomainExpansion>();
        }
        if (domainPrefab != null)
        {
            var so = new SerializedObject(go.GetComponent<Skill_DomainExpansion>());
            var p = so.FindProperty("domainPrefab");
            if (p != null) { p.objectReferenceValue = domainPrefab; so.ApplyModifiedProperties(); }
        }

        // 顺手在预制体上设领域升空数值（不用 update_component——它会在场景实例上误加重复 Player 组件）
        var playerComp = root.GetComponent<Game.Player.Player>();
        if (playerComp != null)
        {
            var pso = new SerializedObject(playerComp);
            var rs  = pso.FindProperty("riseSpeed");       if (rs  != null) rs.floatValue  = 6f;
            var rmd = pso.FindProperty("riseMaxDistance");  if (rmd != null) rmd.floatValue = 2f;
            pso.ApplyModifiedProperties();
        }

        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[MCP] Player 预制体已挂 Skill_DomainExpansion 子物体 + 领域预制体，并设好升空数值(6/2)。请手动试玩验收。");
    }

    // 修复：之前用 update_component 设升空数值时，桥未匹配到预制体实例上的 Player，反而新加了一个游离的
    // 独立 Player 组件 → 玩家身上有两个 Player → 双状态机每帧各调一次 HandleGravity（重力翻倍：跳不高、被下拉）
    // + 双输入打架（战斗发飘/莫名减速）。此菜单删掉游离的那个，保留与预制体相连的。
    [MenuItem("Tools/MCP Tuning/§12 - Fix Player Duplicate Component")]
    public static void FixPlayerDuplicateComponent()
    {
        if (EditorApplication.isPlaying)
        { Debug.LogWarning("[MCP] 请先退出 Play 模式再执行。"); return; }

        var player = Object.FindFirstObjectByType<Game.Player.Player>();
        if (player == null) { Debug.LogError("[MCP] 场景里找不到 Player。"); return; }

        var comps = player.gameObject.GetComponents<Game.Player.Player>();
        if (comps.Length <= 1) { Debug.Log($"[MCP] Player 组件数 = {comps.Length}，无重复，无需处理。"); return; }

        // 保留与预制体相连的那个（GetCorrespondingObjectFromSource 非空）；都不相连则保留第一个
        Game.Player.Player keep = null;
        foreach (var c in comps)
            if (PrefabUtility.GetCorrespondingObjectFromSource(c) != null) { keep = c; break; }
        if (keep == null) keep = comps[0];

        int removed = 0;
        foreach (var c in comps)
            if (c != keep) { Object.DestroyImmediate(c, true); removed++; }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[MCP] 已删除 {removed} 个游离的重复 Player 组件（保留预制体连接的）。跳跃/移动异常应已修复。记得保存场景。");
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

    // ============================ §13 背包 / 物品（C1 数据层 demo） ============================
    private const string ItemDataDir = "Assets/Data/Items";
    private const string ItemIconAtlasPath = "Assets/Art/Items/TransparentIcons.png";
    private const string ItemPickupDir = "Assets/Prefabs/Items";
    private const string ItemPickupPrefabPath = ItemPickupDir + "/Object_ItemPickup.prefab";

    // 取图标图集里第 index 个精灵（按名字尾部数字 _0.._285 排序）。
    private static Sprite ItemIconAt(int index)
    {
        var sprites = new System.Collections.Generic.List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(ItemIconAtlasPath))
            if (a is Sprite sp) sprites.Add(sp);
        sprites.Sort((x, y) => ExtractTrailingInt(x.name).CompareTo(ExtractTrailingInt(y.name)));
        if (sprites.Count == 0) return null;
        return sprites[Mathf.Clamp(index, 0, sprites.Count - 1)];
    }

    // C1 一键 demo：示例物品 SO + Player 挂 Inventory_Player + 拾取物预制体 + 场景放 3 件，供试玩（运行时看 itemList）。
    [MenuItem("Tools/MCP Tuning/§13 - Build C1 Demo (Items + Inventory + Pickups)")]
    public static void BuildInventoryC1Demo()
    {
        int iconCount = 0;
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(ItemIconAtlasPath)) if (a is Sprite) iconCount++;

        // 1) 示例物品 SO（材料 / 装备 / 消耗品）
        EnsureFolder(ItemDataDir);
        var material = MakeItemSO<Game.Inventory.ItemDataSO>("Material - Iron Ore", "Iron Ore", Game.Inventory.ItemType.Material, 20, ItemIconAt(20));
        var sword = MakeItemSO<Game.Inventory.EquipmentDataSO>("Equipment - Iron Sword", "Iron Sword", Game.Inventory.ItemType.Weapon, 1, ItemIconAt(200));
        sword.modifiers = new Game.Inventory.ItemModifier[]
        {
            new Game.Inventory.ItemModifier { statType = StatType.Damage, value = 10 },
            new Game.Inventory.ItemModifier { statType = StatType.Strength, value = 3 },
        };
        EditorUtility.SetDirty(sword);
        var potion = MakeItemSO<Game.Inventory.ConsumableItemDataSO>("Consumable - Health Potion", "Health Potion", Game.Inventory.ItemType.Consumable, 10, ItemIconAt(0));
        AssetDatabase.SaveAssets();

        // 2) Player 预制体挂 Inventory_Player（4 装备槽：武器/护甲/饰品×2）
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (root == null) { Debug.LogError($"[MCP] 找不到玩家预制体：{PlayerPrefabPath}"); return; }
        var inv = root.GetComponent<Game.Inventory.Inventory_Player>();
        if (inv == null) inv = root.AddComponent<Game.Inventory.Inventory_Player>();
        inv.maxInventorySize = 20;
        inv.equipList = new System.Collections.Generic.List<Game.Inventory.Inventory_EquipmentSlot>
        {
            new Game.Inventory.Inventory_EquipmentSlot { slotType = Game.Inventory.ItemType.Weapon },
            new Game.Inventory.Inventory_EquipmentSlot { slotType = Game.Inventory.ItemType.Armor },
            new Game.Inventory.Inventory_EquipmentSlot { slotType = Game.Inventory.ItemType.Trinket },
            new Game.Inventory.Inventory_EquipmentSlot { slotType = Game.Inventory.ItemType.Trinket },
        };
        EditorUtility.SetDirty(inv);
        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);

        // 3) 拾取物预制体（触发器 + Object_ItemPickup，默认 potion）
        EnsureFolder(ItemPickupDir);
        var pickupGo = new GameObject("Object_ItemPickup", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Game.Inventory.Object_ItemPickup));
        var pcol = pickupGo.GetComponent<CircleCollider2D>(); pcol.isTrigger = true; pcol.radius = 0.5f;
        pickupGo.GetComponent<SpriteRenderer>().sortingOrder = 5;
        SetPickupItem(pickupGo, potion);
        var pickupPrefab = PrefabUtility.SaveAsPrefabAsset(pickupGo, ItemPickupPrefabPath);
        Object.DestroyImmediate(pickupGo);

        // 4) 场景里玩家附近放三件拾取物便于试玩
        var player = Object.FindFirstObjectByType<Game.Player.Player>();
        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;
        PlacePickupInstance(pickupPrefab, basePos + new Vector3(2f, 0.5f, 0f), material);
        PlacePickupInstance(pickupPrefab, basePos + new Vector3(3.2f, 0.5f, 0f), sword);
        PlacePickupInstance(pickupPrefab, basePos + new Vector3(4.4f, 0.5f, 0f), potion);
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        Debug.Log($"[MCP] §13 C1 demo 已建：图集 {iconCount} 图标；3 示例物品 SO（{ItemDataDir}）+ Player 挂 Inventory_Player（4 装备槽）+ 拾取物预制体 + 场景放 3 件。试玩：走过去拾取，运行时看 Player 的 Inventory_Player.itemList；图标可在 SO 改 index。");
    }

    private static T MakeItemSO<T>(string fileName, string itemName, Game.Inventory.ItemType type, int maxStack, Sprite icon) where T : Game.Inventory.ItemDataSO
    {
        string path = ItemDataDir + "/" + fileName + ".asset";
        var so = AssetDatabase.LoadAssetAtPath<T>(path);
        if (so == null) { so = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(so, path); }
        so.itemName = itemName; so.itemType = type; so.maxStackSize = maxStack; so.itemIcon = icon;
        EditorUtility.SetDirty(so);
        return so;
    }

    private static void SetPickupItem(GameObject pickupGo, Game.Inventory.ItemDataSO data)
    {
        var so = new SerializedObject(pickupGo.GetComponent<Game.Inventory.Object_ItemPickup>());
        var p = so.FindProperty("itemData");
        if (p != null) { p.objectReferenceValue = data; so.ApplyModifiedProperties(); }
        var sr = pickupGo.GetComponent<SpriteRenderer>();
        if (sr != null && data != null && data.itemIcon != null) sr.sprite = data.itemIcon;
    }

    private static void PlacePickupInstance(GameObject prefab, Vector3 pos, Game.Inventory.ItemDataSO data)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.transform.position = pos;
        SetPickupItem(inst, data);
    }

    // ============================ §13-C5 消耗品 + 唯一物品 ============================

    // C5 消耗品：建 Heal / GrantSkillPoint / RefundAllSkills 效果 SO + 血药接 Heal + 技能之书/重修卷轴 SO + 场景放拾取物。
    [MenuItem("Tools/MCP Tuning/§13 - Build Consumable Assets")]
    public static void BuildConsumableAssets()
    {
        EnsureFolder(ItemDataDir);

        // 1) 治疗效果 → 接到血药（C1 已建；没有则补建）
        var healEffect = MakeEffectSO<Game.Inventory.ItemEffect_Heal>("Item effect - Heal", "Restores 30% of max health.");
        SetSerializedFloat(healEffect, "healPercent", 0.3f);
        var potion = AssetDatabase.LoadAssetAtPath<Game.Inventory.ConsumableItemDataSO>(ItemDataDir + "/Consumable - Health Potion.asset");
        if (potion == null) potion = MakeItemSO<Game.Inventory.ConsumableItemDataSO>("Consumable - Health Potion", "Health Potion", Game.Inventory.ItemType.Consumable, 10, ItemIconAt(0));
        potion.itemEffect = healEffect; EditorUtility.SetDirty(potion);

        // 2) 技能之书（+1 技能点）
        var grantEffect = MakeEffectSO<Game.Inventory.ItemEffect_GrantSkillPoint>("Item effect - Grant skill point", "Grants 1 skill point on use.");
        SetSerializedInt(grantEffect, "pointsToAdd", 1);
        var tome = MakeItemSO<Game.Inventory.ConsumableItemDataSO>("Consumable - Skill Tome", "Skill Tome", Game.Inventory.ItemType.Consumable, 5, ItemIconAt(60));
        tome.itemEffect = grantEffect; EditorUtility.SetDirty(tome);

        // 3) 重修卷轴（退还全部技能）
        var refundEffect = MakeEffectSO<Game.Inventory.ItemEffect_RefundAllSkills>("Item effect - Refund all skills", "Refunds all unlocked skills and returns their skill points.");
        var scroll = MakeItemSO<Game.Inventory.ConsumableItemDataSO>("Consumable - Respec Scroll", "Respec Scroll", Game.Inventory.ItemType.Consumable, 5, ItemIconAt(100));
        scroll.itemEffect = refundEffect; EditorUtility.SetDirty(scroll);

        AssetDatabase.SaveAssets();

        // 4) 场景里玩家附近放拾取物（先清同款旧实例，幂等）
        var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPickupPrefabPath);
        var player = Object.FindFirstObjectByType<Game.Player.Player>();
        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;
        RemovePickupsOf(potion, tome, scroll);
        if (pickupPrefab != null)
        {
            // 摆在 C1/C2 拾取物（最右 -13.32）右侧空地，避免与 C2 铁矿重叠堆叠（步长 1.2）
            PlacePickupInstance(pickupPrefab, basePos + new Vector3(9.2f, 0.5f, 0f), potion);
            PlacePickupInstance(pickupPrefab, basePos + new Vector3(10.4f, 0.5f, 0f), tome);
            PlacePickupInstance(pickupPrefab, basePos + new Vector3(11.6f, 0.5f, 0f), scroll);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        Debug.Log("[MCP] §13 消耗品已建：Heal/GrantSkillPoint/RefundAllSkills 效果 SO + 血药接 Heal + 技能之书/重修卷轴 SO + 场景放 3 件拾取物。试玩：拾取后 I 开背包点用（血药回血/技能之书加点/重修卷轴退技能）。");
    }

    // C5 唯一物品：建被动效果 SO（造成伤害回血 / 低血冰爆）+ 吸血护符(饰品)/寒霜护甲(护甲) 装备 SO + 场景放拾取物。
    [MenuItem("Tools/MCP Tuning/§13 - Build Unique Item Assets")]
    public static void BuildUniqueItemAssets()
    {
        EnsureFolder(ItemDataDir);

        // 1) 吸血护符（饰品）：普攻命中回血被动 + 力量
        var vampEffect = MakeEffectSO<Game.Inventory.ItemEffect_HealOnDoingDamage>("Item effect - Heal on doing damage", "Heals for 25% of the physical damage you deal on hit.");
        SetSerializedFloat(vampEffect, "percentHealedOnAttack", 0.25f);
        var charm = MakeItemSO<Game.Inventory.EquipmentDataSO>("Equipment - Vampiric Charm", "Vampiric Charm", Game.Inventory.ItemType.Trinket, 1, ItemIconAt(150));
        charm.modifiers = new Game.Inventory.ItemModifier[] { new Game.Inventory.ItemModifier { statType = StatType.Strength, value = 4 } };
        charm.itemEffect = vampEffect; EditorUtility.SetDirty(charm);

        // 2) 寒霜护甲（护甲）：低血量受击冰爆被动 + 护甲/体力
        var iceEffect = MakeEffectSO<Game.Inventory.ItemEffect_IceBlastOnTakingDamage>("Item effect - Ice blast", "When struck below 25% health, blast nearby enemies with ice damage and chill (8s cooldown).");
        SetSerializedFloat(iceEffect, "iceDamage", 30f);
        SetSerializedInt(iceEffect, "whatIsEnemy", GetEnemyLayerMask());
        var armor = MakeItemSO<Game.Inventory.EquipmentDataSO>("Equipment - Frost Armor", "Frost Armor", Game.Inventory.ItemType.Armor, 1, ItemIconAt(180));
        armor.modifiers = new Game.Inventory.ItemModifier[]
        {
            new Game.Inventory.ItemModifier { statType = StatType.Armor, value = 20 },
            new Game.Inventory.ItemModifier { statType = StatType.Vitality, value = 5 },
        };
        armor.itemEffect = iceEffect; EditorUtility.SetDirty(armor);

        AssetDatabase.SaveAssets();

        var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPickupPrefabPath);
        var player = Object.FindFirstObjectByType<Game.Player.Player>();
        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;
        RemovePickupsOf(charm, armor);
        if (pickupPrefab != null)
        {
            // 接在消耗品排（…11.6）右侧，继续步长 1.2，整排不与 C1/C2 拾取物重叠
            PlacePickupInstance(pickupPrefab, basePos + new Vector3(12.8f, 0.5f, 0f), charm);
            PlacePickupInstance(pickupPrefab, basePos + new Vector3(14.0f, 0.5f, 0f), armor);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        Debug.Log("[MCP] §13 唯一物品已建：吸血护符(饰品/造成伤害回血)+寒霜护甲(护甲/低血冰爆) 装备 SO + 场景放 2 件拾取物。试玩：装备后打怪看回血，受击血量低于 25% 看冰爆。");
    }

    private static T MakeEffectSO<T>(string fileName, string description) where T : Game.Inventory.ItemEffect_DataSO
    {
        string path = ItemDataDir + "/" + fileName + ".asset";
        var so = AssetDatabase.LoadAssetAtPath<T>(path);
        if (so == null) { so = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(so, path); }
        so.effectDescription = description;
        EditorUtility.SetDirty(so);
        return so;
    }

    // 经 SerializedObject 写效果 SO 的私有序列化字段（沿用 C4 模式，免把调参字段改 public）。
    private static void SetSerializedFloat(Object obj, string prop, float v)
    {
        var so = new SerializedObject(obj); var p = so.FindProperty(prop);
        if (p != null) { p.floatValue = v; so.ApplyModifiedProperties(); EditorUtility.SetDirty(obj); }
        else Debug.LogWarning($"[MCP] {obj.name} 无序列化字段 {prop}");
    }

    private static void SetSerializedInt(Object obj, string prop, int v)
    {
        var so = new SerializedObject(obj); var p = so.FindProperty(prop);
        if (p != null) { p.intValue = v; so.ApplyModifiedProperties(); EditorUtility.SetDirty(obj); }
        else Debug.LogWarning($"[MCP] {obj.name} 无序列化字段 {prop}");
    }

    // 敌人层掩码：优先按层名 "Enemy"；取不到则回退读玩家 Entity_Combat 的攻击目标层（真敌人所在层）。
    private static int GetEnemyLayerMask()
    {
        int mask = LayerMask.GetMask("Enemy");
        if (mask != 0) return mask;
        var player = Object.FindFirstObjectByType<Game.Player.Player>();
        var combat = player != null ? player.GetComponent<Game.Core.Entity_Combat>() : null;
        if (combat != null)
        {
            var p = new SerializedObject(combat).FindProperty("_targetLayer");
            if (p != null) return p.intValue;
        }
        return 0;
    }

    // 从场景移除指定物品的现有拾取物实例（让重复跑建资产菜单时摆放保持幂等）。
    private static void RemovePickupsOf(params Game.Inventory.ItemDataSO[] datas)
    {
        var set = new System.Collections.Generic.HashSet<Game.Inventory.ItemDataSO>(datas);
        foreach (var pickup in Object.FindObjectsByType<Game.Inventory.Object_ItemPickup>(FindObjectsSortMode.None))
        {
            var p = new SerializedObject(pickup).FindProperty("itemData");
            if (p != null && p.objectReferenceValue is Game.Inventory.ItemDataSO d && set.Contains(d))
                Object.DestroyImmediate(pickup.gameObject);
        }
    }

    // C2：在 UI_Canvas 下建背包面板（art-deco 框 + 5×4=20 格 UI_ItemSlot）+ 接 UI_Inventory / UI_Root。
    // 运行时按 I 键开关（UI_Root），走过拾取物看格子刷新与堆叠数。幂等：已存在则删旧重建。
    [MenuItem("Tools/MCP Tuning/§13 - Build Inventory UI")]
    public static void BuildInventoryUI()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 无 UI_Canvas，先跑 Build Skill Tree (Scaffold + Nodes)"); return; }

        var existing = canvasGO.GetComponentInChildren<UI_Inventory>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        // 1) 面板（居中，暗底 + art-deco 9-slice 边框）
        var panel = NewUIChild("InventoryPanel", canvasGO.transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(560, 520);
        panel.anchoredPosition = Vector2.zero;
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.color = new Color(0.10f, 0.085f, 0.07f, 0.97f);
        var uiInventory = panel.gameObject.AddComponent<UI_Inventory>();

        var frame = LoadSubSprite("Assets/Art/UI/artdecoUI_PIPO_tr.png", "artdecoUI_PIPO_tr_14");
        if (frame != null)
        {
            var frameRT = NewUIChild("Frame", panel);
            frameRT.anchorMin = Vector2.zero; frameRT.anchorMax = Vector2.one;
            frameRT.offsetMin = Vector2.zero; frameRT.offsetMax = Vector2.zero;
            var fimg = frameRT.gameObject.AddComponent<Image>();
            fimg.sprite = frame; fimg.type = Image.Type.Sliced; fimg.color = Color.white;
            fimg.raycastTarget = false; fimg.pixelsPerUnitMultiplier = 1f;
        }

        var title = AddTMP(panel, "Title", 30, FontStyles.Bold, new Vector2(0, 230), new Vector2(520, 44));
        title.text = "Inventory";
        title.alignment = TextAlignmentOptions.Center;

        // 2) 格子父物体（GridLayoutGroup，5 列）
        var grid = NewUIChild("ItemSlotParent", panel);
        grid.anchorMin = grid.anchorMax = grid.pivot = new Vector2(0.5f, 0.5f);
        grid.sizeDelta = new Vector2(500, 420);
        grid.anchoredPosition = new Vector2(0, -20);
        var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(88, 88);
        glg.spacing = new Vector2(10, 10);
        glg.padding = new RectOffset(6, 6, 6, 6);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 5;
        glg.childAlignment = TextAnchor.UpperCenter;

        // 3) 20 个 UI_ItemSlot（= maxInventorySize）
        for (int i = 0; i < 20; i++) CreateSlot<UI_ItemSlot>(grid);

        // 4) 接 UI_Inventory.uiItemSlotParent
        var soInv = new SerializedObject(uiInventory);
        soInv.FindProperty("uiItemSlotParent").objectReferenceValue = grid;
        soInv.ApplyModifiedProperties();

        // 5) 接 UI_Root.inventory
        var root = canvasGO.GetComponent<UI_Root>();
        if (root != null)
        {
            var soRoot = new SerializedObject(root);
            var p = soRoot.FindProperty("inventory");
            if (p != null) { p.objectReferenceValue = uiInventory; soRoot.ApplyModifiedProperties(); }
        }

        panel.SetAsLastSibling();
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] §13 背包 UI 已建：InventoryPanel(art-deco) + 20 格 UI_ItemSlot + 接 UI_Inventory/UI_Root。运行时按 I 开/关；走过拾取物看格子刷新与堆叠数。");
    }

    // C3：在 C2 背包面板上加一排 4 个装备槽（武器/护甲/饰品×2，顺序须与 equipList 一致）+ 接 UI_Inventory.uiEquipSlotParent。
    // 顺手把面板加高、标题上移、物品网格下移腾出顶部。运行时点背包里的装备→穿到对应槽；点装备槽→卸下。幂等。
    [MenuItem("Tools/MCP Tuning/§13 - Build Equipment UI")]
    public static void BuildEquipmentUI()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 无 UI_Canvas"); return; }
        var uiInventory = canvasGO.GetComponentInChildren<UI_Inventory>(true);
        if (uiInventory == null) { Debug.LogError("[MCP] 无 UI_Inventory，先跑 §13 - Build Inventory UI"); return; }
        var panel = uiInventory.GetComponent<RectTransform>();

        var existing = panel.GetComponentInChildren<UI_EquipSlotParent>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        // 面板加高 + 标题上移 + 物品网格下移（腾出顶部放装备槽）
        panel.sizeDelta = new Vector2(560, 680);
        var titleRT = panel.Find("Title") as RectTransform;
        if (titleRT != null) titleRT.anchoredPosition = new Vector2(0, 310);
        var gridRT = panel.Find("ItemSlotParent") as RectTransform;
        if (gridRT != null) gridRT.anchoredPosition = new Vector2(0, -55);

        // 装备槽父物体（横排 4 槽，顺序 = equipList：武器/护甲/饰品/饰品）
        var equipParent = NewUIChild("EquipSlotParent", panel);
        equipParent.anchorMin = equipParent.anchorMax = equipParent.pivot = new Vector2(0.5f, 0.5f);
        equipParent.sizeDelta = new Vector2(420, 100);
        equipParent.anchoredPosition = new Vector2(0, 235);
        var equipParentComp = equipParent.gameObject.AddComponent<UI_EquipSlotParent>();

        var slotTypes = new[]
        {
            Game.Inventory.ItemType.Weapon,
            Game.Inventory.ItemType.Armor,
            Game.Inventory.ItemType.Trinket,
            Game.Inventory.ItemType.Trinket,
        };
        float[] xs = { -150, -50, 50, 150 };
        for (int i = 0; i < slotTypes.Length; i++)
        {
            var es = CreateSlot<UI_EquipSlot>(equipParent);
            es.slotType = slotTypes[i];
            var esRT = es.GetComponent<RectTransform>();
            esRT.anchorMin = esRT.anchorMax = esRT.pivot = new Vector2(0.5f, 0.5f);
            esRT.anchoredPosition = new Vector2(xs[i], 0);
            es.gameObject.name = "UI_EquipSlot - " + slotTypes[i];
        }

        var so = new SerializedObject(uiInventory);
        var p = so.FindProperty("uiEquipSlotParent");
        if (p != null) { p.objectReferenceValue = equipParentComp; so.ApplyModifiedProperties(); }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] §13 装备 UI 已建：顶部 4 装备槽（武器/护甲/饰品×2）+ 接 UI_Inventory.uiEquipSlotParent。运行时点背包里装备→穿戴、点装备槽→卸下；属性随之增减。");
    }

    // 一个物品/装备格子（泛型 T = UI_ItemSlot 或 UI_EquipSlot）：槽底 Image（接收点击）+ ItemIcon 子图标 + 右下角堆叠数字，接序列化字段。
    private static T CreateSlot<T>(RectTransform parent) where T : UI_ItemSlot
    {
        var slot = NewUIChild(typeof(T).Name, parent);
        slot.sizeDelta = new Vector2(88, 88);
        var slotBg = slot.gameObject.AddComponent<Image>();
        slotBg.color = new Color(0.18f, 0.16f, 0.14f, 0.85f); // 槽底（raycastTarget 默认 true，接收点击）
        var slotComp = slot.gameObject.AddComponent<T>();

        var icon = NewUIChild("ItemIcon", slot);
        icon.anchorMin = Vector2.zero; icon.anchorMax = Vector2.one;
        icon.offsetMin = new Vector2(8, 8); icon.offsetMax = new Vector2(-8, -8);
        var iconImg = icon.gameObject.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconImg.color = Color.clear; // 默认空格子（UpdateSlot 填入后变白）

        var stack = AddTMP(slot, "StackSize", 22, FontStyles.Bold, Vector2.zero, new Vector2(80, 30));
        var stackRT = stack.GetComponent<RectTransform>();
        stackRT.anchorMin = stackRT.anchorMax = stackRT.pivot = new Vector2(1f, 0f); // 右下角
        stackRT.anchoredPosition = new Vector2(-6, 4);
        stack.alignment = TextAlignmentOptions.BottomRight;
        stack.text = "";

        var so = new SerializedObject(slotComp);
        so.FindProperty("itemIcon").objectReferenceValue = iconImg;
        so.FindProperty("itemStackSize").objectReferenceValue = stack;
        so.ApplyModifiedProperties();
        return slotComp;
    }

    // 给一个面板叠一层 art-deco 9-slice 边框（在文字/内容下层，仅作装饰，不挡点击）。
    private static void AddArtDecoFrame(RectTransform parent)
    {
        var frame = LoadSubSprite("Assets/Art/UI/artdecoUI_PIPO_tr.png", "artdecoUI_PIPO_tr_14");
        if (frame == null) return;
        var frameRT = NewUIChild("Frame", parent);
        frameRT.anchorMin = Vector2.zero; frameRT.anchorMax = Vector2.one;
        frameRT.offsetMin = Vector2.zero; frameRT.offsetMax = Vector2.zero;
        var fimg = frameRT.gameObject.AddComponent<Image>();
        fimg.sprite = frame; fimg.type = Image.Type.Sliced; fimg.color = Color.white;
        fimg.raycastTarget = false; fimg.pixelsPerUnitMultiplier = 1f;
    }

    // C4-1：物品悬浮提示（名称/类型/详情 + art-deco 框）+ 接 UI_Root.itemToolTip。hover 背包/装备格时显示。幂等。
    [MenuItem("Tools/MCP Tuning/§13 - Build Item ToolTip")]
    public static void BuildItemToolTip()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 无 UI_Canvas"); return; }

        var old = canvasGO.GetComponentInChildren<UI_ItemToolTip>(true);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var tip = NewUIChild("ItemToolTip", canvasGO.transform);
        tip.anchorMin = tip.anchorMax = tip.pivot = new Vector2(0.5f, 0.5f);
        tip.sizeDelta = new Vector2(360, 300);
        var bg = tip.gameObject.AddComponent<Image>();
        bg.color = new Color(0.10f, 0.085f, 0.07f, 0.97f);
        AddArtDecoFrame(tip);

        var nameTmp = AddTMP(tip, "Name", 28, FontStyles.Bold, new Vector2(0, 118), new Vector2(320, 40));
        nameTmp.alignment = TextAlignmentOptions.Top;
        var typeTmp = AddTMP(tip, "Type", 18, FontStyles.Italic, new Vector2(0, 86), new Vector2(320, 26));
        typeTmp.alignment = TextAlignmentOptions.Top; typeTmp.color = new Color(0.72f, 0.7f, 0.62f, 1f);
        var infoTmp = AddTMP(tip, "Info", 18, FontStyles.Normal, new Vector2(0, -28), new Vector2(320, 190));
        infoTmp.alignment = TextAlignmentOptions.TopLeft;

        var itemTip = tip.gameObject.AddComponent<UI_ItemToolTip>();
        var so = new SerializedObject(itemTip);
        so.FindProperty("itemName").objectReferenceValue = nameTmp;
        so.FindProperty("itemType").objectReferenceValue = typeTmp;
        so.FindProperty("itemInfo").objectReferenceValue = infoTmp;
        so.ApplyModifiedProperties();

        tip.SetAsLastSibling();
        var root = canvasGO.GetComponent<UI_Root>();
        var soRoot = new SerializedObject(root);
        var p = soRoot.FindProperty("itemToolTip");
        if (p != null) { p.objectReferenceValue = itemTip; soRoot.ApplyModifiedProperties(); }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] §13 物品 ToolTip 已建并接 UI_Root.itemToolTip（编辑器内可见，运行时自隐于屏外，hover 格子才出现）。");
    }

    // C4-2：角色属性面板（背包左侧 12 行属性，VerticalLayoutGroup）+ 属性 ToolTip + 接 UI_Inventory.uiStatSlotParent / UI_Root.statToolTip。幂等。
    [MenuItem("Tools/MCP Tuning/§13 - Build Character Stats UI")]
    public static void BuildCharacterStatsUI()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 无 UI_Canvas"); return; }
        var uiInventory = canvasGO.GetComponentInChildren<UI_Inventory>(true);
        if (uiInventory == null) { Debug.LogError("[MCP] 无 UI_Inventory，先跑 §13 - Build Inventory UI"); return; }
        var panel = uiInventory.GetComponent<RectTransform>();

        var oldPanel = panel.Find("CharacterPanel");
        if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);
        var oldTip = canvasGO.GetComponentInChildren<UI_StatToolTip>(true);
        if (oldTip != null) Object.DestroyImmediate(oldTip.gameObject);

        // 角色属性面板（背包面板左侧子面板，随背包一起开关）
        var charPanel = NewUIChild("CharacterPanel", panel);
        charPanel.anchorMin = charPanel.anchorMax = charPanel.pivot = new Vector2(0.5f, 0.5f);
        charPanel.sizeDelta = new Vector2(360, 680);
        charPanel.anchoredPosition = new Vector2(-470, 0);
        var cbg = charPanel.gameObject.AddComponent<Image>();
        cbg.color = new Color(0.10f, 0.085f, 0.07f, 0.97f);
        AddArtDecoFrame(charPanel);

        var ctitle = AddTMP(charPanel, "Title", 28, FontStyles.Bold, new Vector2(0, 308), new Vector2(330, 40));
        ctitle.text = "Character"; ctitle.alignment = TextAlignmentOptions.Center;

        // 属性行容器（竖排自动布局）
        var listRT = NewUIChild("StatSlotParent", charPanel);
        listRT.anchorMin = new Vector2(0.5f, 1f); listRT.anchorMax = new Vector2(0.5f, 1f); listRT.pivot = new Vector2(0.5f, 1f);
        listRT.sizeDelta = new Vector2(336, 600);
        listRT.anchoredPosition = new Vector2(0, -64);
        var vlg = listRT.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 4; vlg.padding = new RectOffset(6, 6, 4, 4);
        vlg.childControlWidth = true; vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        vlg.childAlignment = TextAnchor.UpperCenter;

        var stats = new[]
        {
            StatType.Strength, StatType.Agility, StatType.Intelligence, StatType.Vitality,
            StatType.Damage, StatType.CritChance, StatType.CritPower, StatType.AttackSpeed,
            StatType.MaxHealth, StatType.HealthRegen, StatType.Armor, StatType.Evasion,
        };
        foreach (var st in stats) CreateStatSlot(listRT, st);

        var soInv = new SerializedObject(uiInventory);
        var pp = soInv.FindProperty("uiStatSlotParent");
        if (pp != null) { pp.objectReferenceValue = listRT; soInv.ApplyModifiedProperties(); }

        // 属性 ToolTip
        var tip = NewUIChild("StatToolTip", canvasGO.transform);
        tip.anchorMin = tip.anchorMax = tip.pivot = new Vector2(0.5f, 0.5f);
        tip.sizeDelta = new Vector2(380, 170);
        var tbg = tip.gameObject.AddComponent<Image>();
        tbg.color = new Color(0.10f, 0.085f, 0.07f, 0.97f);
        AddArtDecoFrame(tip);
        var tipText = AddTMP(tip, "Text", 18, FontStyles.Normal, Vector2.zero, new Vector2(344, 150));
        tipText.alignment = TextAlignmentOptions.Center;
        var statTip = tip.gameObject.AddComponent<UI_StatToolTip>();
        tip.SetAsLastSibling();

        var root = canvasGO.GetComponent<UI_Root>();
        var soRoot = new SerializedObject(root);
        var sp = soRoot.FindProperty("statToolTip");
        if (sp != null) { sp.objectReferenceValue = statTip; soRoot.ApplyModifiedProperties(); }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] §13 角色属性 UI 已建：背包左侧 12 行属性 + 接 UI_Inventory.uiStatSlotParent + StatToolTip。装备/卸下后数值实时变；hover 行看说明。");
    }

    // 一行属性：名称(左) + 数值(右) + 行底接收 hover，接 UI_StatSlot 的序列化字段（statSlotType/statName/statValue）。
    private static void CreateStatSlot(RectTransform parent, StatType type)
    {
        var row = NewUIChild("UI_StatSlot - " + type, parent);
        row.sizeDelta = new Vector2(320, 40);
        var rowBg = row.gameObject.AddComponent<Image>();
        rowBg.color = new Color(0.16f, 0.14f, 0.12f, 0.55f); // 行底（raycastTarget 默认 true，接收 hover）
        var le = row.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 40; le.preferredHeight = 40;
        var slot = row.gameObject.AddComponent<UI_StatSlot>();

        var nameTmp = AddTMP(row, "Name", 18, FontStyles.Normal, Vector2.zero, new Vector2(210, 36));
        var nameRT = nameTmp.GetComponent<RectTransform>();
        nameRT.anchorMin = new Vector2(0, 0.5f); nameRT.anchorMax = new Vector2(0, 0.5f); nameRT.pivot = new Vector2(0, 0.5f);
        nameRT.anchoredPosition = new Vector2(12, 0);
        nameTmp.alignment = TextAlignmentOptions.Left;
        nameTmp.text = UI_StatSlot.GetStatDisplayName(type);

        var valTmp = AddTMP(row, "Value", 18, FontStyles.Bold, Vector2.zero, new Vector2(90, 36));
        var valRT = valTmp.GetComponent<RectTransform>();
        valRT.anchorMin = new Vector2(1, 0.5f); valRT.anchorMax = new Vector2(1, 0.5f); valRT.pivot = new Vector2(1, 0.5f);
        valRT.anchoredPosition = new Vector2(-12, 0);
        valTmp.alignment = TextAlignmentOptions.Right;
        valTmp.text = "0";

        var so = new SerializedObject(slot);
        so.FindProperty("statSlotType").enumValueIndex = (int)type;
        so.FindProperty("statName").objectReferenceValue = nameTmp;
        so.FindProperty("statValue").objectReferenceValue = valTmp;
        so.ApplyModifiedProperties();
    }

    // =========================== §14 仓库/商店/合成/掉落 ===========================

    // --------------------------- §14-C1 NPC（铁匠 + 商人） ---------------------------
    // 把导入的 NPC 美术/动画（Brothers_Graphics 切片 + NPC.controller + 铁匠/商人 idle）装成两个可交互 NPC
    // 预制体（Assets/Prefabs/Actors/{Blacksmith,Merchant}），并在玩家右侧放连接实例。结构：
    //   根(BoxCollider2D 触发器 = 交互范围 + Object_Blacksmith/Merchant)
    //     ├ Decoration   (铁匠铺 / 商人货车 静态背景图，不翻转)
    //     ├ Graphic      (SpriteRenderer + Animator(NPC.controller)；Object_NPC 翻转作用在它上)
    //     └ InteractToolTip (世界空间 TMP "Press W"，Object_NPC 驱动上下浮动)
    // 交互逻辑：玩家走近按 W → Player.TryInteract → Object_*.Interact（C1 仅记日志，面板留 C2/C3/C4）。
    private const string NpcAnimDir = "Assets/animations/NPCAnimations";
    private const string NpcControllerPath = NpcAnimDir + "/NPC.controller";
    private const string BlacksmithIdleClipPath = NpcAnimDir + "/npcBlacksmithIdle.anim";
    private const string MerchantIdleClipPath = NpcAnimDir + "/npcMerchantIdle.anim";
    private const string BlacksmithCornerSpritePath = "Assets/Art/Decorations/Blacksmith Corner.png";
    private const string MerchantWagonSpritePath = "Assets/Art/Decorations/Merchant Wagon.png";
    private const string ActorsPrefabDir = "Assets/Prefabs/Actors";
    private const string BlacksmithPrefabPath = ActorsPrefabDir + "/Blacksmith.prefab";
    private const string MerchantPrefabPath = ActorsPrefabDir + "/Merchant.prefab";

    [MenuItem("Tools/MCP Tuning/§14 - Build NPC Objects (Blacksmith + Merchant)")]
    public static void BuildNpcObjects()
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(NpcControllerPath);
        if (ctrl == null)
        {
            Debug.LogError($"[MCP] NPC.controller 缺失（{NpcControllerPath}）：先确认 §14 NPC 美术/动画已导入并 Refresh。");
            return;
        }

        var player = Object.FindFirstObjectByType<Game.Player.Player>();
        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;

        BuildOneNpc<Object_Blacksmith>("Blacksmith", ctrl,
            FirstSpriteOf(BlacksmithIdleClipPath), AssetDatabase.LoadAssetAtPath<Sprite>(BlacksmithCornerSpritePath),
            BlacksmithPrefabPath, basePos + new Vector3(4f, 0f, 0f));

        BuildOneNpc<Object_Merchant>("Merchant", ctrl,
            FirstSpriteOf(MerchantIdleClipPath), AssetDatabase.LoadAssetAtPath<Sprite>(MerchantWagonSpritePath),
            MerchantPrefabPath, basePos + new Vector3(11f, 0f, 0f));

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] §14 NPC 已建：铁匠/商人预制体 + 场景实例（触发器交互范围 + NPC.controller 动画 + 头顶 Press W 提示）。" +
                  "走近按 W 触发 Interact（C1 仅记日志；仓库/合成/商店面板留 C2-C4）。位置在玩家右侧，可手动微调贴地。");
    }

    // 构建单个 NPC（铁匠/商人共用）：存成预制体后在场景放连接实例。T = Object_Blacksmith / Object_Merchant。
    private static void BuildOneNpc<T>(string npcName, UnityEditor.Animations.AnimatorController ctrl,
        Sprite charSprite, Sprite decorationSprite, string prefabPath, Vector3 scenePos) where T : Object_NPC
    {
        // 幂等：先删场景里旧的同型 NPC 实例
        foreach (var existing in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
            Object.DestroyImmediate(existing.gameObject);

        var root = new GameObject(npcName, typeof(BoxCollider2D), typeof(T));
        var trigger = root.GetComponent<BoxCollider2D>();
        trigger.isTrigger = true;            // 触发器 = 交互范围（玩家进入显示提示）
        trigger.size = new Vector2(3f, 3f);
        trigger.offset = new Vector2(0f, 1f);

        // 背景道具（铁匠铺 / 商人货车）：教程原图是 ~24×17 单位的整景背板（对齐其大关卡），本项目缩到 ~6 单位
        // 当作 NPC 身后的小布景，置后不翻转、底部抬到角色身后（精确贴位由用户试玩微调）。
        if (decorationSprite != null)
        {
            var deco = new GameObject("Decoration", typeof(SpriteRenderer));
            deco.transform.SetParent(root.transform, false);
            deco.transform.localScale = Vector3.one * 0.25f;
            deco.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var dsr = deco.GetComponent<SpriteRenderer>();
            dsr.sprite = decorationSprite;
            dsr.sortingOrder = -2;            // 玩家精灵在 Default/order 0，布景压到其后避免遮挡玩家
        }

        // 图形子物体：SpriteRenderer + Animator(NPC.controller)。Object_NPC 的翻转作用在它上。
        var gfx = new GameObject("Graphic", typeof(SpriteRenderer), typeof(Animator));
        gfx.transform.SetParent(root.transform, false);
        var sr = gfx.GetComponent<SpriteRenderer>();
        sr.sprite = charSprite;              // 编辑期预览首帧；运行时 Animator 驱动（铁匠 Awake 切 isBlacksmith）
        sr.sortingOrder = -1;                // 在布景(-2)之前、玩家(0)之后：玩家走近时不被 NPC 盖住
        gfx.GetComponent<Animator>().runtimeAnimatorController = ctrl;

        // 头顶交互提示：世界空间 TMP（ASCII "Press W"，无中文字形问题）
        var tipGo = new GameObject("InteractToolTip");
        tipGo.transform.SetParent(root.transform, false);
        tipGo.transform.localPosition = new Vector3(0f, 4f, 0f);   // 抬到角色头顶之上
        tipGo.transform.localScale = Vector3.one * 0.5f;
        var tmp = tipGo.AddComponent<TextMeshPro>();
        tmp.text = "Press W";
        tmp.fontSize = 10;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.9f, 0.35f);   // 金黄：夜空背景下醒目
        tmp.rectTransform.sizeDelta = new Vector2(14f, 3f);
        var tmr = tipGo.GetComponent<MeshRenderer>();
        if (tmr != null) tmr.sortingOrder = 20;   // 盖在角色/布景之上，始终可见

        // 接 Object_NPC 的序列化字段（npc=Graphic 翻转目标、interactToolTip=提示牌）
        var so = new SerializedObject(root.GetComponent<T>());
        so.FindProperty("npc").objectReferenceValue = gfx.transform;
        so.FindProperty("interactToolTip").objectReferenceValue = tipGo;
        so.ApplyModifiedProperties();

        // 存预制体 + 放回场景连接实例
        EnsureFolder(ActorsPrefabDir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position = scenePos;
    }

    // --------------------------- §14-C2 仓库 UI（铁匠处开） ---------------------------
    // 在 UI_Canvas 下建仓库面板（三栏：玩家背包 / 仓库物品 / 材料堆），接 UI_Storage + UI_Root.storageUI；
    // 并给铁匠预制体挂 Inventory_Storage（材料区无限、物品区 maxInventorySize=24）。运行时走近铁匠按 W 开仓库，
    // 点格子在背包↔仓库间转移（Ctrl=整叠），材料自动进材料堆，离开/ESC 关。幂等：已存在则删旧重建。
    [MenuItem("Tools/MCP Tuning/§14 - Build Storage UI")]
    public static void BuildStorageUI()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 无 UI_Canvas，先跑 Build Skill Tree (Scaffold + Nodes)"); return; }

        var existing = canvasGO.GetComponentInChildren<UI_Storage>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        // 1) 面板（居中，暗底 + art-deco 框）
        var panel = NewUIChild("StoragePanel", canvasGO.transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1180, 680);
        panel.anchoredPosition = Vector2.zero;
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.color = new Color(0.10f, 0.085f, 0.07f, 0.97f);
        var uiStorage = panel.gameObject.AddComponent<UI_Storage>();
        AddArtDecoFrame(panel);

        var title = AddTMP(panel, "Title", 30, FontStyles.Bold, new Vector2(0, 305), new Vector2(600, 44));
        title.text = "Storage";
        title.alignment = TextAlignmentOptions.Center;

        var hint = AddTMP(panel, "Hint", 16, FontStyles.Italic, new Vector2(0, -322), new Vector2(900, 28));
        hint.text = "Click to transfer  ·  Hold Ctrl to move full stack";
        hint.alignment = TextAlignmentOptions.Center;
        hint.color = new Color(1f, 1f, 1f, 0.6f);

        // 2) 三栏：玩家背包(20, 点击=入库) / 仓库物品(24, 出库) / 材料堆(24, 出库)
        var gridSize = new Vector2(356, 532);
        var backpackParent = BuildStorageGrid(panel, "Backpack", new Vector2(-390, -30), gridSize, 20, 4, true);
        var storageParent  = BuildStorageGrid(panel, "Storage",  new Vector2(   0, -30), gridSize, 24, 4, false);
        var materialParent = BuildStorageGrid(panel, "Materials", new Vector2( 390, -30), gridSize, 24, 4, false);

        // 3) 接 UI_Storage 三个槽容器
        var soUI = new SerializedObject(uiStorage);
        soUI.FindProperty("playerInventoryParent").objectReferenceValue = backpackParent;
        soUI.FindProperty("storageItemParent").objectReferenceValue = storageParent;
        soUI.FindProperty("materialStashParent").objectReferenceValue = materialParent;
        soUI.ApplyModifiedProperties();

        // 4) 接 UI_Root.storageUI
        var root = canvasGO.GetComponent<UI_Root>();
        if (root != null)
        {
            var soRoot = new SerializedObject(root);
            var p = soRoot.FindProperty("storageUI");
            if (p != null) { p.objectReferenceValue = uiStorage; soRoot.ApplyModifiedProperties(); }
        }

        panel.SetAsLastSibling();
        BringTooltipsToFront(canvasGO); // 面板置顶后把提示框再挪到其上，否则 hover 详情框被面板盖住

        // 5) 给铁匠预制体挂 Inventory_Storage（材料堆 + 转移逻辑的宿主）
        EnsureBlacksmithStorage();

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] §14 仓库 UI 已建：StoragePanel 三栏(Backpack/Storage/Materials) + 接 UI_Storage/UI_Root；铁匠已挂 Inventory_Storage。" +
                  "走近铁匠按 W 开仓库，点格子转移(Ctrl 整叠)，材料进材料堆，离开/ESC 关。");
    }

    // 建一栏带标题的物品格容器（仓库三栏复用）。playerSide=true → 格子 slotType=PlayerInventorySlot（点击=入库）。
    private static UI_ItemSlotParent BuildStorageGrid(RectTransform panel, string label, Vector2 pos, Vector2 size, int slotCount, int columns, bool playerSide)
    {
        var lbl = AddTMP(panel, label + "Label", 22, FontStyles.Bold, pos + new Vector2(0, size.y * 0.5f + 22), new Vector2(size.x, 32));
        lbl.text = label;
        lbl.alignment = TextAlignmentOptions.Center;

        var grid = NewUIChild(label + "Parent", panel);
        grid.anchorMin = grid.anchorMax = grid.pivot = new Vector2(0.5f, 0.5f);
        grid.sizeDelta = size;
        grid.anchoredPosition = pos;
        var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(80, 80);
        glg.spacing = new Vector2(8, 8);
        glg.padding = new RectOffset(6, 6, 6, 6);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = columns;
        glg.childAlignment = TextAnchor.UpperCenter;
        var parentComp = grid.gameObject.AddComponent<UI_ItemSlotParent>();

        for (int i = 0; i < slotCount; i++)
        {
            var slot = CreateSlot<UI_StorageSlot>(grid);
            if (playerSide)
            {
                var so = new SerializedObject(slot);
                var p = so.FindProperty("slotType");
                if (p != null) { p.enumValueIndex = 1; so.ApplyModifiedProperties(); } // PlayerInventorySlot
            }
        }
        return parentComp;
    }

    // 提示框置顶：屏幕空间 Overlay 按 sibling 顺序渲染，后建面板(SetAsLastSibling)会盖住先建的提示框。建完任何面板都把
    // 三个 ToolTip 重新挪到 canvas 末尾（最后调的 itemToolTip 居最顶），保证 hover 物品/属性详情始终浮在面板之上。
    // C4 商店面板建好后同样调一次。
    private static void BringTooltipsToFront(GameObject canvasGO)
    {
        var skillTip = canvasGO.GetComponentInChildren<UI_SkillToolTip>(true);
        var statTip = canvasGO.GetComponentInChildren<UI_StatToolTip>(true);
        var itemTip = canvasGO.GetComponentInChildren<UI_ItemToolTip>(true);
        if (skillTip != null) skillTip.transform.SetAsLastSibling();
        if (statTip != null) statTip.transform.SetAsLastSibling();
        if (itemTip != null) itemTip.transform.SetAsLastSibling();
    }

    // 给铁匠预制体挂 Inventory_Storage（幂等）。改预制体走 LoadPrefabContents+SaveAsPrefabAsset（不对实例 update_component，§12 坑）。
    private static void EnsureBlacksmithStorage()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithPrefabPath);
        if (prefab == null) { Debug.LogError("[MCP] 无 Blacksmith 预制体，先跑 §14 - Build NPC Objects"); return; }

        var contents = PrefabUtility.LoadPrefabContents(BlacksmithPrefabPath);
        var storage = contents.GetComponent<Game.Inventory.Inventory_Storage>();
        if (storage == null) storage = contents.AddComponent<Game.Inventory.Inventory_Storage>();
        storage.maxInventorySize = 24; // 仓库非材料区容量（材料区无限）
        PrefabUtility.SaveAsPrefabAsset(contents, BlacksmithPrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    // --------------------------- §14-C3 合成 UI（铁匠处，与仓库并排） ---------------------------
    // 建可合成产物 SO（Steel Sword=3 铁矿 / Iron Helmet=2 铁矿）+ 可合成清单 SO；在 UI_Canvas 下建 CraftPanel（左侧
    // 产物列表 + 右侧配方预览：产物属性 + 材料"已有/需要" + Craft 按钮）；把仓库面板挪到右侧并排；接 UI_Craft/UI_Root；
    // 铁匠 Interact 现在同时开仓库+合成。幂等：已存在则删旧重建。
    [MenuItem("Tools/MCP Tuning/§14 - Build Craft UI")]
    public static void BuildCraftUI()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 无 UI_Canvas，先跑 Build Skill Tree (Scaffold + Nodes)"); return; }

        // 1) 可合成产物 SO + 配方（材料用现有 Iron Ore）
        EnsureFolder(ItemDataDir);
        var ironOre = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemDataSO>(ItemDataDir + "/Material - Iron Ore.asset");
        if (ironOre == null) { Debug.LogError("[MCP] 无 Iron Ore 材料 SO，先跑 §13 - Build C1 Demo"); return; }

        var steelSword = MakeItemSO<Game.Inventory.EquipmentDataSO>("Equipment - Steel Sword", "Steel Sword", Game.Inventory.ItemType.Weapon, 1, ItemIconAt(202));
        steelSword.modifiers = new Game.Inventory.ItemModifier[]
        {
            new Game.Inventory.ItemModifier { statType = StatType.Damage, value = 18 },
            new Game.Inventory.ItemModifier { statType = StatType.Strength, value = 5 },
        };
        steelSword.craftRecipe = new[] { MakeRecipeEntry(ironOre, 3) };
        EditorUtility.SetDirty(steelSword);

        var ironHelmet = MakeItemSO<Game.Inventory.EquipmentDataSO>("Equipment - Iron Helmet", "Iron Helmet", Game.Inventory.ItemType.Armor, 1, ItemIconAt(110));
        ironHelmet.modifiers = new Game.Inventory.ItemModifier[]
        {
            new Game.Inventory.ItemModifier { statType = StatType.Armor, value = 8 },
            new Game.Inventory.ItemModifier { statType = StatType.Vitality, value = 3 },
        };
        ironHelmet.craftRecipe = new[] { MakeRecipeEntry(ironOre, 2) };
        EditorUtility.SetDirty(ironHelmet);

        string listPath = ItemDataDir + "/List of items - Craftable.asset";
        var craftList = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemListDataSO>(listPath);
        if (craftList == null) { craftList = ScriptableObject.CreateInstance<Game.Inventory.ItemListDataSO>(); AssetDatabase.CreateAsset(craftList, listPath); }
        craftList.itemList = new Game.Inventory.ItemDataSO[] { steelSword, ironHelmet };
        EditorUtility.SetDirty(craftList);
        AssetDatabase.SaveAssets();

        // 2) 删旧 CraftPanel
        var existing = canvasGO.GetComponentInChildren<UI_Craft>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        // 3) CraftPanel（左侧；仓库在右侧，二者构成铁匠界面）
        var panel = NewUIChild("CraftPanel", canvasGO.transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(580, 680);
        panel.anchoredPosition = new Vector2(-650, 0);
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.color = new Color(0.10f, 0.085f, 0.07f, 0.97f);
        var uiCraft = panel.gameObject.AddComponent<UI_Craft>();
        AddArtDecoFrame(panel);

        var title = AddTMP(panel, "Title", 28, FontStyles.Bold, new Vector2(0, 305), new Vector2(540, 44));
        title.text = "Crafting";
        title.alignment = TextAlignmentOptions.Center;

        // 4) 左侧产物列表（竖排按钮，固定建 6 个，运行时按 craftableItems 填充/隐藏）
        var listParent = NewUIChild("CraftList", panel);
        listParent.anchorMin = listParent.anchorMax = listParent.pivot = new Vector2(0.5f, 0.5f);
        listParent.sizeDelta = new Vector2(250, 540);
        listParent.anchoredPosition = new Vector2(-150, -20);
        var vlg = listParent.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8;
        vlg.padding = new RectOffset(6, 6, 10, 6);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false; vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false; vlg.childForceExpandHeight = false;
        for (int i = 0; i < 6; i++) CreateCraftListButton(listParent);

        // 5) 右侧配方预览
        var previewRT = NewUIChild("CraftPreview", panel);
        previewRT.anchorMin = previewRT.anchorMax = previewRT.pivot = new Vector2(0.5f, 0.5f);
        previewRT.sizeDelta = new Vector2(280, 580);
        previewRT.anchoredPosition = new Vector2(150, -20);
        var uiPreview = previewRT.gameObject.AddComponent<UI_CraftPreviw>();

        var outIcon = NewUIChild("OutputIcon", previewRT);
        outIcon.anchorMin = outIcon.anchorMax = outIcon.pivot = new Vector2(0.5f, 0.5f);
        outIcon.sizeDelta = new Vector2(96, 96);
        outIcon.anchoredPosition = new Vector2(0, 200);
        var outIconImg = outIcon.gameObject.AddComponent<Image>();
        outIconImg.preserveAspect = true; outIconImg.raycastTarget = false; outIconImg.color = Color.clear;

        var outName = AddTMP(previewRT, "OutputName", 22, FontStyles.Bold, new Vector2(0, 130), new Vector2(270, 36));
        outName.alignment = TextAlignmentOptions.Center;
        var outInfo = AddTMP(previewRT, "OutputInfo", 16, FontStyles.Normal, new Vector2(0, 55), new Vector2(270, 100));
        outInfo.alignment = TextAlignmentOptions.Top;

        var reqLabel = AddTMP(previewRT, "RequiresLabel", 16, FontStyles.Bold, new Vector2(0, -30), new Vector2(270, 28));
        reqLabel.text = "Requires:";
        reqLabel.alignment = TextAlignmentOptions.Center;
        reqLabel.color = new Color(1f, 1f, 1f, 0.7f);

        float[] sx = { -99, -33, 33, 99 };
        for (int i = 0; i < 4; i++) CreateCraftPreviwSlot(previewRT, new Vector2(sx[i], -90));

        var craftBtn = CreateCraftButton(previewRT, new Vector2(0, -230));

        var soPrev = new SerializedObject(uiPreview);
        soPrev.FindProperty("outputIcon").objectReferenceValue = outIconImg;
        soPrev.FindProperty("outputName").objectReferenceValue = outName;
        soPrev.FindProperty("outputInfo").objectReferenceValue = outInfo;
        soPrev.FindProperty("craftButton").objectReferenceValue = craftBtn;
        soPrev.ApplyModifiedProperties();

        var soCraft = new SerializedObject(uiCraft);
        soCraft.FindProperty("craftableItems").objectReferenceValue = craftList;
        soCraft.FindProperty("preview").objectReferenceValue = uiPreview;
        soCraft.ApplyModifiedProperties();

        // 6) 仓库面板挪到右侧，与合成面板并排（铁匠界面 = 左合成 + 右仓库）
        var storageUI = canvasGO.GetComponentInChildren<UI_Storage>(true);
        if (storageUI != null)
            storageUI.GetComponent<RectTransform>().anchoredPosition = new Vector2(330, 0);

        // 7) 接 UI_Root.craftUI
        var root = canvasGO.GetComponent<UI_Root>();
        if (root != null)
        {
            var soRoot = new SerializedObject(root);
            var p = soRoot.FindProperty("craftUI");
            if (p != null) { p.objectReferenceValue = uiCraft; soRoot.ApplyModifiedProperties(); }
        }

        panel.SetAsLastSibling();
        BringTooltipsToFront(canvasGO);

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] §14 合成 UI 已建：CraftPanel（左：产物列表 + 配方预览 + Craft 按钮）+ 仓库挪到右侧并排 + 接 UI_Craft/UI_Root。" +
                  "产物 Steel Sword(3 铁矿)/Iron Helmet(2 铁矿)。走近铁匠按 W 开铁匠界面；选产物，材料够则 Craft 产物入背包。");
    }

    // 合成试玩用：在玩家附近多放几个 Iron Ore 拾取物（单个配方要 2-3 个，默认场景只有 1 个不够合成）。
    // 放在 §13 三件拾取物右侧，避免重叠。可叠成一摞（Iron Ore maxStackSize=20）。幂等性弱（每次都新增 5 个）——按需跑。
    [MenuItem("Tools/MCP Tuning/§14 - Build Craft Demo (extra Iron Ore)")]
    public static void BuildCraftDemo()
    {
        var ore = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemDataSO>(ItemDataDir + "/Material - Iron Ore.asset");
        var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPickupPrefabPath);
        if (ore == null || pickupPrefab == null) { Debug.LogError("[MCP] 缺 Iron Ore 或拾取物预制体，先跑 §13 - Build C1 Demo"); return; }

        var player = Object.FindFirstObjectByType<Game.Player.Player>();
        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;
        for (int i = 0; i < 5; i++)
            PlacePickupInstance(pickupPrefab, basePos + new Vector3(6f + i * 1.1f, 0.5f, 0f), ore);

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        Debug.Log("[MCP] §14 合成试玩：玩家右侧放 5 个 Iron Ore 拾取物（可叠成 1 摞=5），足够合成 Steel Sword(3)+Iron Helmet(2)。");
    }

    // 配方条目：材料 + 所需数量（Inventory_Item 只用 itemData/stackSize；itemId 等由构造器生成但不影响配方）。
    private static Game.Inventory.Inventory_Item MakeRecipeEntry(Game.Inventory.ItemDataSO material, int amount)
    {
        var entry = new Game.Inventory.Inventory_Item(material);
        entry.stackSize = amount;
        return entry;
    }

    // 合成列表里一行：槽底(接收点击) + 产物图标 + 名称，接 UI_CraftListButton 序列化字段。
    private static UI_CraftListButton CreateCraftListButton(RectTransform parent)
    {
        var btn = NewUIChild("UI_CraftListButton", parent);
        btn.sizeDelta = new Vector2(230, 56);
        var bg = btn.gameObject.AddComponent<Image>();
        bg.color = new Color(0.18f, 0.16f, 0.14f, 0.9f); // raycastTarget 默认 true，接收点击
        var comp = btn.gameObject.AddComponent<UI_CraftListButton>();

        var icon = NewUIChild("Icon", btn);
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f);
        icon.sizeDelta = new Vector2(44, 44);
        icon.anchoredPosition = new Vector2(-80, 0);
        var iconImg = icon.gameObject.AddComponent<Image>();
        iconImg.preserveAspect = true; iconImg.raycastTarget = false; iconImg.color = Color.clear;

        var nameT = AddTMP(btn, "Name", 17, FontStyles.Normal, new Vector2(25, 0), new Vector2(150, 50));
        nameT.alignment = TextAlignmentOptions.Left;

        var so = new SerializedObject(comp);
        so.FindProperty("icon").objectReferenceValue = iconImg;
        so.FindProperty("nameText").objectReferenceValue = nameT;
        so.ApplyModifiedProperties();
        return comp;
    }

    // 预览里一条材料需求：图标 + 下方"已有/需要"，接 UI_CraftPreviwSlot 序列化字段。
    private static UI_CraftPreviwSlot CreateCraftPreviwSlot(RectTransform parent, Vector2 pos)
    {
        var slot = NewUIChild("UI_CraftPreviwSlot", parent);
        slot.anchorMin = slot.anchorMax = slot.pivot = new Vector2(0.5f, 0.5f);
        slot.sizeDelta = new Vector2(60, 84);
        slot.anchoredPosition = pos;
        var comp = slot.gameObject.AddComponent<UI_CraftPreviwSlot>();

        var icon = NewUIChild("Icon", slot);
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f);
        icon.sizeDelta = new Vector2(56, 56);
        icon.anchoredPosition = new Vector2(0, 12);
        var iconImg = icon.gameObject.AddComponent<Image>();
        iconImg.preserveAspect = true; iconImg.raycastTarget = false; iconImg.color = Color.clear;

        var amt = AddTMP(slot, "Amount", 15, FontStyles.Bold, new Vector2(0, -30), new Vector2(64, 22));
        amt.alignment = TextAlignmentOptions.Center;

        var so = new SerializedObject(comp);
        so.FindProperty("icon").objectReferenceValue = iconImg;
        so.FindProperty("amountText").objectReferenceValue = amt;
        so.ApplyModifiedProperties();
        return comp;
    }

    // Craft 按钮（uGUI Button；UI_CraftPreviw 在 Awake 挂 onClick，材料不足时 interactable=false 自动变灰）。
    private static UnityEngine.UI.Button CreateCraftButton(RectTransform parent, Vector2 pos)
    {
        var btn = NewUIChild("CraftButton", parent);
        btn.anchorMin = btn.anchorMax = btn.pivot = new Vector2(0.5f, 0.5f);
        btn.sizeDelta = new Vector2(170, 56);
        btn.anchoredPosition = pos;
        var img = btn.gameObject.AddComponent<Image>();
        img.color = new Color(0.45f, 0.32f, 0.12f, 1f);
        var button = btn.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = img;

        var label = AddTMP(btn, "Label", 20, FontStyles.Bold, Vector2.zero, new Vector2(170, 56));
        label.text = "Craft";
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }

    // --------------------------- §14-C4 商店 UI（商人处，金币买卖） ---------------------------
    // 配置货架物品的商人字段(价格/进货堆叠) + 建货架清单 SO；在 UI_Canvas 下建居中 MerchantPanel（左货架 + 右玩家背包
    // + 顶部金币）；商人预制体挂 Inventory_Merchant 并指定 shopData；接 UI_Root.merchantUI。运行时走近商人按 W 开店，
    // 点货架买、点背包卖（Ctrl 整叠，Z 重新进货）。幂等：面板已存在则删旧重建。
    [MenuItem("Tools/MCP Tuning/§14 - Build Merchant UI")]
    public static void BuildMerchantUI()
    {
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[MCP] 无 UI_Canvas，先跑 Build Skill Tree (Scaffold + Nodes)"); return; }

        // 1) 货架物品的商人字段（价格 + 进货堆叠范围）+ 货架清单 SO
        EnsureFolder(ItemDataDir);
        SetShopItem("Material - Iron Ore", 12, 3, 8);
        SetShopItem("Consumable - Health Potion", 35, 1, 3);
        SetShopItem("Consumable - Skill Tome", 90, 1, 2);
        SetShopItem("Equipment - Iron Sword", 120, 1, 1);
        SetShopItem("Equipment - Frost Armor", 160, 1, 1);
        SetShopItem("Equipment - Vampiric Charm", 200, 1, 1);

        var shopData = LoadOrCreateItemList("List of items - Shop", new[]
        {
            "Material - Iron Ore", "Consumable - Health Potion", "Consumable - Skill Tome",
            "Equipment - Iron Sword", "Equipment - Frost Armor", "Equipment - Vampiric Charm",
        });

        // 2) 删旧 MerchantPanel
        var existing = canvasGO.GetComponentInChildren<UI_Merchant>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        // 3) MerchantPanel（居中，商人是独立 NPC 不与铁匠界面并存）
        var panel = NewUIChild("MerchantPanel", canvasGO.transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1180, 680);
        panel.anchoredPosition = Vector2.zero;
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.color = new Color(0.10f, 0.085f, 0.07f, 0.97f);
        var uiMerchant = panel.gameObject.AddComponent<UI_Merchant>();
        AddArtDecoFrame(panel);

        var title = AddTMP(panel, "Title", 30, FontStyles.Bold, new Vector2(0, 305), new Vector2(600, 44));
        title.text = "Merchant"; title.alignment = TextAlignmentOptions.Center;

        var gold = AddTMP(panel, "Gold", 22, FontStyles.Bold, new Vector2(0, 262), new Vector2(600, 30));
        gold.text = "Gold: 0"; gold.alignment = TextAlignmentOptions.Center;
        gold.color = new Color(1f, 0.82f, 0.29f);

        var hint = AddTMP(panel, "Hint", 15, FontStyles.Italic, new Vector2(0, -322), new Vector2(1000, 26));
        hint.text = "Shop: click to buy   ·   Backpack: click to sell   ·   Ctrl = full stack   ·   Z = restock";
        hint.alignment = TextAlignmentOptions.Center; hint.color = new Color(1f, 1f, 1f, 0.6f);

        // 4) 货架(左, MerchantStock) + 玩家背包(右, PlayerInventory)
        var shelfParent = BuildMerchantGrid(panel, "Shop", new Vector2(-300, -40), new Vector2(356, 460), 12, 4, false);
        var backpackParent = BuildMerchantGrid(panel, "Backpack", new Vector2(280, -40), new Vector2(444, 460), 20, 5, true);

        var soUI = new SerializedObject(uiMerchant);
        soUI.FindProperty("merchantStockParent").objectReferenceValue = shelfParent;
        soUI.FindProperty("playerInventoryParent").objectReferenceValue = backpackParent;
        soUI.FindProperty("goldText").objectReferenceValue = gold;
        soUI.ApplyModifiedProperties();

        // 5) 商人预制体挂 Inventory_Merchant + shopData
        EnsureMerchantStock(shopData);

        // 6) 接 UI_Root.merchantUI
        var root = canvasGO.GetComponent<UI_Root>();
        if (root != null)
        {
            var soRoot = new SerializedObject(root);
            var p = soRoot.FindProperty("merchantUI");
            if (p != null) { p.objectReferenceValue = uiMerchant; soRoot.ApplyModifiedProperties(); }
        }

        panel.SetAsLastSibling();
        BringTooltipsToFront(canvasGO);

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MCP] §14 商店 UI 已建：MerchantPanel（左货架 + 右背包 + 金币）+ 商人挂 Inventory_Merchant(shopData) + 接 UI_Root.merchantUI。" +
                  "走近商人按 W 开店；点货架买、点背包卖，Ctrl 整叠，Z 重新进货；材料买入进仓库材料堆。");
    }

    // 设置一件货架物品的商人字段（价格 + 进货堆叠范围），SetDirty 待统一 SaveAssets。
    private static void SetShopItem(string fileName, int price, int minStack, int maxStack)
    {
        var so = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemDataSO>(ItemDataDir + "/" + fileName + ".asset");
        if (so == null) { Debug.LogWarning("[MCP] 货架物品缺失：" + fileName); return; }
        so.itemPrice = price;
        so.minStackSizeAtShop = minStack;
        so.maxStackSizeAtShop = maxStack;
        EditorUtility.SetDirty(so);
    }

    // 载入/新建一个 ItemListDataSO，按文件名数组填充其 itemList。
    private static Game.Inventory.ItemListDataSO LoadOrCreateItemList(string fileName, string[] itemFiles)
    {
        string path = ItemDataDir + "/" + fileName + ".asset";
        var list = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemListDataSO>(path);
        if (list == null) { list = ScriptableObject.CreateInstance<Game.Inventory.ItemListDataSO>(); AssetDatabase.CreateAsset(list, path); }

        var items = new System.Collections.Generic.List<Game.Inventory.ItemDataSO>();
        foreach (var f in itemFiles)
        {
            var it = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemDataSO>(ItemDataDir + "/" + f + ".asset");
            if (it != null) items.Add(it);
        }
        list.itemList = items.ToArray();
        EditorUtility.SetDirty(list);
        AssetDatabase.SaveAssets();
        return list;
    }

    // 建一栏商店物品格容器（货架/背包复用）。playerSide=true → slotType=PlayerInventory（点击=卖）。
    private static UI_ItemSlotParent BuildMerchantGrid(RectTransform panel, string label, Vector2 pos, Vector2 size, int slotCount, int columns, bool playerSide)
    {
        var lbl = AddTMP(panel, label + "Label", 20, FontStyles.Bold, pos + new Vector2(0, size.y * 0.5f + 22), new Vector2(size.x, 30));
        lbl.text = label; lbl.alignment = TextAlignmentOptions.Center;

        var grid = NewUIChild(label + "Parent", panel);
        grid.anchorMin = grid.anchorMax = grid.pivot = new Vector2(0.5f, 0.5f);
        grid.sizeDelta = size; grid.anchoredPosition = pos;
        var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(80, 80); glg.spacing = new Vector2(8, 8);
        glg.padding = new RectOffset(6, 6, 6, 6);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; glg.constraintCount = columns;
        glg.childAlignment = TextAnchor.UpperCenter;
        var parentComp = grid.gameObject.AddComponent<UI_ItemSlotParent>();

        for (int i = 0; i < slotCount; i++)
        {
            var slot = CreateSlot<UI_MerchantSlot>(grid);
            if (playerSide)
            {
                var so = new SerializedObject(slot);
                var p = so.FindProperty("slotType");
                if (p != null) { p.enumValueIndex = 1; so.ApplyModifiedProperties(); } // PlayerInventory
            }
        }
        return parentComp;
    }

    // 给商人预制体挂 Inventory_Merchant + 指定 shopData（幂等；LoadPrefabContents+SaveAsPrefabAsset）。
    private static void EnsureMerchantStock(Game.Inventory.ItemListDataSO shopData)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MerchantPrefabPath);
        if (prefab == null) { Debug.LogError("[MCP] 无 Merchant 预制体，先跑 §14 - Build NPC Objects"); return; }

        var contents = PrefabUtility.LoadPrefabContents(MerchantPrefabPath);
        var merchant = contents.GetComponent<Game.Inventory.Inventory_Merchant>();
        if (merchant == null) merchant = contents.AddComponent<Game.Inventory.Inventory_Merchant>();
        merchant.maxInventorySize = 12;
        var so = new SerializedObject(merchant);
        var p = so.FindProperty("shopData");
        if (p != null) { p.objectReferenceValue = shopData; so.ApplyModifiedProperties(); }
        PrefabUtility.SaveAsPrefabAsset(contents, MerchantPrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    // --------------------------- §14-C5 掉落系统（敌人死亡掉物） ---------------------------
    // 建带刚体的掉落物预制体（Object_ItemPickup_Drop，复用静态拾取物为模板 + 加 Rigidbody2D）；给掉落物品设稀有度并建骷髅
    // 掉落表 SO；给 Enemy_Skeleton 预制体挂 Entity_DropManager 并指定掉落物预制体 + 掉落表。运行时击杀骷髅按稀有度掷骰
    // 掉物、落地后走近拾取。幂等：预制体/SO 已存在则覆盖更新（静态拾取物预制体作模板不被改动）。
    [MenuItem("Tools/MCP Tuning/§14 - Build Drop Setup")]
    public static void BuildDropSetup()
    {
        EnsureFolder(ItemPickupDir);
        EnsureFolder(ItemDataDir);

        // 1) 掉落物预制体：以静态拾取物为模板，解包成独立预制体，加 Rigidbody2D，碰撞体转实体，清空 itemData（运行时 SetupItem 注入）
        string dropPrefabPath = ItemPickupDir + "/Object_ItemPickup_Drop.prefab";
        var template = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPickupPrefabPath);
        if (template == null) { Debug.LogError("[MCP] 无 Object_ItemPickup 模板预制体，先跑 §13 - Build C1 Demo"); return; }

        var temp = (GameObject)PrefabUtility.InstantiatePrefab(template);
        PrefabUtility.UnpackPrefabInstance(temp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        temp.name = "Object_ItemPickup_Drop";

        var rb = temp.GetComponent<Rigidbody2D>();
        if (rb == null) rb = temp.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3.5f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = temp.GetComponent<Collider2D>();
        if (col != null) col.isTrigger = false;

        var pickup = temp.GetComponent<Game.Inventory.Object_ItemPickup>();
        if (pickup != null)
        {
            var soP = new SerializedObject(pickup);
            var pData = soP.FindProperty("itemData"); if (pData != null) pData.objectReferenceValue = null; // 通用掉落壳
            var pSr = soP.FindProperty("sr");  if (pSr  != null) pSr.objectReferenceValue  = temp.GetComponent<SpriteRenderer>();
            var pRb = soP.FindProperty("rb");  if (pRb  != null) pRb.objectReferenceValue  = rb;
            var pCol = soP.FindProperty("col"); if (pCol != null) pCol.objectReferenceValue = col;
            soP.ApplyModifiedProperties();
        }
        var sr0 = temp.GetComponent<SpriteRenderer>();
        if (sr0 != null) sr0.sprite = null; // 运行时由 SetupItem 设图标

        var dropPrefab = PrefabUtility.SaveAsPrefabAsset(temp, dropPrefabPath);
        Object.DestroyImmediate(temp);

        // 2) 掉落物品稀有度（越高越罕见）+ 骷髅掉落表 SO
        SetItemRarity("Material - Iron Ore", 100);        // 常见：掉率封顶 65%
        SetItemRarity("Consumable - Health Potion", 500); // 不常见：~50%
        SetItemRarity("Equipment - Iron Sword", 850);     // 稀有：~15%

        var dropData = LoadOrCreateItemList("List of items - Skeleton Drops", new[]
        {
            "Material - Iron Ore", "Consumable - Health Potion", "Equipment - Iron Sword",
        });

        // 3) Enemy_Skeleton 预制体挂 Entity_DropManager + 指定掉落物预制体 + 掉落表（LoadPrefabContents+SaveAsPrefabAsset）
        string skeletonPath = ActorsPrefabDir + "/Enemy_Skeleton.prefab";
        var skelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(skeletonPath);
        if (skelPrefab == null) { Debug.LogError("[MCP] 无 Enemy_Skeleton 预制体"); return; }

        var contents = PrefabUtility.LoadPrefabContents(skeletonPath);
        var dm = contents.GetComponent<Entity_DropManager>();
        if (dm == null) dm = contents.AddComponent<Entity_DropManager>();
        var soDm = new SerializedObject(dm);
        soDm.FindProperty("itemDropPrefab").objectReferenceValue = dropPrefab;
        soDm.FindProperty("dropData").objectReferenceValue = dropData;
        soDm.ApplyModifiedProperties();
        PrefabUtility.SaveAsPrefabAsset(contents, skeletonPath);
        PrefabUtility.UnloadPrefabContents(contents);

        AssetDatabase.SaveAssets();
        Debug.Log("[MCP] §14 掉落系统已建：Object_ItemPickup_Drop 预制体(带刚体) + Skeleton Drops 掉落表(铁矿/血瓶/铁剑) + " +
                  "Enemy_Skeleton 挂 Entity_DropManager。击杀骷髅按稀有度掷骰掉物、落地后走近拾取。");
    }

    // 设一件物品的掉落稀有度（同步刷新只读 dropChance 展示）。
    private static void SetItemRarity(string fileName, int rarity)
    {
        var so = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemDataSO>(ItemDataDir + "/" + fileName + ".asset");
        if (so == null) { Debug.LogWarning("[MCP] 掉落物品缺失：" + fileName); return; }
        so.itemRarity = rarity;
        so.dropChance = so.GetDropChance();
        EditorUtility.SetDirty(so);
    }
}
#endif
