# Source audit before shell replacement

AmericasLauncher by isaac-btw and contributors, main 7236fbed9446901922f8b03e6028fd4d740ac0e7 (same as planning). Upstream README and LICENSE name GPL v3, individual headers say GPL-2.0-only. Preserve both and resolve with authors before redistribution. Adapted files change namespace, product and project paths. No upstream artwork, binaries, saves, release feed or webhooks.

LarpCity main 7479583f6d3efd947381cc13968450e0526fca88 uses bin/larp.exe, series scripts, game-dir.txt, title 7952987A and root mods. GeroMod6 c14014e799504c8896e1931646b850c0bf2383af needs Windows CMake/MSVC, ViceHook 0.9.0, banner and ASI, F12, game 1.0.2.1. No published release returned. Portwatch is catalog only. Tests listed are intended coverage, no Windows or game verification at audit time.

| Original files / responsibility | MelonLauncher destination or gap | Coverage |
|---|---|---|
| MainWindow.xaml, App, Sidebar, CoverArt, ModernTheme, ConfigService, AppConfig | replace shared multi-runner UI with two densities and dedicated JSON | manual |
| CNF, CNF.Community, RunnerService, RunnerExecutable, RunnerPackage, LarpCityBuild | Versions, platform guard, staged overlay and rollback. No build-from-Git or Linux | RunnerPackage, LarpCityBuild |
| Setup, GameFinder, Installs, LaunchService, LaunchOptions, ProcessRunner, PlayTime | manual path selection and series scripts, session timer. No global scanning or custom shell | manual |
| CNF.Settings, Controls, ShaderHeap, LarpCitySettingsTabs, LarpCityDisplay, CnfIni, Models | Settings and Keys using original definitions and parser. No driver registry edits | CnfSettings |
| SaveMods, PortwatchBrowser, PortwatchClient/Catalog/Package, ModPackage, ModsFolder, VerifiedZip | Mods with trusted local imports. No bundled third-party installers | PortwatchMods, VerifiedZip |
| AutoSave, SaveBackup, SaveTransfer, SaveScanner, LocalSaveArchive | Saves with rotating local archives, no remote game saves | SaveBackup |
| Runtime, Folders, Storage, LogExport, RunProblems | Tools, local diagnostics. No dependency installers | manual |
| ReleaseNotes, LauncherUpdateService | local changelog. Remove upstream auto-update trust | manual |
| Performance, FrameCapture, FrameReport, CoolStart, Gamepad, Achievements, Photos, Radio, DiscordRpc, Localizer | deferred integrations, English shell, no telemetry | untested |
| Vodka, Darner, FoxHound, MiniXs, Gimzzy, NvidiaVersions, ReVIctory, CustomRelease, PortStatus | excluded by scope. VODKA placeholder only | manual |

## Source inventory

Methods below identify upstream feature entry points for follow-up parity review. Unmapped items are unverified, not implied supported.
- `.github/DISCUSSION_TEMPLATE/ideas.yml` 
- `.github/DISCUSSION_TEMPLATE/q-a.yml` 
- `.github/ISSUE_TEMPLATE/bug_report.yml` 
- `.github/ISSUE_TEMPLATE/config.yml` 
- `.github/ISSUE_TEMPLATE/feature_request.yml` 
- `.github/scripts/discord.py` 
- `.github/workflows/build.yml` 
- `.github/workflows/discord-push.yml` 
- `.github/workflows/release.yml` 
- `.github/workflows/triage-labels.yml` 
- `saves/index.json` 
- `src/AmericasLauncher/AmericasLauncher.csproj` 
- `src/AmericasLauncher/App.xaml` 
- `src/AmericasLauncher/App.xaml.cs` OnStartup, ReportCrash
- `src/AmericasLauncher/Controls/ActionLabelConverter.cs` Convert, ConvertBack
- `src/AmericasLauncher/Controls/AnsiLogBox.cs` IsAtBottom, FindScrollViewer, AppendLines, Url, Problem, Notice, Label, Res, Decorate, Tinted, CreateRun, GetBrush
- `src/AmericasLauncher/Controls/LarpCitySettingsTabs.cs` LarpCitySettingsTabs, For, AddSection, GroupBindings, Render
- `src/AmericasLauncher/Controls/LaunchContentConverter.cs` Convert, ConvertBack
- `src/AmericasLauncher/Controls/PortwatchBrowser.xaml` 
- `src/AmericasLauncher/Controls/PortwatchBrowser.xaml.cs` Choice, ToString, Row, BrowseAsync, Close, GoBack, Exit_Click, Refresh_Click, ReloadAsync, LoadCatalogAsync, Filters_Changed, Runner_Changed, Filter, Results_Changed, ShowDetails, Compatibility, Files_Changed, Review_Click, Install_Click, LeavePreview, RunAsync, Notify, Browser_KeyDown, Cancel_Click, Back_Click, Site_Click, Project_Click, Source_Click, Open
- `src/AmericasLauncher/Controls/RunnerTemplateSelector.cs` SelectTemplate
- `src/AmericasLauncher/Data/runners.json` 
- `src/AmericasLauncher/Data/runtimes.json` 
- `src/AmericasLauncher/KeybindsWindow.xaml` 
- `src/AmericasLauncher/KeybindsWindow.xaml.cs` KeybindRow, Close_Click, Title_MouseLeftButtonDown, Window_KeyDown
- `src/AmericasLauncher/MainWindow.Achievements.cs` AchievementsRunnerName, AchievementsModsFolder, AchievementsInstalledRunners, RefreshAchievementsPanel, AchievementsFetchLatestAsync, AchievementsCheck_Click, AchievementsGitHub_Click, AchievementsDelete_Click, AchievementsAskRunners, AchievementsInstallMenu_Click, AchievementsInstallLatest_Click, AchievementsInstallOld_Click, AchievementsInstallAsync
- `src/AmericasLauncher/MainWindow.AutoSave.cs` AutoSaveItem, AutoSaveSavesFolder, AutoSaveBackupPath, AutoSaveHasBackup, UpdateAutoSaveButtons, AutoSaveListBox_SelectionChanged, BuildAutoSaveDownloadUrl, RefreshAutoSaveListAsync, RebuildAutoSaveList, AutoSaveInstall_Click, PickReSaveTargets, AutoSaveReSave_Click, CopyAutoSaveBackup, ReplaceSavesFolder
- `src/AmericasLauncher/MainWindow.CNF.Achievements.cs` CnfAchievements_Click
- `src/AmericasLauncher/MainWindow.CNF.Community.cs` CommunityPageFor, GetCommunityApiAsync, CommunityFullUrl, AmdZipUrl, CommunityUpdateUrl, CommunityPlatformWarning, CommunityCanUpdate, CommunityDownloadUrl, GimzzyZipUrl, CommunityLinuxUrl, CommunityFetchLatestAsync, CommunityFileName
- `src/AmericasLauncher/MainWindow.CNF.Controls.cs` AddLarpCityControls, AddBinding, BindingRecorder
- `src/AmericasLauncher/MainWindow.CNF.Gimzzy.cs` GimzzyRedirectDataFolder, WriteGimzzyChoice, WithGimzzyResolution, ApplyCnfFirstLaunchName, GimzzyChooseCacheAsync
- `src/AmericasLauncher/MainWindow.CNF.Photos.cs` CnfPhotos_Click
- `src/AmericasLauncher/MainWindow.CNF.Settings.cs` CnfSettings_Expanded, CnfTitleFolder, LoadCnfSettings, AddTitleSettings, ReadCnfRows, CnfWriter, AddHdrSettings, OptionalNumber, AddLarpCityPackageSettings, AddLarpCityInputAndMenu, LabelCnfInput, NameCnfButton, AddChoice, AddField, TryCnfSave, CnfGameRunning, CheckCnfProcesses, WatchCnfGameExit
- `src/AmericasLauncher/MainWindow.CNF.ShaderHeap.cs` AddShaderHeap
- `src/AmericasLauncher/MainWindow.CNF.Storage.cs` CnfRemovalTarget, ForgetCnfInstall, ForgetPlayerFiles
- `src/AmericasLauncher/MainWindow.CNF.cs` CnfReadError, IsNetworkError, CnfFolderFor, CnfDisplayName, CnfDefaultFolderOf, CnfFilesPresentIn, CnfIsNewerTag, CnfLog, UpdateCnfState, GetCnfApiAsync, CnfAssetUrl, CnfFetchLatestAsync, CnfCheck_Click, CnfCardOriginal_Click, CnfCardVodka_Click, SetVodkaOnCnf, CnfCardCommunity_Click, SyncCnfPlatformBox, CnfPlatform_SelectionChanged, CnfCardAmd_Click, CnfCardGimzzy_Click, HomeRunnerChip_Click, UpdateCnfCards, ShowCnfRunner, EnsureCnfShown, CnfCanWorkOn, OpenCnfSection, CnfSelectRunner, CnfGameSettings_Click, CnfSetFolder, CnfCheckFolder_Click, AdoptCnfFolder, CnfCommunityTagFromBuildFileAsync, CnfMoveFolder_Click, CanChangeCnfFolder, ResetCnfFolder, CnfGitHub_Click, CnfInstall_Click, CnfInstallLast_Click, CnfInstallOld_Click, CnfShowBigWarning, CnfInstallAsync, CnfIsKeptFile, CnfErrorFix_Click, CnfPlayS_Click, CnfPlay_Click, CnfSelectedIsX, CnfConsoleS_Click, CnfConsoleX_Click, SetCnfConsole, ApplyCnfConsoleThumb, CnfPlayX_Click, CnfConfigureAsync, CnfConfigureIsPending, SetCnfConfigurePending, CnfRunConfigureAsync, SetCnfPrompt, CnfRunAsync, CnfStop_Click, RefreshCnfPaths, RefreshCnfSavePaths, SetCnfSaveBox, OpenCnfSaves, CnfSaveOpen_Click, CnfCommunitySaveOpen_Click, CnfAmdSaveOpen_Click, CnfGimzzySaveOpen_Click, CnfSaveRefresh_Click, CnfModsOpen_Click, CnfInputBox_KeyDown, CnfSend_Click, SendCnfInput
- `src/AmericasLauncher/MainWindow.CommandLine.cs` ReadCommandLine, CommandLineCnf, PlayFromCommandLine, CommandLineConsoleFor, CommandLineProblem, CommandLineGameEnded
- `src/AmericasLauncher/MainWindow.CoolStart.cs` CanResetStorage, CoolStartTargets, CanResetDirectory, ConfirmCoolStart
- `src/AmericasLauncher/MainWindow.CoverArt.cs` ApplyKeyArt, Solid, AddKeyArt, AddPortrait, Brush, Convert, ConvertBack
- `src/AmericasLauncher/MainWindow.CustomRelease.cs` CustomReleasesAsync, CustomHasReleases, LoadCustomReleasesAsync, ApplyCustomReleaseButton, SyncCustomReleaseButton, CustomRelease_Click, CustomReleaseLatest_Click, CustomReleasePick_Click, InstallCustomReleaseAsync, RefreshReleaseVersionAsync, CheckCustomRunnerAsync
- `src/AmericasLauncher/MainWindow.DarnerTools.cs` NvGetDlss_Click, NvGetFsr_Click, RunDarnerCommand, NvOpenSettingsTxt_Click
- `src/AmericasLauncher/MainWindow.Folders.cs` PickFolder, MoveRunnerExe, VodkaCacheDir, CanChangeVodkaFolder, AddVodkaFolder, ResetVodkaFolder, ConfirmVodkaFolder, SetVodkaFolder, MoveVodkaFolder, MoveFoxHoundFolder
- `src/AmericasLauncher/MainWindow.FoxHound.cs` UpdateFoxHoundState, SetFoxHoundProgress, FoxHoundInstallLast_Click, FoxHoundInstallOld_Click, FoxHoundInstallAsync, FoxHoundCheck_Click, FoxHoundOpen_Click, FoxHoundReleases_Click, FoxGet, FoxSet, FillFoxCombo, LoadFoxSettings, FoxSelect, FoxSave_Click, FoxBrowseExe_Click, FoxBrowseStreamline_Click
- `src/AmericasLauncher/MainWindow.GameFinder.cs` FindGameOnFirstStartAsync, FindGame_Click, FindGameAsync, ChooseGameCopy
- `src/AmericasLauncher/MainWindow.Gamepad.cs` InitControllerNavigation, NavButtons, MoveControllerFocus, ControllerConfirm, ClickControl, ControllerStart, ControllerBack, CycleNavPage, ActiveControllerDialog, MoveDialogFocus, DialogConfirm, DialogBack, CycleDialogTab, SelectAdjacentTab, FocusFirstInDialog, BringFocusedIntoView, ComboOf, OpenComboOf, ShowControllerFocus, GetVisualChild, MeasureOverride, ArrangeOverride, SendKey, ControllerNav_Changed, ApplyControllerNav
- `src/AmericasLauncher/MainWindow.Installs.cs` Spot, RunnerRepositories, CanChangeInstall, Label, Bold, LinkedFolders, RefreshLocationBars, SpotOf, FolderSpot, DarnerSpot, CnfSpot, FillLocationBar, Reveal, Pick, Adopt, UseMiniXsFolder, SetLinkedRunner, HideLinkedActions, ChooseCnfSlot, InstallName, InUse, ShowFindInstalls, DroppedFolder, Window_DragOver, Window_DragLeave, Window_Drop, OfferFolder
- `src/AmericasLauncher/MainWindow.Kerosene.cs` KeroseneTarget, KeroseneTargets, KeroseneRun, ShowKeroseneLog, SafeKeroseneExitCode, KeroseneFinished, RefreshKerosenePanel, KeroseneInstall_Click, KeroseneDelete_Click, KeroseneUpdate_Click, KeroseneLink_RequestNavigate, KeroseneGitHub_Click
- `src/AmericasLauncher/MainWindow.LogExport.cs` ExportLog_Click
- `src/AmericasLauncher/MainWindow.Menyoo.cs` MenyooRunner, MenyooRunners, MenyooQuote, MenyooRun, ShowMenyooLog, SafeExitCode, MenyooFinished, RefreshMenyooPanel, MenyooLink_RequestNavigate, MenyooInstall_Click, MenyooUpdate_Click, MenyooDelete_Click, MenyooCoop_Click, MenyooGitHub_Click
- `src/AmericasLauncher/MainWindow.MfgUnlocker.cs` MfgInstalledRunners, RefreshMfgPanel, MfgFetchLatestAsync, MfgCheck_Click, MfgGitHub_Click, MfgDelete_Click, MfgAskRunners, MfgInstallMenu_Click, MfgInstallLatest_Click, MfgInstallOld_Click, MfgInstallAsync
- `src/AmericasLauncher/MainWindow.MiniXs.cs` RefreshMiniXsPageAsync, MiniXsApplyLaunchUi, ApplyMiniXsConsoleThumb, MiniXsRuntimeReadyAsync, MiniXsRuntimeStatusAsync, MiniXsPlay_Click, MiniXsSeriesS_Click, MiniXsSeriesX_Click, SetMiniXsSeries, MiniXsInstall_Click, MiniXsInstallStable_Click, MiniXsSelectVersion_Click, MiniXsInstallAsync, PickMiniXsRelease, MiniXsCheck_Click, MiniXsRuntime_Click, MoveMiniXsFolder, DownloadMiniXsRuntimeAsync, ShowMiniXsRuntimeDialog
- `src/AmericasLauncher/MainWindow.NvidiaVersions.cs` JsonText, VersionNumbers, Compare, ShowNvidiaOldReleasesAsync
- `src/AmericasLauncher/MainWindow.Performance.cs` FrameTargets, MeasurePerformance_Click
- `src/AmericasLauncher/MainWindow.PlayTime.cs` PlayKey, PlayTimeStart, PlayTimeStop, StopPlayTracking, PlayTimeCount, PlayTimeCheckpoint, SavePlayTime, FormatPlayTime, UpdatePlayTimeViews
- `src/AmericasLauncher/MainWindow.Portwatch.cs` BrowsePortwatch_Click, PortwatchRunners
- `src/AmericasLauncher/MainWindow.ProgressSweep.cs` WireProgressSweep, UpdateProgressSweep
- `src/AmericasLauncher/MainWindow.Radio.cs` RadioTargets, RadioExeDir, RefreshRadioPanel, RadioFetchLatestAsync, RadioCheck_Click, RadioGitHub_Click, RadioMusic_Click, RadioDelete_Click, RadioUninstallAsync, RadioInstallMenu_Click, RadioInstallLatest_Click, RadioInstallOld_Click, RadioInstallAsync, RadioDownloadAndUnpackAsync, RadioLatestForScriptAsync, RadioRun, ShowRadioLog, RadioFinished
- `src/AmericasLauncher/MainWindow.ReVIctory.cs` ReVIctoryLog, UpdateReVIctoryState, GetReVIctoryApiAsync, ReVIctoryAssetUrl, ReVIctoryInstallLast_Click, ReVIctoryInstallOld_Click, ReVIctoryInstallAsync, ReVIctoryCheck_Click, ReVIctoryReleases_Click, ReVIctoryPlay_Click, ReVIctoryStop_Click, ReVIctoryCheckManual_Click, FindReVIctoryReleaseByHashAsync, ReVIctoryDeleteExe_Click, ReVIctoryDeleteAll_Click, ReVIctoryInputBox_KeyDown, ReVIctorySend_Click, SendReVIctoryInput
- `src/AmericasLauncher/MainWindow.ReleaseNotes.cs` ReleaseChange, ReleaseGroup, ReleaseNote, LoadReleaseNotes, ReleaseVersionList_SelectionChanged, ParseReleaseNote, NormaliseArea, CleanHeading, RenderRelease, ReleaseStep, TimelineHeader, ReleaseTag, ReleaseText
- `src/AmericasLauncher/MainWindow.RunProblems.cs` ShowRunProblem, HideRunProblem, RunProblemClose_Click
- `src/AmericasLauncher/MainWindow.RunnerList.cs` LaunchDetailPanel_SizeChanged, SameId, MigrateAddedCustomRunners, LaunchRunnerCandidates, RebuildLaunchList, OnRunnerSelectionChangedAsync, CustomBlock, UpdateCustomRunnerBlocks, AddCustomRunner_Click, RemoveCustomRunner, IsMiniXs, IsFoxHound, IsReVIctory, PageRunners, RunnerInstalled, PageRunnerInstalled, PageRunnerBusy, PageRunnerRunning, SyncPageRunnerStates, UpdatePageRunnerUi, ApplyPageRunnerUi, PageRunnerPrimary, PageRunnerInstall, OpenPageRunnerSettings, FallbackText, Convert, ConvertBack, NvidiaGameSettings_Click, FoxHoundSettings_Click, ShowSettingsDialog, SetPagePill, VodkaCheck_Click, SyncActionDock, PageRunnerCheck_Click, PageRunnerReleases_Click, NvidiaReleases_Click, PlacePageConsoles, PageRunnerOpen_Click, ToggleFavorite_Click, PopStar
- `src/AmericasLauncher/MainWindow.Runtime.cs` RuntimeRunner, RuntimeRunners, RefreshRuntimePageAsync, RuntimeRow, InstallRuntimeComponentAsync, FileName, TryRuntimeSet, PresenceResult, Present, LogRuntimeError, RuntimeVodkaProfile, RuntimeSummary, SetRuntimeDot
- `src/AmericasLauncher/MainWindow.SaveBackup.cs` BackupSource, ScannedSource, SaveBackupSources, CustomFolderLabel, ResolveSavesFolder, HasSaveContainers, ScanSourcesAsync, PickBestSave, BackupSourceCoreAsync, DescribeSave, CopyFolderShared, AutoSaveBackupAsync, SetSaveBackupStatus, RunSaveBackupActionAsync, StartSaveBackupTimers, RestartSaveBackupTimer, SaveBackupTimer_Tick, ScheduleSaveBackupSoon, SaveBackupAfterGame, RefreshSaveBackupPageIfShownAsync, SaveBackupRefresh_Click, RefreshSaveBackupPageAsync, Card, CardTitle, Pill, RowButton, Divider, AutoBackupCard, Labeled, SourcesCard, SourceRow, BackupsCard, SlotNumber, EmptySlotRow, BackupRow, FormatBytes, AddSaveBackupFolderAsync, DeleteBackupAsync, RestoreBackupAsync, PickRestoreTarget
- `src/AmericasLauncher/MainWindow.SaveMods.cs` VictoryHome, VictoryBasedHome, FindSavesFolderIn, HasFiles, DarnerDataHome, FindSavesFolder, FileListText, OpenFolder, RefreshSavePage, SaveRefresh_Click, SaveOpen_Click, RefreshModsPage, SetModsBox, RefreshCnfModsBoxes, CnfModsRefresh_Click, CnfModsClear_Click, ModsCommunityOpen_Click, ModsCommunityRefresh_Click, ModsCommunityClear_Click, ModsAmdOpen_Click, ModsAmdRefresh_Click, ModsAmdClear_Click, ModsGimzzyOpen_Click, ModsGimzzyRefresh_Click, ModsGimzzyClear_Click, ModsRefresh_Click, ModsClear_Click, ModsVodkaOpen_Click, ModsVodkaClear_Click, ModsVicClear_Click, CanClearMods, DedicatedModsFolder, ConfirmClearMods, ClearModsFolder, ModsOpen_Click, VodkaOption, VodkaOptionPath, VodkaDataHome, RefreshVodkaSavePage, SaveVodkaRefresh_Click, SaveVodkaOpen_Click, RefreshVictorySavePage, SaveVicRefresh_Click, SaveVicOpen_Click, RefreshVictoryModsPage, ModsVicRefresh_Click, ModsVicOpen_Click
- `src/AmericasLauncher/MainWindow.SaveTransfer.cs` LocalSavePath, AutoSaveExportImport_Click, IsLocalSave, ConfirmLocalSaveRemoval, AutoSaveDelete_Click, AutoSaveExport_Click, AutoSaveImport_Click, WriteSaveZip
- `src/AmericasLauncher/MainWindow.SettingsJump.cs` SettingsJump_Click, SettingsScroller_ScrollChanged
- `src/AmericasLauncher/MainWindow.Setup.cs` ApplyCustomRunnerNames, RenameRunner_Click, SetCustomRunnerName, AskText, Themed, Txt, NewDialog, DialogLayout, QuickCnfRunner, QuickCnfId, QuickCnfName, UpdateGameSetupIndicators, LoadGameSplash, LoadCoverArt, ReadCoverArt, UpdateBannerArt, PinBannerArt, UpdateQuickPlayImage, UpdateOneClickState, OneClickGear_Click, OneClickDelete_Click, OneClickChange_Click, OneClickNewSetup_Click, PickCnfQuickRunner, StartCnfQuickSetup, ConfigureQuickSetupCnf, EndQuickSetupCnf, FailQuickSetupCnf, QuickSetupCnfConfiguring, FinishQuickSetupCnf, ShowRunnerSettingsPopup, PrepareCustomBlockForPopup, ConfirmRemoveRunner, SaveRunnerSettings, OneClickCheck_Click, OneClickBusy, ShowLaunchRunner, OneClickBuild_Click, OneClickPlay_Click, OneClickChangeConsole_Click, OneClickPlayS_Click, OneClickPlayX_Click, PlayOneClickCnf, QuickPlayImage_SizeChanged, ApplyQuickPlayCrop
- `src/AmericasLauncher/MainWindow.Sidebar.cs` SidebarToggle_Click, LaunchGroupToggle_Click, ApplyLaunchGroupState, AnimateLaunchSubItems, StartSidebarGlow, AddGlow, EdgeX, Wander, Animate, ApplySidebarState, SetSidebarLabels, SidebarNavItems, SetNavItemCollapsed
- `src/AmericasLauncher/MainWindow.Storage.cs` StorageIdle, ConfirmRemoval, OverlapsDarnerFiles, ProtectedStoragePath, AtOrUnder, ProtectedCachePath, SharedRunnerPath, CanRemoveDirectory, KeepPlayerFiles, CanDeleteRunnerExe, ConfirmRunnerRemoval, RemoveStorageFolderAsync, DeleteCacheAsync
- `src/AmericasLauncher/MainWindow.UpscaleInfo.cs` NvidiaPreload_Click, UpdateUpscaleInfo, UpscaleSize, DlssFactor, DlssLabel
- `src/AmericasLauncher/MainWindow.Vodka.cs` VodkaRuntime, IsVodka, ApplyActionButtons, ApplyVodkaSourceButtons, VodkaBuildPending, VodkaSource_Click, VodkaSourceVersion_Click, PickVodkaVersion, RunVodkaSourceAsync, ResolutionFor, VodkaResolution_Changed, VodkaConsole_Click, UpdateRuntimeButtonColor, Runtime_Click, VodkaOutputDir, VodkaProfileExe, ConfirmVodkaProfile, VodkaProfileResult, ApplyVodkaProfileAsync, ShowVodkaRuntimeDialog, EnsureVodkaD3D12Async, DownloadVodkaRuntimesAsync, RunVodkaRuntimeDownloadAsync
- `src/AmericasLauncher/MainWindow.WorldSmith.cs` WorldSmithRunnerName, WorldSmithModsFolder, WorldSmithInstalledRunners, RefreshWorldSmithPanel, WorldSmithFetchLatestAsync, WorldSmithCheck_Click, WorldSmithGitHub_Click, WorldSmithDelete_Click, WorldSmithAskRunners, WorldSmithInstallMenu_Click, WorldSmithInstallLatest_Click, WorldSmithInstallOld_Click, WorldSmithInstallAsync
- `src/AmericasLauncher/MainWindow.xaml` 
- `src/AmericasLauncher/MainWindow.xaml.cs` UpdateWindowCaption, StartMaximized_Changed, Minimize_Click, Maximize_Click, Close_Click, Log, EnsureLogTimer, FlushLog, SetStatus, GamePathProblem, GamePath_Changed, UpdateMissingPathsBanner, ShowGameSettings, RequireGamePaths, IsCustomId, CustomUrl, SetCustomUrl, CustomRunnerUrlSave_Click, SaveCustomUrl, CustomRunnerInUse, UpdateCustomDirBoxes, GetFolderDialogInitialDirectory, BrowseCustomRunnersDir_Click, ResetCustomRunnersDir_Click, BrowseCustomCacheDir_Click, ResetCustomCacheDir_Click, DeleteKeepingSavesAndMods, CoolStart_Click, ConsoleModeFor, UpdateTitleSection, UiCredit_Click, SetUpdateIndicator, IsNvidiaProfile, CreateHttp, UpdateNvidiaState, NvidiaLog, GetNvidiaApiAsync, DarnerAssetUrl, NvidiaInstall_Click, NvidiaGear_Click, NvidiaDeleteExe_Click, NvidiaDeleteAll_Click, NvidiaInstallLast_Click, NvidiaInstallOld_Click, IsRunnerDestination, NvidiaInstallAsync, NvidiaChangeFolder_Click, NvidiaCheckManual_Click, FindNvidiaReleaseByHashAsync, NvidiaCheck_Click, NvidiaFramegen_Click, NvidiaStop_Click, NvidiaInputBox_KeyDown, NvidiaInputSend_Click, SendNvidiaInput, NvSettingsPath, NvSettingsStamp, NvWatchSettingsFile, NvReadSettings, NvSelectedTag, NvSelectTag, NvSizeForMode, LoadNvidiaSettings, NvSettingsExpander_Expanded, NvKeybinds_Click, BuildNvOtherSettings, NvIsSwitch, BuildNvOtherRow, LoadNvOther, NvUpdatePictureRows, NvSetting_Changed, NvDlss_Changed, NvXInput_Changed, NvSRes_Changed, NvConsole_Changed, NvSaveSettings_Click, NvWriteSettings, Nav_Checked, LoadLaunchOptionsEditor, ShowLaunchOptions, OpenRunnerSettings_Click, RunnerGear_Click, OpenRunnerSettings, LaunchOptionsRunner_SelectionChanged, AddEnvRow, ClearEnvRows, UpdateEnvRowsEmptyText, EnvRow_PropertyChanged, LaunchOptionsArgs_TextChanged, AddEnvRow_Click, RemoveEnvRow_Click, RemoveAllEnvRows_Click, PasteEnvList_Click, CopyEnvList_Click, ScheduleLaunchOptionsSave, FlushLaunchOptionsSave, SaveLaunchOptions, DescribeLaunchOptions, SetLaunchOptionsStatus, RunnerStorageItem, RefreshStorage_Click, RefreshStorageAsync, StorageItemFor, CnfStorageItem, RefreshCacheRowAsync, DeleteCnfCache_Click, DeleteCnfOriginalCache_Click, DeleteCnfAmdCache_Click, DeleteCnfCacheAsync, DeleteDarnerCache_Click, DeleteVodkaCache_Click, DeletePipelineCache_Click, DeleteRunner_Click, DeleteCnfFolderAsync, GithubPageButton_Click, Hyperlink_RequestNavigate, PortRefresh_Click, LoadPortStatusAsync, PortReport_Click, PortRepo_Click, OpenSite, RememberLauncherCheck, CheckLauncherUpdate_Click, OpenRelease_Click, CanInstall, EndLauncherUpdate, WaitUntilLauncherIdleAsync, AutoCheckUpdateAsync, DownloadGameNav_Click, Quit_Click, Coffee_Click, Discord_Click, Discussions_Click, UiScale_Changed, ApplyUiScale, ClampWindowToScreen, Language_Changed, LimitStartupChecks_Changed, AutoUpdate_Changed, ConfigSaveFailed, ShowConfigSaveProblem, DiscordRpc_Changed, DiscordRpcShowBuild_Changed, ReviewBeforeBuild_Changed, ShowPreLaunchTips_Changed, ApplyShowPreLaunchTips, ApplyReviewBeforeBuild, RunnerLink, BuildRunnerLinks, RunnersExpander_Expanded, OpenRunnerGithub_Click, SyncCardInstallState, CanCheckRunnerUpdatesAsync, RefreshVersionAsync, BuiltVersion, IsMissingCustomUrl, SetBusy, SyncGitCheckButton, SetLaunchUi, ApplyRunnerButtons, LaunchButtonEnabled, EndLaunch, DiscordBuildName, RepoNameFromUrl, StopGame, CheckAllRunnersHealthAsync, UpdateRunnerLegendAndButtons, ApplyRunnerLegendAndButtons, BrowseFolder_Click, BrowseExe_Click, UseGameExecutable, SaveGamePaths, UpdateSource_Click, Install_Click, ConfirmBeforeLaunch, Launch_Click, SetLogInputSender, LogInputBox_KeyDown, LogInputSend_Click, SendCurrentLogInput, RunnerGithub_Click
- `src/AmericasLauncher/Models/AppConfig.cs` LauncherCheck, CanReuse
- `src/AmericasLauncher/Models/CnfSettings.cs` CnfSetting
- `src/AmericasLauncher/Models/EnvVarRow.cs` OnPropertyChanged
- `src/AmericasLauncher/Models/LarpCityBindings.cs` LarpCityBinding, ClassicFor, HasUpdatedFlightBindings, Stored, MatchesClassic, Value, Save, Token, Code, SupportsAlternatives, AddAlternative, Validate, Equivalent
- `src/AmericasLauncher/Models/LarpCityHdr.cs` LarpCityHdr, Environment
- `src/AmericasLauncher/Models/LarpCitySettings.cs` SelectLaunchConsole, Choice, DisplayValue, IsControlSwitch, HasBindingExample, ControlSwitchValue
- `src/AmericasLauncher/Models/LarpCityShaderHeap.cs` LarpCityShaderHeap, Parse
- `src/AmericasLauncher/Models/NvOtherSettings.cs` NvOtherSetting
- `src/AmericasLauncher/Models/RunnerLaunchOptions.cs` 
- `src/AmericasLauncher/Models/RunnerProfile.cs` PresetFor, ToString
- `src/AmericasLauncher/Services/AgilityService.cs` BuildEnvironmentAsync, EnsureRuntimeAsync, EnsurePinnedRuntimeAsync, CheckDirectory, Present, TryDelete, OpenVerifiedAsync, HashMatchesAsync, OpenPackageAsync, SourceDefinesExports, ExportedSdkVersion, EnsureRunnerRuntimeAsync, CopyRuntimeFolder, HasExports
- `src/AmericasLauncher/Services/AgilityVersion.cs` Read
- `src/AmericasLauncher/Services/BogdyBuild.cs` OutputDirectory, RelativeExe, PlayArguments
- `src/AmericasLauncher/Services/CnfIni.cs` Row, Entry, Rows, Definition, Save, Update, ReplaceFlatValues, SetValue
- `src/AmericasLauncher/Services/ConfigService.cs` Load, TryRead, Save, SaveOrThrow, LoadProfiles, LoadRunnerList, ParseRunners, TryReadText, TryWrite, ReadEmbeddedRunners
- `src/AmericasLauncher/Services/DarnerFolders.cs` DarnerFolders, Read, ReadChoices
- `src/AmericasLauncher/Services/DependencyService.cs` RefreshPath, IsInstalledAsync, IsCommandAvailableAsync, VswhereAsync, HasVcToolsAsync, AddVcWorkloadAsync, ModifyVsAsync, WindowsKitsRoot, HasWindowsSdk, EnsureWindowsSdkAsync, FindVodkaToolsetAsync, FindVcvars64Async, FindMsvcEnvironment, EnsureAsync, InstallRustupDirectAsync, Filter
- `src/AmericasLauncher/Services/DiscordRpcService.cs` SetEnabled, SetShowBuild, SetBuild, ClearBuild, Shutdown, StartLocked, ApplyPresenceLocked, StopLocked
- `src/AmericasLauncher/Services/DxcService.cs` FindCompatibleAsync, Candidates, FirstCompatibleAsync, SupportsHlsl2021Async, Apply
- `src/AmericasLauncher/Services/FolderSwap.cs` Replace
- `src/AmericasLauncher/Services/FolderTransfer.cs` LeftoverException, Entry, FileId, CheckPath, ReadTree, Measure, CheckTarget, Move, CopyThenRemove, Identity, DeleteReadOnlyOriginal
- `src/AmericasLauncher/Services/FoxHoundPackage.cs` RequireRealFolder, Install
- `src/AmericasLauncher/Services/FrameCapture.cs` Target, ToString, Find, IsCurrent, Command, RunAsync
- `src/AmericasLauncher/Services/FrameReport.cs` FrameReport, ReadFile, Read, Summarize, Export
- `src/AmericasLauncher/Services/GameFinder.cs` ExeIn, IsGame, Search
- `src/AmericasLauncher/Services/GamePaths.cs` GameExeExists, Is32BitProgram, InsideGameFolder, Problem
- `src/AmericasLauncher/Services/GamepadService.cs` Start, PollEvery, Dispose, OnTick, FireIfDue, ResetInput, TryReadPad, Update, Reset, XInputGetState
- `src/AmericasLauncher/Services/GitHubRateLimit.cs` GitHubRateLimitException, SendAsync, Answer, IsRateLimited, ResetNote
- `src/AmericasLauncher/Services/GitHubReleasePages.cs` Sender, FeedEntry, Asset, ApiRequest, ParseApiRequest, TagFromReleaseUrl, FeedEntries, Assets, IsPreRelease, WriteRelease, Json, Page, IsRedirect, TextAsync, AssetsAsync, SizeAsync
- `src/AmericasLauncher/Services/GitHubReleases.cs` Asset, Release, ListAsync, Latest, PickAsset, Text
- `src/AmericasLauncher/Services/GitInstallation.cs` IsGit, FindAsync, Find, InstallRoots
- `src/AmericasLauncher/Services/InstallFinder.cs` FoundInstall, Identify, Find, RootOf, Search, DefaultRoots, Walk, Children, CnfVariant, Describe, Matches, ReadText
- `src/AmericasLauncher/Services/KeroseneService.cs` CreateClient, Release, FetchLatestAsync, PrepareAsync, InstalledEntries, ExpectedHash, FindInstallerFolder, Sanitize
- `src/AmericasLauncher/Services/LarpAchievements.cs` Entry, Title, Library, Read, SafeDirectory, ReadTitle
- `src/AmericasLauncher/Services/LarpCityBuild.cs` InstalledPlatform, CanUpdate
- `src/AmericasLauncher/Services/LarpCityDisplay.cs` LarpCityDisplay, Connected, Select, PlaceWindow, LarpCityMonitorSelection
- `src/AmericasLauncher/Services/LarpPhotos.cs` IsSlot, CheckFolder, List, Preview, ExportPng
- `src/AmericasLauncher/Services/LaunchOptionsService.cs` FilePlaceholderRegex, IsValidName, CheckValue, ParseEnv, ComposeArgs, ResolveEnv, ExpandValue, Apply, Shorten
- `src/AmericasLauncher/Services/LaunchOptionsStore.cs` TakeNotice, Get, Set, Load, Save, Read, SetAside, AsText
- `src/AmericasLauncher/Services/LaunchService.cs` ApplyVodkaResolution, Launch, FollowGameAsync, TailAsync, UseLocalVodkaShaders, FormatArgs
- `src/AmericasLauncher/Services/LauncherUpdateService.cs` LauncherUpdateResult, GetCurrentVersion, TryDelete, CreateClient, CheckForUpdateAsync, CheckViaReleasePageAsync, HeadRequest, NoRelease, Compare, RateLimitResetNote, FindZipAsset, Str, Norm, LogProblem, DownloadAndApplyUpdateAsync, FindAppRoot, Apply, FinishUpdate
- `src/AmericasLauncher/Services/LocalSaveArchive.cs` LocalSaveArchive, CheckLibrary, Inspect, CheckedPath, CheckHandle, CopyToAsync, Delete
- `src/AmericasLauncher/Services/Localizer.Ar.cs` 
- `src/AmericasLauncher/Services/Localizer.Ca.cs` 
- `src/AmericasLauncher/Services/Localizer.De.cs` 
- `src/AmericasLauncher/Services/Localizer.Es.cs` 
- `src/AmericasLauncher/Services/Localizer.Fa.cs` 
- `src/AmericasLauncher/Services/Localizer.Fr.cs` 
- `src/AmericasLauncher/Services/Localizer.Gl.cs` 
- `src/AmericasLauncher/Services/Localizer.It.cs` 
- `src/AmericasLauncher/Services/Localizer.Nl.cs` 
- `src/AmericasLauncher/Services/Localizer.Pl.cs` 
- `src/AmericasLauncher/Services/Localizer.Pt.cs` 
- `src/AmericasLauncher/Services/Localizer.Ro.cs` 
- `src/AmericasLauncher/Services/Localizer.Ru.cs` 
- `src/AmericasLauncher/Services/Localizer.Th.cs` 
- `src/AmericasLauncher/Services/Localizer.Tr.cs` 
- `src/AmericasLauncher/Services/Localizer.Uk.cs` 
- `src/AmericasLauncher/Services/Localizer.Zh.cs` 
- `src/AmericasLauncher/Services/Localizer.ZhHant.cs` 
- `src/AmericasLauncher/Services/Localizer.cs` Load, Add, T, Translate, MatchCase, SetLanguage, OnTick, OnActivated, AnyWindowShown, ApplyAll, Apply, Walk, Handle, FromTemplate, RefreshSelectionBox, ToEnglish, Next, Show
- `src/AmericasLauncher/Services/LogExport.cs` OtherProfiles, UrlUserInfo, UrlQuery, Preview, Save
- `src/AmericasLauncher/Services/MenyooService.cs` CreateClient, Release, FetchLatestAsync, PrepareAsync, FindFile
- `src/AmericasLauncher/Services/MiniXsService.cs` Release, LoadState, SaveState, GetReleasesAsync, InstallAsync, FindUpdate, LatestStable, CompareVersions, ComparePreReleaseId, PlayArguments, NvProfile
- `src/AmericasLauncher/Services/ModPackage.cs` ScratchFile, DownloadAsync, CheckDll, Target, Delete, Install
- `src/AmericasLauncher/Services/ModsFolder.cs` IsDedicated
- `src/AmericasLauncher/Services/MsvcEnvironment.cs` MsvcEnvironment, Versions, HasTools, Find, AppendSetup
- `src/AmericasLauncher/Services/PersianMessageBox.cs` Show
- `src/AmericasLauncher/Services/PlayRun.cs` PlayRun, Count
- `src/AmericasLauncher/Services/PortStatusService.cs` RaceEntry, PortStatusReport, CreateClient, Ranked, FetchAsync, ToEntry, ReachedLabel, Num, Int, Str
- `src/AmericasLauncher/Services/PortwatchCatalog.cs` ModReport, PortwatchMod, Matches, PortwatchCatalog, Parse, HasMods, Field, Flag, ArrayField, Text, Number
- `src/AmericasLauncher/Services/PortwatchClient.cs` PortwatchAsset, ToString, FetchAsync, CatalogFeedAsync, JsonAsync, GetAsync, ReleasesAsync, ValidDigest, SafeSegment, SupportedName, DownloadAsync, AssetResponseAsync, CopyAsync
- `src/AmericasLauncher/Services/PortwatchPackage.cs` PortwatchRunner, Destination, Manual, Part, Dispose, Prepare, Area, IsCode, ValidatePath, Add, CheckFree, CheckLinks, Install
- `src/AmericasLauncher/Services/ProcessRunner.cs` NoGitPrompts, EmptyGitConfigFile, IsGitNetworkSetting, CleanPath, CleanPathValue, QuotedPathEntries, RunAsync, RunAndCaptureAsync, RunInteractiveAsync, PumpAsync
- `src/AmericasLauncher/Services/ReleaseDownload.cs` DownloadAsync, UnpackInto, KeepFromOld
- `src/AmericasLauncher/Services/RunProblems.cs` RunProblem, RunDiagnosis, Watch, Finish, DeviceLost, FromExitCode, Assertion
- `src/AmericasLauncher/Services/RunnerCleanup.cs` RemoveBuild, RemoveFiles, Keep
- `src/AmericasLauncher/Services/RunnerExecutable.cs` InstallAsync, CheckExecutable, TryDelete
- `src/AmericasLauncher/Services/RunnerPackage.cs` RecoveryException, RequireRealFolder, EntryName, FindRoot, Extract, Install, Apply
- `src/AmericasLauncher/Services/RunnerService.cs` SourceDir, LinkedExe, RunDir, RefuseLinked, ExePath, SourceExePath, ExeMarkerPath, DetectBuiltExe, GetDirectorySize, FormatBytes, DeleteDirectorySafe, IsInstalled, ReleaseDir, ReleaseState, ReadRelease, WriteRelease, UsesRelease, InstallReleaseAsync, FindReleaseExe, IsHelperExe, CheckReleaseAsync, KillRunnerProcesses, FindRunnerProcesses, GetInstalledVersionAsync, CheckForUpdateAsync, CheckHealthAsync, CheckVodkaAsync, UpdateVodkaSourceAsync, IsChannelRunner, IsRepositoryGoneLine, HasSource, CustomSourceProblemAsync, SameRepository, CanUpdateSource, SwitchSourceRevisionAsync, CloneSourceAsync, GetSourceVersionAsync, UpdateSourceAsync, InstallOrUpdateAsync, BuildAsync, UseSourceBuild, GetHeadAsync, FindVcvars64
- `src/AmericasLauncher/Services/RuntimeCheck.cs` RuntimeFile, RuntimeSet, ComponentResult, RuntimeResult, Manifest, VerifyAsync, MatchesAsync
- `src/AmericasLauncher/Services/SaveBackupStore.cs` Result, PathOf, List, Create, SetLocked, Delete, WriteZip, AdoptOrphans, Load, Write, TryDelete, TryMove
- `src/AmericasLauncher/Services/SaveScanner.cs` SaveSlot, SaveSummary, Fingerprint, Scan, ScanZip, ReadHeader, Quick, ContentHash, ZipContentHash, FormatProgress, Summarize, TryVersion, ContainerName
- `src/AmericasLauncher/Services/TerminalText.cs` Style, Segment, ControlSequence, StripControlSequences, Segments, ApplyStyle, ParseParameter, ReadExtendedColor, IndexedColor
- `src/AmericasLauncher/Services/ThemeBrushes.cs` Get
- `src/AmericasLauncher/Services/ThemedMessageBox.cs` Show
- `src/AmericasLauncher/Services/TooltipTemplateSelector.cs` SelectTemplate
- `src/AmericasLauncher/Services/VerifiedZip.cs` Extract, CopyChecked
- `src/AmericasLauncher/Services/VodkaSource.cs` ReleaseTag, CreateClient, RepoPath, LatestReleaseTagAsync, ReleaseTagsAsync, State, ReadState, WriteState, MarkBuilt
- `src/AmericasLauncher/Services/VodkaToolset.cs` VodkaToolset, Find
- `src/AmericasLauncher/Themes/ModernTheme.xaml` 
- `tests/AgilityVersion/AgilityVersion.csproj` 
- `tests/AgilityVersion/Program.cs` 
- `tests/BogdyBuild/BogdyBuild.csproj` 
- `tests/BogdyBuild/Program.cs` 
- `tests/CnfSettings/CnfSettings.csproj` 
- `tests/CnfSettings/Program.cs` 
- `tests/CustomOrigin/CustomOrigin.csproj` 
- `tests/CustomOrigin/Program.cs` 
- `tests/DarnerFolders/DarnerFolders.csproj` 
- `tests/DarnerFolders/Program.cs` 
- `tests/FolderSwap/FolderSwap.csproj` 
- `tests/FolderSwap/Program.cs` 
- `tests/FolderTransfer/FolderTransfer.csproj` 
- `tests/FolderTransfer/Program.cs` 
- `tests/FoxHoundPackage/FoxHoundPackage.csproj` 
- `tests/FoxHoundPackage/Program.cs` 
- `tests/FrameReport/FrameReport.csproj` 
- `tests/FrameReport/Program.cs` 
- `tests/GameFinder/GameFinder.csproj` 
- `tests/GameFinder/Program.cs` 
- `tests/GamePaths/GamePaths.csproj` 
- `tests/GamePaths/Program.cs` 
- `tests/GitHubReleases/GitHubReleases.csproj` 
- `tests/GitHubReleases/Program.cs` SendAsync
- `tests/GitInstallation/GitInstallation.csproj` 
- `tests/GitInstallation/Program.cs` 
- `tests/InstallFinder/InstallFinder.csproj` 
- `tests/InstallFinder/Program.cs` 
- `tests/LarpAchievements/LarpAchievements.csproj` 
- `tests/LarpAchievements/Program.cs` 
- `tests/LarpCityBuild/LarpCityBuild.csproj` 
- `tests/LarpCityBuild/Program.cs` 
- `tests/LarpPhotos/LarpPhotos.csproj` 
- `tests/LarpPhotos/Program.cs` 
- `tests/LogExport/LogExport.csproj` 
- `tests/LogExport/Program.cs` 
- `tests/MsvcEnvironment/MsvcEnvironment.csproj` 
- `tests/MsvcEnvironment/Program.cs` 
- `tests/PlayTime/PlayTime.csproj` 
- `tests/PlayTime/Program.cs` 
- `tests/PortwatchMods/PortwatchMods.csproj` 
- `tests/PortwatchMods/Program.cs` SendAsync
- `tests/ProcessRunner/ProcessRunner.csproj` 
- `tests/ProcessRunner/Program.cs` 
- `tests/ReleaseDownload/Program.cs` 
- `tests/ReleaseDownload/ReleaseDownload.csproj` 
- `tests/RunProblems/Program.cs` 
- `tests/RunProblems/RunProblems.csproj` 
- `tests/RunnerCheckout/Program.cs` 
- `tests/RunnerCheckout/RunnerCheckout.csproj` 
- `tests/RunnerCleanup/Program.cs` 
- `tests/RunnerCleanup/RunnerCleanup.csproj` 
- `tests/RunnerExecutable/Program.cs` SendAsync
- `tests/RunnerExecutable/RunnerExecutable.csproj` 
- `tests/RunnerList/Program.cs` 
- `tests/RunnerList/RunnerList.csproj` 
- `tests/RunnerPackage/Program.cs` 
- `tests/RunnerPackage/RunnerPackage.csproj` 
- `tests/SaveBackup/Program.cs` 
- `tests/SaveBackup/SaveBackup.csproj` 
- `tests/VerifiedZip/Program.cs` 
- `tests/VerifiedZip/VerifiedZip.csproj` 
- `tests/check_arabic_localization.py` 
- `tests/check_persian_localization.py` 
- `tests/check_ukrainian_localization.py` 

## Verification and remaining parity gaps

The table at the top is the initial plan. The following reflects the private 0.1.0 implementation after the audit.

- Built upstream with Windows targeting enabled and built the new 13-project solution and self-contained x64 package on Linux. No Windows UI session or genuine game installation was available. Startup, appearance at the requested DPI matrix, controller input, native mod loading, game launch, HDR and real benchmark capture still require Windows verification.
- Exercised LarpCity v1.3.1 NVIDIA FULL and matching UPDATE against the real public assets in temporary storage. Confirmed build identity and retention of controls.ini. No game or downloaded binary was executed. Other platforms have fixture coverage only. Catalog discovery uses the first release page. External installations cannot be updated in place. There is one active runner, no managed relocation or hard uninstall. Staged overlays roll back handled errors, not arbitrary power loss. FULL overlays can retain obsolete files.
- CnfSettings, GameFinder, LarpCityBuild, RunnerPackage, SaveBackup, VerifiedZip, PortwatchMods, FrameReport, LarpAchievements, Library and LogExport have automated checks. The photo test builds only on Linux. Managed file tests use synthetic save headers and PE fixtures. No matching GeroMod6 release was published during setup. These checks do not establish native compatibility. GeroMod6 setup requires independent verification of the full bundle, including the dependency. Existing conflicting files and modified plugin contents block replacement. No generic dependency downloader, advanced mod filtering or arbitrary installer support. Named profiles store activation states. Offline recovery of incomplete transactions and automatic profile version rollback remain open.
- FrameCapture and FrameReport are wired to Tools, including user-selected PresentMon, CSV comparison, graphs and JSON. RuntimeCheck uses upstream reference hashes and is not a version-specific repair service. GameFinder, photo preview/export, achievements and log review are connected. Storage covers disk space and folder access. Advanced cache management, radio, controller navigation, rich presence and driver shader heap editing remain outstanding.
- First run is a single setup page. Classic changes density and banner sizing. Hungarian navigation and common actions are included, but some hints, settings, errors and system labels remain English. There is no claim of full visual or localization parity. Hardware reporting is partial. Settings use file-oriented tabs, live annotated definitions, fallback catalogs, a subset of presets, and generic raw editors. Not every upstream specialty setting or control category has a dedicated editor. Visual keyboard coverage is partial. Profile selection writes immediately. Active session times count runner lifetime.
- Downloads are serialized with in-memory history and network cancellation. No persistent queue or byte-range resume. Backup retention is fixed. Automatic backup during a game may encounter locked files. Local updates are digest-pinned and side by side only. No signing, automatic distribution service, shortcut migration or unattended recovery. VODKA and Multiplayer are intentionally unavailable. No Port Status page, public accounts or fabricated metrics.

## 0.1.1 interface review

Reviewed AmericasLauncher v3.2.0 at 32cc91f372d90f0cdcfc77c76c955bc35cfb0d30, particularly LarpCitySettingsTabs, release notes, Portwatch and localization. The existing runner parsers remain in place. The new grouping uses the F10 keys across files. The release-note view renders a restricted Markdown subset with native WPF elements, no HTML rendering or remote images, and HTTPS links only. The three editable language packs cover launcher navigation, the local settings catalog and key action labels. External data and technical errors can retain their original wording.

The Windows UI check renders isolated test data with no game or mod execution. It does not validate game behavior, arbitrary native code, drivers or all DPI combinations.

## 0.1.3 Discord Rich Presence

Reviewed [Ignition](https://github.com/zro-zro-zro-zro/Ignition/blob/main/DiscordPresence.cs), [LeonidaCord](https://github.com/itzdaimy/LeonidaCord/blob/main/documentation/how-it-works.md) and [VI-AIO](https://github.com/elaaabozak/VI-AIO/blob/main/src/launcher/launcher.cpp). Version 0.1.3 introduced a local Discord desktop IPC client with a configurable public application ID. No third-party IDs or SDKs are bundled. Process lifetime comes from the existing managed LarpCity launch. There is no game memory access, gameplay plugin or Discord account login.

The Library suite uses an isolated pipe name and a simulated Discord client to exercise the protocol. Live profile visibility depends on the desktop Discord app and its activity sharing settings.

## 0.1.4 Built-in Discord identity

The IPC handshake always uses the MelonLauncher application ID. The public verification key is embedded for reference. It is intended for signed HTTP interactions and is never sent over desktop IPC. Only the sharing preference is stored in the profile. The release workflow produces a single self-contained Windows x64 ZIP and its checksum.
