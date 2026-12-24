using System.Globalization;
using ArsenalUI.Core.Localization;

namespace ArsenalUI.Drawing;

/// <summary>
/// The library's words in the current language, read once from the catalogue when the language
/// changes, so the draw path never looks a text up by key (UI-05).
/// </summary>
internal sealed class LibraryText
{
    public LibraryText(TextCatalog catalog, string hostLanguage)
    {
        Catalog = catalog;
        Culture = CultureOf(catalog.Language);
        Close = catalog["window.close"];
        Options = catalog["window.options"];
        Pin = catalog["window.pin"];
        Opacity = catalog["window.opacity"];
        ClickThrough = catalog["window.clickThrough"];
        ClickThroughHint = catalog["window.clickThroughHint"];
        ClickThroughOff = catalog["window.clickThroughOff"];
        Compact = catalog["window.compact"];
        Expand = catalog["window.expand"];
        CloseContext = catalog["window.closeContext"];
        NavFold = catalog["nav.fold"];
        NavUnfold = catalog["nav.unfold"];
        Cancel = catalog["dialog.cancel"];
        ClearFilters = catalog["filters.clear"];
        Months = catalog["calendar.months"].Split('|');
        Weekdays = catalog["calendar.days"].Split('|');
        AchievementLocked = catalog["achievement.locked"];
        ItemLevelShort = catalog["item.level"];
        LevelShort = catalog["item.equip"];
        Copy = catalog["copy.copy"];
        Copied = catalog["copy.copied"];
        ChecklistOf = catalog["checklist.of"];
        ChecklistDone = catalog["checklist.done"];
        ShortcutsTitle = catalog["shortcuts.title"];
        ShortcutsHint = catalog["shortcuts.hint"];
        Undo = catalog["undo.undo"];
        Redo = catalog["undo.redo"];
        History = catalog["undo.history"];
        Open = catalog["schedule.open"];
        NextIn = catalog["schedule.next"];
        MateriaEmpty = catalog["materia.empty"];
        MateriaOvermeld = catalog["materia.overmeld"];
        SettingsNone = catalog["settings.none"];
        CompareBefore = catalog["compare.before"];
        CompareAfter = catalog["compare.after"];
        VentureDone = catalog["venture.done"];
        ResetDaily = catalog["reset.daily"];
        ResetWeekly = catalog["reset.weekly"];
        ResetGrandCompany = catalog["reset.gc"];
        LogDebug = catalog["log.debug"];
        LogSearch = catalog["log.search"];
        LogCopyAll = catalog["log.copyAll"];
        LogCopySelection = catalog["log.copySelection"];
        LogClear = catalog["log.clear"];
        PickerSearch = catalog["picker.search"];
        ItemPlace = catalog["item.place"];
        RangeTo = catalog["range.to"];
        StagesCollapsed = catalog["stages.collapsed"];
        ErrorPageTitle = catalog["error.title"];
        ErrorPageSafe = catalog["error.safe"];
        ErrorPageRetry = catalog["error.retry"];
        ErrorPageReport = catalog["error.report"];
        ErrorPageCopy = catalog["error.copy"];
        ErrorPageDetails = catalog["error.details"];
        InventoryLayouts = catalog["inventory.layouts"].Split('|');
        LogInfo = catalog["log.info"];
        LogWarning = catalog["log.warning"];
        LogError = catalog["log.error"];
        JsonInvalid = catalog["json.invalid"];
        HoldToConfirm = catalog["hold.confirm"];
        NoDate = catalog["date.none"];
        Loading = catalog["busy.loading"];
        ChartLow = catalog["chart.low"];
        ChartMiddle = catalog["chart.middle"];
        ChartHigh = catalog["chart.high"];
        OverlayHint = catalog["overlay.hint"];
        OverlayLock = catalog["overlay.lock"];
        OverlayBackground = catalog["overlay.background"];
        CopyDiagnostics = catalog["diagnostics.copy"];
        FateBonus = catalog["fate.bonus"];
        HuntUnknown = catalog["hunt.unknown"];
        HuntOpensIn = catalog["hunt.opens"];
        HuntInWindow = catalog["hunt.window"];
        HuntOverdue = catalog["hunt.overdue"];
        MacroLines = catalog["macro.lines"];
        MacroWaits = catalog["macro.waits"];
        MacroTooLong = catalog["macro.long"];
        CoordinatesInvalid = catalog["coords.invalid"];
        Favourites = catalog["teleport.favourites"];
        PagePrevious = catalog["page.previous"];
        PageNext = catalog["page.next"];
        FormErrorsTitle = catalog["form.errors"];
        NotesAdded = catalog["notes.added"];
        NotesChanged = catalog["notes.changed"];
        NotesFixed = catalog["notes.fixed"];
        NotesRemoved = catalog["notes.removed"];
        DependencyReady = catalog["dep.ready"];
        DependencyMissing = catalog["dep.missing"];
        DependencyDisabled = catalog["dep.disabled"];
        DependencyOutdated = catalog["dep.outdated"];
        DependencyOptional = catalog["dep.optional"];
        DependencyCheckFailed = catalog["dep.checkFailed"];
        DependencyCheckWaiting = catalog["dep.checkWaiting"];
        DependencyInstall = catalog["dep.install"];
        DependencyEnable = catalog["dep.enable"];
        DependencyUpdate = catalog["dep.update"];
        DependencyOpen = catalog["dep.open"];
        DependencyCopyRepository = catalog["dep.copyRepo"];
        DependencyRepositorySettings = catalog["dep.repoSettings"];
        ViewDelete = catalog["view.delete"];
        ViewHint = catalog["view.hint"];
        ViewSave = catalog["view.save"];
        ViewName = catalog["view.name"];
        ViewSaveConfirm = catalog["view.saveConfirm"];
        MitTooEarly = catalog["mit.early"];
        AccountEnterCode = catalog["account.enterCode"];
        AccountOpenPage = catalog["account.openPage"];
        AccountWaiting = catalog["account.waiting"];
        AccountConnected = catalog["account.connected"];
        AccountNotConnected = catalog["account.notConnected"];
        AccountConnect = catalog["account.connect"];
        AccountDisconnect = catalog["account.disconnect"];
        AccountFailed = catalog["account.failed"];
        AccountRetry = catalog["account.retry"];
        SecretShow = catalog["secret.show"];
        SecretHide = catalog["secret.hide"];
        SecretPaste = catalog["secret.paste"];
        ArmConfirm = catalog["arm.confirm"];
        ArmShort = catalog["arm.short"];
        BlockNotLoggedIn = catalog["block.notLoggedIn"];
        BlockCombat = catalog["block.combat"];
        BlockCutscene = catalog["block.cutscene"];
        BlockTravel = catalog["block.travel"];
        BlockCrafting = catalog["block.crafting"];
        BlockGathering = catalog["block.gathering"];
        BlockFishing = catalog["block.fishing"];
        BlockOccupied = catalog["block.occupied"];
        BlockKnockedOut = catalog["block.knockedOut"];
        BlockDuty = catalog["block.duty"];
        ConsentShared = catalog["consent.shared"];
        ConsentRequired = catalog["consent.required"];
        ConsentPreview = catalog["consent.preview"];
        ConsentHidePreview = catalog["consent.hidePreview"];
        AgoNow = catalog["ago.now"];
        (AgoPrefix, AgoSuffix) = SplitPattern(catalog["ago.past"]);
        (InPrefix, InSuffix) = SplitPattern(catalog["ago.future"]);
        DateLong = catalog["date.long"];
        UnitMinutes = catalog["unit.minutes"];
        UnitHours = catalog["unit.hours"];
        UnitDays = catalog["unit.days"];
        UnitMonths = catalog["unit.months"];
        UnitYears = catalog["unit.years"];
        EditHint = catalog["edit.hint"];
        FavoriteAdd = catalog["favorite.add"];
        FavoriteRemove = catalog["favorite.remove"];
        ReorderHint = catalog["reorder.hint"];
        TimeNow = catalog["time.now"];
        TimeIn = catalog["time.in"];
        TimeLeft = catalog["time.left"];
        TimeEnded = catalog["time.ended"];
        GearSlots = catalog["gear.slots"].Split('|');
        GearEmpty = catalog["gear.empty"];
        FiltersAll = catalog["filters.all"];
        FiltersNone = catalog["filters.none"];
        FiltersSelected = catalog["filters.selected"];
        FiltersNothing = catalog["filters.nothing"];
        FiltersInclude = catalog["filters.include"];
        FiltersExclude = catalog["filters.exclude"];
        Language = catalog.Language;
        RoleNames =
        [
            catalog["role.tank"], catalog["role.healer"], catalog["role.melee"], catalog["role.physicalRanged"],
            catalog["role.magicalRanged"], catalog["role.crafter"], catalog["role.gatherer"],
        ];
        NotificationsOpen = catalog["notifications.open"];
        NotificationsEmpty = catalog["notifications.empty"];
        NotificationsClear = catalog["notifications.clear"];
        TourNext = catalog["tour.next"];
        TourBack = catalog["tour.back"];
        TourDone = catalog["tour.done"];
        TourSkip = catalog["tour.skip"];
        TourStep = catalog["tour.step"];
        PaletteOpen = catalog["palette.open"];
        PaletteHint = catalog["palette.hint"];
        PaletteNone = catalog["palette.none"];
        HotkeyListen = catalog["hotkey.listen"];
        HotkeyNone = catalog["hotkey.none"];
        EorzeaTime = catalog["time.eorzea"];
        New = catalog["badge.new"];
        WhatsNewEmpty = catalog["whatsNew.empty"];
        LauncherHide = catalog["launcher.hide"];
        LauncherAnchor = catalog["launcher.anchor"];
        LauncherReset = catalog["launcher.reset"];
        LauncherOpen = catalog["launcher.open"];
        LauncherLock = catalog["launcher.lock"];
        LauncherHiddenNotice = catalog["launcher.hiddenNotice"];
        LauncherSettingShow = catalog["launcher.settingShow"];
        LauncherSettingShowHelp = catalog["launcher.settingShowHelp"];
        LauncherSettingPosition = catalog["launcher.settingPosition"];
        PickerKeepAccent = catalog["picker.keepAccent"];
        PickerCurrent = catalog["picker.current"];
        EditorSearch = catalog["editor.search"];
        EditorReset = catalog["editor.reset"];
        EditorResetAll = catalog["editor.resetAll"];
        EditorExport = catalog["editor.export"];
        EditorImport = catalog["editor.import"];
        EditorCopied = catalog["editor.copied"];
        EditorImported = catalog["editor.imported"];
        EditorImportFailed = catalog["editor.importFailed"];
        EditorChanged = catalog["editor.changed"];
        EditorContrastLow = catalog["editor.contrastLow"];
        EditorContrastRejected = catalog["editor.contrastRejected"];

        var hostName = catalog.Keys.Contains($"language.{hostLanguage}") ? catalog[$"language.{hostLanguage}"] : hostLanguage;
        LanguageChoices =
        [
            string.Format(Culture, catalog["language.automatic"], hostName),
            .. TextCatalog.Languages.Select(code => catalog[$"language.{code}"]),
        ];
    }

    public TextCatalog Catalog { get; }

    public string Close { get; }

    public string Options { get; }

    public string Pin { get; }

    public string Opacity { get; }

    public string ClickThrough { get; }

    public string ClickThroughHint { get; }

    public string ClickThroughOff { get; }

    public string Compact { get; }

    public string Expand { get; }

    public string CloseContext { get; }

    public string NavFold { get; }

    public string NavUnfold { get; }

    public string Cancel { get; }

    public string ClearFilters { get; }

    /// <summary>Month names, January first.</summary>
    public string[] Months { get; }

    /// <summary>Short weekday names, Monday first.</summary>
    public string[] Weekdays { get; }

    public string AchievementLocked { get; }

    public string ItemLevelShort { get; }

    public string LevelShort { get; }

    public string Copy { get; }

    public string Copied { get; }

    public string ChecklistOf { get; }

    public string ChecklistDone { get; }

    public string ShortcutsTitle { get; }

    public string ShortcutsHint { get; }


    public string Undo { get; }

    public string Redo { get; }

    public string History { get; }

    public string Open { get; }

    public string NextIn { get; }

    public string MateriaEmpty { get; }

    public string MateriaOvermeld { get; }

    public string SettingsNone { get; }

    public string CompareBefore { get; }

    public string CompareAfter { get; }

    public string VentureDone { get; }

    public string ResetDaily { get; }

    public string ResetWeekly { get; }

    public string ResetGrandCompany { get; }

    public string LogDebug { get; }

    public string LogSearch { get; }

    public string LogCopyAll { get; }

    public string LogCopySelection { get; }

    public string LogClear { get; }

    public string PickerSearch { get; }

    /// <summary>A format with the bag, the slot, its row and its column.</summary>
    public string ItemPlace { get; }

    public string RangeTo { get; }

    public string StagesCollapsed { get; }

    public string ErrorPageTitle { get; }

    public string ErrorPageSafe { get; }

    public string ErrorPageRetry { get; }

    public string ErrorPageReport { get; }

    public string ErrorPageCopy { get; }

    public string ErrorPageDetails { get; }

    /// <summary>The names of the inventory layouts: one bag, two bags, all bags.</summary>
    public string[] InventoryLayouts { get; }

    public string LogInfo { get; }

    public string LogWarning { get; }

    public string LogError { get; }

    public string JsonInvalid { get; }

    public string HoldToConfirm { get; }

    public string NoDate { get; }

    public string Loading { get; }

    public string ChartLow { get; }

    public string ChartMiddle { get; }

    public string ChartHigh { get; }

    public string OverlayHint { get; }

    public string OverlayLock { get; }

    public string OverlayBackground { get; }

    public string CopyDiagnostics { get; }

    public string FateBonus { get; }

    public string HuntUnknown { get; }

    public string HuntOpensIn { get; }

    public string HuntInWindow { get; }

    public string HuntOverdue { get; }

    public string MacroLines { get; }

    public string MacroWaits { get; }

    public string MacroTooLong { get; }

    public string CoordinatesInvalid { get; }

    public string Favourites { get; }

    public string PagePrevious { get; }

    public string PageNext { get; }

    public string FormErrorsTitle { get; }

    public string NotesAdded { get; }

    public string NotesChanged { get; }

    public string NotesFixed { get; }

    public string NotesRemoved { get; }

    public string DependencyReady { get; }

    public string DependencyMissing { get; }

    public string DependencyDisabled { get; }

    public string DependencyOutdated { get; }

    public string DependencyOptional { get; }

    public string DependencyCheckFailed { get; }

    public string DependencyCheckWaiting { get; }

    public string DependencyInstall { get; }

    public string DependencyEnable { get; }

    public string DependencyUpdate { get; }

    public string DependencyOpen { get; }

    public string DependencyCopyRepository { get; }

    public string DependencyRepositorySettings { get; }

    public string ViewDelete { get; }

    public string ViewHint { get; }

    public string ViewSave { get; }

    public string ViewName { get; }

    public string ViewSaveConfirm { get; }

    public string MitTooEarly { get; }

    public string AccountEnterCode { get; }

    public string AccountOpenPage { get; }

    public string AccountWaiting { get; }

    public string AccountConnected { get; }

    public string AccountNotConnected { get; }

    public string AccountConnect { get; }

    public string AccountDisconnect { get; }

    public string AccountFailed { get; }

    public string AccountRetry { get; }

    public string SecretShow { get; }

    public string SecretHide { get; }

    public string SecretPaste { get; }

    public string ArmConfirm { get; }

    public string ArmShort { get; }

    public string BlockNotLoggedIn { get; }

    public string BlockCombat { get; }

    public string BlockCutscene { get; }

    public string BlockTravel { get; }

    public string BlockCrafting { get; }

    public string BlockGathering { get; }

    public string BlockFishing { get; }

    public string BlockOccupied { get; }

    public string BlockKnockedOut { get; }

    public string BlockDuty { get; }

    public string ConsentShared { get; }

    public string ConsentRequired { get; }

    public string ConsentPreview { get; }

    public string ConsentHidePreview { get; }

    public string AgoNow { get; }

    public string AgoPrefix { get; }

    public string AgoSuffix { get; }

    public string InPrefix { get; }

    public string InSuffix { get; }

    public string UnitMinutes { get; }

    public string UnitHours { get; }

    public string UnitDays { get; }

    public string UnitMonths { get; }

    public string UnitYears { get; }

    // A pattern such as "vor {0}" split once into the text before and after the number.
    /// <summary>The long date pattern of the language: {d} the day, {m} the month's name, {y} the year.</summary>
    public string DateLong { get; }

    private static (string Prefix, string Suffix) SplitPattern(string pattern)
    {
        var at = pattern.IndexOf("{0}", StringComparison.Ordinal);
        return at < 0 ? (pattern + " ", string.Empty) : (pattern[..at], pattern[(at + 3)..]);
    }

    public string EditHint { get; }

    public string FavoriteAdd { get; }

    public string FavoriteRemove { get; }

    public string ReorderHint { get; }

    public string TimeNow { get; }

    /// <summary>A format with the duration.</summary>
    public string TimeIn { get; }

    /// <summary>A format with the duration.</summary>
    public string TimeLeft { get; }

    public string TimeEnded { get; }

    /// <summary>The slot names in the order of <c>GearSlot</c>.</summary>
    public string[] GearSlots { get; }

    public string GearEmpty { get; }

    public string FiltersAll { get; }

    public string FiltersNone { get; }

    /// <summary>A format with the count.</summary>
    public string FiltersSelected { get; }

    public string FiltersNothing { get; }

    public string FiltersInclude { get; }

    public string FiltersExclude { get; }

    /// <summary>The language of these words, "en" or "de".</summary>
    public string Language { get; }

    /// <summary>The culture of the language, for every number written in it.</summary>
    public CultureInfo Culture { get; }

    private static CultureInfo CultureOf(string language)
    {
        try
        {
            return CultureInfo.GetCultureInfo(language);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    /// <summary>The role names in the order of <c>JobRole</c>.</summary>
    public string[] RoleNames { get; }

    public string NotificationsOpen { get; }

    public string NotificationsEmpty { get; }

    public string NotificationsClear { get; }

    public string TourNext { get; }

    public string TourBack { get; }

    public string TourDone { get; }

    public string TourSkip { get; }

    /// <summary>A format with the step and the count.</summary>
    public string TourStep { get; }

    public string PaletteOpen { get; }

    public string PaletteHint { get; }

    public string PaletteNone { get; }

    public string HotkeyListen { get; }

    public string HotkeyNone { get; }

    public string EorzeaTime { get; }

    public string New { get; }

    public string WhatsNewEmpty { get; }

    public string LauncherHide { get; }

    public string LauncherAnchor { get; }

    public string LauncherReset { get; }

    public string LauncherOpen { get; }

    public string LauncherLock { get; }

    public string LauncherHiddenNotice { get; }

    public string LauncherSettingShow { get; }

    public string LauncherSettingShowHelp { get; }

    public string LauncherSettingPosition { get; }

    public string PickerKeepAccent { get; }

    public string PickerCurrent { get; }

    public string EditorSearch { get; }

    public string EditorReset { get; }

    public string EditorResetAll { get; }

    public string EditorExport { get; }

    public string EditorImport { get; }

    public string EditorCopied { get; }

    public string EditorImported { get; }

    public string EditorImportFailed { get; }

    /// <summary>A format with one placeholder for the count.</summary>
    public string EditorChanged { get; }

    public string EditorContrastLow { get; }

    public string EditorContrastRejected { get; }

    /// <summary>"Follow Dalamud (…)", then one entry per shipped language, in the order of <see cref="TextCatalog.Languages"/>.</summary>
    public string[] LanguageChoices { get; }
}
