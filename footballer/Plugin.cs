using System;
using System.Numerics;
using System.Resources;
using AethertekUI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Game.Command;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.IoC;
using Dalamud.Interface.Windowing;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using footballer.Models;
using footballer.Services;
using footballer.Windows;

namespace footballer;

public sealed partial class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IDtrBar DtrBar { get; private set; } = null!;
    [PluginService] internal static IToastGui ToastGui { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;

    internal Dalamud.Interface.Textures.TextureWraps.IDalamudTextureWrap OriginalIcon
        => TextureProvider.GetFromFile(System.IO.Path.Combine(
            PluginInterface.AssemblyLocation.DirectoryName ?? "", "icon.png")).GetWrapOrEmpty();

    internal AethertekUI.MaterialTitlebarStatus? TitlebarStatus
    {
        get
        {
            if (!Configuration.UiShowTitlebarStatus) return null;
            var state = UiText.T(PartyFeetRefreshService.IsActive ? "Capturing" : !Configuration.PluginEnabled ? "Off" : GetEffectiveRespectLodestonePrivacy() ? "Private" : "On");
            var concise = state;
            if (PartyFeetRefreshService.TotalMembers > 0)
                concise += " \u00b7 " + UiText.F("{0}/{1} captured", PartyFeetRefreshService.CompletedMembers, PartyFeetRefreshService.TotalMembers);
            var details = concise + " \u00b7 " + UiText.T(PartyFeetRefreshService.LastStatus);
            return new(Configuration.UiDetailedTitlebarStatus ? details : concise, concise, details);
        }
    }

    public Configuration Configuration { get; }
    public WindowSystem WindowSystem { get; } = new(PluginInfo.InternalName);
    public PartyShowcaseService PartyShowcaseService { get; }
    public LodestoneProfileService LodestoneProfileService { get; }
    public CommendationPortraitResearchService CommendationPortraitResearchService { get; }
    public CharacterInspectResearchService CharacterInspectResearchService { get; }
    public CharacterInspectPreviewCaptureService CharacterInspectPreviewCaptureService { get; }
    public CharacterInspectPoseService CharacterInspectPoseService { get; }
    public CharacterInspectFootwearService CharacterInspectFootwearService { get; }
    public PartyFeetRefreshService PartyFeetRefreshService { get; }
    public FootShowcaseService FootShowcaseService { get; }
    public bool SessionDebugUnlocked { get; private set; }

    private FootballerFonts uiFonts = null!;
    private UiText uiText = null!;
    private AethertekUI.Dalamud.MaterialTextHost? shapedText;
    private MaterialTheme uiTheme = null!;
    private readonly Dictionary<Dalamud.Interface.Windowing.Window, AethertekUI.Dalamud.MaterialAppearanceTitleBar> appearanceTitleBars = new();
    private static readonly MaterialWindowFold fontStatusMotion = new();
    private static readonly MaterialWindowDecorations fontStatusDecorations = new();
    private readonly MaterialWindowOpacity fontStatusOpacity = new();
    private MaterialOptions<string> languageOptions = null!;
    private string appliedLanguage = "";
    private (bool Main, bool Compact) appliedFontRoles;
    private uint appliedAccent;
    private Vector3 accentDraft;
    private MaterialColorSettings colorDraft = new();
    private MaterialColorSettings? appliedColors;
    private MaterialColorSettings? appliedSavedColors;
    private int checkedFontGeneration = -1;
    private int checkedHindiGeneration = -1;
    private bool fontIssueLogged;
    private MaterialUiSoundPlayer? uiSoundPlayer;
    private bool appliedSoundsMuted = true;
    private readonly Dictionary<Window, TitleBarButton> soundTitleButtons = new();
    private readonly MainWindow mainWindow;
    private readonly ConfigWindow configWindow;
    private bool pendingOpenMainUi;
    private IDtrBarEntry? dtrEntry;
    private ResourceManager? nativeText;
    private string? nativeTextLanguage;
    private CharacterInspectResearchSnapshot? cachedCharacterInspectDebugSnapshot;
    private CommendationPortraitResearchSnapshot? cachedCommendationDebugSnapshot;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        ApplyConfigurationMigrations(Configuration);
        PartyShowcaseService = new PartyShowcaseService(ClientState, ObjectTable, PartyList);
        LodestoneProfileService = new LodestoneProfileService(Log, PluginInterface.GetPluginConfigDirectory());
        CommendationPortraitResearchService = new CommendationPortraitResearchService(GameGui, Configuration);
        CharacterInspectResearchService = new CharacterInspectResearchService(GameGui);
        CharacterInspectPreviewCaptureService = new CharacterInspectPreviewCaptureService(Log, Configuration, PluginInterface.GetPluginConfigDirectory());
        CharacterInspectPoseService = new CharacterInspectPoseService(Log);
        CharacterInspectFootwearService = new CharacterInspectFootwearService(Configuration, Log);
        PartyFeetRefreshService = new PartyFeetRefreshService(
            Log,
            CharacterInspectResearchService,
            CharacterInspectPreviewCaptureService,
            CharacterInspectPoseService,
            CharacterInspectFootwearService,
            PrintStatus,
            FormatDisplayName);
        FootShowcaseService = new FootShowcaseService();
        mainWindow = new MainWindow(this);
        configWindow = new ConfigWindow(this);

        WindowSystem.AddWindow(mainWindow);
        WindowSystem.AddWindow(configWindow);

        RegisterCommands();

        PluginInterface.UiBuilder.Draw += DrawUi;
        PluginInterface.UiBuilder.ResizeBuffers += ReleaseGlassResources;
        PluginInterface.UiBuilder.OpenConfigUi += OpenConfigUi;
        PluginInterface.UiBuilder.OpenMainUi += OpenMainUi;
        pendingOpenMainUi = Configuration.OpenMainWindowOnLoad;
        Framework.Update += OnFrameworkUpdate;

        SetupDtrBar();
        UpdateDtrBar();

        Log.Information("[footballer] Plugin loaded.");
    }

    private bool LcarsActive => Configuration.UiStylingEnabled && Configuration.UiColors?.Mode == MaterialColorMode.Lcars;

    private void PlayLcarsSound(MaterialUiSoundCue cue)
    {
        if (!LcarsActive || Configuration.UiLcarsSoundsMuted) return;
        (uiSoundPlayer ??= new MaterialUiSoundPlayer()).TryPlay(cue);
    }

    internal void SetLcarsSounds(bool enabled)
    {
        Configuration.UiLcarsSoundsMuted = !enabled;
        if (!enabled) ReleaseUiSounds();
        Configuration.Save();
    }

    private void DrawLcarsSounds()
    {
        if (MaterialTheme.Current.IsLcars) MaterialLcars.PanelHeading(UiText.T("LCARS UI sounds"), 1);
        else MaterialSettings.Section(UiText.T("LCARS UI sounds"));
        ImGui.BeginDisabled(!LcarsActive);
        try
        {
            var enabled = !Configuration.UiLcarsSoundsMuted;
            if (UiGui.Checkbox("UI sounds", ref enabled)) SetLcarsSounds(enabled);
            UiGui.TextWrapped("Custom UI tones. The titlebar speaker toggles the same setting.");
            ImGui.BeginDisabled(Configuration.UiLcarsSoundsMuted);
            try
            {
                var activeTheme = MaterialTheme.Current;
                var feedback = activeTheme.Feedback;
                bool preview;
                try { activeTheme.Feedback = null; preview = UiGui.Button("Preview sound"); }
                finally { activeTheme.Feedback = feedback; }
                MaterialLcars.Feedback(preview, MaterialUiSoundCue.Preview);
            }
            finally { ImGui.EndDisabled(); }
            if (uiSoundPlayer?.Error is not null) UiGui.TextWrapped("Audio output is unavailable.");
        }
        finally { ImGui.EndDisabled(); }
        if (!LcarsActive) UiGui.TextDisabled("Select LCARS to use UI sounds.");
        else if (Configuration.UiLcarsSoundsMuted) UiGui.TextDisabled("Turn on UI sounds to preview.");
    }

    public void Dispose()
    {
        pendingOpenMainUi = false;
        Framework.Update -= OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw -= DrawUi;
        PluginInterface.UiBuilder.ResizeBuffers -= ReleaseGlassResources;
        ReleaseWindowResources();
        PluginInterface.UiBuilder.OpenConfigUi -= OpenConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= OpenMainUi;

        UnregisterCommands();
        WindowSystem.RemoveAllWindows();
        dtrEntry?.Remove();
        nativeText?.ReleaseAllResources();

        LodestoneProfileService.Dispose();
        configWindow.Dispose();
        mainWindow.Dispose();
    }

    private bool DrawUiContent()
    {
        if (!mainWindow.IsOpen && !configWindow.IsOpen) return false;
        using var text = uiText.Enter();
        shapedText ??= new(TextureProvider);
        using var shaping = shapedText.Push();
        using var theme = MaterialTheme.Push(uiTheme, ImGuiHelpers.GlobalScale, Configuration.UiStylingEnabled ? MaterialStyleMode.ColorsOnly : MaterialStyleMode.Native);
        using var chrome = MaterialWindowChrome.Push();
        using var nativeButtons = MaterialLcars.NativeButtonStyle();
        if(!uiFonts.Ready)
        {
            DisposeBackgroundGlass();
            if(!fontIssueLogged && uiFonts.LoadException is { } error) { Log.Error(error,"[footballer] Required UI fonts failed to load.");fontIssueLogged=true; }
            // Do not silently present temporary host fonts as the finished UI.
            DrawFontStatus(uiFonts.LoadException is null);
            return false;
        }
        if (checkedHindiGeneration != uiFonts.Generation)
        {
            var generation = uiFonts.Generation;
            var hindiAvailable = true;
            foreach (var size in uiFonts.Sizes)
                hindiAvailable &= shapedText.Renderer.TryCheckGlyphs(["हिन्दी"], size * ImGuiHelpers.GlobalScale, out _);
            languageOptions.Replace(UiText.Languages.Select(l => new MaterialOption<string>(l.Code, l.Code,
                l.Code == "hi" && !hindiAvailable ? "Hindi (unavailable)" : l.Name, l.Code == "hi" && !hindiAvailable)).ToArray());
            checkedHindiGeneration = generation;
        }
        if(checkedFontGeneration!=uiFonts.Generation)
        {
            try
            {
                var generation=uiFonts.Generation;
                foreach (var size in uiFonts.Sizes)
                    shapedText.Renderer.CheckGlyphs(uiText.RequiredText, size * ImGuiHelpers.GlobalScale);
                uiFonts.CheckGlyphs(uiText.RequiredText);
                checkedFontGeneration=generation;
            }
            catch (Exception ex)
            {
                DisposeBackgroundGlass();
                if (!fontIssueLogged) { Log.Error(ex, "[footballer] Required UI glyph coverage failed."); fontIssueLogged = true; }
                DrawFontStatus(false);
                return false;
            }
        }
        using var background = BeginBackgroundFrame();
        using var geometry=new MaterialStyleScope();
        if (Configuration.UiStylingEnabled)
        {
        geometry.Style(Dalamud.Bindings.ImGui.ImGuiStyleVar.WindowPadding,new System.Numerics.Vector2((Configuration.UiCompact ? 12 : 20)*ImGuiHelpers.GlobalScale));
        if (Configuration.UiCompact)
        {
            geometry.Style(ImGuiStyleVar.ItemSpacing, new Vector2(8, 4) * ImGuiHelpers.GlobalScale);
            geometry.Style(ImGuiStyleVar.FramePadding, new Vector2(8, 3) * ImGuiHelpers.GlobalScale);
            geometry.Style(ImGuiStyleVar.CellPadding, new Vector2(6, 3) * ImGuiHelpers.GlobalScale);
        }
        geometry.Style(ImGuiStyleVar.FrameRounding, 4 * ImGuiHelpers.GlobalScale);
        geometry.Style(ImGuiStyleVar.ChildRounding, 4 * ImGuiHelpers.GlobalScale);
        }
        using var body = uiFonts.Push(UiFontRole.Body);
        PrepareAppearanceTitleBars(WindowSystem);
        WindowSystem.Draw();
        return true;
    }

    private void DrawFontStatus(bool loading)
    {
        using var background = MaterialSkin.PushBackgroundRenderer(null, false, 0);
        Dalamud.Bindings.ImGui.ImGui.SetNextWindowSize(new System.Numerics.Vector2(460f*ImGuiHelpers.GlobalScale,0f));
        fontStatusMotion.PreDraw("Footballer##FontStatus", null, null, reducedMotion: !Configuration.UiStylingEnabled, prepareDecorations: Configuration.UiStylingEnabled ? fontStatusDecorations.Prepare : null);
        try
        {
            bool visible;
            var statusFlags = ImGuiWindowFlags.AlwaysAutoResize;
            if (Configuration.UiWindowsLocked) statusFlags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;
            using (MaterialSkin.BackdropStyle())
                visible = ImGui.Begin("Footballer##FontStatus", statusFlags);
            if(visible)
            {
                MaterialSkin.Backdrop();
                fontStatusDecorations.Paint();
                if (appliedLanguage == "hi")
                {
                    ImGui.TextWrapped(loading ? "Loading Hindi UI fonts..." : "Hindi UI fonts are unavailable. See the plugin log.");
                    if (!loading && ImGui.Button("Use English")) { Configuration.UiLanguage = "en"; Configuration.Save(); }
                }
                else MaterialText.TextWrapped(UiText.T(loading?"Loading UI fonts...":"UI fonts failed to load. See the plugin log."));
            }
        }
        finally
        {
            Dalamud.Bindings.ImGui.ImGui.End();
            fontStatusDecorations.Paint();
            fontStatusMotion.PostDraw();
            ApplyWindowOpacity(fontStatusOpacity, "Footballer##FontStatus");
        }
    }

    private void ApplyAppearance()
    {
        var language = UiText.ResolveLanguage(Configuration.UiLanguage);
        if (language != appliedLanguage)
        {
            uiText?.Dispose();
            shapedText?.Dispose();
            shapedText = null;
            uiText = new(language, role => uiFonts.Push(role));
            languageOptions = new(UiText.Languages.Select(l => new MaterialOption<string>(l.Code, l.Code, l.Name)).ToArray());
        }
        var fontRoles = (Main: mainWindow.IsOpen, Compact: mainWindow.IsOpen && Configuration.UiCompact);
        if (uiFonts is null || language != appliedLanguage || fontRoles != appliedFontRoles)
        {
            uiFonts?.Dispose();
            uiFonts = null!;
            var ranges = uiText.GlyphRanges();
            var atlas = PluginInterface.UiBuilder.CreateFontAtlas(FontAtlasAutoRebuildMode.OnNewFrame, true, "Footballer UI");
            uiFonts = new(atlas, ranges, language, PluginInterface.AssemblyLocation.DirectoryName!,
                fontRoles.Main, fontRoles.Compact);
            appliedLanguage = language;
            appliedFontRoles = fontRoles;
            checkedFontGeneration = -1;
            checkedHindiGeneration = -1;
            fontIssueLogged = false;
        }
        var savedColors = Configuration.UiColors ?? new MaterialColorSettings();
        if (savedColors != appliedSavedColors)
        {
            colorDraft = savedColors;
            appliedSavedColors = savedColors;
        }
        if (uiTheme is null || appliedAccent != (Configuration.UiAccentRgb & 0xFFFFFF) || colorDraft != appliedColors)
        {
            appliedAccent=Configuration.UiAccentRgb & 0xFFFFFF;
            appliedColors = colorDraft;
            uiTheme=FootballerPresentation.Theme(appliedAccent, colorDraft);
            uiTheme.Feedback = PlayLcarsSound;
            if (!uiTheme.IsLcars) ReleaseUiSounds();
            var color=FootballerPresentation.Rgb(appliedAccent);
            accentDraft=new(color.X,color.Y,color.Z);
        }
        if (!Configuration.UiStylingEnabled) ReleaseUiSounds();
        uiTheme.HighlightContrastPercent = Configuration.UiHighlightContrastPercent;
        uiTheme.Density = Configuration.UiCompact ? MaterialDensity.Compact : MaterialDensity.Standard;
        if (appliedSoundsMuted != Configuration.UiLcarsSoundsMuted)
        {
            appliedSoundsMuted = Configuration.UiLcarsSoundsMuted;
            if (appliedSoundsMuted) ReleaseUiSounds();
        }
    }

    public void DrawAppearanceSelector()
    {
        using var controls = MaterialControls.Push(FootballerPresentation.Controls(28, 18));
        DrawTitleBarColour();
        ImGui.Spacing();
        var language = appliedLanguage;
        if (!MaterialAppearanceSelector.DrawLanguage("appearance", ref language, languageOptions, 140)) return;
        Configuration.UiLanguage = language;
        Configuration.Save();
    }

    public void DrawHeaderAppearanceSelector()
    {
        var language = appliedLanguage;
        var s = MaterialTheme.Metrics.Scale;
        var compact = FootballerPresentation.Compact;
        var height = compact ? 47 : 49;
        using var controls = MaterialControls.Push(FootballerPresentation.Controls(height, compact ? 30 : 32));
        if (!Configuration.UiLanguageVisibleOnMainWindow) return;
        if (!MaterialAppearanceSelector.DrawLanguage("appearance", ref language, languageOptions, compact ? 196 : 210)) return;
        Configuration.UiLanguage = language; Configuration.Save();
    }

    public void OpenMainUi()
    {
        var wasClosed = !mainWindow.IsOpen;
        mainWindow.IsOpen = true;
        if (!wasClosed)
            return;

        ShowShowcaseGuidanceToast();
        if (Configuration.AutoRefreshPartyOnShowcaseOpen)
            QueuePartyResearchRefresh(forceLodestone: false, refreshFeetCaptures: true);
    }

    public void ToggleMainUi()
    {
        if (!mainWindow.IsOpen)
        {
            OpenMainUi();
            return;
        }

        mainWindow.Toggle();
    }

    public void OpenConfigUi() => configWindow.IsOpen = true;

    public void ToggleConfigUi() => configWindow.Toggle();

    public void SetPluginEnabled(bool enabled, bool printStatus = false)
    {
        Configuration.PluginEnabled = enabled;
        Configuration.Save();
        UpdateDtrBar();

        if (printStatus)
            PrintStatus(enabled ? "Plugin enabled." : "Plugin disabled.");
    }

    public void SetKrangleNames(bool enabled, bool printStatus = false)
    {
        Configuration.KrangleNames = enabled;
        Configuration.Save();
        KrangleService.ClearCache();

        if (printStatus)
            PrintStatus(enabled ? "Krangled labels enabled." : "Krangled labels disabled.");
    }

    public string FormatDisplayName(PartyShowcaseMember member)
        => member.IsLocalPlayer
            ? $"{FormatCharacterName(member.Name)} (You)"
            : FormatCharacterName(member.Name);

    public string FormatWorldName(string? worldName)
        => string.IsNullOrWhiteSpace(worldName)
            ? "No world yet"
            : Configuration.KrangleNames
                ? KrangleService.KrangleServer(worldName)
                : worldName;

    public string FormatCharacterName(string? characterName)
        => string.IsNullOrWhiteSpace(characterName)
            ? "-"
            : Configuration.KrangleNames
                ? KrangleService.KrangleName(characterName)
                : characterName;

    public void ResetWindowPositions()
    {
        mainWindow.QueueResetToOrigin();
        configWindow.QueueResetToOrigin();
        mainWindow.IsOpen = true;
        configWindow.IsOpen = true;
        PrintStatus("Queued both Footballer windows to reset to 1,1.");
    }

    public void JumpWindows()
    {
        mainWindow.QueueRandomVisibleJump();
        configWindow.QueueRandomVisibleJump();
        mainWindow.IsOpen = true;
        configWindow.IsOpen = true;
        PrintStatus("Queued a random visible jump for the Footballer windows.");
    }

    public void OpenUrl(string url)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "[footballer] Failed to open URL.");
            PrintStatus($"Could not open link: {url}");
        }
    }

    public IReadOnlyList<PartyShowcaseMember> GetPartyShowcaseMembers()
        => PartyShowcaseService.CaptureCurrentPartySnapshot();

    public CharacterInspectResearchSnapshot? GetCachedCharacterInspectDebugSnapshot()
        => cachedCharacterInspectDebugSnapshot;

    public CommendationPortraitResearchSnapshot? GetCachedCommendationDebugSnapshot()
        => cachedCommendationDebugSnapshot;

    public CharacterInspectResearchSnapshot RefreshCharacterInspectDebugSnapshot()
    {
        cachedCharacterInspectDebugSnapshot = CharacterInspectResearchService.CaptureSnapshot();
        return cachedCharacterInspectDebugSnapshot;
    }

    public CommendationPortraitResearchSnapshot RefreshCommendationDebugSnapshot()
    {
        cachedCommendationDebugSnapshot = CommendationPortraitResearchService.CaptureSnapshot();
        return cachedCommendationDebugSnapshot;
    }

    public InspectPreviewCaptureRecord? GetInspectPreviewCapture(PartyShowcaseMember member)
        => CharacterInspectPreviewCaptureService.GetLatestCapture(member.CharacterKey);

    public InspectPreviewCaptureRecord? GetCurrentInspectPreviewCapture(
        IReadOnlyList<PartyShowcaseMember> members,
        CharacterInspectResearchSnapshot snapshot)
    {
        var captureKey = ResolveInspectPreviewCaptureKey(members, snapshot.CurrentEntityId);
        return captureKey is null
            ? null
            : CharacterInspectPreviewCaptureService.GetLatestCapture(captureKey);
    }

    public InspectPreviewCaptureResult CaptureCurrentInspectPreview(
        IReadOnlyList<PartyShowcaseMember> members)
    {
        var snapshot = CharacterInspectResearchService.CaptureSnapshot();
        if (SessionDebugUnlocked)
            cachedCharacterInspectDebugSnapshot = snapshot;

        var captureKey = ResolveInspectPreviewCaptureKey(members, snapshot.CurrentEntityId);
        if (captureKey is null)
        {
            return new InspectPreviewCaptureResult(
                false,
                "CharacterInspect has no current entity yet, so there is nothing to capture.",
                null);
        }

        var poseBlockReason = CharacterInspectPoseService.GetCaptureBlockReason(snapshot.CurrentEntityId);
        if (!string.IsNullOrWhiteSpace(poseBlockReason))
            return new InspectPreviewCaptureResult(false, poseBlockReason, null);

        var captureBlockReason = CharacterInspectFootwearService.GetCaptureBlockReason(snapshot.CurrentEntityId);
        if (!string.IsNullOrWhiteSpace(captureBlockReason))
            return new InspectPreviewCaptureResult(false, captureBlockReason, null);

        return CharacterInspectPreviewCaptureService.Capture(snapshot, captureKey, snapshot.CurrentEntityId);
    }

    public void OpenInspectPreviewCaptureFolder()
        => OpenUrl(CharacterInspectPreviewCaptureService.CaptureDirectory);

    public bool GetEffectiveRespectLodestonePrivacy()
        => !SessionDebugUnlocked || Configuration.RespectLodestonePrivacy;

    public void QueuePartyResearchRefresh(bool forceLodestone = false, bool refreshFeetCaptures = false)
    {
        var members = PartyShowcaseService.CaptureCurrentPartySnapshot();
        if (members.Count == 0)
        {
            PrintStatus("No local player or party snapshot is available yet.");
            return;
        }

        LodestoneProfileService.QueueRefresh(members, forceLodestone);
        if (refreshFeetCaptures)
        {
            var result = PartyFeetRefreshService.QueueRefresh(members);
            if (result.QueuedCount > 0)
            {
                var message = forceLodestone
                    ? $"Queued Lodestone face refresh plus automatic feet recapture for {result.QueuedCount} party member(s)."
                    : $"Queued missing Lodestone lookups plus automatic feet recapture for {result.QueuedCount} party member(s).";
                if (result.SkippedCount > 0)
                    message += $" Skipped {result.SkippedCount} member(s) without live entity ids.";

                PrintStatus(message);
                return;
            }

            PrintStatus(forceLodestone
                ? "Queued Lodestone face refresh, but no live party members were available for automatic feet recapture."
                : "Queued missing Lodestone lookups, but no live party members were available for automatic feet recapture.");
            return;
        }

        PrintStatus(forceLodestone
            ? "Queued Lodestone face refresh for the current party snapshot."
            : "Queued missing Lodestone lookups for the current party snapshot.");
    }

    public void PrintStatus(string message) => ChatGui.Print($"[{PluginInfo.DisplayName}] {message}");

    public unsafe void OpenCharacterInspect(PartyShowcaseMember member)
    {
        var displayName = FormatCharacterName(member.Name);
        if (member.EntityId == 0)
        {
            PrintStatus($"Cannot inspect {displayName} yet because no live entity id is available.");
            return;
        }

        var agent = AgentInspect.Instance();
        if (agent == null)
        {
            PrintStatus("AgentInspect is unavailable right now.");
            return;
        }

        agent->ExamineCharacter(member.EntityId);
        CharacterInspectPoseService.QueueForInspectRequest(member.EntityId, displayName);
        CharacterInspectFootwearService.QueueForInspectRequest(member.EntityId, displayName);
        PrintStatus($"Requested CharacterInspect for {displayName}.");
    }

    public void HandleWithoutFootwearChanged()
        => CharacterInspectFootwearService.HandleModeChanged();

    public void UpdateDtrBar()
    {
        if (dtrEntry == null)
            return;

        dtrEntry.Shown = Configuration.DtrBarEnabled;
        if (!Configuration.DtrBarEnabled)
            return;

        var glyph = Configuration.PluginEnabled ? Configuration.DtrIconEnabled : Configuration.DtrIconDisabled;
        var state = NativeLabel(Configuration.PluginEnabled ? "On" : "Off");
        dtrEntry.Text = Configuration.DtrBarMode switch
        {
            1 => new SeString(new TextPayload($"{glyph} FOOT")),
            2 => new SeString(new TextPayload(glyph)),
            _ => new SeString(new TextPayload($"FOOT: {state}")),
        };
        var tooltip = string.Format(NativeLabel("{0} {1}. Click to toggle."), PluginInfo.DisplayName, state);
        dtrEntry.Tooltip = new SeString(new TextPayload(tooltip));
    }

    // Dalamud renders the status bar and toasts outside Footballer's window/font lifetime.
    private string NativeLabel(string key)
    {
        var language = UiText.ResolveLanguage(Configuration.UiLanguage);
        if (language != nativeTextLanguage)
        {
            nativeText?.ReleaseAllResources();
            nativeText = language is "en" or "hi" ? null : UiText.CreateResourceManager(language);
            nativeTextLanguage = language;
        }
        return nativeText?.GetString(key, System.Globalization.CultureInfo.InvariantCulture) ?? key;
    }

    private void RegisterCommands()
    {
        var helpMessage =
            $"Open {PluginInfo.DisplayName}. Use {PluginInfo.Command} config for settings, {PluginInfo.Command} ws to reset window positions, {PluginInfo.Command} j to jump the windows, or /foot as the short alias.";

        CommandManager.AddHandler(PluginInfo.Command, new CommandInfo(OnCommand) { HelpMessage = helpMessage });
        foreach (var alias in PluginInfo.CommandAliases)
            CommandManager.AddHandler(alias, new CommandInfo(OnCommand) { HelpMessage = helpMessage });
    }

    private void UnregisterCommands()
    {
        CommandManager.RemoveHandler(PluginInfo.Command);
        foreach (var alias in PluginInfo.CommandAliases)
            CommandManager.RemoveHandler(alias);
    }

    private void OnCommand(string command, string arguments)
    {
        var trimmed = arguments.Trim();
        if (trimmed.Equals("dtron", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("dtroff", StringComparison.OrdinalIgnoreCase))
        {
            Configuration.DtrBarEnabled = trimmed.Equals("dtron", StringComparison.OrdinalIgnoreCase);
            Configuration.Save();
            UpdateDtrBar();
            return;
        }
        if (trimmed.Equals("lock", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("unlock", StringComparison.OrdinalIgnoreCase))
        { Configuration.UiWindowsLocked = trimmed.Equals("lock", StringComparison.OrdinalIgnoreCase); Configuration.Save(); return; }
        if (trimmed.Equals("style", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("styling", StringComparison.OrdinalIgnoreCase))
        { ToggleUiStyling(); return; }
        if (trimmed.Equals("style on", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("styling on", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("style off", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("styling off", StringComparison.OrdinalIgnoreCase))
        { Configuration.UiStylingEnabled = trimmed.EndsWith(" on", StringComparison.OrdinalIgnoreCase); Configuration.Save(); return; }


        if (trimmed.Equals("config", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("settings", StringComparison.OrdinalIgnoreCase))
        {
            OpenConfigUi();
            return;
        }

        if (trimmed.Equals("on", StringComparison.OrdinalIgnoreCase))
        {
            SetPluginEnabled(true, printStatus: true);
            return;
        }

        if (trimmed.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            SetPluginEnabled(false, printStatus: true);
            return;
        }

        if (trimmed.Equals("status", StringComparison.OrdinalIgnoreCase))
        {
            PrintStatus(Configuration.PluginEnabled ? "Shell is enabled." : "Shell is disabled.");
            return;
        }

        if (trimmed.Equals("debug", StringComparison.OrdinalIgnoreCase))
        {
            SessionDebugUnlocked = !SessionDebugUnlocked;
            if (SessionDebugUnlocked)
            {
                RefreshCharacterInspectDebugSnapshot();
                RefreshCommendationDebugSnapshot();
            }
            else
            {
                cachedCharacterInspectDebugSnapshot = null;
                cachedCommendationDebugSnapshot = null;
            }

            PrintStatus(SessionDebugUnlocked
                ? "Session debug controls enabled. Hidden research surfaces are now visible in the main window and settings."
                : "Session debug controls disabled. Hidden research surfaces are concealed again.");
            OpenConfigUi();
            return;
        }

        if (trimmed.Equals("ws", StringComparison.OrdinalIgnoreCase))
        {
            ResetWindowPositions();
            return;
        }

        if (trimmed.Equals("j", StringComparison.OrdinalIgnoreCase))
        {
            JumpWindows();
            return;
        }

        ToggleMainUi();
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        if (pendingOpenMainUi)
        {
            pendingOpenMainUi = false;
            OpenMainUi();
        }

        UpdateDtrBar();
        CharacterInspectPoseService.OnFrameworkUpdate();
        CharacterInspectFootwearService.OnFrameworkUpdate();
        PartyFeetRefreshService.OnFrameworkUpdate();
    }

    private void SetupDtrBar()
    {
        dtrEntry = DtrBar.Get(PluginInfo.DisplayName);
        dtrEntry.OnClick = _ => SetPluginEnabled(!Configuration.PluginEnabled, printStatus: true);
    }

    private static void ApplyConfigurationMigrations(Configuration configuration)
    {
        var changed = configuration.ApplyCompactDefaults();

        if (configuration.Version < 4)
        {
            configuration.InspectPreviewWindowScalePercent = Configuration.DefaultInspectPreviewWindowScalePercent;
            configuration.InspectPreviewTopTrimFraction = footballer.Configuration.DefaultInspectPreviewTopTrimFraction;
            configuration.InspectPreviewBottomTrimFraction = footballer.Configuration.DefaultInspectPreviewBottomTrimFraction;
            configuration.Version = 4;
            changed = true;
        }

        var clampedScalePercent = Math.Clamp(configuration.InspectPreviewWindowScalePercent, 60, 200);
        if (configuration.InspectPreviewWindowScalePercent != clampedScalePercent)
        {
            configuration.InspectPreviewWindowScalePercent = clampedScalePercent;
            changed = true;
        }

        if (!float.IsFinite(configuration.InspectPreviewTopTrimFraction))
        {
            configuration.InspectPreviewTopTrimFraction = footballer.Configuration.DefaultInspectPreviewTopTrimFraction;
            changed = true;
        }

        if (!float.IsFinite(configuration.InspectPreviewBottomTrimFraction))
        {
            configuration.InspectPreviewBottomTrimFraction = footballer.Configuration.DefaultInspectPreviewBottomTrimFraction;
            changed = true;
        }

        if (changed)
            configuration.Save();
    }

    private void ShowShowcaseGuidanceToast()
    {
        const string guidance = "Pick the Scaling to match the window, and click refresh party when ready";
        var payload = new SeString(new TextPayload(NativeLabel(guidance)));
        var showQuestMethod = ToastGui.GetType().GetMethod("ShowQuest", new[] { typeof(SeString) });
        if (showQuestMethod != null)
        {
            showQuestMethod.Invoke(ToastGui, new object[] { payload });
            return;
        }

        ToastGui.ShowNormal(payload);
    }

    private static string? ResolveInspectPreviewCaptureKey(
        IReadOnlyList<PartyShowcaseMember> members,
        uint currentEntityId)
    {
        if (currentEntityId == 0)
            return null;

        var member = members.FirstOrDefault(candidate => candidate.EntityId != 0 && candidate.EntityId == currentEntityId);
        return member?.CharacterKey ?? $"entity-{currentEntityId:X8}";
    }
    internal void ApplyWindowOpacity(MaterialWindowOpacity opacity, string name)
    {
        opacity.Apply(name, Math.Clamp(Configuration.UiWindowOpacityPercent, 10, 100) / 100f, Configuration.UiTransparencyEnabled,
            Configuration.UiAutoFade, Math.Clamp(Configuration.UiFadedOpacityPercent, 10, 100) / 100f,
            float.IsFinite(Configuration.UiUnfocusedDelaySeconds) ? Math.Max(0, Configuration.UiUnfocusedDelaySeconds) : 10);
    }

    internal void DrawWindowAppearance()
    {
        DrawUiWindowControls();
        var showTitlebarStatus = Configuration.UiShowTitlebarStatus;
        if (UiGui.Checkbox(UiText.T("Show titlebar status") + "###UiShowTitlebarStatus", ref showTitlebarStatus))
        { Configuration.UiShowTitlebarStatus = showTitlebarStatus; Configuration.Save(); }
        var detailedTitlebarStatus = Configuration.UiDetailedTitlebarStatus;
        if (UiGui.Checkbox(UiText.T("Detailed titlebar status") + "###UiDetailedTitlebarStatus", ref detailedTitlebarStatus))
        { Configuration.UiDetailedTitlebarStatus = detailedTitlebarStatus; Configuration.Save(); }
        UiGui.TextUnformatted("Window appearance");
        DrawAppearanceSelector();
        var compact = Configuration.UiCompact;
        if (UiGui.Checkbox("Compact mode", ref compact)) { Configuration.UiCompact = compact; Configuration.Save(); }
        var config = Configuration;
        var changed = false;
        var compactVisibleOnMainWindow = config.UiCompactVisibleOnMainWindow;
        if (UiGui.Checkbox("Compact visible on main window###UiCompactVisibleOnMainWindowSettings", ref compactVisibleOnMainWindow))
        { config.UiCompactVisibleOnMainWindow = compactVisibleOnMainWindow; changed = true; }
        var transparencyVisibleOnMainWindow = config.UiTransparencyVisibleOnMainWindow;
        if (UiGui.Checkbox("Transparency visible on main window###UiTransparencyVisibleOnMainWindowSettings", ref transparencyVisibleOnMainWindow))
        { config.UiTransparencyVisibleOnMainWindow = transparencyVisibleOnMainWindow; changed = true; }
        var languageVisibleOnMainWindow = config.UiLanguageVisibleOnMainWindow;
        if (UiGui.Checkbox("Language visible on main window###UiLanguageVisibleOnMainWindowSettings", ref languageVisibleOnMainWindow))
        { config.UiLanguageVisibleOnMainWindow = languageVisibleOnMainWindow; changed = true; }
        if (changed) config.Save();
        DrawTransparencySettings();
        DrawLcarsSounds();
    }

    private void PrepareAppearanceTitleBars(Dalamud.Interface.Windowing.WindowSystem windows)
    {
        foreach (var window in windows.Windows.OfType<Dalamud.Interface.Windowing.Window>())
        {
            if ((window.Flags & ImGuiWindowFlags.NoTitleBar) != 0) continue;
            window.AllowBackgroundBlur = false;
            if (!appearanceTitleBars.ContainsKey(window))
            {
                appearanceTitleBars.Add(window, AethertekUI.Dalamud.MaterialAppearanceTitleBar.Register(window,
                    () => new(UiText.T("Language"), UiText.T("Compact mode"), UiText.T("Transparency"), UiText.T("Color")),
                    DrawTitleBarLanguage,
                    () => { Configuration.UiCompact = !Configuration.UiCompact; Configuration.Save(); },
                    DrawTransparencySettings, DrawTitleBarColour,
                    () => SetKrangleNames(!Configuration.KrangleNames),
                    () => UiText.T(Configuration.KrangleNames ? "Un-Krangle" : "Krangle Names"),
                    () => window is global::footballer.Windows.MainWindow
                        ? new(Configuration.UiLanguageVisibleOnMainWindow, Configuration.UiCompactVisibleOnMainWindow,
                            Configuration.UiTransparencyVisibleOnMainWindow, true)
                        : new(true, true, true, true)));
                appearanceTitleBars[window].RegisterWindowControls(ToggleUiStyling,
                    () => UiText.T(Configuration.UiStylingEnabled ? "Use native UI" : "Use styled UI"),
                    ToggleWindowLock, () => UiText.T(Configuration.UiWindowsLocked ? "Unlock windows" : "Lock windows"));
            }
            appearanceTitleBars[window].RefreshVisibility();
            appearanceTitleBars[window].SetLcarsIcons(LcarsActive);
            if (!soundTitleButtons.TryGetValue(window, out var sound))
            {
                sound = new TitleBarButton
                {
                    Priority = (int)Math.Max(int.MinValue + 1L, window.TitleBarButtons.Select(static button => (long)button.Priority).DefaultIfEmpty(0).Min() - 1),
                    IconOffset = new(2, 1),
                    Click = mouse => { if (mouse == ImGuiMouseButton.Left && LcarsActive) SetLcarsSounds(Configuration.UiLcarsSoundsMuted); },
                    ShowTooltip = () => MaterialText.SetTooltip(UiText.T(Configuration.UiLcarsSoundsMuted ? "UI sounds muted" : "UI sounds on")),
                };
                soundTitleButtons.Add(window, sound);
            }
            sound.Icon = Configuration.UiLcarsSoundsMuted ? FontAwesomeIcon.VolumeMute : FontAwesomeIcon.VolumeUp;
            if (LcarsActive && !window.TitleBarButtons.Contains(sound)) window.TitleBarButtons.Add(sound);
            else if (!LcarsActive) window.TitleBarButtons.Remove(sound);
        }
    }

    internal void DrawAppearanceTitleBarPopups(Dalamud.Interface.Windowing.Window window, MaterialWindowOpacity opacity)
    {
        if (!appearanceTitleBars.TryGetValue(window, out var titlebar)) return;
        var native = ImGuiP.FindWindowByName(window.WindowName);
        if (backgroundGlass != null) backgroundGlass.Opacity = !Configuration.UiTransparencyEnabled ? 1
            : !native.IsNull && native.Appearing ? Math.Clamp(Configuration.UiWindowOpacityPercent, 10, 100) / 100f
                : opacity.CurrentOpacity;
        titlebar.DrawPopups();
    }

    private void DrawTitleBarLanguage()
    {
        var language = appliedLanguage;
        using var controls = MaterialControls.Push(FootballerPresentation.Controls(28, 18));
        if (!MaterialAppearanceSelector.DrawLanguage("appearance", ref language, languageOptions, 140)) return;
        Configuration.UiLanguage = language;
        Configuration.Save();
    }

    private void DrawTitleBarColour()
    {
        var contrast = Configuration.UiHighlightContrastPercent;
        MaterialText.Text(UiText.T("Highlight contrast"), System.Math.Max(1f, ImGui.GetContentRegionAvail().X));
        ImGui.SetNextItemWidth(MaterialLayout.FitNextItemWidth(280 * MaterialTheme.Metrics.Scale, 120 * MaterialTheme.Metrics.Scale));
        var changed = false;
        using (var field = MaterialSkin.NativeFieldStyle())
        {
            if (ImGui.SliderInt("##UiHighlightContrastPercent", ref contrast, 0, 100, "%d%%", ImGuiSliderFlags.AlwaysClamp))
                Configuration.UiHighlightContrastPercent = contrast;
            changed = ImGui.IsItemDeactivatedAfterEdit();
        }
        MaterialText.Text(UiText.T("Makes controls and selection states more distinct."), System.Math.Max(1f, ImGui.GetContentRegionAvail().X));
        ImGui.Spacing();
        changed |= MaterialAppearanceSelector.DrawColors("appearance", ref colorDraft, ref accentDraft,
                new(UiText.T("Color"), UiText.T("Language"), UiText.T("Teal"), UiText.T("Blue"), UiText.T("Pink"), UiText.T("Custom RGB")),
                new(UiText.T("Auto"), UiText.T("Picker"), UiText.T("Default"), UiText.T("Background, controls and text follow your theme."),
                    UiText.T("Theme colour"), UiText.T("Choose each colour independently."), UiText.T("Background"), UiText.T("Controls"),
                    UiText.T("Text"), UiText.T("Aa  Preview text"), UiText.T("Control"),
                    UiText.T("Switch to Picker to set each colour yourself."), UiText.T("Switch back to Auto to use the automatic theme."))
                {
                    Lcars = UiText.T("LCARS"), LcarsHelp = UiText.T("LCARS panels, bars and controls"),
                    LcarsBar1 = UiText.T("LCARS bar 1"), LcarsBar2 = UiText.T("LCARS bar 2"), LcarsBar3 = UiText.T("LCARS bar 3"),
                    Glassmorphism = UiText.T("Glassmorphism"), Spatial = UiText.T("Spatial"), Cyberpunk = UiText.T("Cyberpunk"),
                    Reset = UiText.T("Reset"), ResetColors = UiText.T("Reset colours"),
                    Animation = UiText.T("Animation"), AnimationSpeed = UiText.T("Animation speed (0.1–10x; default 1x)"),
                    BackgroundMode = UiText.T("Background mode"), Waves = UiText.T("Waves"), Lights = UiText.T("Lights"), Image = UiText.T("Image"),
                    LightEffect = UiText.T("Light effect"), AmbientGlows = UiText.T("Ambient glows"), SweepingBeams = UiText.T("Sweeping beams"), PointerGlow = UiText.T("Mouse-following glow"),
                    ImageFile = UiText.T("Image file"), BrowseImage = UiText.T("Browse..."), LoadImage = UiText.T("Load image"), ImageHelp = UiText.T("The image fills the window. Blur (%) applies to the image."),
                    LightColors = UiText.T("Light colours"), GlassLight1 = UiText.T("Light colour 1"), GlassLight2 = UiText.T("Light colour 2"), GlassLight3 = UiText.T("Light colour 3"), ResetLightColors = UiText.T("Reset light colours"),
                    BackgroundBlur = UiText.T("Background blur"), BlurPercent = UiText.T("Blur (%)"),
                    WaveColors = UiText.T("Wave colours"), GlassWave1 = UiText.T("Wave colour 1"),
                    GlassWave2 = UiText.T("Wave colour 2"), GlassWave3 = UiText.T("Wave colour 3"), ResetWaveColors = UiText.T("Reset wave colours"),
                },
                new MaterialColorSettings(), MaterialColorSettings.Rgb(FootballerPresentation.ReferenceAccent), BrowseBackgroundImage,
                Configuration.UiCompact ? 298 : 316);
        ImGui.PushID("ColourBackdrop");
        try { DrawGlassStatusAndScreenshots(); }
        finally { ImGui.PopID(); }
        if (!changed) return;
        Configuration.UiColors = colorDraft;
        Configuration.UiAccentRgb = MaterialColorSettings.ToRgb(accentDraft);
        Configuration.Save();
    }

    private void DrawTransparencySettings()
    {
        DrawBackgroundSettings();
        var config = Configuration;
        var changed = false;
        var transparencyEnabled = config.UiTransparencyEnabled;
        if (UiGui.Checkbox("Transparency###UiTransparencyEnabledSettings", ref transparencyEnabled))
        { config.UiTransparencyEnabled = transparencyEnabled; changed = true; }
        var autoFade = config.UiAutoFade;
        if (UiGui.Checkbox("Auto-fade when unfocused###UiAutoFadeSettings", ref autoFade))
        { config.UiAutoFade = autoFade; changed = true; }
        ImGui.BeginDisabled(!transparencyEnabled);
        try
        {
        var opacity = Math.Clamp(config.UiWindowOpacityPercent, 10, 100);
        ImGui.SetNextItemWidth(180 * MaterialTheme.Metrics.Scale);
        if (UiGui.AppearanceSliderInt("Opacity (%)###UiWindowOpacityPercentSettings", ref opacity, 10, 100, "%d%%", ImGuiSliderFlags.AlwaysClamp))
        { config.UiWindowOpacityPercent = opacity; changed = true; }
        var fadedOpacity = Math.Clamp(config.UiFadedOpacityPercent, 10, 100);
        ImGui.SetNextItemWidth(180 * MaterialTheme.Metrics.Scale);
        if (UiGui.AppearanceSliderInt("Unfocused opacity (%)###UiFadedOpacityPercentSettings", ref fadedOpacity, 10, 100, "%d%%", ImGuiSliderFlags.AlwaysClamp))
        { config.UiFadedOpacityPercent = fadedOpacity; changed = true; }
        ImGui.BeginDisabled(!autoFade);
        try
        {
        var delay = float.IsFinite(config.UiUnfocusedDelaySeconds) ? Math.Max(0, config.UiUnfocusedDelaySeconds) : 10;
        ImGui.SetNextItemWidth(180 * MaterialTheme.Metrics.Scale);
        if (UiGui.AppearanceInputFloat("Unfocused delay (seconds)###UiUnfocusedDelaySecondsSettings", ref delay))
        { delay = float.IsFinite(delay) ? Math.Max(0, delay) : 10; config.UiUnfocusedDelaySeconds = delay; changed = true; }
        }
        finally { ImGui.EndDisabled(); }
        }
        finally { ImGui.EndDisabled(); }
        if (changed) config.Save();
    }

    internal void DrawTransparency()
    {
        var enabled = Configuration.UiTransparencyEnabled;
        if (UiGui.Checkbox("Transparency###UiTransparencyHeader", ref enabled))
        { Configuration.UiTransparencyEnabled = enabled; Configuration.Save(); }
    }

}
