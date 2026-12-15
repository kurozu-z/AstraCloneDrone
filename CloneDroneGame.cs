using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Astra.Sdk;
using UnityEngine;

namespace AstraCloneDrone
{
    /// <summary>
    /// Reads Clone Drone in the Danger Zone state strictly through <see cref="GameType"/> and
    /// reflection, with zero compile-time dependency on the game's assemblies.
    /// </summary>
    internal static class CloneDroneGame
    {
        // ---- Types ----
        static readonly GameType CharacterTrackerType = GameType.Find("CharacterTracker");
        static readonly GameType CharacterType = GameType.Find("Character");
        static readonly GameType FirstPersonMoverType = GameType.Find("FirstPersonMover");
        static readonly GameType PlayerCameraManagerType = GameType.Find("PlayerCameraManager");
        static readonly GameType GameFlowManagerType = GameType.Find("GameFlowManager");
        static readonly GameType GameUIRootType = GameType.Find("GameUIRoot");
        static readonly GameType UpgradeUIType = GameType.Find("UpgradeUI");
        static readonly GameType GameModeManagerType = GameType.Find("GameModeManager");
        static readonly GameType GameDataManagerType = GameType.Find("GameDataManager");
        static readonly GameType UpgradeManagerType = GameType.Find("UpgradeManager");
        static readonly GameType UpgradeDescriptionType = GameType.Find("UpgradeDescription");
        static readonly GameType UpgradeCollectionType = GameType.Find("UpgradeCollection");
        static readonly GameType LevelManagerType = GameType.Find("LevelManager");
        static readonly GameType LevelDescriptionType = GameType.Find("LevelDescription");
        static readonly GameType EnemyCountType = GameType.Find("EnemyCount");
        static readonly GameType EndlessModeManagerType = GameType.Find("EndlessModeManager");
        static readonly GameType PhysicsManagerType = GameType.Find("PhysicsManager");

        // ---- CharacterTracker ----
        static readonly Member<object> PlayerMover = CharacterTrackerType.Member<object>("_playerFirstPersonMover");
        static readonly Member<IList> LivingCharacters = CharacterTrackerType.Member<IList>("_livingCharacters");

        // ---- Character / FirstPersonMover ----
        static readonly Member<bool> IsAlive = CharacterType.Member<bool>("_isAlive");
        static readonly Member<bool> HasLocalControl = CharacterType.Member<bool>("_hasLocalControl");
        static readonly Member<bool> IsDetached = CharacterType.Member<bool>("_isDetached");
        static readonly Member<bool> IsPlayerTeam = CharacterType.Member<bool>("IsPlayerTeam");
        static readonly Member<bool> IsNeutral = CharacterType.Member<bool>("IsNeutral");
        static readonly Member<bool> IgnoreForVictory = CharacterType.Member<bool>("_ignoreForVictoryCount");
        static readonly Member<object> CharEnemyType = CharacterType.Member<object>("CharacterType");
        static readonly Member<IDictionary> DamagedBodyParts = CharacterType.Member<IDictionary>("_damagedBodyParts");
        static readonly Member<bool> HasLostAnyArmor = CharacterType.Member<bool>("_hasLostAnyArmor");

        static readonly Member<bool> IsOnGround = FirstPersonMoverType.Member<bool>("isOnGround");
        static readonly Member<bool> IsJetpackEngaged = FirstPersonMoverType.Member<bool>("_isJetpackEngaged");
        static readonly Member<bool> IsJumping = FirstPersonMoverType.Member<bool>("_isJumping");
        static readonly Member<bool> IsFalling = FirstPersonMoverType.Member<bool>("_isFalling");
        static readonly Member<bool> IsOnFloorFromKick = FirstPersonMoverType.Member<bool>("_isOnFloorFromKick");
        static readonly Member<bool> IsSlowMoAiming = FirstPersonMoverType.Member<bool>("_isSlowMoAiming");
        static readonly Member<bool> IsGrabbedForUpgrade = FirstPersonMoverType.Member<bool>("_isGrabbedForUpgrade");
        static readonly Member<CharacterController> CharController = FirstPersonMoverType.Member<CharacterController>("_characterController");
        static readonly Member<object> CharUpgradeCollection = FirstPersonMoverType.Member<object>("_upgradeCollection");
        static readonly Member<IDictionary> UpgradeLevels = UpgradeCollectionType.Member<IDictionary>("_upgradeLevels");

        // ---- GameFlowManager / GameUIRoot ----
        static readonly Member<bool> HasWonRound = GameFlowManagerType.Member<bool>("_hasWonRound");
        static readonly Member<bool> HasPlayerDied = GameFlowManagerType.Member<bool>("_hasPlayerDied");
        static readonly Member<bool> RoundStartedField = GameFlowManagerType.Member<bool>("_hasRoundStarted");
        static readonly Member<object> TitleScreenUI = GameUIRootType.Member<object>("TitleScreenUI");
        static readonly Member<object> UpgradeUI = GameUIRootType.Member<object>("UpgradeUI");
        static readonly Member<object> EscMenu = GameUIRootType.Member<object>("EscMenu");
        static readonly Member<object> SettingsMenu = GameUIRootType.Member<object>("SettingsMenu");

        // ---- UpgradeManager / UpgradeDescription ----
        static readonly Member<IList> UpgradeDescriptions = UpgradeManagerType.Member<IList>("UpgradeDescriptions");
        static readonly Member<object> UpgradeDescType = UpgradeDescriptionType.Member<object>("UpgradeType");
        static readonly Member<int> UpgradeDescLevel = UpgradeDescriptionType.Member<int>("Level");
        static readonly Member<string> UpgradeDescName = UpgradeDescriptionType.Member<string>("UpgradeName");
        static readonly Member<int> UpgradeDescCostDefault = UpgradeDescriptionType.Member<int>("SkillPointCostDefault");
        static readonly Member<bool> UpgradeDescRepeatable = UpgradeDescriptionType.Member<bool>("IsRepeatable");

        // ---- LevelDescription / EnemyCount ----
        static readonly Member<string> LevelDescId = LevelDescriptionType.Member<string>("LevelID");
        static readonly Member<object> LevelDescTier = LevelDescriptionType.Member<object>("DifficultyTier");
        static readonly Member<IList> LevelDescEnemies = LevelDescriptionType.Member<IList>("EnemyCounts");
        static readonly Member<object> EnemyCountTypeField = EnemyCountType.Member<object>("EnemyType");
        static readonly Member<int> EnemyCountValue = EnemyCountType.Member<int>("Count");
        static readonly Member<int> EnemyCountArmor = EnemyCountType.Member<int>("CountWithArmor");

        // ---- Cached Methods ----
        static readonly MethodInfo GetMainCameraMethod = FindMethod(PlayerCameraManagerType, "GetMainCamera", BindingFlags.Instance);
        static readonly MethodInfo UpgradeUIIsVisibleMethod = FindMethod(UpgradeUIType, "IsVisible", BindingFlags.Instance);

        static readonly MethodInfo ModeIsOnTitleMethod = FindMethod(GameModeManagerType, "IsOnTitleScreen", BindingFlags.Static);
        static readonly MethodInfo ModeStoryMethod = FindMethod(GameModeManagerType, "UsesStoryModeData", BindingFlags.Static);
        static readonly MethodInfo ModeEndlessMethod = FindMethod(GameModeManagerType, "UsesEndlessModeData", BindingFlags.Static);
        static readonly MethodInfo ModeChallengeMethod = FindMethod(GameModeManagerType, "IsChallenge", BindingFlags.Static);
        static readonly MethodInfo ModeCoopMethod = FindMethod(GameModeManagerType, "IsCoop", BindingFlags.Static);
        static readonly MethodInfo ModeTwitchMethod = FindMethod(GameModeManagerType, "IsTwitchMode", BindingFlags.Static);
        static readonly MethodInfo ModePvpMethod = FindMethod(GameModeManagerType, "IsMultiplayerPvPMode", BindingFlags.Static);
        static readonly MethodInfo ModeEditorMethod = FindMethod(GameModeManagerType, "IsInLevelEditor", BindingFlags.Static);
        static readonly MethodInfo ModeMultiplayerMethod = FindMethod(GameModeManagerType, "IsMultiplayer", BindingFlags.Static);

        static readonly MethodInfo DataGetSkillPointsMethod = FindMethod(GameDataManagerType, "GetAvailableSkillPoints", BindingFlags.Instance);
        static readonly MethodInfo DataGetNumClonesMethod = FindMethod(GameDataManagerType, "GetNumClones", BindingFlags.Instance);
        static readonly MethodInfo DataGetLevelsWonMethod = FindMethod(GameDataManagerType, "GetNumberOfLevelsWon", BindingFlags.Instance);

        static readonly MethodInfo UpgradeMgrSkillPointsMethod = FindMethod(UpgradeManagerType, "GetAvailableSkillPoints", BindingFlags.Instance, 1);
        static readonly MethodInfo UpgradeMgrDictMethod = FindMethod(UpgradeManagerType, "GetPlayerUpgradeDictionary", BindingFlags.Instance, 1);
        static readonly MethodInfo UpgradeMgrCanUpgradeMethod = FindMethod(UpgradeManagerType, "CanUpgrade", BindingFlags.Instance, 2);
        static readonly MethodInfo UpgradeDescGetCostMethod = FindMethod(UpgradeDescriptionType, "GetSkillPointCost", BindingFlags.Instance);

        static readonly MethodInfo LevelMgrCurrentDescMethod = FindMethod(LevelManagerType, "GetCurrentLevelDescription", BindingFlags.Instance);
        static readonly MethodInfo LevelMgrCurrentIdMethod = FindMethod(LevelManagerType, "GetCurrentLevelID", BindingFlags.Instance);
        static readonly MethodInfo EndlessGetCurrentTierMethod = FindMethod(EndlessModeManagerType, "GetCurrentDifficultyTier", BindingFlags.Instance);

        static MethodInfo FindMethod(GameType gt, string name, BindingFlags scope, int paramCount = 0)
        {
            var t = gt.ClrType;
            if (t == null) return null;
            var flags = scope | BindingFlags.Public | BindingFlags.NonPublic;
            for (var cur = t; cur != null; cur = cur.BaseType)
            {
                foreach (var m in cur.GetMethods(flags))
                {
                    if (m.Name == name && m.GetParameters().Length == paramCount)
                        return m;
                }
            }
            return null;
        }

        static T Invoke<T>(MethodInfo m, object target, params object[] args)
        {
            if (m == null) return default;
            if (!m.IsStatic && target == null) return default;
            try
            {
                var r = m.Invoke(target, args);
                return r is T v ? v : default;
            }
            catch
            {
                return default;
            }
        }

        public static int EnvironmentMask => PhysicsManagerType.Static<int>("_environmentLayerMask");

        public static bool IsOnTitleScreen()
        {
            if (Invoke<bool>(ModeIsOnTitleMethod, null)) return true;
            var uiRoot = GameUIRootType.Static<object>("Instance");
            var title = TitleScreenUI.Get(uiRoot) as Component;
            return title != null && title.gameObject.activeSelf;
        }

        public static bool IsPauseOrSettingsOpen()
        {
            var uiRoot = GameUIRootType.Static<object>("Instance");
            if (uiRoot == null) return false;
            var esc = EscMenu.Get(uiRoot) as Component;
            if (esc != null && esc.gameObject.activeSelf) return true;
            var settings = SettingsMenu.Get(uiRoot) as Component;
            return settings != null && settings.gameObject.activeSelf;
        }

        public static bool IsUpgradeUIOpen()
        {
            var uiRoot = GameUIRootType.Static<object>("Instance");
            var uui = UpgradeUI.Get(uiRoot);
            return uui != null && Invoke<bool>(UpgradeUIIsVisibleMethod, uui);
        }

        public static bool IsMultiplayer => Invoke<bool>(ModeMultiplayerMethod, null);

        public static string GetModeName()
        {
            if (Invoke<bool>(ModeEditorMethod, null)) return "editor";
            if (Invoke<bool>(ModeCoopMethod, null)) return "coop";
            if (Invoke<bool>(ModePvpMethod, null)) return "pvp";
            if (Invoke<bool>(ModeChallengeMethod, null)) return "challenge";
            if (Invoke<bool>(ModeTwitchMethod, null)) return "twitch";
            if (Invoke<bool>(ModeEndlessMethod, null)) return "endless";
            if (Invoke<bool>(ModeStoryMethod, null)) return "story";
            return "other";
        }

        public static Camera LocateCamera()
        {
            var pcm = PlayerCameraManagerType.Static<object>("Instance");
            var cam = Invoke<Camera>(GetMainCameraMethod, pcm);
            if (cam != null && cam.isActiveAndEnabled && cam.targetTexture == null)
                return cam;

            var main = Camera.main;
            if (main != null && main.isActiveAndEnabled && main.targetTexture == null)
                return main;

            return cam != null && cam.isActiveAndEnabled ? cam : main;
        }

        public static Component GetLocalPlayerComponent()
        {
            if (IsOnTitleScreen()) return null;

            var tracker = CharacterTrackerType.Static<object>("Instance");
            if (tracker == null) return null;

            var primary = PlayerMover.Get(tracker) as Component;
            if (IsValidLocalPlayer(primary, requireLocalControl: IsMultiplayer))
                return primary;

            var living = LivingCharacters.Get(tracker);
            if (living != null)
            {
                bool mp = IsMultiplayer;
                foreach (var item in living)
                {
                    if (item is Component c && IsValidLocalPlayer(c, requireLocalControl: mp))
                        return c;
                }
            }

            return null;
        }

        static bool IsValidLocalPlayer(Component c, bool requireLocalControl)
        {
            if (c == null || !c.gameObject.activeInHierarchy) return false;
            if (!IsAlive.Get(c) || IsDetached.Get(c)) return false;
            if (requireLocalControl && !HasLocalControl.Get(c)) return false;
            if (!FirstPersonMoverType.ClrType?.IsInstanceOfType(c) ?? false) return false;
            return true;
        }

        public static PlayerInfo? LocatePlayer(Camera _)
        {
            var p = GetLocalPlayerComponent();
            if (p == null) return null;

            bool crawling = IsCrawling(p);
            bool jetpack = IsJetpackEngaged.Get(p);
            bool jumping = IsJumping.Get(p);
            bool grounded = IsOnGround.Get(p) && !jetpack && !jumping;

            float height = 0f;
            if (!crawling)
            {
                var cc = CharController.Get(p);
                float raw = cc != null ? cc.height * Mathf.Max(0.5f, p.transform.lossyScale.y) : 2.0f;
                height = raw > 0.3f ? raw : 2.0f;
            }

            return new PlayerInfo
            {
                Feet = p.transform.position,
                Forward = p.transform.forward,
                Root = p.gameObject,
                Grounded = grounded,
                Height = height,
            };
        }

        public static bool IsCrawling(Component player)
        {
            if (player == null) return false;
            if (IsOnFloorFromKick.Get(player)) return true;
            var dmg = DamagedBodyParts.Get(player);
            if (dmg == null) return false;
            bool leftDamaged = false, rightDamaged = false;
            foreach (DictionaryEntry e in dmg)
            {
                if (e.Value is bool b && b && e.Key != null)
                {
                    string part = e.Key.ToString();
                    if (part == "LeftLeg") leftDamaged = true;
                    else if (part == "RightLeg") rightDamaged = true;
                }
            }
            return leftDamaged && rightDamaged;
        }

        public static int GetDamagedLimbCount(Component player)
        {
            if (player == null) return 0;
            var dmg = DamagedBodyParts.Get(player);
            if (dmg == null) return 0;
            int count = 0;
            foreach (DictionaryEntry e in dmg)
            {
                if (e.Value is bool b && b) count++;
            }
            return count;
        }

        public static bool HasPlayerLostArmor(Component player) => player != null && HasLostAnyArmor.Get(player);
        public static bool PlayerJetpack(Component player) => player != null && IsJetpackEngaged.Get(player);
        public static bool PlayerJumping(Component player) => player != null && IsJumping.Get(player);
        public static bool PlayerFalling(Component player) => player != null && IsFalling.Get(player);
        public static bool PlayerAiming(Component player) => player != null && IsSlowMoAiming.Get(player);
        public static bool PlayerGrabbedForUpgrade(Component player) => player != null && IsGrabbedForUpgrade.Get(player);

        public static bool IsPlayerDeadInSession()
        {
            if (IsOnTitleScreen()) return false;
            var gfm = GameFlowManagerType.Static<object>("Instance");
            if (gfm != null && HasPlayerDied.Get(gfm)) return true;
            var tracker = CharacterTrackerType.Static<object>("Instance");
            if (tracker == null) return false;
            var primary = PlayerMover.Get(tracker) as Component;
            return primary != null && !IsAlive.Get(primary);
        }

        public static bool HasWonCurrentRound()
        {
            var gfm = GameFlowManagerType.Static<object>("Instance");
            return gfm != null && HasWonRound.Get(gfm);
        }

        public static bool HasRoundStarted()
        {
            var gfm = GameFlowManagerType.Static<object>("Instance");
            return gfm != null && RoundStartedField.Get(gfm);
        }

        public static int GetSkillPoints()
        {
            var um = UpgradeManagerType.Static<object>("Instance");
            if (um != null && UpgradeMgrSkillPointsMethod != null)
                return Invoke<int>(UpgradeMgrSkillPointsMethod, um, new object[] { null });
            var dm = GameDataManagerType.Static<object>("Instance");
            return Invoke<int>(DataGetSkillPointsMethod, dm);
        }

        public static int GetClonesLeft()
        {
            var dm = GameDataManagerType.Static<object>("Instance");
            return Invoke<int>(DataGetNumClonesMethod, dm);
        }

        public static int GetLevelsWon()
        {
            var dm = GameDataManagerType.Static<object>("Instance");
            return Invoke<int>(DataGetLevelsWonMethod, dm);
        }

        public static string GetCurrentLevelId()
        {
            var lm = LevelManagerType.Static<object>("Instance");
            var id = Invoke<string>(LevelMgrCurrentIdMethod, lm);
            if (!string.IsNullOrEmpty(id)) return id;
            var desc = Invoke<object>(LevelMgrCurrentDescMethod, lm);
            return desc != null ? (LevelDescId.Get(desc) ?? "") : "";
        }

        public static string NormalizeTier(object tierEnum)
        {
            if (tierEnum == null) return "none";
            switch (tierEnum.ToString().ToLowerInvariant())
            {
                case "bronze": return "bronze";
                case "silver": return "silver";
                case "gold": return "gold";
                case "diamond": return "diamond";
                case "titanium": return "titanium";
                case "uranium": return "uranium";
                case "insanium": return "insanium";
                case "debugtest": return "debug";
                default: return "none";
            }
        }

        public static string GetCurrentTier()
        {
            var lm = LevelManagerType.Static<object>("Instance");
            var desc = Invoke<object>(LevelMgrCurrentDescMethod, lm);
            if (desc != null)
            {
                var tier = NormalizeTier(LevelDescTier.Get(desc));
                if (tier != "none") return tier;
            }
            var em = EndlessModeManagerType.Static<object>("Instance");
            return NormalizeTier(Invoke<object>(EndlessGetCurrentTierMethod, em));
        }

        public static string GetNextTier()
        {
            var em = EndlessModeManagerType.Static<object>("Instance");
            if (em != null)
            {
                var t = NormalizeTier(Invoke<object>(EndlessGetCurrentTierMethod, em));
                if (t != "none") return t;
            }
            return GetCurrentTier();
        }

        public static int GetLivingEnemiesCount()
        {
            var tracker = CharacterTrackerType.Static<object>("Instance");
            var living = LivingCharacters.Get(tracker);
            if (living == null) return 0;
            int count = 0;
            foreach (var item in living)
            {
                if (!(item is Component c) || !c.gameObject.activeInHierarchy) continue;
                if (!IsAlive.Get(c) || IsPlayerTeam.Get(c) || IsNeutral.Get(c) || IgnoreForVictory.Get(c)) continue;
                count++;
            }
            return count;
        }

        public struct EnemyBreakdown
        {
            public string Source;
            public int Total;
            public int Armored;
            public int Bow;
            public int SwordSpear;
            public int Hammer;
            public int JetpackOrKick;
            public string Special;
        }

        public static EnemyBreakdown GetEnemyBreakdown()
        {
            var result = new EnemyBreakdown { Source = "none", Special = "" };
            var specials = new List<string>();

            // Prefer live enemies if combat is active and enemies are spawned, else LevelDescription.EnemyCounts.
            var tracker = CharacterTrackerType.Static<object>("Instance");
            var living = LivingCharacters.Get(tracker);
            bool anyLiving = false;
            if (living != null && !IsOnTitleScreen())
            {
                foreach (var item in living)
                {
                    if (!(item is Component c) || !c.gameObject.activeInHierarchy) continue;
                    if (!IsAlive.Get(c) || IsPlayerTeam.Get(c) || IsNeutral.Get(c) || IgnoreForVictory.Get(c)) continue;
                    anyLiving = true;
                    string typeName = CharEnemyType.Get(c)?.ToString() ?? "";
                    AccumulateEnemy(ref result, typeName, 1, 0, specials);
                }
            }
            if (anyLiving)
            {
                result.Source = "living_arena";
                result.Special = JoinCap64(specials);
                return result;
            }

            var lm = LevelManagerType.Static<object>("Instance");
            var desc = Invoke<object>(LevelMgrCurrentDescMethod, lm);
            var counts = desc != null ? LevelDescEnemies.Get(desc) : null;
            if (counts != null && counts.Count > 0)
            {
                result.Source = "level_description";
                foreach (var ec in counts)
                {
                    if (ec == null) continue;
                    string typeName = EnemyCountTypeField.Get(ec)?.ToString() ?? "";
                    int cnt = EnemyCountValue.Get(ec);
                    int arm = EnemyCountArmor.Get(ec);
                    if (cnt > 0) AccumulateEnemy(ref result, typeName, cnt, arm, specials);
                }
                result.Special = JoinCap64(specials);
            }
            return result;
        }

        static void AccumulateEnemy(ref EnemyBreakdown r, string typeName, int cnt, int arm, List<string> specials)
        {
            r.Total += cnt;
            r.Armored += arm;
            if (typeName.Contains("Bowman")) r.Bow += cnt;
            else if (typeName.Contains("Hammer")) r.Hammer += cnt;
            else if (typeName.Contains("Spear") || typeName.Contains("Sword")) r.SwordSpear += cnt;

            if (typeName.Contains("Jetpack") || typeName.Contains("Kick")) r.JetpackOrKick += cnt;

            if (typeName.Contains("Raptor") || typeName.Contains("BattleCruiser") || typeName.Contains("Battlecruiser")
                || typeName.Contains("Emperor") || typeName.Contains("Fleet") || typeName.Contains("Spidertron")
                || typeName.Contains("SawDog") || typeName.Contains("Sawberus") || typeName.Contains("Unicycle"))
            {
                specials.Add(cnt > 1 ? $"{ShortEnemyName(typeName)}x{cnt}" : ShortEnemyName(typeName));
            }
        }

        static string ShortEnemyName(string n) => n
            .Replace("BattleCruiser", "Cruiser")
            .Replace("Battlecruiser", "Cruiser")
            .Replace("SawbladeUnicycle", "Unicycle")
            .Replace("MindSpace", "MS_");

        public static Dictionary<string, int> GetOwnedUpgrades()
        {
            var dict = new Dictionary<string, int>(StringComparer.Ordinal);
            IDictionary raw = null;
            var um = UpgradeManagerType.Static<object>("Instance");
            if (um != null && UpgradeMgrDictMethod != null)
                raw = Invoke<IDictionary>(UpgradeMgrDictMethod, um, new object[] { null });

            if (raw == null)
            {
                var p = GetLocalPlayerComponent();
                var uc = p != null ? CharUpgradeCollection.Get(p) : null;
                if (uc != null) raw = UpgradeLevels.Get(uc);
            }

            if (raw != null)
            {
                foreach (DictionaryEntry e in raw)
                {
                    if (e.Key != null && e.Value is int lvl && lvl > 0)
                        dict[e.Key.ToString()] = lvl;
                }
            }
            return dict;
        }

        public struct AvailableUpgradeItem
        {
            public string TypeName;
            public int Level;
            public int Cost;
            public string Category;
            public string ShortLabel;
        }

        public static List<AvailableUpgradeItem> GetAvailableUpgrades()
        {
            var list = new List<AvailableUpgradeItem>();
            var um = UpgradeManagerType.Static<object>("Instance");
            if (um == null) return list;
            var descs = UpgradeDescriptions.Get(um);
            if (descs == null) return list;

            foreach (var d in descs)
            {
                if (d == null) continue;
                bool can = Invoke<bool>(UpgradeMgrCanUpgradeMethod, um, d, null);
                if (!can) continue;

                string typeName = UpgradeDescType.Get(d)?.ToString() ?? "";
                if (string.IsNullOrEmpty(typeName) || typeName == "None") continue;
                int level = UpgradeDescLevel.Get(d);
                int cost = UpgradeDescGetCostMethod != null
                    ? Invoke<int>(UpgradeDescGetCostMethod, d)
                    : UpgradeDescCostDefault.Get(d);
                if (cost < 0) continue;

                string cat = CategorizeUpgrade(typeName);
                string shortName = ShortUpgradeName(typeName);
                list.Add(new AvailableUpgradeItem
                {
                    TypeName = typeName,
                    Level = level,
                    Cost = cost,
                    Category = cat,
                    ShortLabel = level > 1 ? $"{shortName}{level}({cost})" : $"{shortName}({cost})",
                });
            }
            return list;
        }

        static string CategorizeUpgrade(string t)
        {
            switch (t)
            {
                case "SwordUnlock":
                case "BowUnlock":
                case "Hammer":
                case "SpearUnlock":
                case "Claws":
                case "FlameBreath":
                case "FireSword":
                case "FireArrow":
                case "FireHammer":
                case "FireSpear":
                case "FireClaws":
                case "FireGrenade":
                case "AimTime":
                case "ArrowWidth":
                case "SeekingArrows":
                case "DualWieldingSwordHammer":
                case "HammerSpikeWave":
                case "EMPSpear":
                case "EmpHammer":
                case "EnergyLaser":
                case "UnbalanceOpponentSword":
                case "UnbalanceOpponentSpear":
                case "SmashJump":
                case "JumpAtEnemy":
                case "RaptorBite":
                    return "offense";

                case "BlockArrows":
                case "BlockSwords":
                case "Armor":
                case "GiveArmor":
                case "FireResistance":
                case "ShieldBash":
                case "ShieldSize":
                case "ShootDownArrows":
                case "Repair":
                case "GoodForm":
                    return "defense";

                case "Jetpack":
                case "Dash":
                case "EnergyCapacity":
                case "EnergyRecharge":
                case "GetUp":
                case "KickUnlock":
                case "KickPower":
                case "Size":
                    return "mobility";

                default:
                    return "utility";
            }
        }

        public static string ShortUpgradeName(string t) => t switch
        {
            "SwordUnlock" => "Sword",
            "BowUnlock" => "Bow",
            "SpearUnlock" => "Spear",
            "KickUnlock" => "Kick",
            "BlockArrows" => "BlkArr",
            "BlockSwords" => "BlkSwd",
            "FireResistance" => "FireRes",
            "EnergyCapacity" => "EngCap",
            "EnergyRecharge" => "EngReg",
            "FireSword" => "FireSwd",
            "FireArrow" => "FireArr",
            "FireHammer" => "FireHam",
            "FireSpear" => "FireSpr",
            "FlameBreath" => "Flame",
            "ShootDownArrows" => "ShotArr",
            "SeekingArrows" => "SeekArr",
            "DualWieldingSwordHammer" => "DualWld",
            "KillsAbsorbsUpgrades" => "Absorb",
            "SummonAlly" => "Ally",
            "SummonFlameRaptor" => "Raptor",
            "SummonSawbladeUnicycle" => "Unicycle",
            _ => t.Length > 10 ? t.Substring(0, 10) : t,
        };

        public static string JoinCap64(IEnumerable<string> parts)
        {
            string acc = "";
            foreach (var p in parts)
            {
                if (string.IsNullOrEmpty(p)) continue;
                string next = acc.Length == 0 ? p : acc + "," + p;
                if (next.Length > 64) break;
                acc = next;
            }
            return acc;
        }
    }
}
