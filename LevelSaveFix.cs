using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Xml;
using System.Reflection;
using UnityEngine.SceneManagement;
using BepInEx.Logging;
using GameEvent;
using UnityEngine.UI;
using System.Collections.Generic;
using Steamworks;
using System.Linq;
using GameSparks.Core;
using System.Linq.Expressions;
using Moserware.Numerics;

[assembly: AssemblyVersion("1.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]

namespace BetterSave
{
    [BepInPlugin("com.Milena.BetterSave", "BetterSave", "1.0.0")]
    public class BetterSaveMod : BaseUnityPlugin
    {
        public static ManualLogSource Log;
        public static ConfigEntry<bool> Mode;
        public static ConfigEntry<bool> LegacyMode;
        public static ConfigEntry<bool> BlockBugFix;
        public static ConfigEntry<bool> AutoSave;
        public static ConfigEntry<bool> FreePlayAutoSave;
        public static ConfigEntry<bool> FastAutoSave;
        public static ConfigEntry<DateFormats> DateFormat;
        public static ConfigEntry<bool> LateSave;
        public static ConfigEntry<int> FreeplaySaveIn;
        public static ConfigEntry<bool> RoundNameFormat;
        public static ConfigEntry<bool> FreeplayNotification;
        public static ConfigEntry<ImgurQuality> ImageQuality;
        public static ConfigEntry<KeyCode> FakeImgur;
        public static ConfigEntry<string> FakeImgurPath;
        public static ConfigEntry<int> Compression;
        public static ConfigEntry<bool> Warning;
        public static ConfigEntry<KeyCode> ctrlS;
        public static ConfigEntry<BttemptsDispla> AttemptsDisplay;
        public static ConfigEntry<Playtime> PlaytimeDisplay;
        public static ConfigEntry<bool> FreeplayOverwrite;
        public static ConfigEntry<bool> FastSave;
        public static ConfigEntry<Websites> imgurMode;
        public static ConfigEntry<int> RecentCodeLimit;
        public static ConfigEntry<bool> RemoveModsLine;
        public static ConfigEntry<bool> Verbose;
        public static ConfigEntry<bool> Tooltip;
        public enum DateFormats
        {
            YYYYMMDD,
            MMDDYYYY,
            DDMMYYYY
        }
        public enum ImgurQuality
        {
            Very_Low,
            Low_Game_Default,
            Medium,
            High,
            Ultra

        }
        public enum BttemptsDispla
        {
            Full,
            Compact,
            Simple,
            Simple_Challenge
        }
        public enum Playtime
        {
            Full_Long,
            Full_Medium,
            Full_Short,
            Compact_Medium,
            Compact_Short,
            Simple_Long,
            Simple_Medium,
            Simple_Short,
        }
        public enum Websites
        {
            compuch,
            imgur
        }

        void Awake()
        {
            Log = Logger;
            Mode = Config.Bind("!Building Settings", "Fixed Level Saving (Floating Wires Fix)", true, "The Main Reason this mod exists, Saves your level in MAX accuracy");
            Warning = Config.Bind("!Building Settings", "Multiplayer Warning", true);
            ctrlS = Config.Bind("!Building Settings", "Overwrite Save (Hold CTRL)", KeyCode.S);
            Tooltip = Config.Bind("!Building Settings", "Fix & Apply ToolTip", true);

            Verbose = Config.Bind("!Building Settings", "Verbose", false, "Adds Extra Debug Logs on the BepInEx Log. Useful for me (Milena) to find out where the problem you're having is laying at, **Will make loading times really slow**");

            LegacyMode = Config.Bind("Z:Legacy Settings", "Legacy Fixed Level Saving", false, "Only use this if current fixed level saving patch is broken, you will experience saving time issues with this being on, also disables fixed level saving in auto saves");
            BlockBugFix = Config.Bind("Z:Legacy Settings", "Legacy Blockbug Fix", false, "Must be used with legacy fixed level saving");

            AutoSave = Config.Bind("Auto Saves", "Auto Saves in Party", false);
            FreePlayAutoSave = Config.Bind("Auto Saves", "Auto Saves in Freeplay", false);
            FastAutoSave = Config.Bind("Auto Saves", "No Auto Save Overwrite", false);
            DateFormat = Config.Bind("Auto Saves", "Date Format", DateFormats.YYYYMMDD);
            FreeplaySaveIn = Config.Bind("Auto Saves", "(Freeplay) Auto Save after...", 300);
            RoundNameFormat = Config.Bind("Auto Saves", "Display Round X instead of Rounds left", false);
            FreeplayNotification = Config.Bind("Auto Saves", "(Freeplay) Auto Save Notification", true);
            FreeplayOverwrite = Config.Bind("Auto Saves", "(Freeplay) Overwrite Original Level", false, "When possible, it will overwrite the current local level you've been building on when Auto Saving, will keep backups on the snapshots folder **Requires Fast Auto Saving to be disabled**");
            FastSave = Config.Bind("Auto Saves", "(Freeplay) Fast Auto Saving", true, "Applies a Fast floating wires fix instead of a full one for the sake of performance");

            ImageQuality = Config.Bind("Level Images", "Image Resolution", ImgurQuality.Medium, "VeryLow = 1k, Low = 2k, Medium = 4k, High = 8k, Ultra = 16k. Note: Imgur automatically shrinks images higher than 2k down to 2k, compuch automatically shrinks images higher than 4k down to 4k");
            FakeImgur = Config.Bind("Level Images", "Level Screenshot Key (Hold Shift)", KeyCode.F2, "Saves screenshots to a local folder and on steam, screenshots may not save or break in steam - if on windows, it will ask you if you want to open the screenshots folder as a backup");
            Compression = Config.Bind("Level Images", "Image Compression %", 0, "Amount of compression used when saving an image or using Imgur/compuch");
            imgurMode = Config.Bind("Level Images", "Level Image Sharing Protocol", Websites.compuch, "Which website to use when getting a full picture of your map? Credits to *Ossie* for working on the compuch.com API for this feature :3");

            AttemptsDisplay = Config.Bind("LVLnet", "Attempt Display Mode", BttemptsDispla.Compact);
            PlaytimeDisplay = Config.Bind("LVLnet", "Playtime Display Mode", Playtime.Compact_Short);
            RecentCodeLimit = Config.Bind("LVLnet", "Recent Codes Limit", 75, "Limit must be atleast 15");
            RemoveModsLine = Config.Bind("LVLnet", "Display Has Modifiers Line", false);

            CheckFolder();
            TreehouseCheckLoop();
            TrueFreeplayCheckLoop();
            TrueChallengeCheckLoop();
            PlaytimeTracker();
            UnityEngine.Debug.Log("BetterSave mod loaded!");
            new Harmony("com.Milena.BetterSave").PatchAll();
        }

        public static int OverwrittenID = 1001;
        public static string AutoLevelName = "Untitled.AutoSave";
        public static string LevelImageName = "UntitledImage";
        public static string OldLevelName;
        public static string playernames;
        public static string cachedplayers;
        public static string Date;
        public static string PreciseDate;
        public static string cacheddate;
        public static bool PendingSave = false;
        public static bool PendtheSaveURGENTLY = false;
        public static string cachedrounds;
        public static float TimerUntilSave;
        public static string LocalSavesFolder = Paths.PluginPath + "\\BetterSave\\LocalLevelsData";
        public static string OnlineSavesFolder = Paths.PluginPath + "\\BetterSave\\OnlineLevelsData";
        public static string ScreenshotFolder = Paths.PluginPath + "\\BetterSave\\BetterSaveScreenshots";
        public static bool pendingexplorer;
        public static float ExplorerTimer;
        public static XmlDocument current;
        public static QuickSaver comp;
        public static FreePlayControl FreeControl;
        public static ChallengeControl Chall;
        public static VersusControl VersusControl;
        public static bool starting;
        public static bool WaitForFix;
        public static bool TrueFreeplay;
        public static bool TrueChallenge;
        public static bool Treehouse;
        public static bool checkplay;
        public static GameObject OverwriteButton;
        public static GameObject ApplyFixButton;
        public static string XMLoverride;
        public static CustomLevelPortal.SnapshotInfo LastPortalUsed;
        public static bool localpageenabled;
        public static Image ScoreBG;
        public static bool nnproofautosave;
        public static bool messagednn;
        public static string test2;
        public static int charlimit = 260;
        public static int CachedPlaytime;
        public static bool PausedPlaytime = false;
        public static string LastMode = "None";
        public static LevelSelectController.PlayedSnapshotInfo LevelInfo;
        public static bool NewStats = false;
        public static GameObject PlaytimeObject;
        public static Text PlaytimeText;
        public static GameObject PersonalAttemptsObject;
        public static Text PersonalAttemptsText;
        public static int Merge = 0;
        public static long CachedTimestamp;
        public static string CachedCode;
        public static string PortalDataFile = Paths.ConfigPath + "\\bettersavestats.data.txt";
        public static long LastTimestamp;
        void Update()
        {
            if (PendingSave)
            {
                PendingSave = false;
                if (!AutoSave.Value && !FreePlayAutoSave.Value) return;
                SetAutoName();
                _ = SaveLevel();
            }
            if (TrueFreeplay && FreePlayAutoSave.Value)
            {
                TimerUntilSave += Time.deltaTime;
                if (TimerUntilSave >= FreeplaySaveIn.Value)
                {
                    PendingSave = true;
                    Log.LogInfo("Triggering An Auto Freeplay Save");
                    TimerUntilSave = 0f;
                    if (!FreeplayNotification.Value) return;
                    UserMessageManager.Instance.UserMessage("Saving...");
                }
            }
            if (pendingexplorer)
            {
                UserMessageManager.Instance.UserMessage("Press " + FakeImgur.Value + " To open the screenshots folder", 0.1f, UserMessageManager.UserMsgPriority.lo, false);
                if (Input.GetKeyDown(FakeImgur.Value))
                {
                    Process.Start(ScreenshotFolder);
                }
                ExplorerTimer += Time.deltaTime;
                if (ExplorerTimer >= 5f)
                {
                    pendingexplorer = false;
                    ExplorerTimer = 0f;
                }
            }
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                if (Input.GetKeyDown(FakeImgur.Value))
                {
                    ScreenshotLevel();
                }
            }
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
            {
                if (Input.GetKeyDown(ctrlS.Value))
                {
                    if (!InFreeplayMode()) return;
                    if (Verbose.Value) Log.LogInfo("ohhh they hit me ohhh they clicked me");
                    FixedLevelSaving(false);
                    if (Verbose.Value) Log.LogInfo("its fixed");
                    OverwriteSave(false);
                    if (Verbose.Value) Log.LogInfo("overwrote with ctrl + s");
                }
            }
            if (Merge > 0)
            {
                if (Merge == 1) 
                {
                    UserMessageManager.instance.UserMessage("Attempts Counter Mod by Bojack found, do you wish to convert the attempt counts to this mod? (Y/N)");
                }
                if (Merge == 2) 
                {
                    UserMessageManager.instance.UserMessage("UCHLevelPlaytime Mod by Ossie found, do you wish to convert the playtime count to this mod? (Y/N)");
                }
                if (Merge == 3)
                {
                    UserMessageManager.instance.UserMessage("Attempts Counter by Bojack and UCHLevelPlaytime by Ossie found, do you wish to convert their stats to this mod? (Y/N)");
                }
                if (Input.GetKeyDown(KeyCode.N))
                {
                    Log.LogInfo("fair enough");
                    Merge = -1;
                    File.WriteAllText(Paths.ConfigPath + "\\bettersavestats.check.txt", "rejected");
                    UserMessageManager.instance.UserMessage("fair enough");
                }
                else if (Input.GetKeyDown(KeyCode.Y))
                {
                    Log.LogInfo("ooooh so excited to merge them :3");
                    var MergeCopy = Merge;
                    Merge = -2;
                    File.WriteAllText(Paths.ConfigPath + "\\bettersavestats.check.txt", "accepted");
                    MergeStats(MergeCopy);
                    UserMessageManager.instance.UserMessage("Stats Merged! have fun :3c");
                } 
            }
        }
        async static void TreehouseCheckLoop()
        {
            while (true)
            {
                if (InTreehouse())
                {
                    Treehouse = true;
                    try
                    {
                        var textchange = GameObject.Find("LevelSelectController/UiCamera/GameRule_NoteBook(Clone)/ComputerHolder/ComputerScreen/TextCanvas/Container/FeaturedTab/ContentRect/QuickInfoPane/Level Info/ScrollContents/LocalLevelInfoColumn/LevelInfo/LevelNameLine/LevelNameInputField");
                        var text = textchange.GetComponent<InputField>();
                        text.characterLimit = 999;
                        if (File.ReadAllText(Paths.ConfigPath + "\\bettersavestats.check.txt") == "unknown")
                        {
                            if (File.Exists(Paths.ConfigPath + "\\AttemptCounter.json"))
                            {
                                Merge = 1;
                                if (File.Exists(Paths.ConfigPath + "\\LevelPlaytime.json"))
                                {
                                    Merge = 3;
                                }
                            }
                            else if (File.Exists(Paths.ConfigPath + "\\LevelPlaytime.json"))
                            {
                                Merge = 2;
                            }
                        }
                    }
                    catch { }
                    GameSettings instance = GameSettings.GetInstance();
                    instance.maxLocalSnapshots = 2147483647;
                }
                else
                {
                    Treehouse = false;
                }
                await Task.Delay(1000);
            }
        }
        async static void TrueFreeplayCheckLoop()
        {
            while (true)
            {
                TrueFreeplay = GameObject.Find("FreePlayController(Clone)");
                await Task.Delay(1000);
            }
        }
        async static void TrueChallengeCheckLoop()
        {
            while (true)
            {
                TrueChallenge = GameObject.Find("ChallengeController(Clone)");
                await Task.Delay(1000);
            }
        }
        private static string RoundCheck(bool remain)
        {
            if (InFreeplayMode()) return "Freeplay";
            var Controller = GameObject.Find("VersusController(Clone)");
            var Control = Controller.GetComponent<VersusControl>();
            if (Controller == null)
            {
                return "Unknown";
            }
            else
            {
                try
                {
                    if (remain == false)
                    {
                        int Rounds = (GameSettings.GetInstance().MaxRounds - Control.RoundNumber + 1);
                        return Rounds.ToString();
                    }
                    else
                    {
                        int Rounds = (Control.RoundNumber);
                        return Rounds.ToString();
                    }
                }
                catch { return "Unknown"; }
            }
        }

        private static bool InFreeplayMode()
        {
            try
            {
                return GameSettings.GetInstance().GameMode == GameState.GameMode.FREEPLAY;
            }
            catch { return false; }
        }
        private static bool InChallengeMode()
        {
            try
            {
                return GameSettings.GetInstance().GameMode == GameState.GameMode.CHALLENGE;
            }
            catch { return false; }
        }
        private static bool InVersusMode()
        {
            try
            {
                return GameSettings.GetInstance().GameMode == GameState.GameMode.PARTY || GameSettings.GetInstance().GameMode == GameState.GameMode.CREATIVE;
            }
            catch { return false; }
        }
        public static bool InTreehouse()
        {
            return SceneManager.GetActiveScene().name == "TreeHouseLobby";
        }
        public static bool Multiplayer()
        {
            return LobbyManager.instance.numPlayers > 1 && !LobbyManager.instance.AllLocal || (LobbyManager.instance.networkAddress != "localhost");
        }

        private static bool Start()
        {
            try
            {
                if (InVersusMode())
                {
                    return VersusControl.Phase == GameControl.GamePhase.START;
                }
                else if (InFreeplayMode())
                {
                    return FreeControl.Phase == GameControl.GamePhase.START;
                }
                return false;
            }
            catch { return false; }
        }
        private static bool Playing()
        {
            var Controller = GameObject.Find("VersusController(Clone)");
            var Control = Controller.GetComponent<VersusControl>();
            return Control.Phase == GameControl.GamePhase.PLAY;
        }
        private static float CheckBlockPixel()
        {
            if (ImageQuality.Value == ImgurQuality.Very_Low)
            {
                return 25f;
            }
            else if (ImageQuality.Value == ImgurQuality.Low_Game_Default)
            {
                return 50f;
            }
            else if (ImageQuality.Value == ImgurQuality.Medium)
            {
                return 100f;
            }
            else if (ImageQuality.Value == ImgurQuality.High)
            {
                return 200f;
            }
            else
            {
                return 400f;
            }
        }
        private static int CheckRes()
        {
            if (ImageQuality.Value == ImgurQuality.Very_Low)
            {
                return 1024;
            }
            else if (ImageQuality.Value == ImgurQuality.Low_Game_Default)
            {
                return 2048;
            }
            else if (ImageQuality.Value == ImgurQuality.Medium)
            {
                return 4096;
            }
            else if (ImageQuality.Value == ImgurQuality.High)
            {
                return 8192;
            }
            else
            {
                return 16384;
            }
        }
        private static void CheckFolder()
        {
            if (!Directory.Exists(ScreenshotFolder))
            {
                Directory.CreateDirectory(ScreenshotFolder);
            }
            if (!Directory.Exists(LocalSavesFolder))
            {
                Directory.CreateDirectory(LocalSavesFolder);
            }
            if (!Directory.Exists(OnlineSavesFolder))
            {
                Directory.CreateDirectory(OnlineSavesFolder);
            }
            if (!File.Exists(Paths.ConfigPath + "\\bettersavestats.check.txt"))
            {
                File.WriteAllText(Paths.ConfigPath + "\\bettersavestats.check.txt", "unknown");
            }
            if (!File.Exists(PortalDataFile))
            {
                File.WriteAllText(PortalDataFile, "A:0:0\nB:0:0\nC:0:0\nD:0:0");
            }
        }
        private static void AddSteamScreenshot(string Path, string Name)
        {
            int width = 0;
            int height = 0;
            using (System.Drawing.Image screenshot = System.Drawing.Image.FromFile(Path))
            {
                width = screenshot.Width;
                height = screenshot.Height;
            }
            if (width == 0 || height == 0) return;
            SteamScreenshots.AddScreenshotToLibrary(Path, null, width, height);
        }
        async static void FixedSavingAtStart()
        {
            if (InVersusMode() || InFreeplayMode())
            {
                while (WaitForFix == true)
                {
                    await Task.Delay(500);
                    if (Verbose.Value) Log.LogInfo("waiting");
                    continue;
                }
                if (DateFormat.Value == DateFormats.YYYYMMDD)
                {
                    Date = $"{DateTime.Now:yyyy.MM.dd HH.mm}";
                }
                else if (DateFormat.Value == DateFormats.MMDDYYYY)
                {
                    Date = $"{DateTime.Now:MM.dd.yyyy HH.mm}";
                }
                else if (DateFormat.Value == DateFormats.DDMMYYYY)
                {
                    Date = $"{DateTime.Now:dd.MM.yyyy HH.mm}";
                }
                LobbyPlayer[] array = LobbyManager.instance.GetLobbyPlayers().ToArray();
                playernames = "";
                if (Verbose.Value) Log.LogInfo("Date Time Set");
                if (InVersusMode())
                {
                    for (int i = 0; i < array.Length; i++)
                    {
                        playernames += array[i].NetworkplayerName + " vs ";
                        if (Verbose.Value) Log.LogInfo(playernames);
                    }
                    if (Verbose.Value) Log.LogInfo(playernames);
                    string[] illegalcharacters = { ":", "<", ">", "/", "\\", "\"", "*", "?", "|" };
                    foreach (var c in illegalcharacters)
                    {
                        playernames = playernames.Replace(c, "_");
                    }
                    playernames = playernames.Substring(0, playernames.Length - 3);
                    if (Verbose.Value) Log.LogInfo(playernames);
                    nnproofautosave = true;
                    foreach (Placeable block in Placeable.AllPlaceables)
                    {
                        if (block.Placed == false) continue;
                        if (block.Name == "Barbed Wire")
                        {
                            Transform a = block.transform.parent;
                            MultipieceBlock parent = a.GetComponent<MultipieceBlock>();
                            if (block.transform.parent == null || parent.Name == "Barbed Wire x3 Setpiece" || parent.Name == "Barbed Wire x3" || parent.Name == "Barbed Wire x2" || parent.Name == "Barbed Wire x1" || parent.Name == "Triple Ice")
                            {
                                block.OriginalPosition = block.transform.position;
                                block.OriginalRotation = block.transform.rotation;
                                if (Verbose.Value) Log.LogInfo("setfix");
                            }
                        }
                        if (block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                        {
                            block.ID = OverwrittenID;
                            OverwrittenID += 2;
                            if (Verbose.Value) Log.LogInfo("setfix2");
                        }
                    }
                    OverwrittenID = 1001;
                    Log.LogInfo("set");
                    nnproofautosave = true;
                }
            }
        }

        [HarmonyPatch(typeof(TabletSaveAndShareScreen), nameof(TabletSaveAndShareScreen.OnClickSaveLocally))]
        public static class LocalFix
        {
            static void Prefix(TabletSaveAndShareScreen __instance)
            {
                if (Modifiers.instance.GetCurrentModifierListString(false) == I2.Loc.ScriptLocalization.Modifiers.None) __instance.saveModifiers = false;
                if (Verbose.Value) FixedLevelSavingVerbose(true);
                else FixedLevelSaving(true);
            }
            static void Postfix()
            {
                OverwrittenID = 1001;
                // Log.LogInfo(comp);
                // Log.LogInfo(current);
                // comp.LoadSnapshotFromXmlDocument(current);
            }
        }
        [HarmonyPatch(typeof(TabletSaveAndShareScreen), nameof(TabletSaveAndShareScreen.UploadCurrentSnapshotBase))]
        public static class OnlineFix
        {
            static void Prefix(TabletSaveAndShareScreen __instance)
            {
                if (Modifiers.instance.GetCurrentModifierListString(false) == I2.Loc.ScriptLocalization.Modifiers.None) __instance.saveModifiers = false;
                if (OverwriteButton != null)
                {
                    OverwriteButton.SetActive(false);
                    ApplyFixButton.SetActive(false);
                }
                if (Verbose.Value) FixedLevelSavingVerbose(true);
                else FixedLevelSaving(true);
            }
            static void Postfix()
            {
                OverwrittenID = 1001;
                // Log.LogInfo(comp);
                // Log.LogInfo(current);
                // comp.LoadSnapshotFromXmlDocument(current);
            }
        }
        static void FixedLevelSavingVerbose(bool overwrite = true, bool forcefix = false)
        {
            // Change all 3 Fixed Level Saving Functions if you're gonna change this one
            QuickSaver quickSaver = LobbyManager.instance.CurrentGameController.GetComponent<QuickSaver>();
            int howbigisit = quickSaver.CalculateLevelFullness();
            if (howbigisit > 10000)
            {
                FixedLevelSavingNormalLog(overwrite, forcefix);
                return;
            }
            if (!InFreeplayMode() && !InVersusMode()) return;
            if (OverwriteButton != null)
            {
                OverwriteButton.GetComponent<TabletButton>().SetDisabled(overwrite);
                OverwriteButton.GetComponentInChildren<Text>().fontSize = 48;
                ApplyFixButton.GetComponent<TabletButton>().SetDisabled(overwrite);
                ApplyFixButton.GetComponentInChildren<Text>().fontSize = 48;
            }
            if ((LegacyMode.Value || (Multiplayer() && Mode.Value)) && forcefix == false)
            {
                if (InVersusMode())
                {
                    foreach (Placeable block in Placeable.AllPlaceables)
                    {
                        if (block.Placed == false) continue;
                        if (block.Name == "Barbed Wire")
                        {
                            if (block.transform.parent == null) 
                            {
                                block.OriginalPosition = block.transform.position;
                                block.OriginalRotation = block.transform.rotation;
                            }
                            else if (block.transform.parent.GetComponent<CrumblingBlock>().falling == true)
                            {
                                block.IsSaveable = false;
                                continue;
                            }
                        }
                        if (BlockBugFix.Value && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                        {
                            block.ID = OverwrittenID;
                            OverwrittenID += 2;
                        }
                    }
                    return;
                }
                ActiveBlock[] array = GameObject.FindObjectsOfType<ActiveBlock>();
                for (int i = 0; i < array.Length; i++)
                {
                    if (array[i].Placed)
                    {
                        array[i].Reset();
                    }
                }
                foreach (Placeable block in Placeable.AllPlaceables)
                {
                    if (block.Placed == false) continue;
                    block.OriginalPosition = block.transform.position;
                    block.OriginalRotation = block.transform.rotation;
                    if (BlockBugFix.Value && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                    {
                        block.ID = OverwrittenID;
                        OverwrittenID += 2;
                    }
                }
                return;
            }
            if (!Mode.Value) return;
            // if (InFreeplayMode()) {
            // var fp = GameObject.Find("FreePlayController(Clone)");
            // comp = fp.GetComponent<QuickSaver>();
            // current = comp.GetCurrentXmlSnapshot(false);
            // }
            string LevelLog = "ohhhh noooo is that a fixedlevelsaving log approaching?? be caaareeefuulll";
            System.Diagnostics.Stopwatch timer = new System.Diagnostics.Stopwatch();
            timer.Start();
            List<Placeable> block3 = new List<Placeable> { };
            List<Placeable> staticblocks = new List<Placeable> { };
            List<Placeable> allwires = new List<Placeable> { };
            bool hasflag = false;
            foreach (Placeable block2 in Placeable.AllPlaceables)
            {
                block3.Add(block2);
                if (block2.Name == "Goal Block")
                {
                    hasflag = true;
                }
                if (block2.transform.GetComponent<ActiveBlock>() == null)
                {
                    if (block2.transform.GetComponent<MovingLevelBlock>() == null && block2.transform.GetComponent<TreadmillPart>() == null)
                    {
                        staticblocks.Add(block2);
                    }
                }
                else
                {
                    if (block2.transform.GetComponent<MultipiecePart>() == null)
                    {
                        allwires.Add(block2);
                    }
                }
                LevelLog += $"\n[Info   :BetterSave] {block2}";
            }
            if (hasflag == false) return;
            if (InFreeplayMode())
            {
                ActiveBlock[] array2 = GameObject.FindObjectsOfType<ActiveBlock>();
                for (int i = 0; i < array2.Length; i++)
                {
                    if (array2[i].Placed)
                    {
                        array2[i].Reset();
                    }
                }
            }
            foreach (Placeable wire in allwires)
            {
                if (!wire.Placed) 
                {
                    LevelLog += $"\n[Info   :BetterSave] goodbye fake wire !";
                    continue;
                }
                LevelLog += $"\n[Info   :BetterSave] heyy wireee";
                LevelLog += $"\n[Info   :BetterSave] {wire}";
                if (wire.Name == "Barbed Wire x3 Setpiece" || wire.Name == "Barbed Wire x3" || wire.Name == "Barbed Wire x2" || wire.Name == "Barbed Wire x1" || wire.Name == "Triple Ice")
                {
                    int mode = 1;
                    if (wire.Name == "Barbed Wire x3" || wire.Name == "Barbed Wire x2")
                    {
                        mode = 2;
                    }
                    else if (wire.Name == "Triple Ice")
                    {
                        mode = 3;
                    }
                    else if (wire.Name == "Barbed Wire x1")
                    {
                        mode = 4;
                    }
                    var checkwires = wire.GetComponent<MultipieceBlock>();
                    LevelLog += $"\n[Info   :BetterSave] 1";
                    var crumble = true;
                    foreach (MultipiecePart Wire in checkwires.Parts)
                    {
                        if (Wire.transform.parent == null) continue;
                        Transform Parent = Wire.transform.parent;
                        if (Parent.GetComponent<CrumblingBlock>())
                        {
                            Wire.scoreboard = true;
                        }
                    }
                    foreach (MultipiecePart Wire in checkwires.Parts)
                    {
                        if (Wire.scoreboard) continue;
                        else
                        {
                            crumble = false;
                        }
                    }
                    if (crumble == true)
                    {
                        LevelLog += $"\n[Info   :BetterSave] goodbye!";
                        continue;
                    }
                    LevelLog += $"\n[Info   :BetterSave] welcome";
                    if (checkwires.Parts.Length == 1)
                    {
                        if (mode == 1)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwireSetPiece2";
                        }
                        else if (mode == 2)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwirePiece2";
                        }
                        else if (mode == 3)
                        {
                            checkwires.Parts[0].originalSubElementName = "IcePiece2";
                        }
                        else if (mode == 4)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwirePiece";
                        }
                        checkwires.OriginalPosition = checkwires.Parts[0].transform.position;
                        LevelLog += $"\n[Info   :BetterSave] get back here";
                    }
                    else
                    {
                        foreach (MultipiecePart Wire in checkwires.Parts)
                        {
                            if (!Wire.IsSaveable)
                            {
                                LevelLog += $"\n[Info   :BetterSave] you can not fix me";
                                continue;
                            }
                            if (Wire.scoreboard)
                            {
                                LevelLog += $"\n[Info   :BetterSave] you can not uncrumble me";
                                continue;
                            }
                            LevelLog += $"\n[Info   :BetterSave] loop 1";
                            Transform Parent = Wire.transform.parent;
                            LevelLog += $"\n[Info   :BetterSave] {Parent}";
                            if (Parent == null || Parent == wire.transform)
                            {
                                LevelLog += $"\n[Info   :BetterSave] parent 1";
                                MultipieceBlock cache1 = new MultipieceBlock();
                                MultipieceBlock cache2 = new MultipieceBlock();
                                MultipieceBlock cache3 = new MultipieceBlock();
                                foreach (MultipiecePart WireCache in checkwires.Parts)
                                {
                                    if (WireCache.MainBlock != checkwires && WireCache.MainBlock != null)
                                    {
                                        if (WireCache.name == "BarbedwireSetPiece1" || WireCache.name == "BarbedwirePiece1" || WireCache.name == "IcePiece1")
                                        {
                                            cache1 = WireCache.MainBlock;
                                            LevelLog += $"\n[Info   :BetterSave] cache1 created";
                                            LevelLog += $"\n[Info   :BetterSave] {cache1}";
                                        }
                                        if (WireCache.name == "BarbedwireSetPiece2" || WireCache.name == "BarbedwirePiece2" || WireCache.name == "IcePiece2")
                                        {
                                            cache2 = WireCache.MainBlock;
                                            LevelLog += $"\n[Info   :BetterSave] cache2 created";
                                            LevelLog += $"\n[Info   :BetterSave] {cache2}";
                                        }
                                        if (WireCache.name == "BarbedwireSetPiece3" || WireCache.name == "BarbedwirePiece3" || WireCache.name == "IcePiece3")
                                        {
                                            cache3 = WireCache.MainBlock;
                                            LevelLog += $"\n[Info   :BetterSave] cache3 created";
                                            LevelLog += $"\n[Info   :BetterSave] {cache3}";
                                        }
                                    }
                                }
                                LevelLog += $"\n[Info   :BetterSave] hello";
                                LevelLog += $"\n[Info   :BetterSave] {Wire.IsSaveable}";
                                LevelLog += $"\n[Info   :BetterSave] {Wire.MainBlock}";
                                LevelLog += $"\n[Info   :BetterSave] {Wire.MainBlock.gameObject}";
                                var newmain = Instantiate(Wire.MainBlock.gameObject);
                                LevelLog += $"\n[Info   :BetterSave] cloned";
                                foreach (MultipiecePart Wire2 in checkwires.Parts)
                                {
                                    LevelLog += $"\n[Info   :BetterSave] loop 2";
                                    Transform Parent2 = Wire2.transform.parent;
                                    if (Parent2 != null)
                                    {
                                        LevelLog += $"\n[Info   :BetterSave] parent 2";
                                        if (cache1 != null && (Wire2.name == "BarbedwireSetPiece1" || Wire2.name == "BarbedwirePiece1" || Wire2.name == "IcePiece1"))
                                        {
                                            Wire2.MainBlock = cache1;
                                            LevelLog += $"\n[Info   :BetterSave] cache1";
                                            LevelLog += $"\n[Info   :BetterSave] {cache1}";
                                        }
                                        else if (cache2 != null && (Wire2.name == "BarbedwireSetPiece2" || Wire2.name == "BarbedwirePiece2" || Wire2.name == "IcePiece2"))
                                        {
                                            Wire2.MainBlock = cache2;
                                            LevelLog += $"\n[Info   :BetterSave] cache2";
                                            LevelLog += $"\n[Info   :BetterSave] {cache2}";
                                        }
                                        else if (cache3 != null && (Wire2.name == "BarbedwireSetPiece3" || Wire2.name == "BarbedwirePiece3" || Wire2.name == "IcePiece3"))
                                        {
                                            Wire2.MainBlock = cache3;
                                            LevelLog += $"\n[Info   :BetterSave] cache3";
                                            LevelLog += $"\n[Info   :BetterSave] {cache3}";
                                        }
                                        else
                                        {
                                            Wire2.MainBlock = checkwires;
                                            LevelLog += $"\n[Info   :BetterSave] hello";
                                        }
                                    }
                                }
                                LevelLog += $"\n[Info   :BetterSave] cloned wireparent";
                                if (mode == 1)
                                {
                                    Wire.originalSubElementName = "BarbedwireSetPiece2";
                                }
                                else if (mode == 2)
                                {
                                    Wire.originalSubElementName = "BarbedwirePiece2";
                                }
                                else if (mode == 3)
                                {
                                    Wire.originalSubElementName = "IcePiece2";
                                }
                                else if (mode == 4)
                                {
                                    Wire.originalSubElementName = "BarbedwirePiece";
                                }
                                Vector3 cachedcords = Wire.transform.position;
                                foreach (MultipiecePart clonedwire in newmain.GetComponentsInChildren<MultipiecePart>())
                                {
                                    LevelLog += $"\n[Info   :BetterSave] destroying";
                                    clonedwire.MainBlock = null;
                                    clonedwire.transform.parent = null;
                                    clonedwire.IsSaveable = false;
                                    clonedwire.transform.position = new Vector3(0, -1000);
                                }
                                Wire.transform.position = cachedcords;
                                Wire.IsSaveable = true;
                                LevelLog += $"\n[Info   :BetterSave] did it check";
                                MultipieceBlock newmaincomp = newmain.GetComponent<MultipieceBlock>();
                                newmaincomp.Active = true;
                                newmaincomp.placed = true;
                                newmaincomp.ToPlayMode();
                                newmaincomp.OriginalPosition = Wire.transform.position;
                                if (mode == 1)
                                {
                                    newmaincomp.SetColor(Wire.CustomColor);
                                }
                                Wire.MainBlock = newmaincomp;
                                Wire.transform.parent = newmaincomp.transform;
                                LevelLog += $"\n[Info   :BetterSave] full";
                            }
                        }
                    }
                }
                continue;
            }
            foreach (Placeable block in staticblocks)
            {
                if (!block.Placed) 
                {
                    Log.LogInfo("goodbye you too, fake block !");
                    continue;
                }
                LevelLog += $"\n[Info   :BetterSave] oooh you're staaatttiiiiicccccccc";
                LevelLog += $"\n[Info   :BetterSave] {block}";
                LevelLog += $"\n[Info   :BetterSave] {block.Placed}";
                if (block.IsSaveable == false && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    LevelLog += $"\n[Info   :BetterSave] Continue";
                    continue;
                }
                block.OriginalPosition = block.transform.position;
                block.OriginalRotation = block.transform.rotation;
            }
            foreach (Placeable block in block3)
            {
                if (block.IsSaveable == false && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    LevelLog += $"\n[Info   :BetterSave] Continue2";
                    continue;
                }
                if (block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    block.ID = OverwrittenID;
                    OverwrittenID += 2;
                    LevelLog += $"\n[Info   :BetterSave] {block.ID}";
                    LevelLog += $"\n[Info   :BetterSave] {block.Name}";
                }
            }
            Log.LogInfo(LevelLog);
            timer.Stop();
            Log.LogInfo($"Full Fixed Level Saving Patch done in {timer.ElapsedMilliseconds} ms (Verbose is enabled! Timings inflated)");
        }
        static void FixedLevelSavingNormalLog(bool overwrite = true, bool forcefix = false)
        {
            if (!InFreeplayMode() && !InVersusMode()) return;
            if (OverwriteButton != null)
            {
                OverwriteButton.GetComponent<TabletButton>().SetDisabled(overwrite);
                OverwriteButton.GetComponentInChildren<Text>().fontSize = 48;
                ApplyFixButton.GetComponent<TabletButton>().SetDisabled(overwrite);
                ApplyFixButton.GetComponentInChildren<Text>().fontSize = 48;
            }
            if ((LegacyMode.Value || (Multiplayer() && Mode.Value)) && forcefix == false)
            {
                if (InVersusMode())
                {
                    foreach (Placeable block in Placeable.AllPlaceables)
                    {
                        if (block.Placed == false) return;
                        if (block.Name == "Barbed Wire")
                        {
                            if (block.transform.parent == null) 
                            {
                                block.OriginalPosition = block.transform.position;
                                block.OriginalRotation = block.transform.rotation;
                            }
                            else if (block.transform.parent.GetComponent<CrumblingBlock>().falling == true)
                            {
                                block.IsSaveable = false;
                                continue;
                            }
                        }
                        if (BlockBugFix.Value && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                        {
                            block.ID = OverwrittenID;
                            OverwrittenID += 2;
                        }
                    }
                    return;
                }
                ActiveBlock[] array = GameObject.FindObjectsOfType<ActiveBlock>();
                for (int i = 0; i < array.Length; i++)
                {
                    if (array[i].Placed)
                    {
                        array[i].Reset();
                    }
                }
                foreach (Placeable block in Placeable.AllPlaceables)
                {
                    if (block.Placed == false) return;
                    block.OriginalPosition = block.transform.position;
                    block.OriginalRotation = block.transform.rotation;
                    if (BlockBugFix.Value && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                    {
                        block.ID = OverwrittenID;
                        OverwrittenID += 2;
                    }
                }
                return;
            }
            if (!Mode.Value) return;
            // if (InFreeplayMode()) {
            // var fp = GameObject.Find("FreePlayController(Clone)");
            // comp = fp.GetComponent<QuickSaver>();
            // current = comp.GetCurrentXmlSnapshot(false);
            // }
            System.Diagnostics.Stopwatch timer = new System.Diagnostics.Stopwatch();
            timer.Start();
            List<Placeable> block3 = new List<Placeable> { };
            List<Placeable> staticblocks = new List<Placeable> { };
            List<Placeable> allwires = new List<Placeable> { };
            bool hasflag = false;
            foreach (Placeable block2 in Placeable.AllPlaceables)
            {
                block3.Add(block2);
                if (block2.Name == "Goal Block")
                {
                    hasflag = true;
                }
                if (block2.transform.GetComponent<ActiveBlock>() == null)
                {
                    if (block2.transform.GetComponent<MovingLevelBlock>() == null && block2.transform.GetComponent<TreadmillPart>() == null)
                    {
                        staticblocks.Add(block2);
                    }
                }
                else
                {
                    if (block2.transform.GetComponent<MultipiecePart>() == null)
                    {
                        allwires.Add(block2);
                    }
                }
                Log.LogInfo(block2);
            }
            if (hasflag == false) return;
            if (InFreeplayMode())
            {
                ActiveBlock[] array2 = GameObject.FindObjectsOfType<ActiveBlock>();
                for (int i = 0; i < array2.Length; i++)
                {
                    if (array2[i].Placed)
                    {
                        array2[i].Reset();
                    }
                }
            }
            foreach (Placeable wire in allwires)
            {
                if (!wire.Placed) 
                {
                    Log.LogInfo("goodbye fake wire !");
                    continue;
                }
                Log.LogInfo("heyy wireee");
                Log.LogInfo(wire);
                if (wire.Name == "Barbed Wire x3 Setpiece" || wire.Name == "Barbed Wire x3" || wire.Name == "Barbed Wire x2" || wire.Name == "Barbed Wire x1" || wire.Name == "Triple Ice")
                {
                    int mode = 1;
                    if (wire.Name == "Barbed Wire x3" || wire.Name == "Barbed Wire x2")
                    {
                        mode = 2;
                    }
                    else if (wire.Name == "Triple Ice")
                    {
                        mode = 3;
                    }
                    else if (wire.Name == "Barbed Wire x1")
                    {
                        mode = 4;
                    }
                    var checkwires = wire.GetComponent<MultipieceBlock>();
                    Log.LogInfo("1");
                    var crumble = true;
                    foreach (MultipiecePart Wire in checkwires.Parts)
                    {
                        if (Wire.transform.parent == null) continue;
                        Transform Parent = Wire.transform.parent;
                        if (Parent.GetComponent<CrumblingBlock>())
                        {
                            Wire.scoreboard = true;
                        }
                    }
                    foreach (MultipiecePart Wire in checkwires.Parts)
                    {
                        if (Wire.scoreboard) continue;
                        else
                        {
                            crumble = false;
                        }
                    }
                    if (crumble == true)
                    {
                        Log.LogInfo("goodbye!");
                        continue;
                    }
                    Log.LogInfo("welcome");
                    if (checkwires.Parts.Length == 1)
                    {
                        if (mode == 1)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwireSetPiece2";
                        }
                        else if (mode == 2)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwirePiece2";
                        }
                        else if (mode == 3)
                        {
                            checkwires.Parts[0].originalSubElementName = "IcePiece2";
                        }
                        else if (mode == 4)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwirePiece";
                        }
                        checkwires.OriginalPosition = checkwires.Parts[0].transform.position;
                        Log.LogInfo("get back here");
                    }
                    else
                    {
                        foreach (MultipiecePart Wire in checkwires.Parts)
                        {
                            if (!Wire.IsSaveable)
                            {
                                Log.LogInfo("you can not fix me");
                                continue;
                            }
                            if (Wire.scoreboard)
                            {
                                Log.LogInfo("you can not uncrumble me");
                                continue;
                            }
                            Log.LogInfo("loop 1");
                            Transform Parent = Wire.transform.parent;
                            Log.LogInfo(Parent);
                            if (Parent == null || Parent == wire.transform)
                            {
                                Log.LogInfo("parent 1");
                                MultipieceBlock cache1 = new MultipieceBlock();
                                MultipieceBlock cache2 = new MultipieceBlock();
                                MultipieceBlock cache3 = new MultipieceBlock();
                                foreach (MultipiecePart WireCache in checkwires.Parts)
                                {
                                    if (WireCache.MainBlock != checkwires && WireCache.MainBlock != null)
                                    {
                                        if (WireCache.name == "BarbedwireSetPiece1" || WireCache.name == "BarbedwirePiece1" || WireCache.name == "IcePiece1")
                                        {
                                            cache1 = WireCache.MainBlock;
                                            Log.LogInfo("cache1 created");
                                            Log.LogInfo(cache1);
                                        }
                                        if (WireCache.name == "BarbedwireSetPiece2" || WireCache.name == "BarbedwirePiece2" || WireCache.name == "IcePiece2")
                                        {
                                            cache2 = WireCache.MainBlock;
                                            Log.LogInfo("cache2 created");
                                            Log.LogInfo(cache2);
                                        }
                                        if (WireCache.name == "BarbedwireSetPiece3" || WireCache.name == "BarbedwirePiece3" || WireCache.name == "IcePiece3")
                                        {
                                            cache3 = WireCache.MainBlock;
                                            Log.LogInfo("cache3 created");
                                            Log.LogInfo(cache3);
                                        }
                                    }
                                }
                                Log.LogInfo("hello");
                                Log.LogInfo(Wire.IsSaveable);
                                Log.LogInfo(Wire.MainBlock);
                                Log.LogInfo(Wire.MainBlock.gameObject);
                                var newmain = Instantiate(Wire.MainBlock.gameObject);
                                Log.LogInfo("cloned");
                                foreach (MultipiecePart Wire2 in checkwires.Parts)
                                {
                                    Log.LogInfo("loop 2");
                                    Transform Parent2 = Wire2.transform.parent;
                                    if (Parent2 != null)
                                    {
                                        Log.LogInfo("parent 2");
                                        if (cache1 != null && (Wire2.name == "BarbedwireSetPiece1" || Wire2.name == "BarbedwirePiece1" || Wire2.name == "IcePiece1"))
                                        {
                                            Wire2.MainBlock = cache1;
                                            Log.LogInfo("cache1");
                                            Log.LogInfo(cache1);
                                        }
                                        else if (cache2 != null && (Wire2.name == "BarbedwireSetPiece2" || Wire2.name == "BarbedwirePiece2" || Wire2.name == "IcePiece2"))
                                        {
                                            Wire2.MainBlock = cache2;
                                            Log.LogInfo("cache2");
                                            Log.LogInfo(cache2);
                                        }
                                        else if (cache3 != null && (Wire2.name == "BarbedwireSetPiece3" || Wire2.name == "BarbedwirePiece3" || Wire2.name == "IcePiece3"))
                                        {
                                            Wire2.MainBlock = cache3;
                                            Log.LogInfo("cache3");
                                            Log.LogInfo(cache3);
                                        }
                                        else
                                        {
                                            Wire2.MainBlock = checkwires;
                                            Log.LogInfo("hello");
                                        }
                                    }
                                }
                                Log.LogInfo("cloned wireparent");
                                if (mode == 1)
                                {
                                    Wire.originalSubElementName = "BarbedwireSetPiece2";
                                }
                                else if (mode == 2)
                                {
                                    Wire.originalSubElementName = "BarbedwirePiece2";
                                }
                                else if (mode == 3)
                                {
                                    Wire.originalSubElementName = "IcePiece2";
                                }
                                else if (mode == 4)
                                {
                                    Wire.originalSubElementName = "BarbedwirePiece";
                                }
                                Vector3 cachedcords = Wire.transform.position;
                                foreach (MultipiecePart clonedwire in newmain.GetComponentsInChildren<MultipiecePart>())
                                {
                                    Log.LogInfo("destroying");
                                    clonedwire.MainBlock = null;
                                    clonedwire.transform.parent = null;
                                    clonedwire.IsSaveable = false;
                                    clonedwire.transform.position = new Vector3(0, -1000);
                                }
                                Wire.transform.position = cachedcords;
                                Wire.IsSaveable = true;
                                Log.LogInfo("did it check");
                                MultipieceBlock newmaincomp = newmain.GetComponent<MultipieceBlock>();
                                newmaincomp.Active = true;
                                newmaincomp.placed = true;
                                newmaincomp.ToPlayMode();
                                newmaincomp.OriginalPosition = Wire.transform.position;
                                if (mode == 1)
                                {
                                    newmaincomp.SetColor(Wire.CustomColor);
                                }
                                Wire.MainBlock = newmaincomp;
                                Wire.transform.parent = newmaincomp.transform;
                                Log.LogInfo("full");
                            }
                        }
                    }
                }
                continue;
            }
            foreach (Placeable block in staticblocks)
            {
                Log.LogInfo("oooh you're staaatttiiiiicccccccc");
                Log.LogInfo(block);
                Log.LogInfo(block.Placed);
                if (block.IsSaveable == false && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    Log.LogInfo("Continue");
                    continue;
                }
                block.OriginalPosition = block.transform.position;
                block.OriginalRotation = block.transform.rotation;
            }
            foreach (Placeable block in block3)
            {
                if (block.IsSaveable == false && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    Log.LogInfo("Continue2");
                    continue;
                }
                if (block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    block.ID = OverwrittenID;
                    OverwrittenID += 2;
                    Log.LogInfo(block.ID);
                    Log.LogInfo(block.Name);
                }
            }
            timer.Stop();
            Log.LogInfo($"Full Fixed Level Saving Patch done in {timer.ElapsedMilliseconds} ms (Verbose enabled! Timings inflated)");
        }
        static void FixedLevelSaving(bool overwrite = true, bool forcefix = false)
        {
            if (!InFreeplayMode() && !InVersusMode()) return;
            if (OverwriteButton != null)
            {
                OverwriteButton.GetComponent<TabletButton>().SetDisabled(overwrite);
                OverwriteButton.GetComponentInChildren<Text>().fontSize = 48;
                ApplyFixButton.GetComponent<TabletButton>().SetDisabled(overwrite);
                ApplyFixButton.GetComponentInChildren<Text>().fontSize = 48;
            }
            if ((LegacyMode.Value || (Multiplayer() && Mode.Value)) && forcefix == false)
            {
                if (InVersusMode())
                {
                    foreach (Placeable block in Placeable.AllPlaceables)
                    {
                        if (block.Placed == false) return;
                        if (block.Name == "Barbed Wire")
                        {
                            if (block.transform.parent == null) 
                            {
                                block.OriginalPosition = block.transform.position;
                                block.OriginalRotation = block.transform.rotation;
                            }
                            else if (block.transform.parent.GetComponent<CrumblingBlock>().falling == true)
                            {
                                block.IsSaveable = false;
                                continue;
                            }
                        }
                        if (BlockBugFix.Value && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                        {
                            block.ID = OverwrittenID;
                            OverwrittenID += 2;
                        }
                    }
                    return;
                }
                ActiveBlock[] array = GameObject.FindObjectsOfType<ActiveBlock>();
                for (int i = 0; i < array.Length; i++)
                {
                    if (array[i].Placed)
                    {
                        array[i].Reset();
                    }
                }
                foreach (Placeable block in Placeable.AllPlaceables)
                {
                    if (block.Placed == false) return;
                    block.OriginalPosition = block.transform.position;
                    block.OriginalRotation = block.transform.rotation;
                    if (BlockBugFix.Value && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                    {
                        block.ID = OverwrittenID;
                        OverwrittenID += 2;
                    }
                }
                return;
            }
            if (!Mode.Value) return;
            // if (InFreeplayMode()) {
            // var fp = GameObject.Find("FreePlayController(Clone)");
            // comp = fp.GetComponent<QuickSaver>();
            // current = comp.GetCurrentXmlSnapshot(false);
            // }
            System.Diagnostics.Stopwatch timer = new System.Diagnostics.Stopwatch();
            timer.Start();
            List<Placeable> block3 = new List<Placeable> { };
            List<Placeable> staticblocks = new List<Placeable> { };
            List<Placeable> allwires = new List<Placeable> { };
            bool hasflag = false;
            foreach (Placeable block2 in Placeable.AllPlaceables)
            {
                block3.Add(block2);
                if (block2.Name == "Goal Block")
                {
                    hasflag = true;
                }
                if (block2.transform.GetComponent<ActiveBlock>() == null)
                {
                    if (block2.transform.GetComponent<MovingLevelBlock>() == null && block2.transform.GetComponent<TreadmillPart>() == null)
                    {
                        staticblocks.Add(block2);
                    }
                }
                else
                {
                    if (block2.transform.GetComponent<MultipiecePart>() == null)
                    {
                        allwires.Add(block2);
                    }
                }
            }
            if (hasflag == false) return;
            if (InFreeplayMode())
            {
                ActiveBlock[] array2 = GameObject.FindObjectsOfType<ActiveBlock>();
                for (int i = 0; i < array2.Length; i++)
                {
                    if (array2[i].Placed)
                    {
                        array2[i].Reset();
                    }
                }
            }
            foreach (Placeable wire in allwires)
            {
                if (!wire.Placed) continue;
                if (wire.Name == "Barbed Wire x3 Setpiece" || wire.Name == "Barbed Wire x3" || wire.Name == "Barbed Wire x2" || wire.Name == "Barbed Wire x1" || wire.Name == "Triple Ice")
                {
                    int mode = 1;
                    if (wire.Name == "Barbed Wire x3" || wire.Name == "Barbed Wire x2")
                    {
                        mode = 2;
                    }
                    else if (wire.Name == "Triple Ice")
                    {
                        mode = 3;
                    }
                    else if (wire.Name == "Barbed Wire x1")
                    {
                        mode = 4;
                    }
                    var checkwires = wire.GetComponent<MultipieceBlock>();
                    var crumble = true;
                    foreach (MultipiecePart Wire in checkwires.Parts)
                    {
                        if (Wire.transform.parent == null) continue;
                        Transform Parent = Wire.transform.parent;
                        if (Parent.GetComponent<CrumblingBlock>())
                        {
                            Wire.scoreboard = true;
                        }
                    }
                    foreach (MultipiecePart Wire in checkwires.Parts)
                    {
                        if (Wire.scoreboard) continue;
                        else
                        {
                            crumble = false;
                        }
                    }
                    if (crumble == true)
                    {
                        continue;
                    }
                    if (checkwires.Parts.Length == 1)
                    {
                        if (mode == 1)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwireSetPiece2";
                        }
                        else if (mode == 2)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwirePiece2";
                        }
                        else if (mode == 3)
                        {
                            checkwires.Parts[0].originalSubElementName = "IcePiece2";
                        }
                        else if (mode == 4)
                        {
                            checkwires.Parts[0].originalSubElementName = "BarbedwirePiece";
                        }
                        checkwires.OriginalPosition = checkwires.Parts[0].transform.position;
                    }
                    else
                    {
                        foreach (MultipiecePart Wire in checkwires.Parts)
                        {
                            if (!Wire.IsSaveable)
                            {
                                continue;
                            }
                            if (Wire.scoreboard)
                            {
                                continue;
                            }
                            Transform Parent = Wire.transform.parent;
                            if (Parent == null || Parent == wire.transform)
                            {
                                MultipieceBlock cache1 = new MultipieceBlock();
                                MultipieceBlock cache2 = new MultipieceBlock();
                                MultipieceBlock cache3 = new MultipieceBlock();
                                foreach (MultipiecePart WireCache in checkwires.Parts)
                                {
                                    if (WireCache.MainBlock != checkwires && WireCache.MainBlock != null)
                                    {
                                        if (WireCache.name == "BarbedwireSetPiece1" || WireCache.name == "BarbedwirePiece1" || WireCache.name == "IcePiece1")
                                        {
                                            cache1 = WireCache.MainBlock;
                                        }
                                        if (WireCache.name == "BarbedwireSetPiece2" || WireCache.name == "BarbedwirePiece2" || WireCache.name == "IcePiece2")
                                        {
                                            cache2 = WireCache.MainBlock;
                                        }
                                        if (WireCache.name == "BarbedwireSetPiece3" || WireCache.name == "BarbedwirePiece3" || WireCache.name == "IcePiece3")
                                        {
                                            cache3 = WireCache.MainBlock;
                                        }
                                    }
                                }
                                var newmain = Instantiate(Wire.MainBlock.gameObject);
                                foreach (MultipiecePart Wire2 in checkwires.Parts)
                                {
                                    Transform Parent2 = Wire2.transform.parent;
                                    if (Parent2 != null)
                                    {
                                        if (cache1 != null && (Wire2.name == "BarbedwireSetPiece1" || Wire2.name == "BarbedwirePiece1" || Wire2.name == "IcePiece1"))
                                        {
                                            Wire2.MainBlock = cache1;
                                        }
                                        else if (cache2 != null && (Wire2.name == "BarbedwireSetPiece2" || Wire2.name == "BarbedwirePiece2" || Wire2.name == "IcePiece2"))
                                        {
                                            Wire2.MainBlock = cache2;
                                        }
                                        else if (cache3 != null && (Wire2.name == "BarbedwireSetPiece3" || Wire2.name == "BarbedwirePiece3" || Wire2.name == "IcePiece3"))
                                        {
                                            Wire2.MainBlock = cache3;
                                        }
                                        else
                                        {
                                            Wire2.MainBlock = checkwires;
                                        }
                                    }
                                }
                                if (mode == 1)
                                {
                                    Wire.originalSubElementName = "BarbedwireSetPiece2";
                                }
                                else if (mode == 2)
                                {
                                    Wire.originalSubElementName = "BarbedwirePiece2";
                                }
                                else if (mode == 3)
                                {
                                    Wire.originalSubElementName = "IcePiece2";
                                }
                                else if (mode == 4)
                                {
                                    Wire.originalSubElementName = "BarbedwirePiece";
                                }
                                Vector3 cachedcords = Wire.transform.position;
                                foreach (MultipiecePart clonedwire in newmain.GetComponentsInChildren<MultipiecePart>())
                                {
                                    clonedwire.MainBlock = null;
                                    clonedwire.transform.parent = null;
                                    clonedwire.IsSaveable = false;
                                    clonedwire.transform.position = new Vector3(0, -1000);
                                }
                                Wire.transform.position = cachedcords;
                                Wire.IsSaveable = true;
                                MultipieceBlock newmaincomp = newmain.GetComponent<MultipieceBlock>();
                                newmaincomp.Active = true;
                                newmaincomp.placed = true;
                                newmaincomp.ToPlayMode();
                                newmaincomp.OriginalPosition = Wire.transform.position;
                                if (mode == 1)
                                {
                                    newmaincomp.SetColor(Wire.CustomColor);
                                }
                                Wire.MainBlock = newmaincomp;
                                Wire.transform.parent = newmaincomp.transform;
                            }
                        }
                    }
                }
                continue;
            }
            foreach (Placeable block in staticblocks)
            {
                if (block.IsSaveable == false && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    continue;
                }
                block.OriginalPosition = block.transform.position;
                block.OriginalRotation = block.transform.rotation;
            }
            foreach (Placeable block in block3)
            {
                if (block.IsSaveable == false && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    continue;
                }
                if (block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                {
                    block.ID = OverwrittenID;
                }
            }
            timer.Stop();
            Log.LogInfo($"Full Fixed Level Saving Patch done in {timer.ElapsedMilliseconds} ms");
        }
        private async Task SaveLevel()
        {
            Log.LogInfo("Attempting To save");
            if (playernames == "" || Date == "")
            {
                SetAutoName();
            }
            if (InFreeplayMode())
            {
                if (FastSave.Value)
                {
                    foreach (Placeable block in Placeable.AllPlaceables)
                    {
                        if (block.Placed == false) continue;
                        if (block.Name == "Barbed Wire" && block.transform.parent == null)
                        {
                            block.OriginalPosition = block.transform.position;
                            block.OriginalRotation = block.transform.rotation;
                        }
                        if (BlockBugFix.Value && block.Name != "Goal Block" && block.Name != "Start Plank" && block.Name != "SetPiece_InvisibleWall" && block.Name != "SetPiece_DeathPit")
                        {
                            block.ID = OverwrittenID;
                            OverwrittenID += 2;
                        }
                    }
                }
                else
                {
                    FixedLevelSaving(false);
                    if (FreeplayOverwrite.Value)
                    {
                        if (!GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace())
                        {
                            Log.LogInfo("Cannot overwrite an online level with auto saving");
                            if (Verbose.Value) Log.LogInfo(GameState.GetInstance().currentSnapshotInfo.snapshotCode);
                            if (Verbose.Value) Log.LogInfo(GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace());
                        }
                        else if (GameState.GetInstance().currentSnapshotInfo.snapshotName.IsNullOrWhiteSpace() || !CheckLevelFile())
                        {
                            Log.LogInfo("Cannot overwrite nothing");
                            if (Verbose.Value) Log.LogInfo(GameState.GetInstance().currentSnapshotInfo.snapshotName);
                            if (Verbose.Value) Log.LogInfo(GameState.GetInstance().currentSnapshotInfo.snapshotName.IsNullOrWhiteSpace());
                            if (Verbose.Value) Log.LogInfo(CheckLevelFile("None", true));
                        }
                        else
                        {
                            OverwriteSave(false);
                            return;
                        }
                    }
                }
            }
            QuickSaver quickSaver = LobbyManager.instance.CurrentGameController.GetComponent<QuickSaver>();
            bool saveMEEEE = false;
            if (Modifiers.instance.GetCurrentModifierListString(false) != I2.Loc.ScriptLocalization.Modifiers.None) saveMEEEE = true;
            XmlDocument currentXmlSnapshot = quickSaver.GetCurrentXmlSnapshot(saveMEEEE);
            byte[] compressedBytes = await Task.Run(() => QuickSaver.GetCompressedBytesFromXmlDoc(currentXmlSnapshot));
            if (Verbose.Value) Log.LogInfo(AutoLevelName);
            File.WriteAllBytes(AutoLevelName, compressedBytes);
            Log.LogInfo("Level Saved");
            quickSaver.SaveLocalThumbnail(QuickSaver.GetSnapshotNameWithoutSuffix(Path.GetFileNameWithoutExtension(AutoLevelName)));
            if ((!FastAutoSave.Value && (cachedplayers == playernames)) || (FastAutoSave.Value && cachedplayers == playernames && cachedrounds == RoundCheck(true) && InVersusMode()) && OldLevelName != AutoLevelName)
            {
                if (cacheddate == Date)
                {
                    File.Delete(OldLevelName);
                    Log.LogInfo("Deleted old level");
                }
            }
            OldLevelName = AutoLevelName;
            cacheddate = Date;
            cachedplayers = playernames;
            cachedrounds = RoundCheck(true);
            Log.LogInfo("Set Old Level Data");
            if (InFreeplayMode() && FreeplayNotification.Value)
            {
                UserMessageManager.Instance.UserMessage("Level Saved", 1f, UserMessageManager.UserMsgPriority.lo, false);
            }
        }
        private void SetAutoName()
        {
            if (playernames == "" || InFreeplayMode())
            {
                LobbyPlayer[] array = LobbyManager.instance.GetLobbyPlayers().ToArray();
                playernames = "";
                for (int i = 0; i < array.Length; i++)
                {
                    playernames += array[i].NetworkplayerName + " & ";
                    if (Verbose.Value) Log.LogInfo(playernames);
                }
                string[] illegalcharacters = { ":", "<", ">", "/", "\\", "\"", "?", "|" };
                foreach (var c in illegalcharacters)
                {
                    playernames = playernames.Replace(c, "_");
                }
                playernames = playernames.Substring(0, playernames.Length - 2);
            }
            string FilteredLevelName = GameState.GetInstance().currentSnapshotInfo.snapshotName;
            string[] illegalcharacters2 = { ":", "<", ">", "/", "\\", "\"", "?", "|" };
            foreach (var c in illegalcharacters2)
            {
                FilteredLevelName = FilteredLevelName.Replace(c, "_");
            }
            string ShortLevelName = "";
            if (FilteredLevelName.Length > 30)
            {
                ShortLevelName = FilteredLevelName.Substring(0, 25) + "...";
            }
            string playernamesbackup = "";
            if (playernames.Length >= 40)
            {
                string f = playernames[37].ToString();
                string g = playernames[38].ToString();
                string h = playernames[39].ToString();
                if (f == " " && g == "v" && h == "s")
                {
                    if (Verbose.Value) Log.LogInfo("meow  :3c");
                    if (Verbose.Value) Log.LogInfo("mrrrrrrp! ^^"); 
                    if (Verbose.Value) Log.LogInfo("mrow :3");
                    if (Verbose.Value) Log.LogInfo("nyaaa~");
                    playernamesbackup = playernames.Substring(0, 36) + "... ";
                }
                else if (f == "v" && g == "s" && h == " ")
                {
                    playernamesbackup = playernames.Substring(0, 35) + "... ";
                }
                else if (f != " " && g == " " && h == "v")
                {
                    playernamesbackup = playernames.Substring(0, 37) + "... ";
                }
                else if (h == "&" && g == " ")
                {
                    playernamesbackup = playernames.Substring(0, 37) + "... ";
                }
                else if (h == " " && g != " ")
                {
                    playernamesbackup = playernames.Substring(0, 38) + "... ";
                }
                else if (h == " " && g == " " && f != " ")
                {
                    playernamesbackup = playernames.Substring(0, 37) + "... ";
                }
                else if (h == " " && g == " " && f == " ")
                {
                    playernamesbackup = playernames.Substring(0, 36) + "... ";
                }
                else
                {
                    playernamesbackup = playernames.Substring(0, 39) + "... ";
                }
            }
            if (InVersusMode())
            {
                Log.LogInfo("SetAutoName for Party");
                if (!FastAutoSave.Value)
                {
                    string Rounds = RoundCheck(false);
                    if (Rounds != "1" && !RoundNameFormat.Value)
                    {
                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "Rounds Left=" + Rounds + " (" + Date + ").v.snapshot";
                        if (AutoLevelName.Length >= charlimit)
                        {
                            if (!playernamesbackup.IsNullOrWhiteSpace())
                            {
                                AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "Rounds Left=" + Rounds + " (" + Date + ").v.snapshot";
                            }
                        }
                    }
                    else if (Rounds != "1" && RoundNameFormat.Value)
                    {
                        Rounds = RoundCheck(true);
                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "Round " + Rounds + " (" + Date + ").v.snapshot";
                        if (AutoLevelName.Length >= charlimit)
                        {
                            if (!playernamesbackup.IsNullOrWhiteSpace())
                            {
                                AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "Round " + Rounds + " (" + Date + ").v.snapshot";
                            }
                        }
                    }
                    else
                    {
                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "in " + FilteredLevelName + " (" + Date + ").v.snapshot";
                        if (AutoLevelName.Length >= charlimit)
                        {
                            if (playernames.Length > FilteredLevelName.Length)
                            {
                                if (!playernamesbackup.IsNullOrWhiteSpace())
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + FilteredLevelName + " (" + Date + ").v.snapshot";
                                    if (AutoLevelName.Length >= charlimit)
                                    {
                                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + ShortLevelName + " (" + Date + ").v.snapshot";
                                    }
                                }
                            }
                            else
                            {
                                if (!ShortLevelName.IsNullOrWhiteSpace())
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "in " + ShortLevelName + " (" + Date + ").v.snapshot";
                                    if (AutoLevelName.Length >= charlimit)
                                    {
                                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + ShortLevelName + " (" + Date + ").v.snapshot";
                                    }
                                }
                            }
                        }
                    }
                }
                else
                {
                    string Rounds = RoundCheck(false);
                    if (Rounds != "1" && RoundNameFormat.Value)
                    {
                        Rounds = RoundCheck(true);
                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "in " + FilteredLevelName + " (Round " + Rounds + ") (" + Date + ").v.snapshot";
                        if (AutoLevelName.Length >= charlimit)
                        {
                            if (playernames.Length > FilteredLevelName.Length)
                            {
                                if (!playernamesbackup.IsNullOrWhiteSpace())
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + FilteredLevelName + " (Round " + Rounds + ") (" + Date + ").v.snapshot";
                                    if (AutoLevelName.Length >= charlimit)
                                    {
                                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + ShortLevelName + " (Round " + Rounds + ") (" + Date + ").v.snapshot";
                                    }
                                }
                            }
                            else
                            {
                                if (!ShortLevelName.IsNullOrWhiteSpace())
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "in " + ShortLevelName + " (Round " + Rounds + ") (" + Date + ").v.snapshot";
                                    if (AutoLevelName.Length >= charlimit)
                                    {
                                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + ShortLevelName + " (Round " + Rounds + ") (" + Date + ").v.snapshot";
                                    }
                                }
                            }
                        }
                    }
                    else if (Rounds != "1" && !RoundNameFormat.Value)
                    {
                        Rounds = RoundCheck(true);
                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "in " + FilteredLevelName + " (Rounds Left=" + Rounds + ") (" + Date + ").v.snapshot";
                        if (AutoLevelName.Length >= charlimit)
                        {
                            if (playernames.Length > FilteredLevelName.Length)
                            {
                                if (!playernamesbackup.IsNullOrWhiteSpace())
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + FilteredLevelName + " (Rounds Left=" + Rounds + ") (" + Date + ").v.snapshot";
                                    if (AutoLevelName.Length >= charlimit)
                                    {
                                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + ShortLevelName + " (Rounds Left=" + Rounds + ") (" + Date + ").v.snapshot";
                                    }
                                }
                            }
                            else
                            {
                                if (!ShortLevelName.IsNullOrWhiteSpace())
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "in " + ShortLevelName + " (Rounds Left=" + Rounds + ") (" + Date + ").v.snapshot";
                                    if (AutoLevelName.Length >= charlimit)
                                    {
                                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + ShortLevelName + " (Rounds Left=" + Rounds + ") (" + Date + ").v.snapshot";
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "in " + FilteredLevelName + " (" + Date + ").v.snapshot";
                        if (AutoLevelName.Length >= charlimit)
                        {
                            if (playernames.Length > FilteredLevelName.Length)
                            {
                                if (!playernamesbackup.IsNullOrWhiteSpace())
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + FilteredLevelName + " (" + Date + ").v.snapshot";
                                    if (AutoLevelName.Length >= charlimit)
                                    {
                                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + ShortLevelName + " (" + Date + ").v.snapshot";
                                    }
                                }
                            }
                            else
                            {
                                if (!ShortLevelName.IsNullOrWhiteSpace())
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "in " + ShortLevelName + " (" + Date + ").v.snapshot";
                                    if (AutoLevelName.Length >= charlimit)
                                    {
                                        AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "in " + ShortLevelName + " (" + Date + ").v.snapshot";
                                    }
                                }
                            }
                        }
                    }
                }
                if (Verbose.Value) Log.LogInfo(AutoLevelName);
            }
            else if (InFreeplayMode())
            {
                Log.LogInfo("SetAutoName for Freeplay");
                if (DateFormat.Value == DateFormats.YYYYMMDD)
                {
                    Date = $"{DateTime.Now:yyyy.MM.dd HH.mm}";
                }
                else if (DateFormat.Value == DateFormats.MMDDYYYY)
                {
                    Date = $"{DateTime.Now:MM.dd.yyyy HH.mm}";
                }
                else if (DateFormat.Value == DateFormats.DDMMYYYY)
                {
                    Date = $"{DateTime.Now:dd.MM.yyyy HH.mm}";
                }
                if (GameState.GetInstance().currentSnapshotInfo.snapshotName != "")
                {
                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "Building in " + FilteredLevelName + " (" + Date + ").v.snapshot";
                    if (AutoLevelName.Length >= charlimit)
                    {
                        if (playernames.Length > FilteredLevelName.Length)
                        {
                            if (!playernamesbackup.IsNullOrWhiteSpace())
                            {
                                AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "Building in " + FilteredLevelName + " (" + Date + ").v.snapshot";
                                if (AutoLevelName.Length >= charlimit)
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "Building in " + ShortLevelName + " (" + Date + ").v.snapshot";
                                }
                            }
                        }
                        else
                        {
                            if (!ShortLevelName.IsNullOrWhiteSpace())
                            {
                                AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "Building in " + FilteredLevelName + " (" + Date + ").v.snapshot";
                                if (AutoLevelName.Length >= charlimit)
                                {
                                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "Building in " + ShortLevelName + " (" + Date + ").v.snapshot";
                                }
                            }
                        }
                    }
                }
                else
                {
                    AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernames + "Building in a Blank Level" + " (" + Date + ").v.snapshot";
                    if (AutoLevelName.Length >= charlimit)
                    {
                        if (playernames.Length > FilteredLevelName.Length)
                        {
                            if (!playernamesbackup.IsNullOrWhiteSpace())
                            {
                                AutoLevelName = QuickSaver.LocalSavesFolder + "/" + playernamesbackup + "Building in a Blank Level" + " (" + Date + ").v.snapshot";
                            }
                        }
                    }
                }
            }
            if (Verbose.Value) Log.LogInfo(playernames);
        }
        private string SetImageLocation()
        {
            PreciseDate = $"{DateTime.Now:yyyy.MM.dd HH.mm.ss}";
            return ScreenshotFolder + $"\\{PreciseDate}.jpg";
        }
        public byte[] ScreenshotLevel(bool save = true)
        {
            float PixelPerBlock = CheckBlockPixel();
            int res = CheckRes();
            if (save == false)
            {
                if (res > 4096) res = 4096;
                if (PixelPerBlock > 100) PixelPerBlock = 100;
            }
            byte[] imageBytes = null;
            QuickSaver component = LobbyManager.instance.CurrentGameController.GetComponent<QuickSaver>();
            Texture2D texture2D;
            texture2D = component.GetCurrentSceneScreenshotHighRes(PixelPerBlock, false, false, res, res);
            int compress = Mathf.Clamp((100 - Compression.Value), 1, 100);
            imageBytes = texture2D.EncodeToJPG(compress);
            UnityEngine.Object.Destroy(texture2D);
            string Location = SetImageLocation();
            try
            {
                if (save == true)
                {
                    File.WriteAllBytes(Location, imageBytes);
                    UserMessageManager.Instance.UserMessage("Level Image Saved");
                }
                string LevelName = "";
                if (!GameState.GetInstance().currentSnapshotInfo.snapshotName.NullOrEmpty())
                {
                    LevelName = GameState.GetInstance().currentSnapshotInfo.snapshotName;
                }
                else
                {
                    Dictionary<string, int> snapshotSequenceNumbers = StatTracker.Instance.GetSaveFileDataForMainUser().snapshotSequenceNumbers;
                    int num = snapshotSequenceNumbers["BlankLevel"];
                    LevelName = "BlankLevel." + num;
                }
                if (save == true)
                {
                    if (ImageQuality.Value == ImgurQuality.High || ImageQuality.Value == ImgurQuality.Ultra)
                    {
                        pendingexplorer = true;
                    }
                    else
                    {
                        AddSteamScreenshot(Location, LevelName);
                    }
                }
            }
            catch { Log.LogInfo(Location); UserMessageManager.Instance.UserMessage("Unable to create a screenshot"); }
            if (save == true)
            {
                return null;
            }
            else
            {
                return imageBytes;
            }
        }
        [HarmonyPatch(typeof(GameEventManager), nameof(GameEventManager.SendEvent))]
        static class AutoLevelSavingStart
        {
            static void Postfix(object e)
            {
                if (!AutoSave.Value && !FreePlayAutoSave.Value) return;
                // if (e is EndPhaseEvent && starting == true)
                // {
                //     starting = false;
                // }
                if (!InVersusMode()) return;
                else if (e is StartPhaseEvent && Playing() && AutoSave.Value)
                {
                    if (!nnproofautosave)
                    {
                        if (messagednn == false)
                        {
                            UserMessageManager.instance.UserMessage("Cannot start Party AutoSave mid-game!", 3f, UserMessageManager.UserMsgPriority.lo, false);
                            messagednn = true;
                        }
                        return;
                    }
                    PendingSave = true;
                    Log.LogInfo("Triggering An Auto Save For Party");
                }
            }
        }
        [HarmonyPatch(typeof(GameControl), nameof(GameControl.Start))]
        static class WarnUser
        {
            async static void Postfix()
            {
                if (Multiplayer() && InFreeplayMode())
                {
                    if (Warning.Value && Mode.Value)
                    {
                        UserMessageManager.instance.UserMessage("BetterSave Warning: BetterSave cannot apply a permanent floating wires fix in a multiplayer freeplay lobby without reloading", 8f, UserMessageManager.UserMsgPriority.lo, false);
                        await Task.Delay(8100);
                        UserMessageManager.instance.UserMessage("BetterSave Warning: if you're the host, please use the Fix & Reload button to apply permanent floating wires fix before uploading your map", 8f, UserMessageManager.UserMsgPriority.lo, false);
                    }
                }
            }
        }
        [HarmonyPatch(typeof(GameControl), nameof(GameControl.SetupStart))]
        public static class altspawnstartpatch
        {
            static void Prefix(GameControl __instance)
            {
                if (InFreeplayMode())
                {
                    FreeControl = (FreePlayControl) __instance;
                }
                if (InChallengeMode())
                {
                    Chall = (ChallengeControl) __instance;
                }
                if (!AutoSave.Value && !FreePlayAutoSave.Value) return;
                // starting = true;
                if (InVersusMode())
                {
                    //     VersusControl = (VersusControl) __instance;
                    nnproofautosave = false;
                    messagednn = false;
                    WaitForFix = true;
                    FixedSavingAtStart();
                }
            }
        }
        [HarmonyPatch(typeof(VersusControl), nameof(VersusControl.SetupPartyBoxForRound))]
        static class WaituntilThis
        {
            static void Postfix()
            {
                if (WaitForFix)
                {
                    WaitForFix = false;
                    if (Verbose.Value) Log.LogInfo("yea");
                }
            }
        }
        [HarmonyPatch(typeof(TabletButton), nameof(TabletButton.SetDisabled))]
        static class EnableItBackNOWWWWW
        {
            static void Prefix(TabletButton __instance, ref bool disabled)
            {
                if (__instance.name == "Loaded Level")
                {
                    disabled = false;
                }
            }
        }
        [HarmonyPatch(typeof(TabletPlayButtonController), nameof(TabletPlayButtonController.DisablePlayButtons))]
        static class EnableItBackAGAAINNNNNNN
        {
            static void Prefix(TabletPlayButtonController __instance)
            {
                if (Verbose.Value) Log.LogInfo("hello12");
                if (__instance.transform.parent.name == "OtherContainer")
                {
                    if (Verbose.Value) Log.LogInfo("hello1");
                    __instance.EnablePlayButtons();
                    _ = TryAgain(__instance);
                }
            }
        }
        static async Task TryAgain(TabletPlayButtonController TheButtonmn)
        {
            var count = 0;
            while (true)
            {
                if (TheButtonmn.isActiveAndEnabled)
                {
                    count += 1;
                }
                else
                {
                    count = 0;
                }
                if (count >= 3) return;
                await Task.Delay(20);
                if (Verbose.Value) Log.LogInfo("okay so this might hurt but I WILL need to disable you, I promise it's for a good cause");
                TheButtonmn.EnablePlayButtons();
            }
        }
        [HarmonyPatch(typeof(FeaturedQuickInfoPane), nameof(FeaturedQuickInfoPane.SetLocalSaveInfo))]
        static class t
        {
            async static void Postfix(FeaturedQuickInfoPane __instance)
            {
                if (NewStats == false)
                {
                    Transform ParentRightPage = __instance.PlayCount.transform.parent;
                    GameObject Playtime = Instantiate(__instance.attemptsText.transform.gameObject);
                    Playtime.name = "Playtime Tracker";
                    Playtime.transform.SetParent(ParentRightPage);
                    Playtime.transform.localScale = new Vector3(1,1,1);
                    Playtime.transform.rotation = new Quaternion(0,0,0,0);
                    Playtime.GetComponent<Text>().alignment = TextAnchor.MiddleRight;
                    PlaytimeText = Playtime.GetComponent<Text>();
                    PlaytimeObject = Playtime;
                    Transform ParentLeftPage = __instance.attemptsText.transform.parent;
                    GameObject Pattempts = Instantiate(__instance.attemptsText.transform.gameObject);
                    int AttemptINT = __instance.attemptsText.transform.GetSiblingIndex();
                    Pattempts.name = "Pattempts";
                    Pattempts.transform.SetParent(ParentLeftPage);
                    Pattempts.transform.localScale = new Vector3(1,1,1);
                    Pattempts.transform.rotation = new Quaternion(0,0,0,0);
                    Pattempts.transform.SetSiblingIndex(AttemptINT += 1);
                    PersonalAttemptsText = Pattempts.GetComponent<Text>();
                    PersonalAttemptsObject = Pattempts;
                    NewStats = true;
                }
                if (Verbose.Value) Log.LogInfo("hey its local");
                localpageenabled = true;
                PersonalAttemptsObject.SetActive(false);
                PlaytimeObject.SetActive(true);
                __instance.additionalInfoColumn.gameObject.SetActive(true);
                __instance.completedText.gameObject.SetActive(false);
                __instance.CodeButton.transform.parent.gameObject.SetActive(false);
                __instance.levelModsText.gameObject.SetActive(false);
                // if (__instance.noCoinsScoresContainer.childCount < 5) {
                //    __instance.LoadRecords(1, 5);
                //    while (true)
                //     {
                //         Log.LogInfo("waiting");
                //         if (__instance.noCoinsScoresContainer.childCount >= 5) break;
                //         await Task.Delay(100);
                //     }
                // }
                //
                // ADD I2.Loc.ScriptLocalization.Snapshot stuff
                __instance.highScoreColumn.gameObject.SetActive(true);
                var MainScoreParent = __instance.highScoreColumn.GetChild(0);
                ScoreBG = MainScoreParent.GetComponent<Image>();
                ScoreBG.enabled = false;
                MainScoreParent.GetChild(0).gameObject.SetActive(false);
                MainScoreParent.GetChild(2).gameObject.SetActive(false);
                MainScoreParent.GetChild(3).gameObject.SetActive(false);
                var scorecolumns = MainScoreParent.GetChild(1);
                scorecolumns.GetChild(0).GetChild(0).gameObject.SetActive(false);
                scorecolumns.GetChild(0).GetChild(1).gameObject.SetActive(false);
                scorecolumns.GetChild(1).GetChild(0).gameObject.SetActive(false);
                scorecolumns.GetChild(1).GetChild(1).gameObject.SetActive(false);
                scorecolumns.GetChild(0).GetChild(3).GetChild(0).gameObject.SetActive(false);
                scorecolumns.GetChild(0).GetChild(3).GetChild(1).gameObject.SetActive(false);
                scorecolumns.GetChild(1).GetChild(3).GetChild(0).gameObject.SetActive(false);
                scorecolumns.GetChild(1).GetChild(3).GetChild(1).gameObject.SetActive(false);
                try
                {
                    QuickSaver.FindLocalSaveFilenameWithoutExt(__instance.localLevelNameText.text, delegate (string filename)
                    {
                        if (Verbose.Value) Log.LogInfo(QuickSaver.LocalSavesFolder + "/" + filename + ".snapshot");
                        DateTime filecreation = File.GetCreationTimeUtc(QuickSaver.LocalSavesFolder + "/" + filename + ".snapshot");
                        DateTime currenttime = DateTime.UtcNow;
                        long unixFile = new DateTimeOffset(filecreation).ToUnixTimeSeconds();
                        long unixCurrent = new DateTimeOffset(currenttime).ToUnixTimeSeconds();
                        long timedifference = unixCurrent - unixFile;
                        if (Verbose.Value) Log.LogInfo($"{unixFile}, {unixCurrent}, {timedifference}");
                        if (Verbose.Value) Log.LogInfo($"{filecreation}, {currenttime}");
                        if (timedifference > -1)
                        {
                            var currentSnapshotInfo = UndergroundComputer.TimeToString(timedifference);
                            __instance.PublishedDate.text = "Created: " + currentSnapshotInfo;
                        }
                        else
                        {
                            __instance.PublishedDate.text = "Something went wrong..";
                        }
                    });
                }
                catch (Exception ex) { Log.LogInfo($"WHAT DID THEY DO TO MY CREATION DAAAAAAAATEEEEEEEEE NOOOOOOOOOOOOOOOOOOOOOOOO {ex}"); __instance.PublishedDate.text = "Something went terribly wrong.."; }
                await CheckLevelFiles(__instance.localLevelNameText.text);
                try
                {
                    if (!Directory.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text))
                    {
                        PlaytimeText.text = "Playtime: N/A";
                        __instance.attemptsText.text = "Attempts: N/A";
                        __instance.successesText.text = "Successes: N/A";
                        __instance.PlayCount.text = "Played: N/A time(s)";
                        scorecolumns.GetChild(0).GetChild(3).GetChild(2).GetComponent<Text>().text = "--:--.--";
                    }
                    else
                    {
                        if (Verbose.Value) Log.LogInfo(__instance.localLevelNameText.text);
                        if (Verbose.Value) Log.LogInfo(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\Attempts.txt");
                        int attemptnumb = 0;
                        string attemptchall = "0";
                        string attemptfp = "0";
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\ChallAttempts.txt"))
                        {
                            attemptchall = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\ChallAttempts.txt");
                        }
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\FreeplayAttempts.txt"))
                        {
                            attemptfp = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\FreeplayAttempts.txt");
                        }
                        int.TryParse(attemptchall, out int result1);
                        int.TryParse(attemptfp, out int result2);
                        attemptnumb = (result1 += result2);
                        string TotalAttSTR = I2.Loc.ScriptLocalization.Stats.Total + " " + I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Attempts.Substring(0, I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Attempts.Length - 3);
                        string AttSTR = I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Attempts.Substring(0, I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Attempts.Length - 3);
                        string SuccessSTR = I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Successes.Substring(0, I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Successes.Length - 10);
                        string PlayedSTR = I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Played + " ";
                        if (AttemptsDisplay.Value == BttemptsDispla.Full)
                        {
                            if (attemptnumb > 0)
                            {
                                __instance.attemptsText.text = TotalAttSTR + attemptnumb + "\nFreeplay Attempts: " + attemptfp + "\nChallenge Attempts: " + attemptchall + ")";
                            }
                            else
                            {
                                __instance.attemptsText.text = AttSTR + "N/A";
                            }
                        }
                        if (AttemptsDisplay.Value == BttemptsDispla.Compact)
                        {
                            if (attemptnumb > 0)
                            {
                                __instance.attemptsText.text = TotalAttSTR + attemptnumb + "\n(FP: " + attemptfp + "/CH: " + attemptchall + ")";
                            }
                            else
                            {
                                __instance.attemptsText.text = AttSTR + "N/A";
                            }
                        }
                        if (AttemptsDisplay.Value == BttemptsDispla.Simple)
                        {
                            if (attemptnumb > 0)
                            {
                                __instance.attemptsText.text = TotalAttSTR + attemptnumb + ")";
                            }
                            else
                            {
                                __instance.attemptsText.text = AttSTR + "N/A";
                            }
                        }
                        if (AttemptsDisplay.Value == BttemptsDispla.Simple_Challenge)
                        {
                            if (attemptnumb > 0)
                            {
                                __instance.attemptsText.text = AttSTR + attemptchall + ")";
                            }
                            else
                            {
                                __instance.attemptsText.text = AttSTR + "N/A";
                            }
                        }
                        int Playtimenumb = 0;
                        int PlaytimePaused = 0;
                        int PlaytimeTotal = 0;
                        string Playtimechall = "0";
                        string Playtimefp = "0";
                        string PausedPlaytimechall = "0";
                        string PausedPlaytimefp = "0";
                        string UnknownPlaytime = "0";
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\ChallengePlaytime.txt"))
                        {
                            Playtimechall = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\ChallengePlaytime.txt");
                        }
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\FreeplayPlaytime.txt"))
                        {
                            Playtimefp = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\FreeplayPlaytime.txt");
                        }
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\PausedChallengePlaytime.txt"))
                        {
                            PausedPlaytimechall = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\PausedChallengePlaytime.txt");
                        }
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\PausedFreeplayPlaytime.txt"))
                        {
                            PausedPlaytimefp = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\PausedFreeplayPlaytime.txt");
                        }
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\UnknownPlaytime.txt"))
                        {
                            UnknownPlaytime = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\UnknownPlaytime.txt");
                        }
                        int.TryParse(Playtimechall, out int PlaytimeResult1);
                        int.TryParse(Playtimefp, out int PlaytimeResult2);
                        int.TryParse(PausedPlaytimechall, out int PausedPlaytimeResult1);
                        int.TryParse(PausedPlaytimefp, out int PausedPlaytimeResult2);
                        int.TryParse(UnknownPlaytime, out int PlaytimeResult3);
                        Playtimenumb = (PlaytimeResult1 + PlaytimeResult2 + PlaytimeResult3);
                        PlaytimePaused = (PausedPlaytimeResult1 + PausedPlaytimeResult2);
                        PlaytimeTotal = (Playtimenumb + PlaytimePaused);
                        if (PlaytimeDisplay.Value == Playtime.Simple_Short)
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime;
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Simple_Medium) {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string paused = PlaytimeToText(PlaytimePaused);
                                string total = PlaytimeToText(PlaytimeTotal);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\n[Paused: " + paused + "]";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Simple_Long) {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string paused = PlaytimeToText(PlaytimePaused);
                                string total = PlaytimeToText(PlaytimeTotal);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\nPaused: " + paused + "\nTotal: " + total;
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Compact_Short) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1, true);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2, true);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\n(FP: " + FreeplayPlaytime + "/CH: " + ChallengePlaytime + ")";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Compact_Medium) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1, true);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2, true);
                                string paused = PlaytimeToText(PlaytimePaused, true);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\n(FP: " + FreeplayPlaytime + "/CH: " + ChallengePlaytime + ")\n[Paused: " + paused + "]";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Full_Short) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\nFreeplay: " + FreeplayPlaytime + "\nChallenge: " + ChallengePlaytime;
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Full_Medium) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2);
                                string paused = PlaytimeToText(PlaytimePaused);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\nFreeplay: " + FreeplayPlaytime + "\nChallenge: " + ChallengePlaytime + "\n[Paused: " + paused + "]";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Full_Long) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2);
                                string paused = PlaytimeToText(PlaytimePaused);
                                string total = PlaytimeToText(PlaytimeTotal);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\nFreeplay: " + FreeplayPlaytime + "\nChallenge: " + ChallengePlaytime + "\n[Paused: " + paused + "]\n[Total: " + total + "]";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        string succes = "0";
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\Success.txt"))
                        {
                            succes = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\Success.txt");
                        }
                        int therealsuces = int.Parse(succes);
                        float j = 0;
                        if (therealsuces > 0)
                        {
                            j = ((float)therealsuces / (float)result1) * 100;
                        }
                        int successrate = (int)Math.Round(j);
                        if (therealsuces > 0)
                        {
                            __instance.successesText.text = SuccessSTR + therealsuces + " (" + successrate + "%)";
                        }
                        else
                        {
                            __instance.successesText.text = SuccessSTR + "N/A";
                        }
                        string plays = "0";
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\Plays.txt"))
                        {
                            plays = File.ReadAllText(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\Plays.txt");
                        }
                        if (int.Parse(plays) > 0)
                        {
                            __instance.PlayCount.text = PlayedSTR + plays + " time(s)";
                        }
                        else
                        {
                            __instance.PlayCount.text = PlayedSTR + "N/A time(s)";
                        }
                        float besttime = -1;
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\Times.txt"))
                        {
                            var array = File.ReadAllLines(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\Times.txt");
                            {
                                for (int i = 0; i < array.Length; i++)
                                {
                                    float t = float.Parse(array[i]);
                                    if (t > 0)
                                    {
                                        if (t < besttime || besttime == -1)
                                        {
                                            besttime = t;
                                        }
                                    }
                                }
                            }
                        }
                        if (besttime > 0)
                        {
                            scorecolumns.GetChild(0).GetChild(3).GetChild(2).GetComponent<Text>().text = HighscoreDisplayEntry.GetTimeString(besttime);
                        }
                        else
                        {
                            scorecolumns.GetChild(0).GetChild(3).GetChild(2).GetComponent<Text>().text = "--:--.--";
                        }
                        float besttimeFC = -1;
                        if (File.Exists(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\FCTimes.txt"))
                        {
                            var array = File.ReadAllLines(LocalSavesFolder + "\\" + __instance.localLevelNameText.text + "\\FCTimes.txt");
                            {
                                for (int i = 0; i < array.Length; i++)
                                {
                                    float t = float.Parse(array[i]);
                                    if (t > 0)
                                    {
                                        if (t < besttimeFC || besttimeFC == -1)
                                        {
                                            besttimeFC = t;
                                        }
                                    }
                                }
                            }
                        }
                        if (besttimeFC > 0)
                        {
                            scorecolumns.GetChild(1).gameObject.SetActive(true);
                            scorecolumns.GetChild(1).GetChild(2).GetComponent<Text>().text = I2.Loc.ScriptLocalization.Scoreboard_Challenge.AllCoins + ":";
                            scorecolumns.GetChild(1).GetChild(3).GetChild(2).GetComponent<Text>().text = HighscoreDisplayEntry.GetTimeString(besttimeFC);
                        }
                        else
                        {
                            scorecolumns.GetChild(1).gameObject.SetActive(false);
                        }
                    }
                }
                catch (Exception ex) { Log.LogInfo(ex); __instance.attemptsText.text = "Attempts: N/A"; __instance.successesText.text = "Successes: N/A"; __instance.PlayCount.text = "Played: N/A time(s)"; }
            }
        }
        [HarmonyPatch(typeof(FeaturedQuickInfoPane), nameof(FeaturedQuickInfoPane.SetSnapshotInfo))]
        static class REMOVETHELOCAL
        {
            static void Prefix(FeaturedQuickInfoPane __instance, UndergroundComputer.FeaturedLevelData featuredLevelData)
            {
                if (NewStats == false)
                {
                    Transform ParentRightPage = __instance.PlayCount.transform.parent;
                    GameObject Playtime = Instantiate(__instance.attemptsText.transform.gameObject);
                    Playtime.name = "Playtime Tracker";
                    Playtime.transform.SetParent(ParentRightPage);
                    Playtime.transform.localScale = new Vector3(1,1,1);
                    Playtime.transform.rotation = new Quaternion(0,0,0,0);
                    Playtime.GetComponent<Text>().alignment = TextAnchor.MiddleRight;
                    PlaytimeText = Playtime.GetComponent<Text>();
                    PlaytimeObject = Playtime;
                    Transform ParentLeftPage = __instance.attemptsText.transform.parent;
                    GameObject Pattempts = Instantiate(__instance.attemptsText.transform.gameObject);
                    int AttemptINT = __instance.attemptsText.transform.GetSiblingIndex();
                    Pattempts.name = "Pattempts";
                    Pattempts.transform.SetParent(ParentLeftPage);
                    Pattempts.transform.localScale = new Vector3(1,1,1);
                    Pattempts.transform.rotation = new Quaternion(0,0,0,0);
                    Pattempts.transform.SetSiblingIndex(AttemptINT += 1);
                    PersonalAttemptsText = Pattempts.GetComponent<Text>();
                    PersonalAttemptsObject = Pattempts;
                    NewStats = true;
                }
                if (Verbose.Value) Log.LogInfo("HELLOOOOOOOOO CANT YOU SEE IM IN AN ONLINE GAAAAAAAAMEEEEE?!?!?");
                CachedTimestamp = featuredLevelData.timestamp;
                CachedCode = featuredLevelData.code;
                PersonalAttemptsObject.SetActive(true);
                __instance.completedText.gameObject.SetActive(true);
                __instance.CodeButton.transform.parent.gameObject.SetActive(true);
                __instance.levelModsText.gameObject.SetActive(true);
                var MainScoreParent = __instance.highScoreColumn.GetChild(0);
                ScoreBG = MainScoreParent.GetComponent<Image>();
                ScoreBG.enabled = true;
                MainScoreParent.GetChild(0).gameObject.SetActive(true);
                MainScoreParent.GetChild(2).gameObject.SetActive(true);
                MainScoreParent.GetChild(3).gameObject.SetActive(true);
                var scorecolumns = MainScoreParent.GetChild(1);
                scorecolumns.GetChild(0).GetChild(0).gameObject.SetActive(true);
                scorecolumns.GetChild(0).GetChild(1).gameObject.SetActive(true);
                scorecolumns.GetChild(1).GetChild(0).gameObject.SetActive(true);
                scorecolumns.GetChild(1).GetChild(1).gameObject.SetActive(true);
                scorecolumns.GetChild(0).GetChild(3).GetChild(1).gameObject.SetActive(true);
                scorecolumns.GetChild(1).GetChild(3).GetChild(1).gameObject.SetActive(true);
                scorecolumns.GetChild(1).GetChild(2).GetComponent<Text>().text = I2.Loc.ScriptLocalization.Scoreboard_Challenge.YourBest;
            }
            static void Postfix(FeaturedQuickInfoPane __instance) 
            {
                __instance.levelModsText.gameObject.SetActive(RemoveModsLine.Value);
                var code = __instance.CodeButton.GetComponent<Text>().text.Substring(0, 4) + __instance.CodeButton.GetComponent<Text>().text.Substring(5);
                CheckLevelFiles(code, true);
                try
                {
                    if (!Directory.Exists(OnlineSavesFolder + "\\" + code))
                    {
                        PersonalAttemptsText.text = "Personal Attempts: N/A";
                        PlaytimeText.text = "Playtime: N/A";
                    }
                    else
                    {
                        if (Verbose.Value) Log.LogInfo(OnlineSavesFolder + "\\" + code + "\\Attempts.txt");
                        int attemptnumb = 0;
                        string attemptchall = "0";
                        string attemptfp = "0";
                        if (File.Exists(OnlineSavesFolder + "\\" + code + "\\ChallAttempts.txt"))
                        {
                            attemptchall = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\ChallAttempts.txt");
                        }
                        if (File.Exists(OnlineSavesFolder + "\\" + code + "\\FreeplayAttempts.txt"))
                        {
                            attemptfp = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\FreeplayAttempts.txt");
                        }
                        int.TryParse(attemptchall, out int result1);
                        int.TryParse(attemptfp, out int result2);
                        attemptnumb = (result1 += result2);
                        string AttSTR = "Personal " + I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Attempts.Substring(0, I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Attempts.Length - 3);
                        string SuccessSTR = I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Successes.Substring(0, I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Successes.Length - 10);
                        string PlayedSTR = I2.Loc.ScriptLocalization.UndergroundComputer_Stats.Played + " ";
                        if (AttemptsDisplay.Value == BttemptsDispla.Full)
                        {
                            if (attemptnumb > 0)
                            {
                                PersonalAttemptsText.text = AttSTR + attemptnumb + "\nFreeplay Attempts: " + attemptfp + "\nChallenge Attempts: " + attemptchall + ")";
                            }
                            else
                            {
                                PersonalAttemptsText.text = AttSTR + "N/A";
                            }
                        }
                        if (AttemptsDisplay.Value == BttemptsDispla.Compact)
                        {
                            if (attemptnumb > 0)
                            {
                                PersonalAttemptsText.text = AttSTR + attemptnumb + "\n(FP: " + attemptfp + "/CH: " + attemptchall + ")";
                            }
                            else
                            {
                                PersonalAttemptsText.text = AttSTR + "N/A";
                            }
                        }
                        if (AttemptsDisplay.Value == BttemptsDispla.Simple)
                        {
                            if (attemptnumb > 0)
                            {
                                PersonalAttemptsText.text = AttSTR + attemptnumb + ")";
                            }
                            else
                            {
                                PersonalAttemptsText.text = AttSTR + "N/A";
                            }
                        }
                        if (AttemptsDisplay.Value == BttemptsDispla.Simple_Challenge)
                        {
                            if (attemptnumb > 0)
                            {
                                PersonalAttemptsText.text = AttSTR + attemptchall + ")";
                            }
                            else
                            {
                                PersonalAttemptsText.text = AttSTR + "N/A";
                            }
                        }
                        int Playtimenumb = 0;
                        int PlaytimePaused = 0;
                        int PlaytimeTotal = 0;
                        string Playtimechall = "0";
                        string Playtimefp = "0";
                        string PausedPlaytimechall = "0";
                        string PausedPlaytimefp = "0";
                        string UnknownPlaytime = "0";
                        if (File.Exists(OnlineSavesFolder + "\\" + code + "\\ChallengePlaytime.txt"))
                        {
                            Playtimechall = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\ChallengePlaytime.txt");
                        }
                        if (File.Exists(OnlineSavesFolder + "\\" + code + "\\FreeplayPlaytime.txt"))
                        {
                            Playtimefp = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\FreeplayPlaytime.txt");
                        }
                        if (File.Exists(OnlineSavesFolder + "\\" + code + "\\PausedChallengePlaytime.txt"))
                        {
                            PausedPlaytimechall = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\PausedChallengePlaytime.txt");
                        }
                        if (File.Exists(OnlineSavesFolder + "\\" + code + "\\PausedFreeplayPlaytime.txt"))
                        {
                            PausedPlaytimefp = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\PausedFreeplayPlaytime.txt");
                        }
                        if (File.Exists(OnlineSavesFolder + "\\" + code + "\\UnknownPlaytime.txt"))
                        {
                            UnknownPlaytime = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\UnknownPlaytime.txt");
                        }
                        int.TryParse(Playtimechall, out int PlaytimeResult1);
                        int.TryParse(Playtimefp, out int PlaytimeResult2);
                        int.TryParse(PausedPlaytimechall, out int PausedPlaytimeResult1);
                        int.TryParse(PausedPlaytimefp, out int PausedPlaytimeResult2);
                        int.TryParse(UnknownPlaytime, out int PlaytimeResult3);
                        Playtimenumb = (PlaytimeResult1 + PlaytimeResult2 + PlaytimeResult3);
                        PlaytimePaused = (PausedPlaytimeResult1 + PausedPlaytimeResult2);
                        PlaytimeTotal = (Playtimenumb + PlaytimePaused);
                        if (PlaytimeDisplay.Value == Playtime.Simple_Short)
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime;
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Simple_Medium) {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string paused = PlaytimeToText(PlaytimePaused);
                                string total = PlaytimeToText(PlaytimeTotal);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\n[Paused: " + paused + "]";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Simple_Long) {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string paused = PlaytimeToText(PlaytimePaused);
                                string total = PlaytimeToText(PlaytimeTotal);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\nPaused: " + paused + "\nTotal: " + total;
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Compact_Short) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1, true);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2, true);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\n(FP: " + FreeplayPlaytime + "/CH: " + ChallengePlaytime + ")";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Compact_Medium) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1, true);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2, true);
                                string paused = PlaytimeToText(PlaytimePaused, true);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\n(FP: " + FreeplayPlaytime + "/CH: " + ChallengePlaytime + ")\n[Paused: " + paused + "]";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Full_Short) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\nFreeplay: " + FreeplayPlaytime + "\nChallenge: " + ChallengePlaytime;
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Full_Medium) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2);
                                string paused = PlaytimeToText(PlaytimePaused);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\nFreeplay: " + FreeplayPlaytime + "\nChallenge: " + ChallengePlaytime + "\n[Paused: " + paused + "]";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                        if (PlaytimeDisplay.Value == Playtime.Full_Long) 
                        {
                            if (Playtimenumb > 0)
                            {
                                string AccuratePlaytime = PlaytimeToText(Playtimenumb);
                                string ChallengePlaytime = PlaytimeToText(PlaytimeResult1);
                                string FreeplayPlaytime = PlaytimeToText(PlaytimeResult2);
                                string paused = PlaytimeToText(PlaytimePaused);
                                string total = PlaytimeToText(PlaytimeTotal);
                                PlaytimeText.text = "Playtime: " + AccuratePlaytime + "\nFreeplay: " + FreeplayPlaytime + "\nChallenge: " + ChallengePlaytime + "\n[Paused: " + paused + "]\n[Total: " + total + "]";
                            }
                            else
                            {   
                                PlaytimeText.text = "Playtime: N/A";
                            }
                        }
                    }
                } catch (Exception ex) { Log.LogInfo(ex); PersonalAttemptsText.text = "Personal Attempts: N/A"; PlaytimeText.text = "Playtime: N/A"; }
            }
        }
        [HarmonyPatch(typeof(FreePlayControl), nameof(FreePlayControl.resetPlayerCharacter))]
        static class create
        {
            async static void Postfix(Character c)
            {
                if (c.LocalPlayer == null) return;
                if (GameState.GetInstance().currentSnapshotInfo.snapshotName.IsNullOrWhiteSpace()) return;
                if (GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace() && InFreeplayMode())
                {
                    if (!CheckLevelFile()) return;
                    var h = GameState.GetInstance().currentSnapshotInfo.snapshotName;
                    try
                    {
                        if (!File.Exists(LocalSavesFolder + "\\" + h + "\\FreeplayAttempts.txt"))
                        {
                            await CheckLevelFiles(h);
                        }
                        string f = File.ReadAllText(LocalSavesFolder + "\\" + h + "\\FreeplayAttempts.txt");
                        if (f == "" || f == null)
                        {
                            f = "0";
                        }
                        if (Verbose.Value) Log.LogInfo(f);
                        int old = int.Parse(f);
                        File.WriteAllText(LocalSavesFolder + "\\" + h + "\\FreeplayAttempts.txt", (old += 1).ToString());
                    }
                    catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                }
                else if (!GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace())
                {
                    var code = GameState.GetInstance().currentSnapshotInfo.snapshotCode;
                    if (code.Length > 8)
                    {
                        code = GameState.instance.currentSnapshotInfo.snapshotCode.Substring(0, 4) + GameState.instance.currentSnapshotInfo.snapshotCode.Substring(5);
                    }
                    try
                    {
                        if (!File.Exists(OnlineSavesFolder + "\\" + code + "\\FreeplayAttempts.txt"))
                        {
                            await CheckLevelFiles(code, true);
                        }
                        string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\FreeplayAttempts.txt");
                        if (f == "" || f == null)
                        {
                            f = "0";
                        }
                        if (Verbose.Value) Log.LogInfo(f);
                        int old = int.Parse(f);
                        File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\FreeplayAttempts.txt", (old += 1).ToString());
                    }
                    catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                }
            }
        }
        [HarmonyPatch(typeof(ChallengeControl), nameof(ChallengeControl.NotifyChallengeAttempt))]
        public class LogTime
        {
            async static void Prefix(ChallengeControl __instance, bool success)
            {
                if (GameState.GetInstance().currentSnapshotInfo.snapshotName.IsNullOrWhiteSpace()) return;
                if (GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace())
                {
                    if (!CheckLevelFile()) return;
                    var h = GameState.GetInstance().currentSnapshotInfo.snapshotName;
                    try
                    {
                        if (!File.Exists(LocalSavesFolder + "\\" + h + "\\ChallAttempts.txt"))
                        {
                            await CheckLevelFiles(h);
                        }
                        string f = File.ReadAllText(LocalSavesFolder + "\\" + h + "\\ChallAttempts.txt");
                        if (f == "" || f == null)
                        {
                            f = "0";
                        }
                        if (Verbose.Value) Log.LogInfo(f);
                        int old = int.Parse(f);
                        File.WriteAllText(LocalSavesFolder + "\\" + h + "\\ChallAttempts.txt", (old += 1).ToString());
                    }
                    catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                    if (success == true)
                    {
                        var averageTime = __instance.runTime;
                        if (__instance.scoreboardInstance.TotalCoins != 0 && __instance.scoreboardInstance.TotalCoins == __instance.scoreboardInstance.CountCoins())
                        {
                            try
                            {
                                if (!File.Exists(LocalSavesFolder + "\\" + h + "\\FCTimes.txt"))
                                {
                                    await CheckLevelFiles(h);
                                }
                                string f = File.ReadAllText(LocalSavesFolder + "\\" + h + "\\FCTimes.txt");
                                File.WriteAllText(LocalSavesFolder + "\\" + h + "\\FCTimes.txt", f.ToString() + "\n" + averageTime.ToString());
                            }
                            catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                        }
                        if (Verbose.Value) Log.LogInfo(averageTime);
                        try
                        {
                            if (!File.Exists(LocalSavesFolder + "\\" + h + "\\Success.txt"))
                            {
                                await CheckLevelFiles(h);
                            }
                            if (!File.Exists(LocalSavesFolder + "\\" + h + "\\Times.txt"))
                            {
                                await CheckLevelFiles(h);
                            }
                            string g = File.ReadAllText(LocalSavesFolder + "\\" + h + "\\Success.txt");
                            int old = int.Parse(g);
                            File.WriteAllText(LocalSavesFolder + "\\" + h + "\\Success.txt", (old += 1).ToString());
                            string f = File.ReadAllText(LocalSavesFolder + "\\" + h + "\\Times.txt");
                            File.WriteAllText(LocalSavesFolder + "\\" + h + "\\Times.txt", f.ToString() + "\n" + averageTime.ToString());
                        }
                        catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                    }
                }
                else
                {
                    var code = GameState.GetInstance().currentSnapshotInfo.snapshotCode;
                    if (code.Length > 8)
                    {
                        code = GameState.instance.currentSnapshotInfo.snapshotCode.Substring(0, 4) + GameState.instance.currentSnapshotInfo.snapshotCode.Substring(5);
                    }
                    try
                    {
                        if (!File.Exists(OnlineSavesFolder + "\\" + code + "\\ChallAttempts.txt"))
                        {
                            await CheckLevelFiles(code, true);
                        }
                        string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\ChallAttempts.txt");
                        if (f == "" || f == null)
                        {
                            f = "0";
                        }
                        if (Verbose.Value) Log.LogInfo(f);
                        int old = int.Parse(f);
                        File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\ChallAttempts.txt", (old += 1).ToString());
                    }
                    catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                    if (success == true)
                    {
                        var averageTime = __instance.runTime;
                        if (__instance.scoreboardInstance.TotalCoins != 0 && __instance.scoreboardInstance.TotalCoins == __instance.scoreboardInstance.CountCoins())
                        {
                            try
                            {
                                if (!File.Exists(OnlineSavesFolder + "\\" + code + "\\FCTimes.txt"))
                                {
                                    await CheckLevelFiles(code, true);
                                }
                                string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\FCTimes.txt");
                                File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\FCTimes.txt", f.ToString() + "\n" + averageTime.ToString());
                            }
                            catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                        }
                        if (Verbose.Value) Log.LogInfo(averageTime);
                        try
                        {
                            if (!File.Exists(OnlineSavesFolder + "\\" + code + "\\Success.txt"))
                            {
                                await CheckLevelFiles(code, true);
                            }
                            if (!File.Exists(OnlineSavesFolder + "\\" + code + "\\Times.txt"))
                            {
                                await CheckLevelFiles(code, true);
                            }
                            string g = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\Success.txt");
                            int old = int.Parse(g);
                            File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\Success.txt", (old += 1).ToString());
                            string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\Times.txt");
                            File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\Times.txt", f.ToString() + "\n" + averageTime.ToString());
                        }
                        catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                    }
                }
            }
        }
        static Task MakeStuff(string h, string mode, float time = 0, bool online = false)
        {
            string FolderToSave = LocalSavesFolder;
            if (online)
            {
                FolderToSave = OnlineSavesFolder;
            }
            if (!Directory.Exists(FolderToSave + "\\" + h))
            {
                Directory.CreateDirectory(FolderToSave + "\\" + h);
            }
            if (!File.Exists(FolderToSave + "\\" + h + "\\" + mode + ".txt"))
            {
                if (mode != "Times" || mode != "FCTimes")
                {
                    File.WriteAllText(FolderToSave + "\\" + h + "\\" + mode + ".txt", "0");
                }
                else
                {
                    File.WriteAllText(FolderToSave + "\\" + h + "\\Times.txt", time.ToString());
                }
            }
            return Task.CompletedTask;
        }
        async static void FixLoadedLevelPage()
        {
            if (Verbose.Value) Log.LogInfo("hello");
            TabletPlayButtonController[] array = GameObject.FindObjectsOfType<TabletPlayButtonController>(true);
            if (Verbose.Value) Log.LogInfo(array.Length);
            for (int i = 0; i < array.Length; i++)
            {
                if (Verbose.Value) Log.LogInfo(array[i]);
                if (Verbose.Value) Log.LogInfo(array[i].transform.parent.name);
                if (array[i].transform.parent.name == "OtherContainer")
                {
                    array[i].transform.GetChild(0).GetComponent<Text>().text = "Reload Level";
                    if (GameState.GetInstance().SelectedLevel != GameState.LevelName.BLANKLEVEL || GameState.GetInstance().currentSnapshotInfo.snapshotName.IsNullOrWhiteSpace())
                    {
                        if (Verbose.Value) Log.LogInfo("ohh its a dev");
                        array[i].EnablePlayButtons();
                        var found = array[i].transform.parent;
                        var Container = found;
                        var n = Container.GetChild(1);
                        var LevelName = n.GetComponent<Text>();
                        LevelName.text = GameState.GetInstance().SelectedLevel.ToString();
                        var c = Container.GetChild(2);
                        c.gameObject.SetActive(true);
                        var c2 = c.GetChild(2);
                        var c3 = c.GetChild(3);
                        var c4 = c.GetChild(4);
                        var Creator = c3.GetComponent<Text>();
                        c2.gameObject.SetActive(false);
                        c4.gameObject.SetActive(false);
                        Creator.text = "Clever Endeavour";
                        var s = Container.GetChild(6);
                        var save = s.GetComponent<TabletButton>();
                        save.SetDisabled(true);
                        var f = Container.GetChild(7);
                        var fav = f.GetComponent<TabletButton>();
                        fav.SetDisabled(true);
                        c.gameObject.SetActive(true);
                        await Task.Delay(50);
                        c.gameObject.SetActive(true);
                    }
                    await Task.Delay(50);
                    array[i].transform.GetChild(0).GetComponent<Text>().text = "Reload Level";
                    break;
                }
            }
        }
        async static void FixSaveLevelPage()
        {
            if (Verbose.Value) Log.LogInfo("hello2");
            TabletPlayButtonController[] array = GameObject.FindObjectsOfType<TabletPlayButtonController>(true);
            if (Verbose.Value) Log.LogInfo(array.Length);
            for (int i = 0; i < array.Length; i++)
            {
                if (Verbose.Value) Log.LogInfo(array[i]);
                if (Verbose.Value) Log.LogInfo(array[i].transform.parent.name);
                if (array[i].transform.parent.name == "Dynamic Form")
                {
                    Transform ThePage = array[i].transform.parent.parent;
                    Transform LocalPage = array[i].transform.parent;
                    ThePage.GetChild(3).GetChild(0).GetComponent<Text>().alignment = TextAnchor.MiddleLeft;
                    ThePage.GetChild(3).GetChild(1).GetComponent<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
                    LocalPage.GetChild(0).GetChild(1).GetChild(0).GetChild(0).GetComponent<InputField>().characterLimit = 100;
                    Transform OurButton = null;
                    Transform MultiplayerButton = null;
                    TabletButton TabletSave = null;
                    TabletButton TabletMultiplayer = null;
                    RectTransform FixTooltip = null;
                    if (ThePage.childCount < 6)
                    {
                        if (Verbose.Value) Log.LogInfo("w-wheres button? i need button!");
                        OurButton = Instantiate(LocalPage.GetChild(3).GetChild(0));
                        OurButton.parent = ThePage;
                        OurButton.name = "Overwrite Save";
                        OurButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(270, (float)-616.25);
                        OurButton.GetComponent<RectTransform>().sizeDelta = new Vector2(520, 96);
                        OurButton.rotation = new Quaternion(0, 0, 0, 1);
                        OurButton.localScale = new Vector3(1, 1, 1);
                        TabletSave = OurButton.GetComponent<TabletButton>();
                        OverwriteButton = OurButton.gameObject;
                    }
                    else
                    {
                        OurButton = ThePage.GetChild(5);
                        TabletSave = OurButton.GetComponent<TabletButton>();
                    }
                    if (ThePage.childCount < 7)
                    {
                        if (Verbose.Value) Log.LogInfo("w-wheres fix button? i need fix button!");
                        MultiplayerButton = Instantiate(LocalPage.GetChild(3).GetChild(0));
                        MultiplayerButton.parent = ThePage;
                        MultiplayerButton.name = "Fix & Reload";
                        MultiplayerButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(-270, (float)-616.25);
                        MultiplayerButton.GetComponent<RectTransform>().sizeDelta = new Vector2(520, 96);
                        MultiplayerButton.rotation = new Quaternion(0, 0, 0, 1);
                        MultiplayerButton.localScale = new Vector3(1, 1, 1);
                        if (Tooltip.Value) 
                        {
                            var westealingtooltipfromthisone = ThePage.GetChild(1).GetComponent<TabletButton>().toolTip;
                            FixTooltip = Instantiate(westealingtooltipfromthisone);
                            FixTooltip.SetParent(westealingtooltipfromthisone.parent);
                            TabletMultiplayer = MultiplayerButton.GetComponent<TabletButton>();
                            FixTooltip.anchoredPosition = new Vector2(1750, -675);
                            FixTooltip.sizeDelta = new Vector2(1043.6f, 332.1f);
                            FixTooltip.rotation = new Quaternion(0, 0, 0, 0);
                            FixTooltip.localScale = new Vector3(1, 1, 1);
                            var FixTooltipText = FixTooltip.GetChild(0).GetComponent<Text>();
                            FixTooltipText.text = "Multiplayer Only.\n\nFixed Level Saving fix is always applied on Singleplayer. However, the only way to apply the fix on Multiplayer is by having everyone reload the level, otherwise it may desync clients.";
                            FixTooltipText.fontSize = 32;
                            TabletMultiplayer.toolTip = FixTooltip;
                        }
                        ApplyFixButton = MultiplayerButton.gameObject;
                    }
                    else
                    {
                        MultiplayerButton = ThePage.GetChild(6);
                        TabletMultiplayer = MultiplayerButton.GetComponent<TabletButton>();
                    }
                    OurButton.GetComponentInChildren<Text>().text = "Overwrite Save";
                    MultiplayerButton.GetComponentInChildren<Text>().text = "Fix & Reload";
                    await Task.Delay(50);
                    if (Tooltip.Value && TabletMultiplayer.toolTip != null)
                    {
                        TabletMultiplayer.tracksCursors = true;
                        TabletMultiplayer.tracksCursorsWhenDisabled = true;
                        FixTooltip = TabletMultiplayer.toolTip;
                        FixTooltip.rotation = new Quaternion(0, 0, 0, 0);
                        FixTooltip.localScale = new Vector3(1, 1, 1);
                    }
                    OurButton.rotation = new Quaternion(0, 0, 0, 1);
                    OurButton.localScale = new Vector3(1, 1, 1);
                    MultiplayerButton.rotation = new Quaternion(0, 0, 0, 1);
                    MultiplayerButton.localScale = new Vector3(1, 1, 1);
                    OurButton.GetComponentInChildren<Text>().text = "Overwrite Save";
                    MultiplayerButton.GetComponentInChildren<Text>().text = "Fix & Reload";
                    if (!GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace() || GameState.GetInstance().SelectedLevel != GameState.LevelName.BLANKLEVEL || GameState.GetInstance().currentSnapshotInfo.snapshotName.IsNullOrWhiteSpace() || !CheckLevelFile())
                    {
                        TabletSave.SetDisabled(true);
                        TabletMultiplayer.SetDisabled(true);
                    }
                    if (!Multiplayer() || !LobbyManager.instance.IsHost || !InFreeplayMode())
                    {
                        MultiplayerButton.GetComponent<TabletButton>().SetDisabled(true);
                    }
                    await Task.Delay(50);
                    if (Tooltip.Value && TabletMultiplayer.toolTip != null)
                    {
                        FixTooltip.rotation = new Quaternion(0, 0, 0, 0);
                        FixTooltip.localScale = new Vector3(1, 1, 1);
                    }
                    OurButton.rotation = new Quaternion(0, 0, 0, 1);
                    OurButton.localScale = new Vector3(1, 1, 1);
                    OurButton.GetComponentInChildren<Text>().fontSize = 48;
                    MultiplayerButton.rotation = new Quaternion(0, 0, 0, 1);
                    MultiplayerButton.localScale = new Vector3(1, 1, 1);
                    MultiplayerButton.GetComponentInChildren<Text>().fontSize = 48;
                    OurButton.GetComponentInChildren<Text>().text = "Overwrite Save";
                    MultiplayerButton.GetComponentInChildren<Text>().text = "Fix & Reload";
                    await Task.Delay(50);
                    if (Tooltip.Value && TabletMultiplayer.toolTip != null)
                    {
                        FixTooltip.rotation = new Quaternion(0, 0, 0, 0);
                        FixTooltip.localScale = new Vector3(1, 1, 1);
                    }
                    OurButton.rotation = new Quaternion(0, 0, 0, 1);
                    OurButton.localScale = new Vector3(1, 1, 1);
                    MultiplayerButton.rotation = new Quaternion(0, 0, 0, 1);
                    MultiplayerButton.localScale = new Vector3(1, 1, 1);
                    OurButton.GetComponentInChildren<Text>().fontSize = 48;
                    MultiplayerButton.GetComponentInChildren<Text>().fontSize = 48;
                    OurButton.GetComponentInChildren<Text>().text = "Overwrite Save";
                    MultiplayerButton.GetComponentInChildren<Text>().text = "Fix & Reload";
                    await Task.Delay(50);
                    if (Tooltip.Value && TabletMultiplayer.toolTip != null)
                    {
                        FixTooltip.rotation = new Quaternion(0, 0, 0, 0);
                        FixTooltip.localScale = new Vector3(1, 1, 1);
                    }
                    OurButton.rotation = new Quaternion(0, 0, 0, 1);
                    OurButton.localScale = new Vector3(1, 1, 1);
                    MultiplayerButton.rotation = new Quaternion(0, 0, 0, 1);
                    MultiplayerButton.localScale = new Vector3(1, 1, 1);
                    OurButton.GetComponentInChildren<Text>().fontSize = 48;
                    MultiplayerButton.GetComponentInChildren<Text>().fontSize = 48;
                    OurButton.GetComponentInChildren<Text>().text = "Overwrite Save";
                    MultiplayerButton.GetComponentInChildren<Text>().text = "Fix & Reload";
                }
            }
        }
        [HarmonyPatch(typeof(TabletSaveAndShareScreen), nameof(TabletSaveAndShareScreen.ResetButton))]
        static class ResetOverwrite
        {
            static void Prefix()
            {
                OverwriteButton.SetActive(true);
                ApplyFixButton.SetActive(true);
                if (!GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace() || GameState.GetInstance().SelectedLevel != GameState.LevelName.BLANKLEVEL || GameState.GetInstance().currentSnapshotInfo.snapshotName.IsNullOrWhiteSpace() || !CheckLevelFile())
                {
                    OverwriteButton.GetComponent<TabletButton>().SetDisabled(true);
                    ApplyFixButton.GetComponent<TabletButton>().SetDisabled(true);
                }
                else
                {
                    OverwriteButton.GetComponent<TabletButton>().SetDisabled(false);
                    ApplyFixButton.GetComponent<TabletButton>().SetDisabled(false);
                }
                if (!Multiplayer() || !LobbyManager.instance.IsHost || !InFreeplayMode())
                {
                    ApplyFixButton.GetComponent<TabletButton>().SetDisabled(true);
                }
                else
                {
                    ApplyFixButton.GetComponent<TabletButton>().SetDisabled(false);
                }
                OverwriteButton.transform.rotation = new Quaternion(0, 0, 0, 1);
                OverwriteButton.transform.localScale = new Vector3(1, 1, 1);
                OverwriteButton.GetComponentInChildren<Text>().text = "Overwrite Save";
                OverwriteButton.GetComponentInChildren<Text>().fontSize = 48;
                ApplyFixButton.transform.rotation = new Quaternion(0, 0, 0, 1);
                ApplyFixButton.transform.localScale = new Vector3(1, 1, 1);
                ApplyFixButton.GetComponentInChildren<Text>().text = "Fix & Reload";
                ApplyFixButton.GetComponentInChildren<Text>().fontSize = 48;
            }
        }
        [HarmonyPatch(typeof(TabletButton), nameof(TabletButton.OnAccept))]
        static class makeitlooknicepleaseandty
        {
            static bool Prefix(TabletButton __instance)
            {
                if (__instance.name == "Loaded Level")
                {
                    FixLoadedLevelPage();
                    return true;
                }
                if (__instance.name == "Save & Share")
                {
                    FixSaveLevelPage();
                    return true;
                }
                if (__instance.name == "Overwrite Save")
                {
                    if (__instance.clickAnimation != TabletButton.ClickAnimation.None)
                    {
                        __instance.AnimateClick();
                    }
                    if (!__instance.clickSound.NullOrEmpty())
                    {
                        AkSoundEngine.PostEvent(__instance.clickSound, __instance.transform.GetComponent<TabletStyledObject>().gameObject);
                    }
                    FixedLevelSaving(true);
                    OverwriteSave(false);
                    return false;
                }
                if (__instance.name == "Fix & Reload")
                {
                    if (__instance.clickAnimation != TabletButton.ClickAnimation.None)
                    {
                        __instance.AnimateClick();
                    }
                    if (!__instance.clickSound.NullOrEmpty())
                    {
                        AkSoundEngine.PostEvent(__instance.clickSound, __instance.transform.GetComponent<TabletStyledObject>().gameObject);
                    }
                    FixedLevelSaving(true, true);
                    OverwriteSave(true);
                    return false;
                }
                if (__instance.name == "Imgur Button")
                {
                    if (imgurMode.Value == Websites.compuch)
                    {
                        if (__instance.clickAnimation != TabletButton.ClickAnimation.None)
                        {
                            __instance.AnimateClick();
                        }
                        if (!__instance.clickSound.NullOrEmpty())
                        {
                            AkSoundEngine.PostEvent(__instance.clickSound, __instance.transform.GetComponent<TabletStyledObject>().gameObject);
                        }
                        var jul = new BetterSaveMod();
                        byte[] imageBytes = jul.ScreenshotLevel(false);
                        string levelname = "";
                        string rawcode = null;
                        string code = null;
                        long date = 0;
                        string mods = null;
                        if (!GameState.instance.currentSnapshotInfo.snapshotName.NullOrEmpty())
                        {
                            levelname = GameState.instance.currentSnapshotInfo.snapshotName;
                        }
                        else
                        {
                            levelname = GameState.instance.SelectedLevel.ToString();
                        }
                        if (!GameState.instance.currentSnapshotInfo.snapshotCode.NullOrEmpty())
                        {
                            rawcode = GameState.instance.currentSnapshotInfo.snapshotCode;
                            code = GameState.instance.currentSnapshotInfo.snapshotCode.Substring(0, 4) + "-" + GameState.instance.currentSnapshotInfo.snapshotCode.Substring(4);
                        }
                        if (__instance.transform.parent.parent.name == "Dynamic Form")
                        {
                            var h = __instance.transform.parent.parent;
                            code = h.GetChild(3).GetChild(1).GetChild(0).GetChild(0).GetComponent<Text>().text;
                            levelname = h.GetChild(0).GetChild(1).GetChild(0).GetChild(0).GetComponent<InputField>().text;
                        }
                        if (rawcode == CachedCode && CachedTimestamp != 0)
                        {
                            date = CachedTimestamp;
                        }
                        if (Modifiers.instance.GetCurrentModifierListString(false) != I2.Loc.ScriptLocalization.Modifiers.None)
                        {
                            mods = Modifiers.instance.GetCurrentModifierListString(false);
                        }
                        _ = UploadToBetterImgur(imageBytes, levelname, code, date, mods);
                        return false;
                    }
                    return true;
                }
                if (__instance.name == "Publish Button")
                {
                    DateTime currenttime = DateTime.UtcNow;
                    long unixCurrent = new DateTimeOffset(currenttime).ToUnixTimeMilliseconds();
                    LastTimestamp = CachedTimestamp;
                    CachedTimestamp = unixCurrent;
                }
                if (__instance.name == "ResetButton")
                {
                    CachedTimestamp = LastTimestamp;
                }
                return true;
            }
            static void Postfix(TabletButton __instance)
            {
                if (__instance.name == "ResetButton") 
                {
                    __instance.transform.parent.parent.GetChild(0).GetComponent<TabletButton>().SetDisabled(false);
                }
            }
        }
        [HarmonyPatch(typeof(TabletPlayButtonController), nameof(TabletPlayButtonController.OnClickPlayInChallenge))]
        static class countplaych
        {
            static void Prefix()
            {
                checkplay = true;
            }
        }
        [HarmonyPatch(typeof(TabletPlayButtonController), nameof(TabletPlayButtonController.OnClickPlayInFreePlay))]
        static class countplayfp
        {
            static void Prefix()
            {
                checkplay = true;
            }
        }
        [HarmonyPatch(typeof(TabletPlayButtonController), nameof(TabletPlayButtonController.OnClickPlayInParty))]
        static class countplayvs
        {
            static void Prefix()
            {
                checkplay = true;
            }
        }
        [HarmonyPatch(typeof(TabletPlayButtonController), nameof(TabletPlayButtonController.OnClickPlayInCreative))]
        static class countplaycr
        {
            static void Prefix()
            {
                checkplay = true;
            }
        }
        [HarmonyPatch(typeof(LevelSelectController), nameof(LevelSelectController.LaunchLevel))]
        static class countplayonload
        {
            static void Prefix(LevelPortal lp)
            {
                NewStats = false;
                var Level = lp.transform.GetComponent<CustomLevelPortal>();
                if (localpageenabled)
                {
                    localpageenabled = false;
                    FeaturedQuickInfoPane __instance = GameObject.FindObjectOfType<FeaturedQuickInfoPane>();
                    if (Verbose.Value) Log.LogInfo("HELLOOOOOOOOO CANT YOU SEE IM IN AN ONLINE GAAAAAAAAMEEEEE?!?!?");
                    __instance.completedText.gameObject.SetActive(true);
                    __instance.CodeButton.transform.parent.gameObject.SetActive(true);
                    __instance.levelModsText.gameObject.SetActive(true);
                    var MainScoreParent = __instance.highScoreColumn.GetChild(0);
                    ScoreBG = MainScoreParent.GetComponent<Image>();
                    ScoreBG.enabled = true;
                    MainScoreParent.GetChild(0).gameObject.SetActive(true);
                    MainScoreParent.GetChild(2).gameObject.SetActive(true);
                    MainScoreParent.GetChild(3).gameObject.SetActive(true);
                    var scorecolumns = MainScoreParent.GetChild(1);
                    scorecolumns.GetChild(0).GetChild(0).gameObject.SetActive(true);
                    scorecolumns.GetChild(0).GetChild(1).gameObject.SetActive(true);
                    scorecolumns.GetChild(1).GetChild(0).gameObject.SetActive(true);
                    scorecolumns.GetChild(1).GetChild(1).gameObject.SetActive(true);
                    scorecolumns.GetChild(0).GetChild(3).GetChild(1).gameObject.SetActive(true);
                    scorecolumns.GetChild(1).GetChild(3).GetChild(1).gameObject.SetActive(true);
                    scorecolumns.GetChild(1).GetChild(2).GetComponent<Text>().text = I2.Loc.ScriptLocalization.Scoreboard_Challenge.YourBest;
                }
                LastPortalUsed = null;
                if (Level == null) return;
                if (Level.levelCode.text == I2.Loc.ScriptLocalization.Snapshot.localSnapshot)
                {
                    if (!LobbyManager.instance.IsHost) return;
                    var h2 = Level.levelName.text;
                    LastPortalUsed = Level.snapshotInfo;
                    if (!CheckLevelFile(h2, true)) return;
                    try
                    {
                        if (!File.Exists(LocalSavesFolder + "\\" + h2 + "\\Plays.txt"))
                        {
                            CheckLevelFiles(h2);
                        }
                        string f = File.ReadAllText(LocalSavesFolder + "\\" + h2 + "\\Plays.txt");
                        if (f == "" || f == null)
                        {
                            f = "0";
                        }
                        int old = int.Parse(f);
                        File.WriteAllText(LocalSavesFolder + "\\" + h2 + "\\Plays.txt", (old += 1).ToString());
                        string g = File.ReadAllText(LocalSavesFolder + "\\" + h2 + "\\Sessions.txt");
                        if (g == "" || g == null)
                        {
                            g = "0";
                        }
                        int oldg = int.Parse(g);
                        File.WriteAllText(LocalSavesFolder + "\\" + h2 + "\\Sessions.txt", (oldg += 1).ToString());
                    }
                    catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                }
                else
                {
                    var code = Level.snapshotInfo.code;
                    LastPortalUsed = Level.snapshotInfo;
                    var slot = lp.PortalID.ToString().Substring(lp.PortalID.ToString().Length - 1);
                    int intslot = 0;
                    if (slot == "A") intslot = 0;
                    if (slot == "B") intslot = 1;
                    if (slot == "C") intslot = 2;
                    if (slot == "D") intslot = 3;
                    string[] SlotLines = File.ReadAllLines(PortalDataFile);
                    var rawdata = SlotLines[intslot];
                    var data = rawdata.Split(':');
                    if (data[1] != "0")
                    {
                        CachedCode = data[1];
                    }
                    if (data[2] != "0")
                    {
                        CachedTimestamp = (long) Convert.ToDouble(data[2]);
                    }
                    try
                    {
                        if (!File.Exists(OnlineSavesFolder + "\\" + code + "\\Plays.txt"))
                        {
                            CheckLevelFiles(code, true);
                        }
                        string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\Plays.txt");
                        if (f == "" || f == null)
                        {
                            f = "0";
                        }
                        int old = int.Parse(f);
                        File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\Plays.txt", (old += 1).ToString());
                        string r = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\Sessions.txt");
                        if (r == "" || r == null)
                        {
                            r = "0";
                        }
                        int oldR = int.Parse(r);
                        File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\Sessions.txt", (oldR += 1).ToString());
                    }
                    catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }

                }
            }
        }
        static Task CheckLevelFiles(string filename, bool online = false)
        {
            MakeStuff(filename, "ChallAttempts", 0, online);
            MakeStuff(filename, "FreeplayAttempts", 0, online);
            MakeStuff(filename, "Success", 0, online);
            MakeStuff(filename, "Times", 0, online);
            MakeStuff(filename, "FCTimes", 0, online);
            MakeStuff(filename, "Plays", 0, online);
            MakeStuff(filename, "Sessions", 0, online);
            MakeStuff(filename, "PausedChallengePlaytime", 0, online);
            MakeStuff(filename, "ChallengePlaytime", 0, online);
            MakeStuff(filename, "PausedFreeplayPlaytime", 0, online);
            MakeStuff(filename, "FreeplayPlaytime", 0, online);
            MakeStuff(filename, "UnknownPlaytime", 0, online);
            return Task.CompletedTask;
        }
        [HarmonyPatch(typeof(LobbyManager), nameof(LobbyManager.ReloadScene))]
        static class checklog
        {
            static void Prefix()
            {
                if (checkplay == false) return;
                checkplay = false;
                if (Verbose.Value) Log.LogInfo("helo! im reloading it for you");
                if (GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace())
                {
                    if (!CheckLevelFile("None", true)) return;
                    if (GameState.GetInstance().SelectedLevel == GameState.LevelName.BLANKLEVEL)
                    {
                        var h2 = GameState.GetInstance().currentSnapshotInfo.snapshotName;
                        try
                        {
                            if (!File.Exists(LocalSavesFolder + "\\" + h2 + "\\Plays.txt"))
                            {
                                CheckLevelFiles(h2);
                            }
                            string f = File.ReadAllText(LocalSavesFolder + "\\" + h2 + "\\Plays.txt");
                            if (f == "" || f == null)
                            {
                                f = "0";
                            }
                            int old = int.Parse(f);
                            File.WriteAllText(LocalSavesFolder + "\\" + h2 + "\\Plays.txt", (old += 1).ToString());
                        }
                        catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                    }
                }
                else
                {
                    var code = GameState.GetInstance().currentSnapshotInfo.snapshotCode;
                    try
                    {
                        if (!File.Exists(OnlineSavesFolder + "\\" + code + "\\Plays.txt"))
                        {
                            CheckLevelFiles(code, true);
                        }
                        string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\Plays.txt");
                        if (f == "" || f == null)
                        {
                            f = "0";
                        }
                        int old = int.Parse(f);
                        File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\Plays.txt", (old += 1).ToString());
                    }
                    catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
                }
            }
        }
        [HarmonyPatch(typeof(TabletSaveAndShareScreen), nameof(TabletSaveAndShareScreen.RecalculateLevelFullness))]
        static class removetheFULL
        {
            static bool Prefix(TabletSaveAndShareScreen __instance)
            {
                if (LobbyManager.instance != null && LobbyManager.instance.CurrentGameController != null)
                {
                    int num = LobbyManager.instance.CurrentGameController.GetComponent<QuickSaver>().CalculateLevelFullness();
                    int percentage = num / 50;
                    __instance.lastLevelFullnessScore = num;
                    __instance.levelFullnessText.text = num.ToString() + " (" + percentage.ToString() + "%)";
                }
                return false;
            }
        }
        async static void OverwriteSave(bool reload = false)
        {
            QuickSaver quickSaver = LobbyManager.instance.CurrentGameController.GetComponent<QuickSaver>();
            var levelname = "";
            if (!GameState.GetInstance().currentSnapshotInfo.snapshotCode.IsNullOrWhiteSpace())
            {
                UserMessageManager.instance.UserMessage("Cannot overwrite online levels.");
                Log.LogInfo("they really think they can update their online level like that");
                return;
            }
            if (GameState.GetInstance().currentSnapshotInfo.snapshotName.IsNullOrWhiteSpace() || !CheckLevelFile())
            {
                UserMessageManager.instance.UserMessage("Cannot overwrite an unsaved map.");
                Log.LogInfo("u-unsaved?!");
                Log.LogInfo($"well {GameState.GetInstance().currentSnapshotInfo.snapshotName} is mmmm {CheckLevelFile("None", true)}");
                return;
            }
            if (Verbose.Value) Log.LogInfo(GameState.GetInstance().currentSnapshotInfo.snapshotName);
            var level = GameState.GetInstance().currentSnapshotInfo.snapshotName;
            try
            {
                QuickSaver.FindLocalSaveFilenameWithoutExt(level, delegate (string filename) { levelname = filename; });
                if (Verbose.Value) Log.LogInfo(QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot");
                if (File.Exists(QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot.backup2"))
                {
                    File.Delete(QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot.backup2");
                    if (Verbose.Value) Log.LogInfo("DELTED");
                }
                if (File.Exists(QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot.backup"))
                {
                    File.Move(QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot.backup", QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot.backup2");
                    if (Verbose.Value) Log.LogInfo("moved backup2");
                }
                File.Move(QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot", QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot.backup");
                if (Verbose.Value) Log.LogInfo("moved backup1");
                bool saveMEEEE = false;
                if (Modifiers.instance.GetCurrentModifierListString(false) != I2.Loc.ScriptLocalization.Modifiers.None) saveMEEEE = true;
                XmlDocument currentXmlSnapshot = quickSaver.GetCurrentXmlSnapshot(saveMEEEE);
                string Levelfilename = QuickSaver.LocalSavesFolder + "/" + levelname + ".snapshot";
                byte[] compressedBytes = await Task.Run(() => QuickSaver.GetCompressedBytesFromXmlDoc(currentXmlSnapshot));
                File.WriteAllBytes(Levelfilename, compressedBytes);
                Log.LogInfo("overwrote save");
                quickSaver.SaveLocalThumbnail(QuickSaver.GetSnapshotNameWithoutSuffix(Path.GetFileNameWithoutExtension(Levelfilename)));
                if (LobbyManager.instance.IsHost)
                {
                    if (Verbose.Value) Log.LogInfo("oh hey host");
                    if (Verbose.Value) Log.LogInfo(LastPortalUsed);
                    XMLoverride = currentXmlSnapshot.OuterXml;
                    QuickSaver.lastLoadedXml = XMLoverride;
                    if (LastPortalUsed != null)
                    {
                        LastPortalUsed.xml = XMLoverride;
                    }
                }
                if (reload == true)
                {
                    await Task.Delay(50);
                    TabletPlayButtonController[] array = GameObject.FindObjectsOfType<TabletPlayButtonController>(true);
                    for (int i = 0; i < array.Length; i++)
                    {
                        if (Verbose.Value) Log.LogInfo(array[i]);
                        if (Verbose.Value) Log.LogInfo(array[i].transform.parent.name);
                        if (array[i].transform.parent.name == "OtherContainer")
                        {
                            GameObject LoadedScreen = array[i].transform.parent.parent.parent.gameObject;
                            if (Verbose.Value) Log.LogInfo(LoadedScreen);
                            LoadedScreen.SetActive(true);
                            TabletPlayButtonController ReloadButton = array[i];
                            ReloadButton.OnClickPlayInFreePlay(null);
                        }
                    }
                    return;
                }
                UserMessageManager.instance.UserMessage($"Overwrote Level: {levelname.Substring(0, levelname.Length - 2)}");
            }
            catch (Exception ex) { Log.LogInfo($"it no overwrote.. im sorry {ex}"); UserMessageManager.instance.UserMessage($"Unable to overwrite. Please report this issue to Milena"); }
        }
        [HarmonyPatch(typeof(InventoryBook), nameof(InventoryBook.GotoPage), new Type[] { typeof(bool), typeof(InventoryPage.PageTypes), typeof(bool), typeof(bool) })]
        static class removbg
        {
            static void Postfix()
            {
                if (localpageenabled)
                {
                    ScoreBG.enabled = false;
                }
            }
        }
        static bool CheckLevelFile(string CurrentLevel = "None", bool debug = false)
        {
            if (CurrentLevel == "None")
            {
                CurrentLevel = "/" + GameState.instance.currentSnapshotInfo.snapshotName;
            }
            if (debug == true)
            {
                Log.LogInfo(CurrentLevel);
                if (File.Exists(QuickSaver.LocalSavesFolder + CurrentLevel + ".v.snapshot"))
                {
                    Log.LogInfo("True (1)");
                    return true;
                }
                else if (File.Exists(QuickSaver.LocalSavesFolder + CurrentLevel + ".c.snapshot"))
                {
                    Log.LogInfo("True (2)");
                    return true;
                }
                else if (File.Exists(QuickSaver.LocalSavesFolder + CurrentLevel + ".snapshot"))
                {
                    Log.LogInfo("True (3)");
                    return true;
                }
                else
                {
                    Log.LogInfo("False (0)");
                    return false;
                    //    try
                    //    {
                    //        string heydoIexist = Path.GetFileNameWithoutExtension(QuickSaver.LocalSavesFolder + CurrentLevel);
                    //        string extension = Path.GetExtension
                    //        Log.LogInfo(heydoIexist);
                    //        if (!heydoIexist.NullOrEmpty() && heydoIexist.Length > 0 && heydoIexist.EndsWith(".snapshot")) 
                    //        {
                    //            heydoIexist = heydoIexist.Substring(0, heydoIexist.Length - 9);
                    //            Log.LogInfo("True (4)");
                    //            Log.LogInfo(heydoIexist);
                    //            return heydoIexist;
                    //        }
                    //        else
                    //        {
                    //            Log.LogInfo("False (1)");
                    //            return "false"; 
                    //       }
                    //    }
                    //    catch { Log.LogInfo("False (2)"); return "false"; }
                }
            }
            else
            {
                if (File.Exists(QuickSaver.LocalSavesFolder + CurrentLevel + ".v.snapshot"))
                {
                    return true;
                }
                else if (File.Exists(QuickSaver.LocalSavesFolder + CurrentLevel + ".c.snapshot"))
                {
                    return true;
                }
                else if (File.Exists(QuickSaver.LocalSavesFolder + CurrentLevel + ".snapshot"))
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }

        [HarmonyPatch(typeof(UndergroundComputer), nameof(UndergroundComputer.RenameSnapshotThumbnail))]
        static class RenameResyncReRerR
        {
            static void Prefix(string originalName, string newName)
            {
                Log.LogInfo("may i get one resync?");
                Log.LogInfo(originalName);
                Log.LogInfo(newName);
                try
                {
                    Directory.Move(LocalSavesFolder + "\\" + originalName, LocalSavesFolder + "\\" + newName);
                }
                catch (Exception ex) { Log.LogInfo($"im sorry to tell you this but, i tripped on the resync {ex}"); }
            }
        }
        public static void CheckFileLimit()
        {
            // I will make this later
            return;
        }
        private static async Task UploadToBetterImgur(byte[] imageData, string snapshotName, string snapshotCode, long snapshotDate, string snapshotModifiers)
        {
            Log.LogInfo("HERES MY IMAGE REQUEST.....");
            if (Verbose.Value) Log.LogInfo(snapshotName);
            if (Verbose.Value) Log.LogInfo(snapshotCode);
            if (Verbose.Value) Log.LogInfo(snapshotDate);
            if (Verbose.Value) Log.LogInfo(snapshotModifiers);
            WWWForm wwwform = new WWWForm();
            wwwform.AddBinaryData("image", imageData, PreciseDate, "image/png");
            wwwform.AddField("name", snapshotName);
            if (!snapshotCode.IsNullOrWhiteSpace())
            {
                wwwform.AddField("code", snapshotCode);
            }
            if (snapshotModifiers != null)
            {
                wwwform.AddField("modifiers", snapshotModifiers);
            }
            if (snapshotDate > 0 && !snapshotCode.IsNullOrWhiteSpace())
            {
                wwwform.AddField("created", snapshotDate.ToString());
            }
            Dictionary<string, string> headers = wwwform.headers;
            headers.Add("Authorization", "Client-ID 20f9d5ac906ea1c");
            WWW w = new WWW("https://cdn.compuch.com/level", wwwform.data, headers);
            while (!w.isDone)
            {
                await Task.Delay(20);
            }
            Dictionary<string, object> dictionary = GSJson.From(w.text) as Dictionary<string, object>;
            var array = dictionary.ToArray();
            if (Verbose.Value) Log.LogInfo(w.text);
            if (dictionary.TryGetValue("url", out object url))
            {
                Log.LogInfo("betterimgur created with success");
                Process.Start(url.ToString());
            }
            if (dictionary.TryGetValue("error", out object error))
            {
                Log.LogInfo(error.ToString());
                Log.LogInfo(w.error);
                if (w.error.Substring(0, 3) == "400")
                {
                    UserMessageManager.instance.UserMessage("Image could not be read..\nPlease report this issue to Milena if it keeps happening");
                    Log.LogInfo("who sabotaged my image");
                    return;
                }
                if (w.error.Substring(0, 3) == "401")
                {
                    UserMessageManager.instance.UserMessage("Unauthorized request. \nPlease report this issue to Milena");
                    Log.LogInfo("mmm oooopssieesss guess I'm not authorized anymore");
                    return;
                }
                if (w.error.Substring(0, 3) == "413")
                {
                    UserMessageManager.instance.UserMessage("Image is too big! Please reduce the image quality in settings.");
                    Log.LogInfo("fatass image");
                    return;
                }
                if (w.error.Substring(0, 3) == "429")
                {
                    UserMessageManager.instance.UserMessage("Too many image uploads today!");
                    Log.LogInfo("hi i don't got a silly log.loginfo for this one");
                    return;
                }
                if (w.error.Substring(0, 3) == "503")
                {
                    UserMessageManager.instance.UserMessage("compuch.com is currently down for maintenance.");
                    Log.LogInfo("me when i fall");
                    return;
                }
                UserMessageManager.instance.UserMessage($"{error}, Please report this issue to Milena if it keeps happening");
            }
        }
        async public static void PlaytimeTracker()
        {
            LastMode = "None";
            Character Player = null;
            Log.LogInfo("Getting Ready to track it,,,");
            LevelInfo = await GrabSnapshotInfo();
            Log.LogInfo("I will start tracking it nooowwwww! :333");
            while (true)
            {
                try {
                if (Player == null)
                {
                    try {
                    foreach (Character character in GameObject.FindObjectsOfType<Character>())
                    {
                        if (character.LocalPlayer != null)
                        {
                            Player = character;
                            break;
                        }
                    }
                    } catch { Log.LogInfo("w-where are you ,,, 3:");}
                }
                if (TrueFreeplay)
                {
                    if (LastMode == "Challenge")
                    {
                        LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                        CachedPlaytime = 0;
                        LastMode = "Freeplay";
                    }
                    if (Player == null || Player.frozen || Player.idleTimer > 5f)
                    {
                        if (!PausedPlaytime)
                        {
                            LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                            CachedPlaytime = 0;
                        }
                        PausedPlaytime = true;
                    }
                    else if (FreeControl.paused)
                    {
                        if (!PausedPlaytime)
                        {
                            LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                            CachedPlaytime = 0;
                        }
                        PausedPlaytime = true;
                    }
                    else
                    {
                        if (PausedPlaytime)
                        {
                            LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                            CachedPlaytime = 0;
                        }
                        PausedPlaytime = false;
                    }
                    LastMode = "Freeplay";
                    CachedPlaytime += 1;
                }
                else if (TrueChallenge)
                {
                    if (LastMode == "Freeplay")
                    {
                        LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                        CachedPlaytime = 0;
                        LastMode = "Challenge";
                    }
                    if (Player == null || Player.frozen || Player.idleTimer > 5f || Player.succeeding || Player.success || Player.deathTimer > 5f)
                    {
                        if (!PausedPlaytime)
                        {
                            LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                            CachedPlaytime = 0;
                        }
                        PausedPlaytime = true;
                    }
                    else
                    {
                        if (Chall.runTime <= 0 || Chall.paused)
                        {
                            if (!PausedPlaytime)
                            {
                                LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                                CachedPlaytime = 0;
                            }
                            PausedPlaytime = true;
                        }
                        else
                        {
                            if (PausedPlaytime)
                            {
                                LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                                CachedPlaytime = 0;
                            }
                            PausedPlaytime = false;
                        }
                    }
                    LastMode = "Challenge";
                    CachedPlaytime += 1;
                }
                else
                {
                    if (LastMode != "None") 
                    {
                        LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
                    }
                    CachedPlaytime = 0;
                    LastMode = "None";
                }
                LevelInfo = GameState.instance.currentSnapshotInfo;
                } catch (Exception ex) { Log.LogInfo($"oopsies! guess I was tracking a bit too early :3c {ex}"); }
                await Task.Delay(1000);
            }
        }
        async static void LogPlaytime(int Playtime, LevelSelectController.PlayedSnapshotInfo LevelInfo, string Mode, bool Paused)
        {
            if (Mode == "None") return;
            if (LevelInfo.snapshotName.IsNullOrWhiteSpace()) return;
            if (Playtime <= 0) return;
            if (Verbose.Value) Log.LogInfo("hello!! lets track your addiction together !!! :33333");
            if (Verbose.Value) Log.LogInfo(LevelInfo);
            if (Verbose.Value) Log.LogInfo(LevelInfo.snapshotCode);
            if (Verbose.Value) Log.LogInfo(LevelInfo.snapshotName);
            string PausedSTR = "";
            if (Paused)
            {
                PausedSTR = "Paused";
            }
            string filename = PausedSTR + Mode + "Playtime.txt";
            if (Verbose.Value) Log.LogInfo(filename);
            if (Verbose.Value) Log.LogInfo(Playtime);
            if (Verbose.Value) Log.LogInfo(Mode);
            if (Verbose.Value) Log.LogInfo(Paused);
            if (LevelInfo.snapshotCode.IsNullOrWhiteSpace())
            {
                if (!CheckLevelFile()) return;
                var h = LevelInfo.snapshotName;
                try
                {
                    if (!File.Exists(LocalSavesFolder + "\\" + h + "\\" + filename))
                    {
                        await CheckLevelFiles(h);
                        if (Verbose.Value) Log.LogInfo("checking ,,,,,,,,,,,,,,,,,,,,,");
                    }
                    string f = File.ReadAllText(LocalSavesFolder + "\\" + h + "\\" + filename);
                    if (f == "" || f == null)
                    {
                        f = "0";
                    }
                    int old = int.Parse(f);
                    File.WriteAllText(LocalSavesFolder + "\\" + h + "\\" + filename, (old += Playtime).ToString());
                }
                catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
            }
            else if (!LevelInfo.snapshotCode.IsNullOrWhiteSpace())
            {
                var code = LevelInfo.snapshotCode;
                if (code.Length > 8)
                    {
                        code = LevelInfo.snapshotCode.Substring(0, 4) + LevelInfo.snapshotCode.Substring(5);
                    }
                try
                {
                    if (!File.Exists(OnlineSavesFolder + "\\" + code + "\\" + filename))
                    {
                        await CheckLevelFiles(code, true);
                    }
                    string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\" + filename);
                    if (f == "" || f == null)
                    {
                        f = "0";
                    }
                    int old = int.Parse(f);
                    File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\" + filename, (old += Playtime).ToString());
                }
                catch (Exception ex) { Log.LogInfo($"evil windows defender running {ex}"); return; }
            }
        }
        async static Task<LevelSelectController.PlayedSnapshotInfo> GrabSnapshotInfo()
        {
            while (true) 
            try {
                LevelSelectController.PlayedSnapshotInfo infotograb = GameState.instance.currentSnapshotInfo;
            return infotograb;
            } catch { await Task.Delay(1000); }
        }
        void OnApplicationQuit()
        {
            LogPlaytime(CachedPlaytime, LevelInfo, LastMode, PausedPlaytime);
        }
        [HarmonyPatch(typeof(Character), nameof(Character.StartInvincibleTimer))]
        static class makemeidleforever
        {
            static void Prefix(Character __instance)
            {
                if (__instance.LocalPlayer == null) return;
                __instance.IdleTime = 2147484000;
            }
        }
        static string PlaytimeToText(int Playtimenumb, bool OneDigit = false)
        {
            int PlaytimenumbCopy = Playtimenumb;
            int PlaytimeH = 0;
            int PlaytimeM = 0;
            int PlaytimeS = 0;
            bool Playtime = true;
            if (OneDigit == true)
            {
                if (PlaytimenumbCopy > 3600)
                {
                    while (true) 
                    {
                        if (PlaytimenumbCopy > 3600) 
                        {
                            PlaytimenumbCopy -= 3600;
                            PlaytimeH += 1;
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                else if (PlaytimenumbCopy > 60)
                {
                    while (true) 
                    {
                        if (PlaytimenumbCopy > 60) 
                        {
                            PlaytimenumbCopy -= 60;
                            PlaytimeM += 1;
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                else if (PlaytimenumbCopy > 0)
                {
                    PlaytimeS = PlaytimenumbCopy;
                }
                else
                {
                    Playtime = false;
                }
            }
            else 
            {
                while (true) 
                {
                    if (PlaytimenumbCopy > 3600)
                    {
                        PlaytimenumbCopy -= 3600;
                        PlaytimeH += 1;
                    }
                    else if (PlaytimenumbCopy > 60)
                    {
                        PlaytimenumbCopy -= 60;
                        PlaytimeM += 1;
                    }
                    else
                    {
                        PlaytimeS = PlaytimenumbCopy;
                        break;
                    }
                }
            }
            if (OneDigit == true)
            {
                if (Playtime == false) return "N/A";
                else if (PlaytimeH > 0) return PlaytimeH.ToString() + "h";
                else if (PlaytimeM > 0) return PlaytimeM.ToString() + "m";
                else if (PlaytimeS > 0) return PlaytimeS.ToString() + "s";
            }
            string PlaytimeHstr = "0";
            string PlaytimeMstr = "0";
            string PlaytimeSstr = "0";
            if (PlaytimeH < 10)
            {
                PlaytimeHstr = "0" + PlaytimeH.ToString() + "h ";
            }
            else
            {
                PlaytimeHstr = PlaytimeH.ToString() + "h ";
            }
            if (PlaytimeM < 10)
            {
                PlaytimeMstr = "0" + PlaytimeM.ToString() + "m ";
            }
            else
            {
                PlaytimeMstr = PlaytimeM.ToString() + "m ";
            }
            if (PlaytimeS < 10)
            {
                PlaytimeSstr = "0" + PlaytimeS.ToString() + "s";
            }
            else
            {
                PlaytimeSstr = PlaytimeS.ToString() + "s";
            }
            return PlaytimeHstr + PlaytimeMstr + PlaytimeSstr;
        }
        [HarmonyPatch(typeof(SaveFileData), nameof(SaveFileData.AddRecentSnapshotCode))]
        static class MOREMOREMROEMROEMOREMROEMO
        {
            static bool Prefix(SaveFileData __instance, SaveFileData.RecentSnapshotEntry.SnapshotType type, string code, string name)
            {
                int num = __instance.recentSnapshotEntries.FindIndex((SaveFileData.RecentSnapshotEntry e) => e.code == code);
                if (num == 0 && __instance.recentSnapshotEntries[num].type == type)
                {
                    return false;
                }
                if (num != -1)
                {
                    __instance.recentSnapshotEntries.RemoveAt(num);
                }
                __instance.recentSnapshotEntries.Insert(0, new SaveFileData.RecentSnapshotEntry
                {
                    code = code,
                    type = type,
                    name = name
                });
                if (RecentCodeLimit.Value < 15)
                {
                    if (__instance.recentSnapshotEntries.Count > 15)
                    {
                        __instance.recentSnapshotEntries = __instance.recentSnapshotEntries.GetRange(0, 15);
                    }
                }
                else if (__instance.recentSnapshotEntries.Count > RecentCodeLimit.Value)
                {
                    __instance.recentSnapshotEntries = __instance.recentSnapshotEntries.GetRange(0, RecentCodeLimit.Value);
                }
                return false;
            }
        }
        static void MergeStats(int MergeCopy)
        {
            if (MergeCopy == 1 || MergeCopy == 3)
            {
                var h = File.ReadAllLines(Paths.ConfigPath + "\\AttemptCounter.json");
                bool returnquestionmark = false;
                for (int i = 0; i < h.Length; i++)
                {
                    if (returnquestionmark) continue;
                    if (i == 0) continue;
                    var d = h[i].Split(':');
                    var code = d[1];
                    var att = d[2];
                    code = code.Substring(0,8);
                    if (att.EndsWith(",")) 
                    {
                        att = att.Substring(1, att.Length - 2);
                    }
                    else
                    {
                        att = att.Substring(1);
                        returnquestionmark = true;
                    }
                    if (!Directory.Exists(OnlineSavesFolder + "\\" + code))
                    {
                        CheckLevelFiles(code, true);
                        File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\ChallAttempts.txt", att);
                    }
                    else
                    {
                        string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\ChallAttempts.txt");
                        if (f == "" || f == null)
                        {
                            f = "0";
                        }
                        int newatt = int.Parse(f);
                        int old = int.Parse(att);
                        if (old >= newatt) 
                        {
                            File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\ChallAttempts.txt", old.ToString());
                        }
                    }
                }
            }
            if (MergeCopy == 2 || MergeCopy == 3)
            {
                var h = File.ReadAllLines(Paths.ConfigPath + "\\LevelPlaytime.json");
                bool returnquestionmark = false;
                for (int i = 0; i < h.Length; i++)
                {
                    if (returnquestionmark) continue;
                    if (i == 0) continue;
                    var d = h[i].Split(':');
                    var mode = d[0].Substring(3);
                    var code = d[1];
                    var playtime = d[2];
                    code = code.Substring(0, code.Length - 1);
                    if (playtime.EndsWith(",")) 
                    {
                        playtime = playtime.Substring(1, playtime.Length - 2);
                    }
                    else
                    {
                        playtime = playtime.Substring(1);
                        returnquestionmark = true;
                    }
                    if (code.EndsWith(".c") || code.EndsWith(".v"))
                    {
                        code = code.Substring(0, code.Length - 2);
                    }
                    if (mode == "local")
                    {
                    }
                    if (mode == "code")
                    {
                    }
                    if (mode == "local")
                    {
                        if (!Directory.Exists(LocalSavesFolder + "\\" + code))
                        {
                            CheckLevelFiles(code, false);
                            File.WriteAllText(LocalSavesFolder + "\\" + code + "\\UnknownPlaytime.txt", playtime);
                        }
                        else
                        {
                            string f = File.ReadAllText(LocalSavesFolder + "\\" + code + "\\FreeplayPlaytime.txt");
                            if (f == "" || f == null)
                            {
                                f = "0";
                            }
                            string g = File.ReadAllText(LocalSavesFolder + "\\" + code + "\\ChallengePlaytime.txt");
                            if (g == "" || g == null)
                            {
                                g = "0";
                            }
                            string C = File.ReadAllText(LocalSavesFolder + "\\" + code + "\\UnknownPlaytime.txt");
                            if (C == "" || C == null)
                            {
                                C = "0";
                            }
                            int j = int.Parse(f);
                            int b = int.Parse(g);
                            int c = int.Parse(C);
                            int newplaytime = j + b;
                            int old = int.Parse(playtime);
                            int oldcheck = old - newplaytime;
                            if (oldcheck > 0 && old > c) 
                            {
                                File.WriteAllText(LocalSavesFolder + "\\" + code + "\\UnknownPlaytime.txt", old.ToString());
                            }
                        }
                    }
                    else
                    {
                        if (!Directory.Exists(OnlineSavesFolder + "\\" + code))
                        {
                            CheckLevelFiles(code, true);
                            File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\UnknownPlaytime.txt", playtime);
                        }
                        else
                        {
                            string f = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\FreeplayPlaytime.txt");
                            if (f == "" || f == null)
                            {
                                f = "0";
                            }
                            string g = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\ChallengePlaytime.txt");
                            if (g == "" || g == null)
                            {
                                g = "0";
                            }
                            string C = File.ReadAllText(OnlineSavesFolder + "\\" + code + "\\UnknownPlaytime.txt");
                            if (C == "" || C == null)
                            {
                                C = "0";
                            }
                            int j = int.Parse(f);
                            int b = int.Parse(g);
                            int c = int.Parse(C);
                            int newplaytime = j + b;
                            int old = int.Parse(playtime);
                            int oldcheck = old - newplaytime;
                            if (oldcheck > 0 && old > c) 
                            {
                                File.WriteAllText(OnlineSavesFolder + "\\" + code + "\\UnknownPlaytime.txt", old.ToString());
                            }
                        }
                    }
                }
            }
        }
        // [HarmonyPatch(typeof(UndergroundComputer), nameof(UndergroundComputer.LoadSnapshotIntoPortalSlot))] after first click
        [HarmonyPatch(typeof(UndergroundComputer), nameof(UndergroundComputer.LoadCurrentRecentCodeIntoSlot))] // first click
        static class Log3
        {
            static void Prefix(PickableBuildButton.LevelSlotEnum slot)
            {
                var h = slot.ToString();
                string DataText = h + ":" + CachedCode + ":" + CachedTimestamp;
                string[] newData = File.ReadAllLines(PortalDataFile);
                newData[(int)slot] = DataText;
                File.WriteAllLines(PortalDataFile, newData);
            }
        }
     }
}