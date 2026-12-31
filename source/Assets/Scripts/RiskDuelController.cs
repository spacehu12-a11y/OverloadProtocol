using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum RiskDifficulty
{
    Easy,
    Normal,
    Hard
}

/// <summary>
/// 「过载协议」v6 主控制器。
/// 每回合拆成扫描、能力、同化值三个阶段页面；右侧常驻本轮样本记录。
/// 基础牌「验牌」只查看侵蚀值；玩家独立能力「高级验牌」查看侵蚀值与种类并带 3 回合冷却。
/// </summary>
public class RiskDuelController : MonoBehaviour
{
    [Serializable]
    public class RiskTypeEntry
    {
        public string id;
        public string displayName;
        [Min(0)] public int risk;
        public RiskCardDefinition ability;
        public RiskCardDefinition exclusiveAbility;
        public Sprite icon;
        public Color accentColor = Color.white;
    }

    [Serializable]
    public class RiskActionSlot
    {
        public Button button;
        public Text label;
        public Text detail;
        public CanvasGroup group;
        public Image outline;
    }

    [Serializable]
    public class SaveSlotWidget
    {
        public Button button;
        public Text titleText;
        public Text detailText;
    }

    [Serializable]
    public class AbilityCatalogSlot
    {
        public Image icon;
        public Text nameText;
        public Text effectText;
        public Text sourceText;
    }

    [Serializable]
    public class ScanDisplaySlot
    {
        public GameObject root;
        public Image typeIcon;
        public Text typeName;
        public Text valueText;
        public Image baseIcon;
        public Text baseName;
        public Text baseDescription;
        public GameObject exclusiveRoot;
        public Image exclusiveIcon;
        public Text exclusiveName;
        public Text exclusiveDescription;
    }

    private enum InspectSource
    {
        None,
        Card,
        PlayerAbility
    }

    private enum SlotMode
    {
        Load,
        NewGame
    }

    [Header("规则")]
    [SerializeField, Min(1)] private int maxRisk = 80;
    [SerializeField, Min(1f)] private float enemyRiskLimitMultiplier = 1.5f;
    [SerializeField, Min(1)] private int handLimit = 6;
    [SerializeField, Min(1)] private int enemyAbilityInterval = 3;
    [SerializeField, Min(0)] private int enemyAbilityDamage = 6;

    [Header("卡带类型（六种，每轮随机取三种）")]
    [SerializeField] private RiskTypeEntry[] riskTypes = new RiskTypeEntry[0];

    [Header("主菜单")]
    [SerializeField] private GameObject mainMenuRoot;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button loadGameButton;
    [SerializeField] private Button abilityCatalogButton;
    [SerializeField] private Button quitGameButton;

    [Header("能力介绍")]
    [SerializeField] private GameObject abilityCatalogPanel;
    [SerializeField] private Text abilityCatalogProgressText;
    [SerializeField] private Button abilityCatalogBackButton;
    [SerializeField] private AbilityCatalogSlot[] abilityCatalogSlots = new AbilityCatalogSlot[0];
    [SerializeField] private Sprite catalogUnknownSprite;

    [Header("扫描页与右侧样本记录")]
    [SerializeField] private GameObject scanPageRoot;
    [SerializeField] private Button scanContinueButton;
    [SerializeField] private GameObject scanSidebarRoot;
    [SerializeField] private ScanDisplaySlot[] scanPageSlots = new ScanDisplaySlot[0];
    [SerializeField] private ScanDisplaySlot[] scanSidebarSlots = new ScanDisplaySlot[0];

    [Header("阶段提示与玩家能力")]
    [SerializeField] private Text phaseTitleText;
    [SerializeField] private Text phaseHintText;
    [SerializeField] private Button playerAbilityButton;
    [SerializeField] private Text playerAbilityText;
    [SerializeField] private Button viewStatusButton;
    [SerializeField] private Text viewStatusButtonText;
    [SerializeField] private Button characterButton;
    [SerializeField] private GameObject characterPanel;
    [SerializeField] private Button characterCloseButton;
    [SerializeField] private Button sampleInfoCloseButton;

    [Header("界面：卡牌使用确认")]
    [SerializeField] private GameObject abilityConfirmPanel;
    [SerializeField] private Text abilityConfirmTitleText;
    [SerializeField] private Text abilityConfirmDescriptionText;
    [SerializeField] private Button abilityConfirmUseButton;
    [SerializeField] private Button abilityConfirmCancelButton;

    [Header("存档面板")]
    [SerializeField] private GameObject slotPanel;
    [SerializeField] private Text slotPanelTitle;
    [SerializeField] private Text slotPanelHint;
    [SerializeField] private Button slotBackButton;
    [SerializeField] private SaveSlotWidget[] saveSlots = new SaveSlotWidget[0];

    [Header("覆盖确认")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Text confirmText;
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;

    [Header("难度选择")]
    [SerializeField] private GameObject difficultyPanel;
    [SerializeField] private Text difficultyPanelTitle;
    [SerializeField] private Text difficultyPanelHint;
    [SerializeField] private Button difficultyEasyButton;
    [SerializeField] private Button difficultyNormalButton;
    [SerializeField] private Button difficultyHardButton;
    [SerializeField] private Button difficultyBackButton;

    [Header("游戏界面")]
    [SerializeField] private GameObject gameRoot;
    [SerializeField] private Text roundText;
    [SerializeField] private Text turnInfoText;
    [SerializeField] private Text recordText;
    [SerializeField] private Text playerRiskText;
    [SerializeField] private Text opponentRiskText;
    [SerializeField] private Text playerStatusText;
    [SerializeField] private Text opponentStatusText;
    [SerializeField] private Text playerHandCountText;
    [SerializeField] private Text opponentHandCountText;
    [SerializeField] private Text difficultyText;
    [SerializeField] private Image playerRiskFill;
    [SerializeField] private Image opponentRiskFill;

    [Header("界面：扫描 / 执行区")]
    [SerializeField] private Image dropZoneImage;
    [SerializeField] private Sprite dropZoneIdleSprite;
    [SerializeField] private Sprite dropZoneActiveSprite;
    [SerializeField] private Text scanText;
    [SerializeField] private Text feedbackText;
    [SerializeField] private Text dropZoneHintText;

    [Header("界面：手牌")]
    [SerializeField] private Transform handContainer;
    [SerializeField] private GameObject handCardTemplate;
    [SerializeField] private Text handTitleText;
    [SerializeField] private Text actionPointText;
    [SerializeField] private Text handEmptyText;
    [SerializeField] private GameObject handPanel;
    [SerializeField] private Button endAbilityButton;
    [SerializeField] private Image[] opponentCardBacks = new Image[0];

    [Header("界面：隐藏卡带")]
    [SerializeField] private RiskActionSlot[] riskActionSlots = new RiskActionSlot[3];

    [Header("界面：结算")]
    [SerializeField] private GameObject gameOverOverlay;
    [SerializeField] private Text resultTitleText;
    [SerializeField] private Text resultSubtitleText;
    [SerializeField] private Text resultSummaryText;
    [SerializeField] private Text resultRuleText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button resultMainMenuButton;

    [Header("界面：设置")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button settingsCloseButton;
    [SerializeField] private Button settingsMainMenuButton;
    [SerializeField] private Button settingsQuitButton;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Text volumeValueText;

    [Header("音频")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip riskClip;
    [SerializeField] private AudioClip cardClip;
    [SerializeField] private AudioClip healClip;
    [SerializeField] private AudioClip damageClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;

    [Header("表现参数")]
    [SerializeField] private Color safeFillColor = new Color(0.21f, 0.91f, 1f, 1f);
    [SerializeField] private Color dangerFillColor = new Color(1f, 0.25f, 0.47f, 1f);
    [SerializeField] private Color dangerTextColor = new Color(1f, 0.36f, 0.55f, 1f);
    [SerializeField] private Color opponentAccentColor = new Color(1f, 0.45f, 0.70f, 1f);
    [SerializeField] private Color noticeColor = new Color(0.86f, 0.98f, 1f, 1f);
    [SerializeField] private Color victoryColor = new Color(0.45f, 1f, 0.80f, 1f);
    [SerializeField, Min(0.1f)] private float feedbackHoldSeconds = 2.0f;
    [SerializeField, Min(0.05f)] private float feedbackFadeSeconds = 0.35f;
    [SerializeField, Min(0.1f)] private float barSmoothSpeed = 3.2f;
    [SerializeField, Min(0.05f)] private float revealDelaySeconds = 0.35f;
    [SerializeField, Min(0.05f)] private float riskPauseSeconds = 0.35f;
    [SerializeField, Min(0.1f)] private float roundHoldSeconds = 1.15f;

    [Header("舞台取景与转场")]
    [SerializeField] private CanvasGroup phaseFadeGroup;
    [SerializeField] private CanvasGroup viewfinderGroup;
    [SerializeField] private CanvasGroup spotlightGroup;
    [SerializeField] private CanvasGroup scanlineGroup;
    [SerializeField] private RectTransform scanlineRect;
    [SerializeField, Min(0.01f)] private float stageFadeOutSeconds = 0.08f;
    [SerializeField, Min(0.01f)] private float stageFadeInSeconds = 0.22f;
    [SerializeField, Min(0.01f)] private float viewfinderFadeSeconds = 0.16f;
    [SerializeField, Min(0.05f)] private float coreGlideSeconds = 0.28f;
    [SerializeField, Min(0.05f)] private float handRevealSeconds = 0.22f;
    [SerializeField, Min(0.05f)] private float handHideSeconds = 0.10f;
    [SerializeField, Min(0.05f)] private float scanSweepSeconds = 0.42f;
    [SerializeField, Min(0.01f)] private float scanCardStaggerSeconds = 0.05f;
    [SerializeField, Min(0.05f)] private float scanCardFadeSeconds = 0.20f;
    [SerializeField, Min(0.05f)] private float spotlightFadeSeconds = 0.25f;
    [SerializeField, Min(0f)] private float coreRevealOrderGapSeconds = 0.16f;

    private const int BoardSize = 3;
    private const string VolumePrefKey = "OverloadMasterVolume";

    private int round;
    private int playerRisk;
    private int opponentRisk;
    private int playerShield;
    private int opponentShield;
    private int playerNextBonus;
    private int opponentNextBonus;
    private int playerActionPoints;
    private bool playerTurn;
    private bool busy;
    private bool gameOver;
    private bool settingsOpen;
    private bool playerChoiceLocked;
    private bool inspectMode;
    private InspectSource inspectSource = InspectSource.None;
    private bool menuVisible = true;
    private bool scanPhase;
    private bool scanStatusOpen;
    private bool characterOpen;
    private readonly bool[] coreHovered = new bool[BoardSize];
    private readonly bool[] coreVanishing = new bool[BoardSize];
    private readonly float[] coreOutlineAlpha = new float[BoardSize];
    private static readonly Color CoreHoverGold = new Color(0.91f, 0.76f, 0.44f, 1f);
    private static readonly Color CorePlayerCyan = new Color(0.36f, 0.86f, 0.92f, 1f);
    private static readonly Color CoreOpponentRose = new Color(0.89f, 0.36f, 0.56f, 1f);
    private bool abilityPhase;
    private bool abilityCardUsedThisRound;
    private bool skipRiskThisRound;
    private bool takeTwoRisksThisRound;
    private bool transferRiskThisRound;
    private bool discardMode;
    private int pendingInspectCardIndex = -1;
    private bool abilityConfirmOpen;
    private int pendingAbilityCardIndex = -1;
    private readonly bool[] revealedSlots = new bool[BoardSize];
    private readonly bool[] valueRevealed = new bool[BoardSize];
    private int playerAbilityReadyRound = 1;

    private int wins;
    private int losses;
    private int bestRound;

    private int currentSlotIndex = -1;
    private SlotMode slotMode = SlotMode.Load;
    private int pendingOverwriteSlot = -1;
    private int pendingNewGameSlot = -1;
    private RiskDifficulty difficulty = RiskDifficulty.Normal;
    private int opponentBoardChoice = -1;
    private int[] boardTypeIndices = new int[BoardSize];
    private readonly List<int> playerBoardChoices = new List<int>();

    private readonly List<RiskCardDefinition> playerHand = new List<RiskCardDefinition>();
    private readonly List<RiskCardDefinition> opponentHand = new List<RiskCardDefinition>();

    private float masterVolume = 1f;
    private float playerDisplayFill;
    private float opponentDisplayFill;
    private float playerTargetFill;
    private float opponentTargetFill;

    private Coroutine feedbackRoutine;
    private Coroutine resolutionRoutine;
    private Coroutine stageTransitionRoutine;
    private bool transitioning;
    private CanvasGroup handMotionGroup;
    private RectTransform handContainerRect;
    private Vector2 handRestAnchoredPosition;
    private CanvasGroup[] scanCardGroups = new CanvasGroup[0];
    private Vector2[] scanCardRestPositions = new Vector2[0];
    private CanvasGroup mainMenuMotionGroup;
    private RectTransform mainMenuMotionRect;
    private Coroutine mainMenuRevealRoutine;

    private struct CorePose
    {
        public Vector2 position;
        public Vector3 scale;
        public float alpha;
    }

    private class PanelMotion
    {
        public GameObject root;
        public CanvasGroup group;
        public RectTransform scaleTarget;
        public Coroutine routine;
        public bool closing;
        public float openSeconds;
        public float closeSeconds;
        public float startScale;
    }

    private readonly List<PanelMotion> panelMotions = new List<PanelMotion>();

    private int SafeMaxRisk
    {
        get { return Mathf.Max(1, maxRisk); }
    }

    private int OpponentMaxRisk
    {
        get { return Mathf.Max(1, Mathf.RoundToInt(SafeMaxRisk * Mathf.Max(1f, enemyRiskLimitMultiplier))); }
    }

    public bool CanInteractWithCards
    {
        get
        {
            if (gameOver || settingsOpen || menuVisible || gameRoot == null || !gameRoot.activeSelf) return false;
            if (transitioning) return false;
            if (abilityConfirmOpen) return false;
            if (discardMode) return true;
            return abilityPhase && !busy && !inspectMode;
        }
    }

    private void Start()
    {
        LoadVolumeSetting();
        RegisterListeners();
        InitializeStagePresentation();
        ShowMainMenu();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscape();
        }

        float step = Time.unscaledDeltaTime * barSmoothSpeed;
        playerDisplayFill = Mathf.MoveTowards(playerDisplayFill, playerTargetFill, step);
        opponentDisplayFill = Mathf.MoveTowards(opponentDisplayFill, opponentTargetFill, step);
        ApplyBar(playerRiskFill, playerDisplayFill, playerTargetFill);
        ApplyBar(opponentRiskFill, opponentDisplayFill, opponentTargetFill);
        UpdateCoreOutlineVisuals();
    }

    // -----------------------------------------------------------------
    // 按钮绑定
    // -----------------------------------------------------------------

    private void RegisterListeners()
    {
        if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGameClicked);
        if (loadGameButton != null) loadGameButton.onClick.AddListener(OnLoadGameClicked);
        if (abilityCatalogButton != null) abilityCatalogButton.onClick.AddListener(OnAbilityCatalogClicked);
        if (quitGameButton != null) quitGameButton.onClick.AddListener(OnQuitGameClicked);
        if (abilityCatalogBackButton != null) abilityCatalogBackButton.onClick.AddListener(OnAbilityCatalogBackClicked);
        if (slotBackButton != null) slotBackButton.onClick.AddListener(OnSlotBackClicked);
        if (confirmYesButton != null) confirmYesButton.onClick.AddListener(OnConfirmOverwriteYes);
        if (confirmNoButton != null) confirmNoButton.onClick.AddListener(OnConfirmOverwriteNo);
        if (difficultyEasyButton != null) difficultyEasyButton.onClick.AddListener(() => OnDifficultyChosen(RiskDifficulty.Easy));
        if (difficultyNormalButton != null) difficultyNormalButton.onClick.AddListener(() => OnDifficultyChosen(RiskDifficulty.Normal));
        if (difficultyHardButton != null) difficultyHardButton.onClick.AddListener(() => OnDifficultyChosen(RiskDifficulty.Hard));
        if (difficultyBackButton != null) difficultyBackButton.onClick.AddListener(OnDifficultyBackClicked);
        if (endAbilityButton != null) endAbilityButton.onClick.AddListener(OnEndAbilityClicked);
        if (scanContinueButton != null) scanContinueButton.onClick.AddListener(OnScanContinueClicked);
        if (playerAbilityButton != null) playerAbilityButton.onClick.AddListener(OnPlayerAbilityClicked);
        if (viewStatusButton != null) viewStatusButton.onClick.AddListener(OnViewStatusClicked);
        if (characterButton != null) characterButton.onClick.AddListener(OnCharacterClicked);
        if (characterCloseButton != null) characterCloseButton.onClick.AddListener(OnCharacterCloseClicked);
        if (sampleInfoCloseButton != null) sampleInfoCloseButton.onClick.AddListener(OnSampleInfoCloseClicked);
        if (abilityConfirmUseButton != null) abilityConfirmUseButton.onClick.AddListener(OnAbilityConfirmUseClicked);
        if (abilityConfirmCancelButton != null) abilityConfirmCancelButton.onClick.AddListener(OnAbilityConfirmCancelClicked);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
        if (settingsCloseButton != null) settingsCloseButton.onClick.AddListener(OnSettingsCloseClicked);
        if (settingsMainMenuButton != null) settingsMainMenuButton.onClick.AddListener(OnSettingsMainMenuClicked);
        if (settingsQuitButton != null) settingsQuitButton.onClick.AddListener(OnQuitGameClicked);
        if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
        if (resultMainMenuButton != null) resultMainMenuButton.onClick.AddListener(OnResultMainMenuClicked);
        if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);

        if (saveSlots != null)
        {
            for (int i = 0; i < saveSlots.Length; i++)
            {
                if (saveSlots[i] == null || saveSlots[i].button == null) continue;
                int captured = i;
                saveSlots[i].button.onClick.AddListener(() => OnSlotClicked(captured));
            }
        }

        if (riskActionSlots != null)
        {
            for (int i = 0; i < riskActionSlots.Length; i++)
            {
                if (riskActionSlots[i] == null || riskActionSlots[i].button == null) continue;
                int captured = i;
                riskActionSlots[i].button.onClick.AddListener(() => OnRiskSlotClicked(captured));
            }
        }
    }

    private void HandleEscape()
    {
        if (transitioning) return;

        if (abilityCatalogPanel != null && abilityCatalogPanel.activeSelf)
        {
            OnAbilityCatalogBackClicked();
            return;
        }

        if (confirmPanel != null && confirmPanel.activeSelf)
        {
            OnConfirmOverwriteNo();
            return;
        }

        if (settingsOpen)
        {
            CloseSettings();
            return;
        }

        if (abilityConfirmOpen)
        {
            OnAbilityConfirmCancelClicked();
            return;
        }

        if (characterOpen)
        {
            OnCharacterCloseClicked();
            return;
        }

        if (scanStatusOpen)
        {
            OnSampleInfoCloseClicked();
            return;
        }

        if (difficultyPanel != null && difficultyPanel.activeSelf)
        {
            OnDifficultyBackClicked();
            return;
        }

        if (slotPanel != null && slotPanel.activeSelf)
        {
            OnSlotBackClicked();
            return;
        }

        if (IsGameVisible() && !gameOver && !busy && !playerChoiceLocked)
        {
            OpenSettings();
        }
    }

    // -----------------------------------------------------------------
    // 主菜单与存档位
    // -----------------------------------------------------------------

    private void ShowMainMenu()
    {
        StopAllCoroutines();
        feedbackRoutine = null;
        resolutionRoutine = null;
        stageTransitionRoutine = null;
        mainMenuRevealRoutine = null;
        transitioning = false;
        ResetStagePresentationForIdle();
        ResetPanelMotionsForSceneChange();

        menuVisible = true;
        settingsOpen = false;
        busy = false;
        gameOver = false;
        playerChoiceLocked = false;
        playerTurn = false;
        abilityPhase = false;
        scanPhase = false;
        scanStatusOpen = false;
        characterOpen = false;
        inspectMode = false;
        inspectSource = InspectSource.None;
        discardMode = false;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;

        SetActive(mainMenuRoot, true);
        SetActive(gameRoot, false);
        SetActive(slotPanel, false);
        SetActive(difficultyPanel, false);
        SetActive(abilityCatalogPanel, false);
        SetActive(confirmPanel, false);
        SetActive(settingsPanel, false);
        SetActive(gameOverOverlay, false);
        if (settingsButton != null) settingsButton.interactable = false;
        if (mainMenuRoot != null) mainMenuRoot.transform.SetAsLastSibling();
        PlayMainMenuReveal();
    }

    private void OnNewGameClicked()
    {
        PlaySfx(clickClip, 0.5f);
        OpenSlotPanel(SlotMode.NewGame);
    }

    private void OnLoadGameClicked()
    {
        PlaySfx(clickClip, 0.5f);
        OpenSlotPanel(SlotMode.Load);
    }

    private void OnAbilityCatalogClicked()
    {
        PlaySfx(clickClip, 0.5f);
        menuVisible = false;
        SetActive(mainMenuRoot, false);
        HidePanel(slotPanel);
        HidePanel(difficultyPanel);
        HidePanel(confirmPanel);
        ShowPanel(abilityCatalogPanel);
        RefreshAbilityCatalog();
    }

    private void OnAbilityCatalogBackClicked()
    {
        PlaySfx(clickClip, 0.5f);
        ShowMainMenu();
    }

    private void RefreshAbilityCatalog()
    {
        if (abilityCatalogSlots == null) return;

        int slotIndex = 0;
        int discoveredCount = 0;
        int total = 0;

        RiskCardDefinition baseCard = FindBaseInspectCard();
        if (baseCard != null)
        {
            AddCatalogEntry(baseCard, "基础牌 · 所有卡带", ref slotIndex, ref discoveredCount, ref total);
        }

        if (riskTypes != null)
        {
            for (int i = 0; i < riskTypes.Length; i++)
            {
                RiskTypeEntry type = riskTypes[i];
                if (type == null || type.exclusiveAbility == null) continue;
                string source = $"专属牌 · 来自：{type.displayName}（侵蚀 +{type.risk}）";
                AddCatalogEntry(type.exclusiveAbility, source, ref slotIndex, ref discoveredCount, ref total);
            }
        }

        for (int i = slotIndex; i < abilityCatalogSlots.Length; i++)
        {
            AbilityCatalogSlot slot = abilityCatalogSlots[i];
            if (slot != null && slot.nameText != null)
            {
                slot.nameText.transform.parent.gameObject.SetActive(false);
            }
        }

        if (abilityCatalogProgressText != null)
        {
            abilityCatalogProgressText.text = $"已发现 {discoveredCount} / {Mathf.Max(1, total)}";
        }
    }

    private RiskCardDefinition FindBaseInspectCard()
    {
        if (riskTypes == null) return null;
        for (int i = 0; i < riskTypes.Length; i++)
        {
            RiskTypeEntry type = riskTypes[i];
            if (type != null && type.ability != null && type.ability.effect == RiskCardEffect.InspectRisk)
            {
                return type.ability;
            }
        }
        for (int i = 0; i < riskTypes.Length; i++)
        {
            if (riskTypes[i] != null && riskTypes[i].ability != null) return riskTypes[i].ability;
        }
        return null;
    }

    private void AddCatalogEntry(RiskCardDefinition ability, string source,
        ref int slotIndex, ref int discoveredCount, ref int total)
    {
        if (ability == null) return;
        if (slotIndex >= abilityCatalogSlots.Length) return;

        AbilityCatalogSlot slot = abilityCatalogSlots[slotIndex];
        if (slot == null) { slotIndex++; return; }

        bool discovered = RiskDiscoverySystem.IsDiscovered(ability.id);
        if (slot.icon != null)
        {
            slot.icon.sprite = discovered ? ability.icon : catalogUnknownSprite;
            slot.icon.enabled = true;
            slot.icon.preserveAspect = true;
        }
        if (slot.nameText != null)
        {
            slot.nameText.text = discovered ? ability.displayName : "未遇到";
        }
        if (slot.effectText != null)
        {
            slot.effectText.text = discovered ? ability.description : "尚未接触过的能力";
        }
        if (slot.sourceText != null)
        {
            slot.sourceText.text = discovered ? source : "获取途径未知";
        }

        if (discovered) discoveredCount++;
        total++;
        slotIndex++;
    }

    private void OnQuitGameClicked()
    {
        PlaySfx(clickClip, 0.5f);
        QuitApplication();
    }

    private void OpenSlotPanel(SlotMode mode)
    {
        slotMode = mode;
        pendingOverwriteSlot = -1;
        menuVisible = false;

        SetActive(mainMenuRoot, false);
        HidePanel(abilityCatalogPanel);
        HidePanel(confirmPanel);
        HidePanel(difficultyPanel);
        ShowPanel(slotPanel);

        if (slotPanelTitle != null)
        {
            slotPanelTitle.text = mode == SlotMode.NewGame ? "开始新游戏" : "读取存档";
        }
        if (slotPanelHint != null)
        {
            slotPanelHint.text = mode == SlotMode.NewGame
                ? "选择存档位；已有存档会先确认是否覆盖。"
                : "选择一个正在进行的存档。";
        }

        RefreshSlotPanel();
    }

    private void OnSlotBackClicked()
    {
        PlaySfx(clickClip, 0.5f);
        ShowMainMenu();
    }

    private void RefreshSlotPanel()
    {
        if (saveSlots == null) return;

        for (int i = 0; i < saveSlots.Length; i++)
        {
            SaveSlotWidget widget = saveSlots[i];
            if (widget == null || widget.button == null) continue;

            RiskDuelSaveData data = RiskSaveSystem.LoadSlot(i);
            bool hasData = data != null;
            bool active = hasData && (data.version == 3 || data.version == 4 || data.version == 5) && data.hasActiveRun;
            bool loadable = active && data.round >= 1;

            if (widget.titleText != null)
            {
                widget.titleText.text = $"存档 {i + 1:00}";
            }

            if (widget.detailText != null)
            {
                if (!hasData)
                {
                    widget.detailText.text = "空存档";
                }
                else if (active)
                {
                    RiskDifficulty savedDifficulty = data.version >= 4
                        ? (RiskDifficulty)Mathf.Clamp(data.difficulty, 0, 2)
                        : RiskDifficulty.Normal;
                    string detail = $"{DifficultyName(savedDifficulty)} · 第 {data.round:00} 轮 · 你 {data.playerRisk}/{SafeMaxRisk} · 裁决者 {data.opponentRisk}/{OpponentMaxRisk}";
                    if (slotMode == SlotMode.NewGame) detail += " · 点击覆盖";
                    widget.detailText.text = detail;
                }
                else
                {
                    widget.detailText.text = slotMode == SlotMode.NewGame
                        ? $"已结束 · 第 {data.round:00} 轮 · 点击开始新局"
                        : "已结束 · 不可读取";
                }
            }

            widget.button.interactable = slotMode == SlotMode.NewGame || loadable;
            CanvasGroup group = widget.button.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = widget.button.interactable ? 1f : 0.45f;
            }
        }
    }

    private void OnSlotClicked(int index)
    {
        if (index < 0 || index >= RiskSaveSystem.SlotCount) return;
        PlaySfx(clickClip, 0.5f);

        if (slotMode == SlotMode.Load)
        {
            RiskDuelSaveData data = RiskSaveSystem.LoadSlot(index);
            if (data == null || (data.version != 3 && data.version != 4 && data.version != 5) || !data.hasActiveRun)
            {
                RefreshSlotPanel();
                return;
            }

            if (!LoadRun(index, data))
            {
                if (slotPanelHint != null)
                {
                    slotPanelHint.text = "存档无法读取或已损坏，请尝试其他存档位。";
                }
                RefreshSlotPanel();
                return;
            }
            return;
        }

        RiskDuelSaveData existing = RiskSaveSystem.LoadSlot(index);
        if (existing != null)
        {
            pendingOverwriteSlot = index;
            if (confirmText != null)
            {
                confirmText.text = $"存档 {index + 1:00} 已有数据。\n覆盖该存档并开始新游戏？";
            }
            ShowPanel(confirmPanel);
            return;
        }

        OpenDifficultyPanel(index);
    }

    private void OnConfirmOverwriteYes()
    {
        PlaySfx(clickClip, 0.5f);
        int index = pendingOverwriteSlot;
        pendingOverwriteSlot = -1;
        if (index >= 0)
        {
            OpenDifficultyPanel(index);
        }
    }

    private void OpenDifficultyPanel(int slotIndex)
    {
        pendingNewGameSlot = slotIndex;
        pendingOverwriteSlot = -1;
        HidePanel(confirmPanel);
        HidePanel(slotPanel);
        ShowPanel(difficultyPanel);
        if (difficultyPanelTitle != null)
        {
            difficultyPanelTitle.text = $"选择难度 · 存档 {slotIndex + 1:00}";
        }
        if (difficultyPanelHint != null)
        {
            difficultyPanelHint.text = "简单：裁决者知道全部侵蚀值，拿剩余卡带里最大的。\n"
                + "普通：裁决者不知道侵蚀值，从剩余卡带中随机选。\n"
                + "困难：与改造人信息相同，尽量选侵蚀值增加最小的。\n"
                + "裁决者不持有卡牌，只使用每隔几回合发动的固定能力。";
        }
    }

    private void OnDifficultyChosen(RiskDifficulty chosen)
    {
        PlaySfx(clickClip, 0.5f);
        if (pendingNewGameSlot < 0 || pendingNewGameSlot >= RiskSaveSystem.SlotCount) return;
        int slotIndex = pendingNewGameSlot;
        pendingNewGameSlot = -1;
        StartNewRun(slotIndex, chosen);
    }

    private void OnDifficultyBackClicked()
    {
        PlaySfx(clickClip, 0.45f);
        pendingNewGameSlot = -1;
        OpenSlotPanel(SlotMode.NewGame);
    }

    private void OnConfirmOverwriteNo()
    {
        PlaySfx(clickClip, 0.45f);
        pendingOverwriteSlot = -1;
        HidePanel(confirmPanel);
    }

    // -----------------------------------------------------------------
    // 开始 / 读取 / 回合
    // -----------------------------------------------------------------

    private void StartNewRun(int slotIndex, RiskDifficulty selectedDifficulty)
    {
        StopAllCoroutines();
        resolutionRoutine = null;
        feedbackRoutine = null;
        stageTransitionRoutine = null;
        mainMenuRevealRoutine = null;
        transitioning = true;
        ResetPanelMotionsForSceneChange();
        SetPhaseOverlayAlphaInstant(1f);
        SetSelectionOverlaysAlphaInstant(0f);
        if (scanlineGroup != null) scanlineGroup.alpha = 0f;
        RestoreHandPose();
        RestoreScanCardPose();

        currentSlotIndex = slotIndex;
        difficulty = selectedDifficulty;
        scanStatusOpen = false;
        characterOpen = false;
        settingsOpen = false;
        menuVisible = false;
        gameOver = false;
        busy = false;
        playerTurn = true;
        playerChoiceLocked = false;
        inspectMode = false;
        inspectSource = InspectSource.None;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        abilityCardUsedThisRound = false;
        skipRiskThisRound = false;
        takeTwoRisksThisRound = false;
        transferRiskThisRound = false;
        discardMode = false;
        playerAbilityReadyRound = 1;
        round = 1;
        playerRisk = 0;
        opponentRisk = 0;
        playerShield = 0;
        opponentShield = 0;
        playerNextBonus = 0;
        opponentNextBonus = 0;
        playerActionPoints = 1;
        wins = 0;
        losses = 0;
        bestRound = 0;
        playerBoardChoices.Clear();
        opponentBoardChoice = -1;
        for (int i = 0; i < revealedSlots.Length; i++) revealedSlots[i] = false;

        playerHand.Clear();
        opponentHand.Clear();

        SetActive(mainMenuRoot, false);
        SetActive(slotPanel, false);
        SetActive(difficultyPanel, false);
        SetActive(abilityCatalogPanel, false);
        SetActive(confirmPanel, false);
        SetActive(settingsPanel, false);
        SetActive(gameOverOverlay, false);
        SetActive(gameRoot, true);

        ClearFeedback();
        ResetDropZoneVisual();
        UpdateRecordText();
        UpdateHud();
        SnapBars();
        RefreshHand();
        RefreshOpponentHandDock();

        // 新局建立时写入初始存档；之后只在每轮结束时更新。
        SaveCurrentRun(true);
        BeginRound();
        Debug.Log($"[过载协议] 新游戏写入存档位 {slotIndex + 1:00}，难度 {DifficultyName(difficulty)}。");
        stageTransitionRoutine = StartCoroutine(PlayInfoEntryRoutine());
    }

    private bool LoadRun(int slotIndex, RiskDuelSaveData data)
    {
        if (!TryRestore(data))
        {
            return false;
        }

        StopAllCoroutines();
        resolutionRoutine = null;
        feedbackRoutine = null;
        stageTransitionRoutine = null;
        mainMenuRevealRoutine = null;
        transitioning = true;
        ResetPanelMotionsForSceneChange();
        SetPhaseOverlayAlphaInstant(1f);
        SetSelectionOverlaysAlphaInstant(0f);
        if (scanlineGroup != null) scanlineGroup.alpha = 0f;
        RestoreHandPose();
        RestoreScanCardPose();

        currentSlotIndex = slotIndex;
        scanStatusOpen = false;
        characterOpen = false;
        settingsOpen = false;
        menuVisible = false;
        gameOver = false;
        busy = false;
        playerChoiceLocked = false;
        inspectMode = false;
        inspectSource = InspectSource.None;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        abilityCardUsedThisRound = false;
        skipRiskThisRound = false;
        takeTwoRisksThisRound = false;
        transferRiskThisRound = false;
        discardMode = false;

        SetActive(mainMenuRoot, false);
        SetActive(slotPanel, false);
        SetActive(difficultyPanel, false);
        SetActive(abilityCatalogPanel, false);
        SetActive(confirmPanel, false);
        SetActive(settingsPanel, false);
        SetActive(gameOverOverlay, false);
        SetActive(gameRoot, true);

        ClearFeedback();
        ResetDropZoneVisual();
        UpdateRecordText();
        UpdateHud();
        SnapBars();
        RefreshHand();
        RefreshOpponentHandDock();

        BeginRound();
        Debug.Log($"[过载协议] 读取存档位 {slotIndex + 1:00}：ROUND {round:00}，难度 {DifficultyName(difficulty)}，你 {playerRisk}/{SafeMaxRisk}，裁决者 {opponentRisk}/{OpponentMaxRisk}。");
        stageTransitionRoutine = StartCoroutine(PlayInfoEntryRoutine());
        return true;
    }

    private void BeginRound()
    {
        if (gameOver) return;

        playerTurn = true;
        busy = false;
        playerChoiceLocked = false;
        inspectMode = false;
        inspectSource = InspectSource.None;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        playerActionPoints = 1;
        scanPhase = true;
        scanStatusOpen = false;
        characterOpen = false;
        abilityPhase = false;
        abilityCardUsedThisRound = false;
        skipRiskThisRound = false;
        takeTwoRisksThisRound = false;
        transferRiskThisRound = false;
        discardMode = false;
        playerBoardChoices.Clear();
        opponentBoardChoice = -1;
        for (int i = 0; i < revealedSlots.Length; i++) revealedSlots[i] = false;
        for (int i = 0; i < valueRevealed.Length; i++) valueRevealed[i] = false;

        GenerateBoard();
        ResetRoundActionSlots();
        RefreshScanDisplays();
        ShowFeedback($"ROUND {round:00} · 本轮卡带信息已载入。", noticeColor);

        UpdateHud();
        RefreshHand();
        RefreshOpponentHandDock();

        SetRiskActionsInteractable(false);
        if (settingsButton != null) settingsButton.interactable = true;
        if (endAbilityButton != null) endAbilityButton.interactable = true;
    }

    private void GenerateBoard()
    {
        for (int i = 0; i < boardTypeIndices.Length; i++)
        {
            boardTypeIndices[i] = -1;
        }

        List<int> pool = new List<int>();
        if (riskTypes != null)
        {
            for (int i = 0; i < riskTypes.Length; i++)
            {
                if (riskTypes[i] != null && riskTypes[i].ability != null)
                {
                    pool.Add(i);
                }
            }
        }

        Shuffle(pool);
        for (int i = 0; i < BoardSize && i < pool.Count; i++)
        {
            boardTypeIndices[i] = pool[i];
        }

        // 位置单独打乱，扫描列表仍按类型目录顺序显示，避免泄露位置。
        for (int i = BoardSize - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int temp = boardTypeIndices[i];
            boardTypeIndices[i] = boardTypeIndices[j];
            boardTypeIndices[j] = temp;
        }

        string names = string.Empty;
        for (int typeIndex = 0; typeIndex < (riskTypes != null ? riskTypes.Length : 0); typeIndex++)
        {
            if (riskTypes[typeIndex] == null) continue;
            bool present = false;
            for (int slot = 0; slot < BoardSize; slot++)
            {
                if (boardTypeIndices[slot] == typeIndex)
                {
                    present = true;
                    break;
                }
            }
            if (!present) continue;
            if (names.Length > 0) names += " / ";
            names += riskTypes[typeIndex].displayName;
        }

        if (scanText != null)
        {
            scanText.text = "扫描：当前卡带类型  " + names;
        }
    }

    private void RefreshScanDisplays()
    {
        List<RiskTypeEntry> presentTypes = new List<RiskTypeEntry>();
        if (riskTypes != null)
        {
            for (int typeIndex = 0; typeIndex < riskTypes.Length; typeIndex++)
            {
                if (riskTypes[typeIndex] == null) continue;
                for (int slot = 0; slot < BoardSize; slot++)
                {
                    if (boardTypeIndices[slot] == typeIndex)
                    {
                        presentTypes.Add(riskTypes[typeIndex]);
                        break;
                    }
                }
            }
        }

        FillScanSlots(scanPageSlots, presentTypes, false);
        FillScanSlots(scanSidebarSlots, presentTypes, false);
    }

    private void FillScanSlots(ScanDisplaySlot[] slots, List<RiskTypeEntry> presentTypes, bool compact)
    {
        if (slots == null) return;
        for (int i = 0; i < slots.Length; i++)
        {
            ScanDisplaySlot slot = slots[i];
            if (slot == null) continue;
            bool used = i < presentTypes.Count;
            if (slot.root != null) slot.root.SetActive(used);
            if (!used) continue;

            RiskTypeEntry type = presentTypes[i];
            RiskCardDefinition baseCard = type.ability;
            if (slot.typeIcon != null)
            {
                Sprite iconSprite = type.icon != null ? type.icon : (baseCard != null ? baseCard.icon : null);
                slot.typeIcon.sprite = iconSprite;
                slot.typeIcon.enabled = iconSprite != null;
                slot.typeIcon.preserveAspect = true;
            }
            if (slot.typeName != null) slot.typeName.text = type.displayName;
            if (slot.valueText != null)
            {
                slot.valueText.text = $"侵蚀值 +{type.risk}";
                slot.valueText.color = type.accentColor;
            }
            if (slot.baseIcon != null)
            {
                slot.baseIcon.sprite = baseCard != null ? baseCard.icon : null;
                slot.baseIcon.enabled = baseCard != null && baseCard.icon != null;
                slot.baseIcon.preserveAspect = true;
            }
            if (slot.baseName != null)
            {
                string baseName = baseCard != null ? baseCard.displayName : "无";
                slot.baseName.text = compact ? "基础 · " + baseName : baseName;
            }
            if (slot.baseDescription != null)
            {
                slot.baseDescription.text = baseCard != null ? baseCard.description : string.Empty;
            }

            RiskCardDefinition exclusive = type.exclusiveAbility;
            bool hasExclusive = exclusive != null;
            if (slot.exclusiveRoot != null) slot.exclusiveRoot.SetActive(hasExclusive);
            if (slot.exclusiveIcon != null)
            {
                slot.exclusiveIcon.sprite = hasExclusive ? exclusive.icon : null;
                slot.exclusiveIcon.enabled = hasExclusive && exclusive.icon != null;
                slot.exclusiveIcon.preserveAspect = true;
            }
            if (slot.exclusiveName != null)
            {
                string exclusiveName = hasExclusive ? exclusive.displayName : "无专属牌";
                slot.exclusiveName.text = compact ? "专属 · " + exclusiveName : exclusiveName;
            }
            if (slot.exclusiveDescription != null)
            {
                slot.exclusiveDescription.text = hasExclusive ? exclusive.description : string.Empty;
            }
        }
    }

    private void ResetRoundActionSlots()
    {
        if (riskActionSlots == null) return;

        for (int i = 0; i < riskActionSlots.Length; i++)
        {
            RiskActionSlot slot = riskActionSlots[i];
            if (slot == null) continue;
            if (slot.label != null) slot.label.text = "?";
            if (slot.detail != null) slot.detail.text = string.Empty;
            if (slot.group != null)
            {
                slot.group.alpha = 1f;
                slot.group.interactable = true;
                slot.group.blocksRaycasts = true;
            }
            if (slot.button != null) slot.button.transform.localScale = Vector3.one;
            if (slot.outline != null)
            {
                Color outlineColor = CoreHoverGold;
                outlineColor.a = 0f;
                slot.outline.color = outlineColor;
                slot.outline.enabled = false;
            }
            if (i < coreHovered.Length) coreHovered[i] = false;
            if (i < coreVanishing.Length) coreVanishing[i] = false;
            if (i < coreOutlineAlpha.Length) coreOutlineAlpha[i] = 0f;
        }
    }

    // -----------------------------------------------------------------
    // 卡带交互效果：悬停金边、读牌脉冲、被选后消失
    // -----------------------------------------------------------------

    public void SetCoreHover(int slotIndex, bool hovered)
    {
        if (slotIndex < 0 || slotIndex >= coreHovered.Length) return;
        if (slotIndex < coreVanishing.Length && coreVanishing[slotIndex]) return;
        coreHovered[slotIndex] = hovered;
    }

    private bool CoreHoverAllowed()
    {
        if (transitioning || gameOver || settingsOpen || scanPhase || busy || menuVisible || !IsGameVisible()) return false;
        if (!playerTurn) return false;
        if (abilityPhase) return inspectMode;
        return !playerChoiceLocked && !skipRiskThisRound;
    }

    private void UpdateCoreOutlineVisuals()
    {
        if (riskActionSlots == null) return;
        bool allowed = CoreHoverAllowed();
        Color gold = CoreHoverGold;
        for (int i = 0; i < riskActionSlots.Length && i < coreOutlineAlpha.Length; i++)
        {
            RiskActionSlot slot = riskActionSlots[i];
            if (slot == null || slot.outline == null) continue;
            if (i < coreVanishing.Length && coreVanishing[i]) continue;
            bool show = allowed && i < coreHovered.Length && coreHovered[i];
            float target = show ? 1f : 0f;
            coreOutlineAlpha[i] = Mathf.MoveTowards(coreOutlineAlpha[i], target, Time.unscaledDeltaTime * 7f);
            gold.a = coreOutlineAlpha[i];
            slot.outline.color = gold;
            bool visible = coreOutlineAlpha[i] > 0.01f;
            if (slot.outline.enabled != visible) slot.outline.enabled = visible;
        }
    }

    private void PlayCoreDisappearEffects(bool playerSide)
    {
        if (riskActionSlots == null) return;
        for (int i = 0; i < riskActionSlots.Length && i < BoardSize; i++)
        {
            bool byPlayer = playerBoardChoices.Contains(i);
            bool byOpponent = i == opponentBoardChoice;
            if (playerSide ? !byPlayer : !byOpponent) continue;
            RiskActionSlot slot = riskActionSlots[i];
            if (slot == null || slot.button == null) continue;
            if (i < coreVanishing.Length && coreVanishing[i]) continue;
            if (i < coreVanishing.Length) coreVanishing[i] = true;
            if (i < coreHovered.Length) coreHovered[i] = false;
            StartCoroutine(FadeOutCore(slot, i, byPlayer));
        }
    }

    private IEnumerator FadeOutCore(RiskActionSlot slot, int index, bool byPlayer)
    {
        if (slot == null || slot.button == null) yield break;
        CanvasGroup group = slot.group != null ? slot.group : slot.button.GetComponent<CanvasGroup>();
        Transform buttonTransform = slot.button.transform;
        Vector3 startScale = buttonTransform.localScale;
        if (startScale == Vector3.zero) startScale = Vector3.one;
        Color flash = byPlayer ? CorePlayerCyan : CoreOpponentRose;
        if (slot.outline != null)
        {
            flash.a = 1f;
            slot.outline.color = flash;
            slot.outline.enabled = true;
        }

        const float duration = 0.34f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            float ease = k * k * (3f - 2f * k);
            if (group != null) group.alpha = 1f - ease;
            buttonTransform.localScale = Vector3.Lerp(startScale, Vector3.one * 0.68f, ease);
            yield return null;
        }
        if (group != null)
        {
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
        buttonTransform.localScale = Vector3.one * 0.68f;
        if (slot.label != null) slot.label.text = string.Empty;
        if (slot.detail != null) slot.detail.text = string.Empty;
    }

    private void OnRiskSlotClicked(int slotIndex)
    {
        if (transitioning) return;
        if (slotIndex < 0 || slotIndex >= BoardSize) return;
        if (boardTypeIndices[slotIndex] < 0) return;

        if (inspectMode)
        {
            if (!abilityPhase || busy || settingsOpen || gameOver) return;
            InspectRiskSlot(slotIndex);
            return;
        }

        if (!CanSelectRisk()) return;
        if (playerBoardChoices.Contains(slotIndex)) return;

        PlaySfx(clickClip, 0.5f);
        playerBoardChoices.Add(slotIndex);
        int required = takeTwoRisksThisRound ? 2 : 1;
        RefreshRiskSlotVisuals();
        SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
        UpdateHud();

        if (playerBoardChoices.Count < required)
        {
            ShowFeedback($"选择已锁定 {playerBoardChoices.Count} / {required} · 请继续选择卡带", noticeColor);
            return;
        }

        FinishPlayerRiskSelection();
    }

    private void FinishPlayerRiskSelection()
    {
        opponentBoardChoice = ChooseOpponentSlot(playerBoardChoices);
        playerChoiceLocked = true;
        busy = true;
        playerTurn = false;

        SetRiskActionsInteractable(false);
        RefreshHand();
        UpdateHud();
        ShowFeedback("选择已锁定 · 裁决者正在选择…", noticeColor);

        if (resolutionRoutine != null) StopCoroutine(resolutionRoutine);
        resolutionRoutine = StartCoroutine(ResolveRoundRoutine());
    }

    private void OnScanContinueClicked()
    {
        if (!scanPhase || busy || gameOver || settingsOpen || transitioning) return;
        PlaySfx(clickClip, 0.45f);
        BeginStageTransition(EnterAbilityStageRoutine());
    }

    private void OnViewStatusClicked()
    {
        if (scanPhase || gameOver || settingsOpen || abilityConfirmOpen || transitioning) return;
        PlaySfx(clickClip, 0.4f);
        scanStatusOpen = !scanStatusOpen;
        if (scanStatusOpen) characterOpen = false;
        UpdateHud();
    }

    private void OnSampleInfoCloseClicked()
    {
        if (!scanStatusOpen || transitioning) return;
        PlaySfx(clickClip, 0.4f);
        scanStatusOpen = false;
        UpdateHud();
    }

    private void OnCharacterClicked()
    {
        if (gameOver || settingsOpen || abilityConfirmOpen || transitioning || !IsGameVisible()) return;
        PlaySfx(clickClip, 0.4f);
        characterOpen = !characterOpen;
        if (characterOpen) scanStatusOpen = false;
        UpdateHud();
    }

    private void OnCharacterCloseClicked()
    {
        if (!characterOpen || transitioning) return;
        PlaySfx(clickClip, 0.4f);
        characterOpen = false;
        UpdateHud();
    }

    private void OnEndAbilityClicked()
    {
        if (!abilityPhase || busy || gameOver || settingsOpen || inspectMode || abilityConfirmOpen || transitioning) return;
        PlaySfx(clickClip, 0.45f);
        if (skipRiskThisRound) BeginStageTransition(EnterSkippedResolutionRoutine());
        else BeginStageTransition(EnterSelectionStageRoutine());
    }

    // -----------------------------------------------------------------
    // 舞台取景与转场
    // -----------------------------------------------------------------

    private void InitializeStagePresentation()
    {
        stageTransitionRoutine = null;
        transitioning = false;

        handMotionGroup = handContainer != null ? handContainer.GetComponent<CanvasGroup>() : null;
        handContainerRect = handContainer as RectTransform;
        if (handContainerRect != null) handRestAnchoredPosition = handContainerRect.anchoredPosition;

        if (scanPageSlots != null)
        {
            scanCardGroups = new CanvasGroup[scanPageSlots.Length];
            scanCardRestPositions = new Vector2[scanPageSlots.Length];
            for (int i = 0; i < scanPageSlots.Length; i++)
            {
                ScanDisplaySlot slot = scanPageSlots[i];
                if (slot == null || slot.root == null) continue;
                CanvasGroup group = slot.root.GetComponent<CanvasGroup>();
                if (group == null) group = slot.root.AddComponent<CanvasGroup>();
                group.alpha = 1f;
                group.interactable = false;
                group.blocksRaycasts = false;
                scanCardGroups[i] = group;
                scanCardRestPositions[i] = ((RectTransform)slot.root.transform).anchoredPosition;
            }
        }

        if (phaseFadeGroup != null)
        {
            phaseFadeGroup.interactable = false;
            phaseFadeGroup.blocksRaycasts = false;
        }
        if (viewfinderGroup != null)
        {
            viewfinderGroup.interactable = false;
            viewfinderGroup.blocksRaycasts = false;
        }
        if (spotlightGroup != null)
        {
            spotlightGroup.interactable = false;
            spotlightGroup.blocksRaycasts = false;
        }
        if (scanlineGroup != null)
        {
            scanlineGroup.interactable = false;
            scanlineGroup.blocksRaycasts = false;
            scanlineGroup.alpha = 0f;
        }
        SetPhaseOverlayAlphaInstant(0f);
        SetSelectionOverlaysAlphaInstant(0f);
        InitializePanelMotions();
    }

    private void ResetStagePresentationForIdle()
    {
        transitioning = false;
        stageTransitionRoutine = null;
        SetPhaseOverlayAlphaInstant(0f);
        SetSelectionOverlaysAlphaInstant(0f);
        if (scanlineGroup != null) scanlineGroup.alpha = 0f;
        RestoreScanCardPose();
        RestoreHandPose();
    }

    // -----------------------------------------------------------------
    // 弹窗 / 菜单面板的淡入、淡出与轻微缩放
    // -----------------------------------------------------------------

    private void InitializePanelMotions()
    {
        panelMotions.Clear();
        RegisterPanelMotion(slotPanel, "SlotPanelCard", 0.14f, 0.10f, 0.985f);
        RegisterPanelMotion(difficultyPanel, "DifficultyCard", 0.14f, 0.10f, 0.985f);
        RegisterPanelMotion(abilityCatalogPanel, "AbilityCatalogCard", 0.14f, 0.10f, 0.985f);
        RegisterPanelMotion(confirmPanel, "ConfirmCard", 0.12f, 0.10f, 0.985f);
        RegisterPanelMotion(settingsPanel, "SettingsCard", 0.16f, 0.10f, 0.97f);
        RegisterPanelMotion(scanSidebarRoot, "SampleInfoPanel", 0.14f, 0.10f, 0.975f);
        RegisterPanelMotion(characterPanel, "CharacterCard", 0.14f, 0.10f, 0.975f);
        RegisterPanelMotion(abilityConfirmPanel, "AbilityConfirmCard", 0.14f, 0.10f, 0.975f);
        RegisterPanelMotion(gameOverOverlay, "ResultCard", 0.28f, 0.12f, 0.96f);

        if (mainMenuRoot != null)
        {
            mainMenuMotionGroup = mainMenuRoot.GetComponent<CanvasGroup>();
            if (mainMenuMotionGroup == null) mainMenuMotionGroup = mainMenuRoot.AddComponent<CanvasGroup>();
            mainMenuMotionGroup.alpha = 1f;
            mainMenuMotionGroup.interactable = true;
            mainMenuMotionGroup.blocksRaycasts = true;
            mainMenuMotionRect = (RectTransform)mainMenuRoot.transform;
        }
    }

    private void RegisterPanelMotion(GameObject root, string cardName, float openSeconds, float closeSeconds, float startScale)
    {
        if (root == null) return;
        CanvasGroup group = root.GetComponent<CanvasGroup>();
        if (group == null) group = root.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;

        RectTransform target = (RectTransform)root.transform;
        if (!string.IsNullOrEmpty(cardName))
        {
            Transform card = root.transform.Find(cardName);
            if (card != null) target = (RectTransform)card;
        }

        PanelMotion motion = new PanelMotion();
        motion.root = root;
        motion.group = group;
        motion.scaleTarget = target;
        motion.openSeconds = openSeconds;
        motion.closeSeconds = closeSeconds;
        motion.startScale = startScale;
        motion.closing = false;
        motion.routine = null;
        panelMotions.Add(motion);
    }

    private PanelMotion FindPanelMotion(GameObject root)
    {
        if (root == null) return null;
        for (int i = 0; i < panelMotions.Count; i++)
        {
            if (panelMotions[i] != null && panelMotions[i].root == root) return panelMotions[i];
        }
        return null;
    }

    private void FinishPanelHide(PanelMotion motion)
    {
        if (motion == null) return;
        motion.root.SetActive(false);
        motion.group.alpha = 1f;
        motion.group.interactable = true;
        motion.group.blocksRaycasts = true;
        if (motion.scaleTarget != null) motion.scaleTarget.localScale = Vector3.one;
        motion.closing = false;
        motion.routine = null;
    }

    private void ResetPanelMotionsForSceneChange()
    {
        for (int i = 0; i < panelMotions.Count; i++)
        {
            PanelMotion motion = panelMotions[i];
            if (motion == null || motion.root == null) continue;
            if (motion.routine != null)
            {
                StopCoroutine(motion.routine);
                motion.routine = null;
            }
            motion.root.SetActive(false);
            motion.group.alpha = 1f;
            motion.group.interactable = true;
            motion.group.blocksRaycasts = true;
            if (motion.scaleTarget != null) motion.scaleTarget.localScale = Vector3.one;
            motion.closing = false;
        }
    }

    private void ShowPanel(GameObject root, float durationOverride = -1f, float startScaleOverride = -1f)
    {
        if (root == null) return;
        PanelMotion motion = FindPanelMotion(root);
        if (motion == null)
        {
            root.SetActive(true);
            return;
        }
        if (root.activeSelf && !motion.closing) return;

        bool restartingFromClose = root.activeSelf;
        float alphaFrom = restartingFromClose ? motion.group.alpha : 0f;
        float scaleFrom = restartingFromClose && motion.scaleTarget != null
            ? motion.scaleTarget.localScale.x
            : (startScaleOverride > 0f ? startScaleOverride : motion.startScale);
        if (motion.routine != null)
        {
            StopCoroutine(motion.routine);
            motion.routine = null;
        }
        root.SetActive(true);
        motion.closing = false;
        motion.group.alpha = alphaFrom;
        motion.group.interactable = true;
        motion.group.blocksRaycasts = true;
        if (motion.scaleTarget != null) motion.scaleTarget.localScale = Vector3.one * scaleFrom;

        float duration = durationOverride > 0f ? durationOverride : motion.openSeconds;
        if (duration <= 0.0001f)
        {
            motion.group.alpha = 1f;
            if (motion.scaleTarget != null) motion.scaleTarget.localScale = Vector3.one;
            return;
        }
        motion.routine = StartCoroutine(AnimatePanelInRoutine(motion, alphaFrom, scaleFrom, duration));
    }

    private IEnumerator AnimatePanelInRoutine(PanelMotion motion, float alphaFrom, float scaleFrom, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            motion.group.alpha = Mathf.Lerp(alphaFrom, 1f, k);
            if (motion.scaleTarget != null)
            {
                motion.scaleTarget.localScale = Vector3.one * Mathf.Lerp(scaleFrom, 1f, k);
            }
            yield return null;
        }
        motion.group.alpha = 1f;
        if (motion.scaleTarget != null) motion.scaleTarget.localScale = Vector3.one;
        motion.routine = null;
    }

    private void HidePanel(GameObject root, float durationOverride = -1f)
    {
        if (root == null) return;
        PanelMotion motion = FindPanelMotion(root);
        if (motion == null)
        {
            root.SetActive(false);
            return;
        }
        if (!root.activeSelf || motion.closing) return;

        if (motion.routine != null)
        {
            StopCoroutine(motion.routine);
            motion.routine = null;
        }
        motion.closing = true;
        motion.group.interactable = false;
        motion.group.blocksRaycasts = false;

        float duration = durationOverride > 0f ? durationOverride : motion.closeSeconds;
        if (duration <= 0.0001f)
        {
            FinishPanelHide(motion);
            return;
        }
        motion.routine = StartCoroutine(AnimatePanelOutRoutine(motion, motion.group.alpha, duration));
    }

    private void HidePanelInstant(GameObject root)
    {
        if (root == null) return;
        PanelMotion motion = FindPanelMotion(root);
        if (motion == null)
        {
            root.SetActive(false);
            return;
        }
        if (motion.routine != null)
        {
            StopCoroutine(motion.routine);
            motion.routine = null;
        }
        FinishPanelHide(motion);
    }

    private IEnumerator AnimatePanelOutRoutine(PanelMotion motion, float alphaFrom, float duration)
    {
        float scaleFrom = motion.scaleTarget != null ? motion.scaleTarget.localScale.x : 1f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            motion.group.alpha = Mathf.Lerp(alphaFrom, 0f, k);
            if (motion.scaleTarget != null)
            {
                motion.scaleTarget.localScale = Vector3.one * Mathf.Lerp(scaleFrom, motion.startScale, k);
            }
            yield return null;
        }
        FinishPanelHide(motion);
    }

    private void SyncPanelVisibility(GameObject root, bool visible)
    {
        if (root == null) return;
        PanelMotion motion = FindPanelMotion(root);
        if (motion == null)
        {
            root.SetActive(visible);
            return;
        }
        if (visible)
        {
            if (!root.activeSelf || motion.closing) ShowPanel(root);
        }
        else if (root.activeSelf && !motion.closing)
        {
            HidePanel(root);
        }
    }

    private void PlayMainMenuReveal()
    {
        if (mainMenuRoot == null || mainMenuMotionGroup == null) return;
        if (mainMenuRevealRoutine != null)
        {
            StopCoroutine(mainMenuRevealRoutine);
            mainMenuRevealRoutine = null;
        }
        mainMenuMotionGroup.alpha = 0f;
        mainMenuMotionGroup.interactable = true;
        mainMenuMotionGroup.blocksRaycasts = true;
        if (mainMenuMotionRect != null) mainMenuMotionRect.localScale = Vector3.one * 0.992f;
        mainMenuRevealRoutine = StartCoroutine(AnimateMainMenuRevealRoutine());
    }

    private IEnumerator AnimateMainMenuRevealRoutine()
    {
        const float duration = 0.26f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            mainMenuMotionGroup.alpha = k;
            if (mainMenuMotionRect != null) mainMenuMotionRect.localScale = Vector3.one * Mathf.Lerp(0.992f, 1f, k);
            yield return null;
        }
        if (mainMenuMotionGroup != null)
        {
            mainMenuMotionGroup.alpha = 1f;
            mainMenuMotionGroup.interactable = true;
            mainMenuMotionGroup.blocksRaycasts = true;
        }
        if (mainMenuMotionRect != null) mainMenuMotionRect.localScale = Vector3.one;
        mainMenuRevealRoutine = null;
    }

    private void SetPhaseOverlayAlphaInstant(float alpha)
    {
        if (phaseFadeGroup == null) return;
        phaseFadeGroup.alpha = Mathf.Clamp01(alpha);
        if (alpha > 0.001f) phaseFadeGroup.transform.SetAsLastSibling();
    }

    private void SetSelectionOverlaysAlphaInstant(float alpha)
    {
        if (viewfinderGroup != null) viewfinderGroup.alpha = alpha;
        if (spotlightGroup != null) spotlightGroup.alpha = alpha;
    }

    private void SetViewfinderAlpha(float alpha)
    {
        if (viewfinderGroup != null) viewfinderGroup.alpha = Mathf.Clamp01(alpha);
    }

    private void SetSpotlightAlpha(float alpha)
    {
        if (spotlightGroup != null) spotlightGroup.alpha = Mathf.Clamp01(alpha);
    }

    private void RestoreHandPose()
    {
        if (handContainerRect != null) handContainerRect.anchoredPosition = handRestAnchoredPosition;
        if (handMotionGroup != null) handMotionGroup.alpha = 1f;
    }

    private void RestoreScanCardPose()
    {
        for (int i = 0; i < scanCardGroups.Length; i++)
        {
            if (scanCardGroups[i] != null) scanCardGroups[i].alpha = 1f;
            if (scanPageSlots != null && i < scanPageSlots.Length && scanPageSlots[i] != null
                && scanPageSlots[i].root != null)
            {
                ((RectTransform)scanPageSlots[i].root.transform).anchoredPosition = scanCardRestPositions[i];
            }
        }
        if (scanlineGroup != null) scanlineGroup.alpha = 0f;
    }

    private CorePose[] CaptureCorePoses()
    {
        int count = riskActionSlots != null ? riskActionSlots.Length : 0;
        CorePose[] poses = new CorePose[count];
        for (int i = 0; i < count; i++)
        {
            RiskActionSlot slot = riskActionSlots[i];
            if (slot == null || slot.button == null) continue;
            RectTransform rect = (RectTransform)slot.button.transform;
            poses[i].position = rect.anchoredPosition;
            poses[i].scale = rect.localScale;
            poses[i].alpha = slot.group != null ? slot.group.alpha : 1f;
        }
        return poses;
    }

    private void ApplyCorePoses(CorePose[] poses)
    {
        if (poses == null || riskActionSlots == null) return;
        int count = Mathf.Min(poses.Length, riskActionSlots.Length);
        for (int i = 0; i < count; i++)
        {
            RiskActionSlot slot = riskActionSlots[i];
            if (slot == null || slot.button == null) continue;
            RectTransform rect = (RectTransform)slot.button.transform;
            rect.anchoredPosition = poses[i].position;
            rect.localScale = poses[i].scale;
            if (slot.group != null) slot.group.alpha = poses[i].alpha;
        }
    }

    private static CorePose BlendCorePose(CorePose a, CorePose b, float t)
    {
        CorePose pose;
        pose.position = Vector2.Lerp(a.position, b.position, t);
        pose.scale = Vector3.Lerp(a.scale, b.scale, t);
        pose.alpha = Mathf.Lerp(a.alpha, b.alpha, t);
        return pose;
    }

    private void BeginStageTransition(IEnumerator routine)
    {
        transitioning = true;
        stageTransitionRoutine = StartCoroutine(routine);
    }

    private IEnumerator FadePhaseOverlayRoutine(float to, float duration)
    {
        if (phaseFadeGroup == null) yield break;
        float from = phaseFadeGroup.alpha;
        if (duration <= 0.0001f)
        {
            SetPhaseOverlayAlphaInstant(to);
            yield break;
        }
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            phaseFadeGroup.alpha = Mathf.Lerp(from, to, k);
            yield return null;
        }
        SetPhaseOverlayAlphaInstant(to);
    }

    private IEnumerator PlayInfoEntryRoutine()
    {
        float fadeFrom = phaseFadeGroup != null ? phaseFadeGroup.alpha : 0f;
        for (int i = 0; i < scanCardGroups.Length; i++)
        {
            if (scanCardGroups[i] != null) scanCardGroups[i].alpha = 0f;
            if (scanPageSlots != null && i < scanPageSlots.Length && scanPageSlots[i] != null
                && scanPageSlots[i].root != null)
            {
                ((RectTransform)scanPageSlots[i].root.transform).anchoredPosition =
                    scanCardRestPositions[i] + new Vector2(0f, -14f);
            }
        }
        if (scanlineGroup != null) scanlineGroup.alpha = 0f;

        float cardFinish = scanCardFadeSeconds + Mathf.Max(0, scanCardGroups.Length - 1) * scanCardStaggerSeconds;
        float duration = Mathf.Max(stageFadeInSeconds, Mathf.Max(cardFinish, scanSweepSeconds));
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            if (phaseFadeGroup != null)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, stageFadeInSeconds)));
                phaseFadeGroup.alpha = Mathf.Lerp(fadeFrom, 0f, k);
            }
            for (int i = 0; i < scanCardGroups.Length; i++)
            {
                if (scanCardGroups[i] == null || scanPageSlots == null || i >= scanPageSlots.Length) continue;
                ScanDisplaySlot slot = scanPageSlots[i];
                if (slot == null || slot.root == null) continue;
                float k = Mathf.Clamp01((elapsed - i * scanCardStaggerSeconds) / Mathf.Max(0.01f, scanCardFadeSeconds));
                float ease = Mathf.SmoothStep(0f, 1f, k);
                scanCardGroups[i].alpha = ease;
                ((RectTransform)slot.root.transform).anchoredPosition =
                    scanCardRestPositions[i] + new Vector2(0f, -14f * (1f - ease));
            }
            if (scanlineGroup != null && scanlineRect != null && scanPageRoot != null)
            {
                float k = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, scanSweepSeconds));
                float h = ((RectTransform)scanPageRoot.transform).rect.height;
                if (h < 1f) h = 1080f;
                float y = Mathf.Lerp(h * 0.04f, h * 0.96f, Mathf.SmoothStep(0f, 1f, k));
                scanlineRect.anchoredPosition = new Vector2(0f, -y);
                scanlineGroup.alpha = Mathf.Sin(k * Mathf.PI) * 0.5f;
            }
            yield return null;
        }
        SetPhaseOverlayAlphaInstant(0f);
        RestoreScanCardPose();
        transitioning = false;
        UpdateHud();
        stageTransitionRoutine = null;
    }

    private IEnumerator EnterAbilityStageRoutine()
    {
        ClearFeedback();
        SetSelectionOverlaysAlphaInstant(0f);
        yield return FadePhaseOverlayRoutine(1f, stageFadeOutSeconds);
        if (gameOver || !scanPhase)
        {
            SetPhaseOverlayAlphaInstant(0f);
            transitioning = false;
            UpdateHud();
            stageTransitionRoutine = null;
            yield break;
        }

        scanPhase = false;
        scanStatusOpen = false;
        characterOpen = false;
        abilityPhase = true;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        for (int i = 0; i < coreHovered.Length; i++) coreHovered[i] = false;

        RefreshHand();
        UpdateHud();
        ShowFeedback("卡带类型已确认，位置仍未知；可先使用手牌或高级验牌。", noticeColor);

        CorePose[] targets = CaptureCorePoses();
        CorePose[] starts = new CorePose[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            starts[i] = targets[i];
            starts[i].position = targets[i].position + new Vector2(0f, -18f);
            starts[i].scale = targets[i].scale * 0.86f;
            starts[i].alpha = 0f;
        }
        ApplyCorePoses(starts);
        if (handMotionGroup != null) handMotionGroup.alpha = 0f;
        if (handContainerRect != null)
        {
            handContainerRect.anchoredPosition = handRestAnchoredPosition + new Vector2(0f, -22f);
        }

        float duration = Mathf.Max(stageFadeInSeconds, Mathf.Max(handRevealSeconds, coreGlideSeconds));
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float fadeK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, stageFadeInSeconds)));
            if (phaseFadeGroup != null) phaseFadeGroup.alpha = Mathf.Lerp(1f, 0f, fadeK);

            float handK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, handRevealSeconds)));
            if (handMotionGroup != null) handMotionGroup.alpha = handK;
            if (handContainerRect != null)
            {
                handContainerRect.anchoredPosition = handRestAnchoredPosition + new Vector2(0f, -22f * (1f - handK));
            }

            float coreK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, coreGlideSeconds)));
            CorePose[] current = new CorePose[targets.Length];
            for (int i = 0; i < targets.Length; i++) current[i] = BlendCorePose(starts[i], targets[i], coreK);
            ApplyCorePoses(current);
            yield return null;
        }

        SetPhaseOverlayAlphaInstant(0f);
        if (handMotionGroup != null) handMotionGroup.alpha = 1f;
        if (handContainerRect != null) handContainerRect.anchoredPosition = handRestAnchoredPosition;
        ApplyCorePoses(targets);
        transitioning = false;
        // 转场期间刷新的手牌以过渡锁状态创建；收尾时按已解锁状态重建，避免卡牌留在半透明 / 不可点状态。
        RefreshHand();
        UpdateHud();
        SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
        stageTransitionRoutine = null;
    }

    private IEnumerator EnterSelectionStageRoutine()
    {
        ClearFeedback();
        CorePose[] starts = CaptureCorePoses();
        float handStartAlpha = handMotionGroup != null ? handMotionGroup.alpha : 1f;
        float handDuration = Mathf.Max(0.01f, handHideSeconds);
        float frameDuration = Mathf.Max(0.01f, viewfinderFadeSeconds);
        float spotDuration = Mathf.Max(0.01f, spotlightFadeSeconds);
        SetViewfinderAlpha(0f);
        SetSpotlightAlpha(0f);

        float elapsed = 0f;
        while (elapsed < handDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / handDuration));
            if (handMotionGroup != null) handMotionGroup.alpha = Mathf.Lerp(handStartAlpha, 0f, k);
            if (handContainerRect != null)
            {
                handContainerRect.anchoredPosition = handRestAnchoredPosition + new Vector2(0f, -18f * k);
            }
            SetViewfinderAlpha(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / frameDuration)));
            SetSpotlightAlpha(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / spotDuration)));
            yield return null;
        }
        RestoreHandPose();

        abilityPhase = false;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        playerChoiceLocked = false;
        RefreshHand();
        UpdateHud();

        CorePose[] targets = CaptureCorePoses();
        for (int i = 0; i < targets.Length; i++) targets[i].alpha = 1f;
        ApplyCorePoses(starts);

        float glideElapsed = 0f;
        while (glideElapsed < coreGlideSeconds)
        {
            glideElapsed += Time.unscaledDeltaTime;
            float overall = handDuration + glideElapsed;
            SetViewfinderAlpha(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(overall / frameDuration)));
            SetSpotlightAlpha(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(overall / spotDuration)));
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(glideElapsed / Mathf.Max(0.01f, coreGlideSeconds)));
            CorePose[] current = new CorePose[targets.Length];
            for (int i = 0; i < targets.Length; i++) current[i] = BlendCorePose(starts[i], targets[i], k);
            ApplyCorePoses(current);
            yield return null;
        }

        SetViewfinderAlpha(1f);
        SetSpotlightAlpha(1f);
        ApplyCorePoses(targets);
        transitioning = false;
        UpdateHud();
        SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
        ShowFeedback(takeTwoRisksThisRound ? "卡带选取：请依次选择两枚卡带" : "卡带选取：请选择一枚卡带", noticeColor);
        stageTransitionRoutine = null;
    }

    private IEnumerator EnterSkippedResolutionRoutine()
    {
        ClearFeedback();
        SetSelectionOverlaysAlphaInstant(0f);
        yield return FadePhaseOverlayRoutine(1f, stageFadeOutSeconds);

        abilityPhase = false;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        RefreshHand();
        playerBoardChoices.Clear();
        playerChoiceLocked = true;
        busy = true;
        playerTurn = false;
        opponentBoardChoice = ChooseOpponentSlot(playerBoardChoices);
        SetRiskActionsInteractable(false);
        ShowFeedback("端口封锁：本轮你跳过卡带选择，裁决者正在选择…", noticeColor);
        UpdateHud();

        yield return FadePhaseOverlayRoutine(0f, stageFadeInSeconds);
        transitioning = false;
        UpdateHud();
        if (resolutionRoutine != null) StopCoroutine(resolutionRoutine);
        resolutionRoutine = StartCoroutine(ResolveRoundRoutine());
        stageTransitionRoutine = null;
    }

    private IEnumerator FadeOutSelectionStageRoutine()
    {
        float frameFrom = viewfinderGroup != null ? viewfinderGroup.alpha : 0f;
        float spotFrom = spotlightGroup != null ? spotlightGroup.alpha : 0f;
        if (frameFrom <= 0.001f && spotFrom <= 0.001f)
        {
            SetSelectionOverlaysAlphaInstant(0f);
            yield break;
        }
        float duration = Mathf.Max(0.05f, viewfinderFadeSeconds);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            SetViewfinderAlpha(Mathf.Lerp(frameFrom, 0f, k));
            SetSpotlightAlpha(Mathf.Lerp(spotFrom, 0f, k));
            yield return null;
        }
        SetSelectionOverlaysAlphaInstant(0f);
    }

    private IEnumerator AdvanceToNextRoundRoutine(int actedRound)
    {
        transitioning = true;
        float phaseFrom = phaseFadeGroup != null ? phaseFadeGroup.alpha : 0f;
        float frameFrom = viewfinderGroup != null ? viewfinderGroup.alpha : 0f;
        float spotFrom = spotlightGroup != null ? spotlightGroup.alpha : 0f;
        float outDuration = Mathf.Max(0.05f, Mathf.Max(stageFadeOutSeconds, 0.10f));
        float elapsed = 0f;
        while (elapsed < outDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / outDuration));
            if (phaseFadeGroup != null) phaseFadeGroup.alpha = Mathf.Lerp(phaseFrom, 1f, k);
            SetViewfinderAlpha(Mathf.Lerp(frameFrom, 0f, k));
            SetSpotlightAlpha(Mathf.Lerp(spotFrom, 0f, k));
            yield return null;
        }
        SetPhaseOverlayAlphaInstant(1f);
        SetSelectionOverlaysAlphaInstant(0f);

        round = actedRound + 1;
        playerTurn = true;
        busy = false;
        playerChoiceLocked = false;
        inspectMode = false;
        inspectSource = InspectSource.None;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        playerActionPoints = 1;
        resolutionRoutine = null;

        UpdateHud();
        RefreshHand();
        RefreshOpponentHandDock();
        UpdateRecordText();

        // 每轮结束自动存档（此时已经进入下一轮的起点）。
        SaveCurrentRun(true);
        Debug.Log($"[过载协议] ROUND {actedRound:00} 结束，自动存档位 {currentSlotIndex + 1:00}；进入 ROUND {round:00}。");
        BeginRound();
        yield return StartCoroutine(PlayInfoEntryRoutine());
        resolutionRoutine = null;
    }

    private bool CanUsePlayerAbility()
    {
        return !transitioning && !gameOver && !settingsOpen && !busy && !scanPhase && !playerChoiceLocked
            && !inspectMode && !discardMode && !abilityConfirmOpen && round >= Mathf.Max(1, playerAbilityReadyRound) && IsGameVisible();
    }

    private void OnPlayerAbilityClicked()
    {
        if (transitioning) return;

        if (inspectMode && inspectSource == InspectSource.PlayerAbility)
        {
            inspectMode = false;
            inspectSource = InspectSource.None;
            pendingInspectCardIndex = -1;
            abilityConfirmOpen = false;
            pendingAbilityCardIndex = -1;
            PlaySfx(clickClip, 0.4f);
            ShowFeedback("已取消高级验牌。", noticeColor);
            UpdateHud();
            SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
            return;
        }

        if (!CanUsePlayerAbility()) return;

        inspectMode = true;
        inspectSource = InspectSource.PlayerAbility;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        PlaySfx(clickClip, 0.45f);
        ShowFeedback("高级验牌：选择一张背面卡带，查看侵蚀值与具体种类。", noticeColor);
        UpdateHud();
        SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
        RefreshHand();
    }

    private void InspectRiskSlot(int slotIndex)
    {
        if (!inspectMode || scanPhase || busy || settingsOpen || gameOver) return;
        if (inspectSource == InspectSource.Card && !abilityPhase) return;
        if (slotIndex < 0 || slotIndex >= BoardSize) return;
        RiskTypeEntry type = GetRiskType(boardTypeIndices[slotIndex]);
        if (type == null) return;

        if (inspectSource == InspectSource.Card)
        {
            if (valueRevealed[slotIndex])
            {
                PlaySfx(clickClip, 0.4f);
                ShowFeedback("这张卡带的侵蚀值已经验明，请选择另一张。", noticeColor);
                return;
            }

            if (pendingInspectCardIndex < 0 || pendingInspectCardIndex >= playerHand.Count)
            {
                inspectMode = false;
                inspectSource = InspectSource.None;
                pendingInspectCardIndex = -1;
                abilityConfirmOpen = false;
                pendingAbilityCardIndex = -1;
                RefreshHand();
                UpdateHud();
                return;
            }

            RiskCardDefinition usedCard = playerHand[pendingInspectCardIndex];
            if (usedCard == null || usedCard.effect != RiskCardEffect.InspectRisk)
            {
                inspectMode = false;
                inspectSource = InspectSource.None;
                pendingInspectCardIndex = -1;
                abilityConfirmOpen = false;
                pendingAbilityCardIndex = -1;
                RefreshHand();
                UpdateHud();
                return;
            }

            PlaySfx(clickClip, 0.45f);
            playerHand.RemoveAt(pendingInspectCardIndex);
            pendingInspectCardIndex = -1;
            abilityConfirmOpen = false;
            pendingAbilityCardIndex = -1;
            inspectMode = false;
            inspectSource = InspectSource.None;
            valueRevealed[slotIndex] = true;
            RefreshRiskSlotVisuals();
            ShowFeedback($"验牌：位置 {slotIndex + 1} 的侵蚀值为 +{type.risk}。种类未揭示，消耗 1 张验牌。", noticeColor);
            RefreshHand();
            UpdateHud();
            SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
            return;
        }

        if (revealedSlots[slotIndex])
        {
            PlaySfx(clickClip, 0.4f);
            ShowFeedback("这张卡带的种类已经解析，请选择另一张。", noticeColor);
            return;
        }

        PlaySfx(clickClip, 0.45f);
        inspectMode = false;
        inspectSource = InspectSource.None;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        revealedSlots[slotIndex] = true;
        valueRevealed[slotIndex] = true;
        playerAbilityReadyRound = round + 3;
        RefreshRiskSlotVisuals();
        string reward = type.exclusiveAbility != null
            ? $"，对应专属牌「{type.exclusiveAbility.displayName}」"
            : string.Empty;
        ShowFeedback($"高级验牌：位置 {slotIndex + 1} 是「{type.displayName}」，侵蚀值 +{type.risk}{reward}。", noticeColor);
        UpdateHud();
        RefreshHand();
        SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
    }

    private void RefreshRiskSlotVisuals()
    {
        if (riskActionSlots == null) return;
        for (int i = 0; i < riskActionSlots.Length; i++)
        {
            RiskActionSlot slot = riskActionSlots[i];
            if (slot == null) continue;
            bool picked = playerBoardChoices.Contains(i);
            bool known = i < revealedSlots.Length && revealedSlots[i];
            bool valueKnown = i < valueRevealed.Length && valueRevealed[i];
            RiskTypeEntry type = known ? GetRiskType(boardTypeIndices[i]) : null;
            if (known && type != null)
            {
                if (slot.label != null) slot.label.text = type.displayName;
                if (slot.detail != null) slot.detail.text = $"侵蚀值 +{type.risk}";
            }
            else if (valueKnown && boardTypeIndices[i] >= 0)
            {
                RiskTypeEntry valueType = GetRiskType(boardTypeIndices[i]);
                if (slot.label != null) slot.label.text = valueType != null ? $"侵蚀值 +{valueType.risk}" : "侵蚀值 +?";
                if (slot.detail != null) slot.detail.text = string.Empty;
            }
            else
            {
                if (slot.label != null) slot.label.text = "?";
                if (slot.detail != null) slot.detail.text = string.Empty;
            }
        }
    }

    private bool CanSelectRisk()
    {
        return !transitioning && !gameOver && !scanPhase && !abilityPhase && playerTurn && !busy && !settingsOpen && !playerChoiceLocked
            && !inspectMode && IsGameVisible();
    }

    private bool ShouldRiskActionsBeInteractable()
    {
        if (transitioning || gameOver || settingsOpen || busy || discardMode || scanPhase || !IsGameVisible()) return false;
        if (abilityPhase) return inspectMode;
        return playerTurn && !playerChoiceLocked && !skipRiskThisRound;
    }

    private RiskTypeEntry GetRiskType(int typeIndex)
    {
        if (riskTypes == null || typeIndex < 0 || typeIndex >= riskTypes.Length)
        {
            return null;
        }
        return riskTypes[typeIndex];
    }

    private IEnumerator ResolveRoundRoutine()
    {
        PlayCoreDisappearEffects(true);
        if (playerBoardChoices.Count > 0 && coreRevealOrderGapSeconds > 0f)
        {
            yield return new WaitForSecondsRealtime(coreRevealOrderGapSeconds);
        }
        PlayCoreDisappearEffects(false);
        yield return new WaitForSecondsRealtime(revealDelaySeconds);

        List<RiskTypeEntry> playerTypes = new List<RiskTypeEntry>();
        for (int i = 0; i < playerBoardChoices.Count; i++)
        {
            RiskTypeEntry pickedType = GetRiskType(boardTypeIndices[playerBoardChoices[i]]);
            if (pickedType != null && pickedType.ability != null) playerTypes.Add(pickedType);
        }
        RiskTypeEntry opponentType = GetRiskType(boardTypeIndices[opponentBoardChoice]);
        if (opponentType == null || opponentType.ability == null || playerTypes.Count != playerBoardChoices.Count)
        {
            resolutionRoutine = null;
            FinishGame(false);
            yield break;
        }

        int actedRound = round;
        int previewHandCount = playerHand.Count;
        string scan = string.Empty;
        if (playerBoardChoices.Count == 0)
        {
            scan += "你：跳过本轮卡带选择（不获得牌）\n";
        }
        else
        {
            for (int i = 0; i < playerTypes.Count; i++)
            {
                RiskTypeEntry picked = playerTypes[i];
                scan += $"你：{picked.displayName}（侵蚀 +{picked.risk}）→ {BuildRewardPreview(picked, previewHandCount)}\n";
                previewHandCount++;
            }
        }
        scan += $"裁决者：{opponentType.displayName}（侵蚀 +{opponentType.risk}）→ 不获得牌";
        if (scanText != null) scanText.text = scan;

        // 不管玩家有没有选牌，裁决者选择的类型都会被揭晓，同样记入能力图鉴。
        for (int i = 0; i < playerTypes.Count; i++) RecordRiskDiscovery(playerTypes[i]);
        RecordRiskDiscovery(opponentType);

        RevealActionSlots(playerTypes, opponentType);
        yield return new WaitForSecondsRealtime(0.45f);

        // 玩家同化值结算
        int playerBonus = 0;
        int playerRaw = 0;
        if (playerTypes.Count > 0)
        {
            playerBonus = Mathf.Max(0, playerNextBonus);
            playerNextBonus = 0;
            for (int i = 0; i < playerTypes.Count; i++) playerRaw += Mathf.Max(0, playerTypes[i].risk);
            playerRaw += playerBonus;
        }
        playerActionPoints = 0;

        if (playerTypes.Count == 0)
        {
            ShowFeedback("你跳过本轮卡带选择，不增加同化值，也不获得本轮卡带。", noticeColor);
            UpdateHud();
            yield return new WaitForSecondsRealtime(riskPauseSeconds);
        }
        else if (transferRiskThisRound)
        {
            opponentRisk += playerRaw;
            ShowFeedback($"核心熔毁：本轮你的 {playerRaw} 点侵蚀转嫁给裁决者 · 判定负荷 {opponentRisk} / {OpponentMaxRisk}", opponentAccentColor);
            PlaySfx(riskClip, 0.85f);
            UpdateHud();
            yield return new WaitForSecondsRealtime(riskPauseSeconds);
            if (opponentRisk >= OpponentMaxRisk)
            {
                resolutionRoutine = null;
                FinishGame(true);
                yield break;
            }
        }
        else
        {
            int playerBlocked = Mathf.Min(Mathf.Max(0, playerShield), playerRaw);
            playerShield -= playerBlocked;
            int playerGained = playerRaw - playerBlocked;
            playerRisk += playerGained;
            string playerNotes = BuildRiskNotes(playerBonus, playerBlocked);
            string pickedNames = string.Empty;
            for (int i = 0; i < playerTypes.Count; i++)
            {
                if (pickedNames.Length > 0) pickedNames += " + ";
                pickedNames += playerTypes[i].displayName;
            }
            ShowFeedback($"你读取「{pickedNames}」：同化值 +{playerRaw}{playerNotes} · 当前 {playerRisk} / {SafeMaxRisk}", playerTypes.Count > 0 ? playerTypes[0].accentColor : noticeColor);
            PlaySfx(riskClip, 0.85f);
            UpdateHud();
            yield return new WaitForSecondsRealtime(riskPauseSeconds);

            if (playerRisk >= SafeMaxRisk)
            {
                resolutionRoutine = null;
                FinishGame(false);
                yield break;
            }
        }

        // 玩家领取卡带奖励：每次保底 1 张「验牌」，高级卡带再额外给专属牌。
        for (int i = 0; i < playerTypes.Count; i++)
        {
            GrantRiskRewards(playerTypes[i]);
        }
        RefreshHand();
        UpdateHud();

        // 手牌超过持有上限时，由玩家在当前阶段选择弃牌，保证每次卡带奖励都先把基础牌发到手里。
        if (playerHand.Count > Mathf.Max(1, handLimit))
        {
            yield return StartCoroutine(FadeOutSelectionStageRoutine());
            BeginDiscardMode();
            while (discardMode)
            {
                yield return null;
            }
        }

        // 智械固定冷却能力（占位效果）：每隔若干回合在智械行动窗口发动一次。
        bool enemyAbilityTriggered = TryActivateEnemyAbility();
        if (gameOver)
        {
            resolutionRoutine = null;
            yield break;
        }
        if (enemyAbilityTriggered)
        {
            yield return new WaitForSecondsRealtime(riskPauseSeconds);
        }

        // 裁决者判定负荷结算
        int opponentBonus = Mathf.Max(0, opponentNextBonus);
        opponentNextBonus = 0;
        int opponentRaw = Mathf.Max(0, opponentType.risk) + opponentBonus;
        int opponentBlocked = Mathf.Min(Mathf.Max(0, opponentShield), opponentRaw);
        opponentShield -= opponentBlocked;
        int opponentGained = opponentRaw - opponentBlocked;
        opponentRisk += opponentGained;

        string opponentNotes = BuildRiskNotes(opponentBonus, opponentBlocked);
        ShowFeedback($"裁决者吸收「{opponentType.displayName}」：判定负荷 +{opponentGained}{opponentNotes} · 判定负荷 {opponentRisk} / {OpponentMaxRisk}", opponentAccentColor);
        PlaySfx(riskClip, 0.65f);
        UpdateHud();
        RefreshHand();
        RefreshOpponentHandDock();
        yield return new WaitForSecondsRealtime(riskPauseSeconds);

        if (opponentRisk >= OpponentMaxRisk)
        {
            resolutionRoutine = null;
            FinishGame(true);
            yield break;
        }

        yield return new WaitForSecondsRealtime(roundHoldSeconds);
        yield return StartCoroutine(AdvanceToNextRoundRoutine(actedRound));
    }

    private void RevealActionSlots(List<RiskTypeEntry> playerTypes, RiskTypeEntry opponentType)
    {
        RefreshRiskSlotVisuals();
    }

    private bool GrantPlayerCard(RiskCardDefinition ability)
    {
        if (ability == null) return false;
        playerHand.Add(ability);
        RiskDiscoverySystem.Discover(ability.id);
        return true;
    }

    private void BeginDiscardMode()
    {
        discardMode = true;
        inspectMode = false;
        inspectSource = InspectSource.None;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        RefreshHand();
        UpdateHud();
        ShowFeedback($"手牌超过上限：请点击一张牌丢弃（还需 {Mathf.Max(0, playerHand.Count - Mathf.Max(1, handLimit))} 张）。", dangerTextColor);
    }

    private void GrantRiskRewards(RiskTypeEntry type)
    {
        if (type == null) return;
        GrantPlayerCard(type.ability);
        if (type.exclusiveAbility != null)
        {
            GrantPlayerCard(type.exclusiveAbility);
        }
    }

    private string BuildRewardPreview(RiskTypeEntry type, int handCount)
    {
        if (type == null || type.ability == null) return "无奖励";

        List<string> names = new List<string>();
        names.Add("「" + type.ability.displayName + "」");
        if (type.exclusiveAbility != null)
        {
            names.Add("「" + type.exclusiveAbility.displayName + "」");
        }

        string text = "获得" + string.Join("、", names.ToArray());
        if (handCount + names.Count > Mathf.Max(1, handLimit)) text += "（超过持有上限，结算后选择弃牌）";
        return text;
    }

    private void RecordRiskDiscovery(RiskTypeEntry type)
    {
        if (type == null) return;
        if (type.ability != null) RiskDiscoverySystem.Discover(type.ability.id);
        if (type.exclusiveAbility != null) RiskDiscoverySystem.Discover(type.exclusiveAbility.id);
    }

    // -----------------------------------------------------------------
    // 能力
    // -----------------------------------------------------------------

    public void RequestCardUse(int index)
    {
        if (!CanInteractWithCards) return;
        if (index < 0 || index >= playerHand.Count) return;

        if (discardMode)
        {
            PlayCardAt(index);
            return;
        }

        RiskCardDefinition definition = playerHand[index];
        if (definition == null) return;
        if (definition.effect == RiskCardEffect.InspectRisk && AllRiskValuesRevealed())
        {
            ShowFeedback($"三枚卡带的侵蚀值都已经读取。", noticeColor);
            return;
        }
        if (definition.effect != RiskCardEffect.InspectRisk && abilityCardUsedThisRound)
        {
            ShowFeedback("本回合已经使用过一张能力牌，只能再使用基础牌「验牌」。", noticeColor);
            return;
        }

        pendingAbilityCardIndex = index;
        abilityConfirmOpen = true;
        if (abilityConfirmTitleText != null) abilityConfirmTitleText.text = definition.displayName;
        if (abilityConfirmDescriptionText != null) abilityConfirmDescriptionText.text = definition.description;
        PlaySfx(clickClip, 0.35f);
        UpdateHud();
    }

    private void OnAbilityConfirmUseClicked()
    {
        if (!abilityConfirmOpen || transitioning) return;
        int index = pendingAbilityCardIndex;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        UpdateHud();
        if (index >= 0) PlayCardAt(index);
    }

    private void OnAbilityConfirmCancelClicked()
    {
        if (!abilityConfirmOpen || transitioning) return;
        PlaySfx(clickClip, 0.35f);
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        UpdateHud();
    }

    public void PlayCardAt(int index)
    {
        if (!CanInteractWithCards) return;
        if (index < 0 || index >= playerHand.Count) return;

        if (discardMode)
        {
            RiskCardDefinition discarded = playerHand[index];
            playerHand.RemoveAt(index);
            PlaySfx(clickClip, 0.4f);
            if (playerHand.Count <= Mathf.Max(1, handLimit))
            {
                discardMode = false;
                ShowFeedback("手牌已整理到持有上限以内，继续结算。", noticeColor);
            }
            else
            {
                ShowFeedback($"已丢弃「{(discarded != null ? discarded.displayName : "卡牌")}」，还需丢弃 {playerHand.Count - Mathf.Max(1, handLimit)} 张。", noticeColor);
            }
            RefreshHand();
            UpdateHud();
            return;
        }

        if (inspectMode) return;

        RiskCardDefinition definition = playerHand[index];
        if (definition == null) return;

        if (definition.effect == RiskCardEffect.InspectRisk)
        {
            if (AllRiskValuesRevealed())
            {
                ShowFeedback("三枚卡带的侵蚀值都已经读取。", noticeColor);
                return;
            }
            inspectMode = true;
            inspectSource = InspectSource.Card;
            pendingInspectCardIndex = index;
            PlaySfx(clickClip, 0.4f);
            ShowFeedback("验牌：请选择一枚背面卡带，读取它的侵蚀值（不显示类型）。", noticeColor);
            UpdateHud();
            SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
            RefreshHand();
            return;
        }

        if (abilityCardUsedThisRound)
        {
            ShowFeedback("本回合已经使用过一张能力牌，只能再使用基础牌「验牌」。", noticeColor);
            return;
        }

        string summary = string.Empty;
        switch (definition.effect)
        {
            case RiskCardEffect.SkipRisk:
                skipRiskThisRound = true;
                summary = "本轮跳过你的卡带选择（不增加同化值，也不获得卡带），裁决者仍会选一枚。";
                break;
            case RiskCardEffect.TakeTwoRisks:
                takeTwoRisksThisRound = true;
                summary = "本轮你可以选择两枚卡带，分别结算并获得奖励。";
                break;
            case RiskCardEffect.TransferRisk:
                transferRiskThisRound = true;
                summary = "本轮你的同化值增加改为由裁决者承受；你仍获得所选卡带的奖励。";
                break;
            default:
                ShowFeedback("这张牌在当前版本不可用。", noticeColor);
                return;
        }

        playerHand.RemoveAt(index);
        abilityCardUsedThisRound = true;
        PlaySfx(cardClip, 0.75f);
        ShowFeedback($"你使用「{definition.displayName}」：{summary}", definition.accentColor);
        Debug.Log($"[过载协议] 你使用能力牌「{definition.displayName}」：{summary}");

        UpdateHud();
        RefreshHand();
        SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
    }

    private bool AllRiskValuesRevealed()
    {
        for (int i = 0; i < BoardSize; i++)
        {
            if (!valueRevealed[i]) return false;
        }
        return true;
    }

    private bool TryActivateEnemyAbility()
    {
        if (gameOver) return false;
        int interval = Mathf.Max(1, enemyAbilityInterval);
        if (round % interval != 0) return false;
        int damage = Mathf.Max(0, enemyAbilityDamage);
        if (damage <= 0) return false;

        playerRisk += damage;
        ShowFeedback($"裁决者发动能力「判定反压」：你的同化值 +{damage}", opponentAccentColor);
        PlaySfx(damageClip, 0.75f);
        UpdateHud();
        Debug.Log($"[过载协议] 裁决者发动固定能力「判定反压」：玩家侵蚀 +{damage}。");

        if (playerRisk >= SafeMaxRisk)
        {
            FinishGame(false);
        }
        return true;
    }

    private List<int> GetAvailableSlots(List<int> excluded)
    {
        List<int> remaining = new List<int>();
        for (int i = 0; i < BoardSize; i++)
        {
            if (boardTypeIndices[i] < 0) continue;
            if (excluded != null && excluded.Contains(i)) continue;
            remaining.Add(i);
        }
        return remaining;
    }

    private int ChooseOpponentSlot(List<int> excluded)
    {
        List<int> remaining = GetAvailableSlots(excluded);
        if (remaining.Count == 0) return -1;
        if (remaining.Count == 1) return remaining[0];

        if (difficulty == RiskDifficulty.Easy)
        {
            int best = remaining[0];
            int bestRisk = -1;
            for (int i = 0; i < remaining.Count; i++)
            {
                RiskTypeEntry type = GetRiskType(boardTypeIndices[remaining[i]]);
                if (type != null && type.risk > bestRisk)
                {
                    bestRisk = type.risk;
                    best = remaining[i];
                }
            }
            return best;
        }

        if (difficulty == RiskDifficulty.Normal)
        {
            return remaining[UnityEngine.Random.Range(0, remaining.Count)];
        }

        // 困难：使用和玩家相同的信息。已验明的位置按实际侵蚀值；未知位置按剩余类型的平均值估计。
        float lowest = float.MaxValue;
        List<int> bestSlots = new List<int>();
        for (int i = 0; i < remaining.Count; i++)
        {
            float expected = ExpectedRiskForSlot(remaining[i]);
            if (expected < lowest - 0.001f)
            {
                lowest = expected;
                bestSlots.Clear();
                bestSlots.Add(remaining[i]);
            }
            else if (Mathf.Abs(expected - lowest) <= 0.001f)
            {
                bestSlots.Add(remaining[i]);
            }
        }
        if (bestSlots.Count == 0) return remaining[UnityEngine.Random.Range(0, remaining.Count)];
        return bestSlots[UnityEngine.Random.Range(0, bestSlots.Count)];
    }

    private float ExpectedRiskForSlot(int slot)
    {
        if (slot < 0 || slot >= BoardSize) return 0f;
        RiskTypeEntry actual = GetRiskType(boardTypeIndices[slot]);
        if (actual == null) return 0f;
        if (revealedSlots[slot] || valueRevealed[slot]) return actual.risk;

        bool[] knownTypes = new bool[riskTypes != null ? riskTypes.Length : 0];
        for (int i = 0; i < BoardSize; i++)
        {
            if (!revealedSlots[i] && !valueRevealed[i]) continue;
            int typeIndex = boardTypeIndices[i];
            if (typeIndex >= 0 && typeIndex < knownTypes.Length) knownTypes[typeIndex] = true;
        }

        float sum = 0f;
        int count = 0;
        for (int i = 0; i < riskTypes.Length; i++)
        {
            if (i < knownTypes.Length && knownTypes[i]) continue;
            bool present = false;
            for (int s = 0; s < BoardSize; s++)
            {
                if (boardTypeIndices[s] == i)
                {
                    present = true;
                    break;
                }
            }
            if (!present) continue;
            sum += Mathf.Max(0, riskTypes[i].risk);
            count++;
        }
        return count > 0 ? sum / count : actual.risk;
    }

    // -----------------------------------------------------------------
    // 结算 / 设置 / 存档
    // -----------------------------------------------------------------

    private void FinishGame(bool playerWon)
    {
        if (gameOver) return;

        gameOver = true;
        busy = false;
        playerTurn = false;
        playerChoiceLocked = true;
        settingsOpen = false;
        scanStatusOpen = false;
        characterOpen = false;
        HidePanelInstant(settingsPanel);
        if (stageTransitionRoutine != null)
        {
            StopCoroutine(stageTransitionRoutine);
            stageTransitionRoutine = null;
        }
        transitioning = false;
        SetPhaseOverlayAlphaInstant(0f);
        StartCoroutine(FadeOutSelectionStageRoutine());
        if (scanlineGroup != null) scanlineGroup.alpha = 0f;

        if (playerWon) wins++; else losses++;
        bestRound = Mathf.Max(bestRound, round);

        ClearFeedback();
        ResetDropZoneVisual();
        SetRiskActionsInteractable(false);

        if (resultTitleText != null)
        {
            resultTitleText.text = playerWon ? "脱离成功" : "同化完成";
            resultTitleText.color = playerWon ? victoryColor : dangerTextColor;
        }
        if (resultSubtitleText != null)
        {
            resultSubtitleText.text = playerWon
                ? "裁决者的判定核心过载，判定中断。你获得了逃离窗口。"
                : "同化值达到上限，你被判定为失格样本。";
        }
        if (resultSummaryText != null)
        {
            resultSummaryText.text = $"ROUND {round:00} 结束  ·  同化值 {playerRisk} / {SafeMaxRisk}  ·  判定负荷 {opponentRisk} / {OpponentMaxRisk}";
        }
        if (resultRuleText != null)
        {
            resultRuleText.text = playerWon
                ? "裁决者判定负荷达到上限，脱离成功"
                : "你的同化值达到上限，同化完成";
        }

        UpdateHud();
        RefreshHand();
        UpdateRecordText();

        ShowPanel(gameOverOverlay);
        SaveCurrentRun(false);
        PlaySfx(playerWon ? winClip : loseClip, 0.9f);
        Debug.Log($"[过载协议] {(playerWon ? "脱离成功" : "同化完成")}：ROUND {round:00}，你 {playerRisk}/{SafeMaxRisk}，裁决者 {opponentRisk}/{OpponentMaxRisk}，战绩 {wins} 胜 {losses} 负。");
    }

    private void OnRestartClicked()
    {
        PlaySfx(clickClip, 0.5f);
        if (currentSlotIndex < 0) return;
        StartNewRun(currentSlotIndex, difficulty);
    }

    private void OnResultMainMenuClicked()
    {
        PlaySfx(clickClip, 0.5f);
        ShowMainMenu();
    }

    private void OnSettingsClicked()
    {
        if (transitioning || gameOver || busy || abilityConfirmOpen || !IsGameVisible() || slotPanel != null && slotPanel.activeSelf) return;
        OpenSettings();
    }

    private void OpenSettings()
    {
        if (settingsOpen || gameOver || !IsGameVisible()) return;

        settingsOpen = true;
        inspectMode = false;
        inspectSource = InspectSource.None;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        ShowPanel(settingsPanel);
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(masterVolume);
        }
        UpdateVolumeText();
        if (settingsButton != null) settingsButton.interactable = false;
        SetRiskActionsInteractable(false);
        RefreshHand();
        UpdateHud();
    }

    private void OnSettingsCloseClicked()
    {
        PlaySfx(clickClip, 0.45f);
        CloseSettings();
    }

    private void CloseSettings()
    {
        if (!settingsOpen) return;
        settingsOpen = false;
        HidePanel(settingsPanel);
        if (settingsButton != null) settingsButton.interactable = !gameOver && !busy;
        SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
        RefreshHand();
        UpdateHud();
    }

    private void OnSettingsMainMenuClicked()
    {
        PlaySfx(clickClip, 0.45f);
        settingsOpen = false;
        ShowMainMenu();
    }

    private void OnVolumeChanged(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        AudioListener.volume = masterVolume;
        PlayerPrefs.SetFloat(VolumePrefKey, masterVolume);
        PlayerPrefs.Save();
        UpdateVolumeText();
    }

    private void LoadVolumeSetting()
    {
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, 1f));
        AudioListener.volume = masterVolume;
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(masterVolume);
        }
        UpdateVolumeText();
    }

    private void UpdateVolumeText()
    {
        if (volumeValueText != null)
        {
            volumeValueText.text = Mathf.RoundToInt(masterVolume * 100f) + "%";
        }
    }

    private void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SaveCurrentRun(bool active)
    {
        if (currentSlotIndex < 0) return;
        RiskSaveSystem.SaveSlot(currentSlotIndex, BuildSaveData(active));
    }

    private RiskDuelSaveData BuildSaveData(bool active)
    {
        return new RiskDuelSaveData
        {
            version = 5,
            slotIndex = currentSlotIndex,
            hasActiveRun = active,
            difficulty = (int)difficulty,
            playerAbilityReadyRound = playerAbilityReadyRound,
            round = round,
            playerRisk = playerRisk,
            opponentRisk = opponentRisk,
            playerShield = playerShield,
            opponentShield = opponentShield,
            playerNextBonus = playerNextBonus,
            opponentNextBonus = opponentNextBonus,
            playerActionPoints = 1,
            playerTurn = true,
            playerHandIds = active ? IdsOf(playerHand) : new string[0],
            opponentHandIds = new string[0],
            wins = wins,
            losses = losses,
            bestRound = bestRound
        };
    }

    private static string[] IdsOf(List<RiskCardDefinition> cards)
    {
        string[] ids = new string[cards.Count];
        for (int i = 0; i < cards.Count; i++)
        {
            ids[i] = cards[i] != null ? cards[i].id : string.Empty;
        }
        return ids;
    }

    private bool TryRestore(RiskDuelSaveData data)
    {
        if (data == null || (data.version != 3 && data.version != 4 && data.version != 5) || data.round < 1) return false;
        if (data.playerRisk < 0 || data.opponentRisk < 0 || data.playerRisk >= SafeMaxRisk || data.opponentRisk >= OpponentMaxRisk) return false;
        if (data.playerShield < 0 || data.opponentShield < 0 || data.playerNextBonus < 0 || data.opponentNextBonus < 0) return false;

        List<RiskCardDefinition> restoredPlayer = new List<RiskCardDefinition>();
        if (!TryResolveAbilities(data.playerHandIds, restoredPlayer))
        {
            return false;
        }
        int limit = Mathf.Max(1, handLimit);
        if (restoredPlayer.Count > limit)
        {
            restoredPlayer.RemoveRange(limit, restoredPlayer.Count - limit);
        }

        playerHand.Clear();
        playerHand.AddRange(restoredPlayer);
        opponentHand.Clear();

        foreach (RiskCardDefinition ability in restoredPlayer) RiskDiscoverySystem.Discover(ability.id);

        difficulty = data.version >= 4
            ? (RiskDifficulty)Mathf.Clamp(data.difficulty, 0, 2)
            : RiskDifficulty.Normal;
        playerAbilityReadyRound = Mathf.Max(1, data.playerAbilityReadyRound);
        round = data.round;
        playerRisk = data.playerRisk;
        opponentRisk = data.opponentRisk;
        playerShield = data.playerShield;
        opponentShield = data.opponentShield;
        playerNextBonus = data.playerNextBonus;
        opponentNextBonus = data.opponentNextBonus;
        playerActionPoints = 1;
        playerTurn = true;
        busy = false;
        gameOver = false;
        playerChoiceLocked = false;
        inspectMode = false;
        inspectSource = InspectSource.None;
        pendingInspectCardIndex = -1;
        abilityConfirmOpen = false;
        pendingAbilityCardIndex = -1;
        abilityCardUsedThisRound = false;
        skipRiskThisRound = false;
        takeTwoRisksThisRound = false;
        transferRiskThisRound = false;
        discardMode = false;
        wins = Mathf.Max(0, data.wins);
        losses = Mathf.Max(0, data.losses);
        bestRound = Mathf.Max(0, data.bestRound);
        return true;
    }

    private bool TryResolveAbilities(string[] ids, List<RiskCardDefinition> target)
    {
        if (ids == null) return true;
        foreach (string rawId in ids)
        {
            string id = NormalizeLegacyCardId(rawId);
            RiskCardDefinition ability = FindAbilityById(id);
            if (ability == null) continue;
            target.Add(ability);
        }
        return true;
    }

    private static string NormalizeLegacyCardId(string id)
    {
        // v4 的六张旧基础牌全部折算成 v5 的基础牌「验牌」；专属牌沿用原 id，但效果已重做。
        switch (id)
        {
            case "purge":
            case "calm":
            case "shield":
            case "virus":
            case "thread":
            case "pulse":
                return "inspect";
            default:
                return id;
        }
    }

    private RiskCardDefinition FindAbilityById(string id)
    {
        if (string.IsNullOrEmpty(id) || riskTypes == null) return null;
        foreach (RiskTypeEntry type in riskTypes)
        {
            if (type == null) continue;
            if (type.ability != null && type.ability.id == id) return type.ability;
            if (type.exclusiveAbility != null && type.exclusiveAbility.id == id) return type.exclusiveAbility;
        }
        return null;
    }

    // -----------------------------------------------------------------
    // 界面
    // -----------------------------------------------------------------

    private bool IsGameVisible()
    {
        return gameRoot != null && gameRoot.activeSelf && !menuVisible;
    }

    private void UpdateHud()
    {
        if (abilityConfirmOpen && (!abilityPhase || scanPhase || busy || inspectMode || discardMode || gameOver || menuVisible))
        {
            abilityConfirmOpen = false;
            pendingAbilityCardIndex = -1;
        }

        int playerMaximum = SafeMaxRisk;
        int opponentMaximum = OpponentMaxRisk;

        if (roundText != null) roundText.text = $"ROUND {round:00}";
        if (playerRiskText != null) playerRiskText.text = $"{playerRisk} / {playerMaximum}";
        if (opponentRiskText != null) opponentRiskText.text = $"{opponentRisk} / {opponentMaximum}";
        if (playerStatusText != null) playerStatusText.text = BuildStatusText(playerShield, playerNextBonus);
        if (opponentStatusText != null) opponentStatusText.text = "裁决者不持有卡牌";
        if (difficultyText != null) difficultyText.text = $"难度：{DifficultyName(difficulty)}";

        if (turnInfoText != null)
        {
            if (gameOver) turnInfoText.text = "判定终止";
            else if (settingsOpen) turnInfoText.text = "已暂停";
            else if (scanPhase) turnInfoText.text = "卡带信息";
            else if (discardMode) turnInfoText.text = $"手牌超过上限 · 请丢弃 {Mathf.Max(0, playerHand.Count - Mathf.Max(1, handLimit))} 张牌";
            else if (busy || playerChoiceLocked) turnInfoText.text = "选择已锁定 · 判定中…";
            else if (inspectMode) turnInfoText.text = inspectSource == InspectSource.PlayerAbility ? "高级验牌 · 选择目标" : "验牌 · 选择目标";
            else if (abilityPhase) turnInfoText.text = "能力使用";
            else if (skipRiskThisRound) turnInfoText.text = "端口封锁 · 本轮跳过卡带选择";
            else if (takeTwoRisksThisRound) turnInfoText.text = $"卡带选取 · 请选择 2 枚（{playerBoardChoices.Count} / 2）";
            else turnInfoText.text = "卡带选取 · 请选择卡带";
        }

        if (phaseTitleText != null)
        {
            if (gameOver) phaseTitleText.text = "判定终止";
            else if (scanPhase) phaseTitleText.text = "卡带信息";
            else if (discardMode) phaseTitleText.text = "整理手牌";
            else if (busy || playerChoiceLocked) phaseTitleText.text = "揭晓与结算";
            else if (abilityPhase) phaseTitleText.text = "能力使用";
            else phaseTitleText.text = "卡带选取";
        }
        if (phaseHintText != null)
        {
            if (gameOver) phaseHintText.text = string.Empty;
            else if (scanPhase) phaseHintText.text = "先确认本轮三枚卡带的类型、侵蚀值与能力；它们的位置仍然未知。";
            else if (discardMode) phaseHintText.text = "点击一张卡牌丢弃，直到手牌回到 6 张以内。";
            else if (busy || playerChoiceLocked) phaseHintText.text = "双方选择已锁定，按顺序结算。";
            else if (inspectMode && inspectSource == InspectSource.PlayerAbility) phaseHintText.text = "高级验牌：选择一枚卡带，读取侵蚀值与具体类型。";
            else if (inspectMode) phaseHintText.text = "验牌：选择一枚背面卡带，只读取侵蚀值。";
            else if (abilityPhase) phaseHintText.text = "使用手牌或高级验牌确认卡带位置，再进入判定阶段选择卡带。";
            else if (skipRiskThisRound) phaseHintText.text = "端口封锁：本轮你跳过卡带选取，裁决者仍会选一枚。";
            else phaseHintText.text = "选择一枚卡带；裁决者随后从剩余卡带中选择。";
        }

        if (handTitleText != null) handTitleText.text = $"手牌 {playerHand.Count} / {Mathf.Max(1, handLimit)}";
        if (playerHandCountText != null) playerHandCountText.text = $"手牌 {playerHand.Count} / {Mathf.Max(1, handLimit)}";
        if (opponentHandCountText != null) opponentHandCountText.text = EnemyAbilityStatusText();
        if (actionPointText != null)
        {
            if (discardMode) actionPointText.text = "请选择弃牌";
            else actionPointText.text = abilityCardUsedThisRound ? "能力牌 已使用 1 / 1" : "能力牌 0 / 1";
        }

        if (playerAbilityButton != null)
        {
            playerAbilityButton.gameObject.SetActive(abilityPhase && !scanPhase && !gameOver && !menuVisible);
        }
        if (handEmptyText != null)
        {
            bool showEmpty = abilityPhase && !gameOver && !busy && !settingsOpen && playerHand.Count == 0;
            handEmptyText.gameObject.SetActive(showEmpty);
            if (showEmpty)
            {
                handEmptyText.text = "暂无卡牌";
            }
        }

        if (settingsButton != null) settingsButton.interactable = !gameOver && !busy && !transitioning;
        if (scanContinueButton != null) scanContinueButton.interactable = scanPhase && !gameOver && !busy && !settingsOpen && !transitioning;
        if (endAbilityButton != null)
        {
            endAbilityButton.gameObject.SetActive(abilityPhase && !discardMode && !gameOver);
            endAbilityButton.interactable = abilityPhase && !gameOver && !busy && !settingsOpen && !inspectMode && !transitioning;
            endAbilityButton.interactable = endAbilityButton.interactable && !discardMode;
        }
        if (playerAbilityButton != null)
        {
            bool ready = round >= Mathf.Max(1, playerAbilityReadyRound);
            bool targetingAbility = inspectMode && inspectSource == InspectSource.PlayerAbility;
            playerAbilityButton.interactable = !transitioning && (targetingAbility || CanUsePlayerAbility());
            if (playerAbilityText != null)
            {
                if (targetingAbility) playerAbilityText.text = "取消高级验牌";
                else if (ready) playerAbilityText.text = "高级验牌 · 可用";
                else playerAbilityText.text = $"高级验牌 · 冷却 {Mathf.Max(1, playerAbilityReadyRound - round)} 回合";
            }
        }
        SetActive(scanPageRoot, scanPhase && !gameOver && !menuVisible);
        SyncPanelVisibility(scanSidebarRoot, scanStatusOpen && !scanPhase && !gameOver && !menuVisible);
        SyncPanelVisibility(abilityConfirmPanel, abilityConfirmOpen && !gameOver && !menuVisible);
        SyncPanelVisibility(characterPanel, characterOpen && !gameOver && !menuVisible);
        if (viewStatusButton != null)
        {
            viewStatusButton.gameObject.SetActive(IsGameVisible() && !gameOver && !scanPhase);
            viewStatusButton.interactable = IsGameVisible() && !gameOver && !settingsOpen && !scanPhase && !transitioning;
            if (viewStatusButtonText != null)
            {
                viewStatusButtonText.text = scanStatusOpen ? "关闭信息" : "黑匣信息";
            }
        }
        if (characterButton != null)
        {
            characterButton.gameObject.SetActive(IsGameVisible() && !gameOver);
            characterButton.interactable = IsGameVisible() && !gameOver && !settingsOpen && !transitioning;
        }
        SetActive(handPanel, (abilityPhase || discardMode) && !gameOver);
        if (riskActionSlots != null)
        {
            foreach (RiskActionSlot slot in riskActionSlots)
            {
                if (slot == null || slot.button == null) continue;
                slot.button.gameObject.SetActive(!scanPhase && !gameOver);
            }
        }
        SetRiskActionsInteractable(ShouldRiskActionsBeInteractable());
        if (handContainer != null)
        {
            CanvasGroup handGroup = handContainer.GetComponent<CanvasGroup>();
            if (handGroup == null) handGroup = handContainer.gameObject.AddComponent<CanvasGroup>();
            handGroup.interactable = CanInteractWithCards;
            handGroup.alpha = settingsOpen ? 0.45f : 1f;
        }

        playerTargetFill = Mathf.Clamp01((float)playerRisk / playerMaximum);
        opponentTargetFill = Mathf.Clamp01((float)opponentRisk / opponentMaximum);
        UpdateCoreSceneLayout();
    }

    private void UpdateCoreSceneLayout()
    {
        if (riskActionSlots == null) return;
        RectTransform rootRect = gameRoot != null ? gameRoot.GetComponent<RectTransform>() : null;
        float w = rootRect != null && rootRect.rect.width > 0f ? rootRect.rect.width : 1920f;
        float h = rootRect != null && rootRect.rect.height > 0f ? rootRect.rect.height : 1080f;
        bool compact = abilityPhase && !scanPhase;
        float scale = compact ? 0.74f : 1f;
        // 能力使用场景：卡带缩小并停在手牌上方；卡带选取场景：卡带放回背景圆台上方。
        float bottom = compact ? 350f : (h * 0.165f + 8f);
        const float coreW = 250f;
        float total = 3f * coreW * scale + 2f * (compact ? 40f : 37f);
        float start = (w - total) * 0.5f;
        for (int i = 0; i < riskActionSlots.Length && i < BoardSize; i++)
        {
            RiskActionSlot slot = riskActionSlots[i];
            if (slot == null || slot.button == null) continue;
            RectTransform rect = (RectTransform)slot.button.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            float x = compact ? start + i * (coreW * scale + 40f) : start + i * (coreW + 37f);
            rect.anchoredPosition = new Vector2(x, bottom);
            rect.localScale = Vector3.one * scale;
        }
    }

    private string BuildStatusText(int shield, int nextBonus)
    {
        string text = string.Empty;
        if (shield > 0) text += $"护盾 {shield}";
        if (nextBonus > 0)
        {
            if (text.Length > 0) text += " · ";
            text += $"下一行动 +{nextBonus}";
        }
        return text.Length > 0 ? text : "同化稳定";
    }

    private void SetRiskActionsInteractable(bool interactable)
    {
        if (riskActionSlots == null) return;
        for (int i = 0; i < riskActionSlots.Length; i++)
        {
            RiskActionSlot slot = riskActionSlots[i];
            if (slot == null || slot.button == null) continue;
            slot.button.interactable = interactable;
            if (i < coreVanishing.Length && coreVanishing[i]) continue;
            if (slot.group != null)
            {
                slot.group.alpha = interactable ? 1f : 0.55f;
                slot.group.interactable = interactable;
                slot.group.blocksRaycasts = interactable;
            }
        }
    }

    private void SnapBars()
    {
        playerDisplayFill = playerTargetFill;
        opponentDisplayFill = opponentTargetFill;
        ApplyBar(playerRiskFill, playerDisplayFill, playerTargetFill);
        ApplyBar(opponentRiskFill, opponentDisplayFill, opponentTargetFill);
    }

    private void ApplyBar(Image image, float displayAmount, float targetAmount)
    {
        if (image == null) return;
        image.fillAmount = Mathf.Clamp01(displayAmount);
        image.color = CurrentBarColor(targetAmount);
    }

    private Color CurrentBarColor(float target)
    {
        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, target));
        return Color.Lerp(safeFillColor, dangerFillColor, t);
    }

    public void RefreshHand()
    {
        if (handContainer == null || handCardTemplate == null) return;

        for (int i = handContainer.childCount - 1; i >= 0; i--)
        {
            GameObject old = handContainer.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }

        bool canAct = CanInteractWithCards;
        for (int i = 0; i < playerHand.Count; i++)
        {
            RiskCardDefinition definition = playerHand[i];
            if (definition == null) continue;

            GameObject instance = Instantiate(handCardTemplate, handContainer);
            instance.name = $"AbilityCard_{i}_{definition.id}";
            instance.SetActive(true);
            RiskCardView view = instance.GetComponent<RiskCardView>();
            if (view != null)
            {
                bool canPlay = canAct && (discardMode || definition.effect == RiskCardEffect.InspectRisk || !abilityCardUsedThisRound);
                view.Setup(definition, i, playerHand.Count, canPlay, this);
            }
        }
    }

    private void RefreshOpponentHandDock()
    {
        if (opponentCardBacks == null) return;
        for (int i = 0; i < opponentCardBacks.Length; i++)
        {
            if (opponentCardBacks[i] != null)
            {
                opponentCardBacks[i].gameObject.SetActive(false);
            }
        }
    }

    private string EnemyAbilityStatusText()
    {
        int interval = Mathf.Max(1, enemyAbilityInterval);
        int remainder = round % interval;
        if (remainder == 0)
        {
            return $"判定反压 · 本回合发动（同化值 +{Mathf.Max(0, enemyAbilityDamage)}）";
        }
        return $"判定反压 · 冷却 {interval - remainder} 回合";
    }

    private static string DifficultyName(RiskDifficulty value)
    {
        switch (value)
        {
            case RiskDifficulty.Easy: return "简单";
            case RiskDifficulty.Hard: return "困难";
            default: return "普通";
        }
    }

    private void UpdateRecordText()
    {
        if (recordText != null)
        {
            recordText.text = $"战绩 {wins} 胜 {losses} 负  ·  最佳 {bestRound} 回合";
        }
    }

    private static string BuildRiskNotes(int bonus, int blocked)
    {
        string notes = string.Empty;
        if (bonus > 0) notes += $"（过载 +{bonus}）";
        if (blocked > 0) notes += $"（护盾抵消 {blocked}）";
        return notes;
    }

    // -----------------------------------------------------------------
    // 拖拽 / 执行区
    // -----------------------------------------------------------------

    public bool IsPointerOverDropZone(Vector2 screenPosition, Camera eventCamera)
    {
        return dropZoneImage != null
            && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)dropZoneImage.transform, screenPosition, eventCamera);
    }

    public void NotifyCardDragStarted(int cardIndex)
    {
        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
        }
        if (dropZoneImage != null && dropZoneActiveSprite != null)
        {
            dropZoneImage.sprite = dropZoneActiveSprite;
        }
        if (dropZoneHintText != null)
        {
            dropZoneHintText.text = "释放鼠标 · 执行此能力";
        }
        if (feedbackText != null)
        {
            feedbackText.text = "释放到执行区以发动能力…";
            Color color = noticeColor;
            color.a = 1f;
            feedbackText.color = color;
        }
    }

    public void NotifyCardDragEnded()
    {
        ResetDropZoneVisual();
        ClearFeedback();
    }

    private void ResetDropZoneVisual()
    {
        if (dropZoneImage != null && dropZoneIdleSprite != null)
        {
            dropZoneImage.sprite = dropZoneIdleSprite;
        }
        if (dropZoneHintText != null)
        {
            dropZoneHintText.text = "先看样本记录 · 能力阶段使用卡牌 · 结束后再选卡带";
        }
    }

    private void ClearFeedback()
    {
        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
        }
        if (feedbackText != null)
        {
            feedbackText.text = string.Empty;
            Color color = feedbackText.color;
            color.a = 0f;
            feedbackText.color = color;
        }
    }

    private void ShowFeedback(string message, Color color)
    {
        if (feedbackText == null) return;
        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
        }
        feedbackText.text = message;
        Color visible = color;
        visible.a = 1f;
        feedbackText.color = visible;
        feedbackRoutine = StartCoroutine(FadeFeedbackRoutine());
    }

    private IEnumerator FadeFeedbackRoutine()
    {
        yield return new WaitForSecondsRealtime(feedbackHoldSeconds);
        Color baseColor = feedbackText.color;
        float elapsed = 0f;
        while (elapsed < feedbackFadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / feedbackFadeSeconds));
            feedbackText.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            yield return null;
        }
        feedbackText.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);
        feedbackRoutine = null;
    }

    // -----------------------------------------------------------------
    // 音频
    // -----------------------------------------------------------------

    private void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfxSource == null || masterVolume <= 0.001f) return;
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private void OnValidate()
    {
        maxRisk = Mathf.Max(1, maxRisk);
        enemyRiskLimitMultiplier = Mathf.Max(1f, enemyRiskLimitMultiplier);
        handLimit = Mathf.Max(1, handLimit);
        feedbackHoldSeconds = Mathf.Max(0.1f, feedbackHoldSeconds);
        feedbackFadeSeconds = Mathf.Max(0.05f, feedbackFadeSeconds);
        barSmoothSpeed = Mathf.Max(0.1f, barSmoothSpeed);
        revealDelaySeconds = Mathf.Max(0.05f, revealDelaySeconds);
        riskPauseSeconds = Mathf.Max(0.05f, riskPauseSeconds);
        roundHoldSeconds = Mathf.Max(0.1f, roundHoldSeconds);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null) target.SetActive(active);
    }

    private static void Shuffle<T>(IList<T> list)
    {
        System.Random random = new System.Random();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}
