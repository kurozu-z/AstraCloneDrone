using System;
using System.Collections.Generic;
using Astra.Bridge;
using Astra.Sdk;
using UnityEngine;

namespace AstraCloneDrone
{
    /// <summary>
    /// Connects Clone Drone's level, enemies, player build, and upgrade options to Astra Link.
    /// </summary>
    internal static class CloneDroneLink
    {
        static bool wasDead;
        static bool wasRoundWon;
        static string lastContextKey;
        static int frameCounter;

        public static void Register(GameIntegration astra, CloneDroneBrain brain)
        {
            var link = astra.Link;

            link.Tool("come_here", _ =>
            {
                if (!AstraSdk.Drawn) return LinkResult.Refuse(LinkRefusal.NotHolding);
                var player = CloneDroneGame.GetLocalPlayerComponent();
                if (player == null) return LinkResult.Refuse(LinkRefusal.NotInWorld);

                float dist = brain.LastPosition.HasValue
                    ? Vector3.Distance(brain.LastPosition.Value, player.transform.position)
                    : 0f;
                bool arrived = dist <= 3.0f;
                if (!arrived) brain.RequestComeHere();

                return LinkResult.Done(new LinkData()
                    .Set("arrived", arrived)
                    .Set("distance_m", Math.Round(dist, 2)));
            });

            link.Tool("get_level_overview", _ =>
            {
                if (CloneDroneGame.IsOnTitleScreen())
                    return LinkResult.Refuse(LinkRefusal.NotInWorld);

                var b = CloneDroneGame.GetEnemyBreakdown();
                int meleeHeavy = b.Hammer + b.SwordSpear;
                int rangedOrSpecial = b.Bow + b.JetpackOrKick;
                string levelId = Clamp64(CloneDroneGame.GetCurrentLevelId());

                return LinkResult.Done(new LinkData()
                    .Set("mode", CloneDroneGame.GetModeName())
                    .Set("level_id", levelId)
                    .Set("tier", CloneDroneGame.GetCurrentTier())
                    .Set("next_tier", CloneDroneGame.GetNextTier())
                    .Set("levels_won", CloneDroneGame.GetLevelsWon())
                    .Set("archers", b.Bow)
                    .Set("melee_heavy", meleeHeavy)
                    .Set("ranged_or_special", rangedOrSpecial));
            });

            link.Tool("get_level_enemies", _ =>
            {
                if (CloneDroneGame.IsOnTitleScreen())
                    return LinkResult.Refuse(LinkRefusal.NotInWorld);

                var b = CloneDroneGame.GetEnemyBreakdown();
                return LinkResult.Done(new LinkData()
                    .Set("source", b.Source)
                    .Set("total_enemies", b.Total)
                    .Set("armored_count", b.Armored)
                    .Set("bow_enemies", b.Bow)
                    .Set("sword_spear_enemies", b.SwordSpear)
                    .Set("hammer_enemies", b.Hammer)
                    .Set("jetpack_or_kick_enemies", b.JetpackOrKick)
                    .Set("boss_or_special", Clamp64(b.Special)));
            });

            link.Tool("get_build_summary", _ =>
            {
                if (CloneDroneGame.IsOnTitleScreen())
                    return LinkResult.Refuse(LinkRefusal.NotInWorld);

                var owned = CloneDroneGame.GetOwnedUpgrades();
                var player = CloneDroneGame.GetLocalPlayerComponent();

                string weapons = FormatUpgradeGroup(owned, new[]
                {
                    ("SwordUnlock", "swd"), ("BowUnlock", "bow"), ("Hammer", "ham"),
                    ("SpearUnlock", "spr"), ("KickUnlock", "kck"), ("Claws", "clw")
                });
                string defense = FormatUpgradeGroup(owned, new[]
                {
                    ("Armor", "arm"), ("BlockArrows", "blkArr"), ("BlockSwords", "blkSwd"),
                    ("FireResistance", "fireRes"), ("ShieldSize", "shld")
                });
                string mobility = FormatUpgradeGroup(owned, new[]
                {
                    ("Jetpack", "jet"), ("Dash", "dsh"), ("EnergyCapacity", "eCap"),
                    ("EnergyRecharge", "eReg"), ("GetUp", "getUp")
                });
                string special = FormatUpgradeGroup(owned, new[]
                {
                    ("FireSword", "fSwd"), ("FireArrow", "fArr"), ("FireHammer", "fHam"),
                    ("FlameBreath", "flm"), ("SummonAlly", "ally"), ("Repair", "rep")
                });

                return LinkResult.Done(new LinkData()
                    .Set("skill_points", CloneDroneGame.GetSkillPoints())
                    .Set("clones", CloneDroneGame.GetClonesLeft())
                    .Set("weapons", weapons)
                    .Set("defense", defense)
                    .Set("mobility", mobility)
                    .Set("fire_and_special", special)
                    .Set("damaged_limbs", CloneDroneGame.GetDamagedLimbCount(player))
                    .Set("has_armor_missing", CloneDroneGame.HasPlayerLostArmor(player)));
            });

            link.Tool("get_available_upgrades", args =>
            {
                if (CloneDroneGame.IsOnTitleScreen())
                    return LinkResult.Refuse(LinkRefusal.NotInWorld);

                string category = args.Str("category") ?? "all";
                if (category != "all" && category != "offense" && category != "defense"
                    && category != "mobility" && category != "utility")
                {
                    return LinkResult.Refuse(LinkRefusal.BadArgs);
                }

                var items = CloneDroneGame.GetAvailableUpgrades();
                var offense = new List<string>();
                var defense = new List<string>();
                var mobility = new List<string>();
                var utility = new List<string>();
                var best = new List<string>();

                foreach (var item in items)
                {
                    if (category != "all" && item.Category != category) continue;
                    best.Add(item.ShortLabel);
                    switch (item.Category)
                    {
                        case "offense": offense.Add(item.ShortLabel); break;
                        case "defense": defense.Add(item.ShortLabel); break;
                        case "mobility": mobility.Add(item.ShortLabel); break;
                        default: utility.Add(item.ShortLabel); break;
                    }
                }

                return LinkResult.Done(new LinkData()
                    .Set("skill_points", CloneDroneGame.GetSkillPoints())
                    .Set("upgrade_ui_open", CloneDroneGame.IsUpgradeUIOpen())
                    .Set("affordable_count", items.Count)
                    .Set("best_picks", CloneDroneGame.JoinCap64(best))
                    .Set("offense_ready", CloneDroneGame.JoinCap64(offense))
                    .Set("defense_ready", CloneDroneGame.JoinCap64(defense))
                    .Set("mobility_ready", CloneDroneGame.JoinCap64(mobility))
                    .Set("utility_ready", CloneDroneGame.JoinCap64(utility)));
            });

            link.OnFrame(() =>
            {
                bool onTitle = CloneDroneGame.IsOnTitleScreen();
                link.Quiet(onTitle || CloneDroneGame.IsPauseOrSettingsOpen());
                link.Alone(!CloneDroneGame.IsMultiplayer);

                bool dead = CloneDroneGame.IsPlayerDeadInSession();
                if (dead && !wasDead && !onTitle)
                {
                    link.Event("player_died", new LinkData()
                        .Set("level_id", Clamp64(CloneDroneGame.GetCurrentLevelId()))
                        .Set("clones_left", CloneDroneGame.GetClonesLeft()));
                }
                wasDead = dead;

                bool won = CloneDroneGame.HasWonCurrentRound();
                if (won && !wasRoundWon && !onTitle)
                {
                    link.Event("goal_reached", new LinkData()
                        .Set("level_id", Clamp64(CloneDroneGame.GetCurrentLevelId()))
                        .Set("skill_points", CloneDroneGame.GetSkillPoints()));
                }
                wasRoundWon = won;

                frameCounter++;
                string phase = ComputePhase(onTitle, dead, won);
                string mode = CloneDroneGame.GetModeName();
                string levelId = Clamp64(CloneDroneGame.GetCurrentLevelId());
                string tier = CloneDroneGame.GetCurrentTier();
                int sp = CloneDroneGame.GetSkillPoints();
                int clones = CloneDroneGame.GetClonesLeft();
                bool upgradeOpen = CloneDroneGame.IsUpgradeUIOpen();
                int enemies = CloneDroneGame.GetLivingEnemiesCount();

                string key = $"{phase}|{mode}|{levelId}|{tier}|{sp}|{clones}|{upgradeOpen}|{enemies}";
                if (key != lastContextKey || frameCounter % 60 == 0)
                {
                    lastContextKey = key;
                    link.Context(new LinkData()
                        .Set("phase", phase)
                        .Set("mode", mode)
                        .Set("level_id", levelId)
                        .Set("tier", tier)
                        .Set("skill_points", sp)
                        .Set("clones_left", clones)
                        .Set("upgrade_ui_open", upgradeOpen)
                        .Set("enemies_alive", enemies));
                }
            });
        }

        static string ComputePhase(bool onTitle, bool dead, bool won)
        {
            if (onTitle) return "title";
            if (dead) return "dead";
            if (CloneDroneGame.IsUpgradeUIOpen() || CloneDroneGame.PlayerGrabbedForUpgrade(CloneDroneGame.GetLocalPlayerComponent()))
                return "upgrade_room";
            if (won) return "victory";
            if (CloneDroneGame.HasRoundStarted()) return "combat";
            return "upgrade_room";
        }

        static string FormatUpgradeGroup(Dictionary<string, int> owned, (string Key, string Label)[] defs)
        {
            var parts = new List<string>();
            foreach (var (key, label) in defs)
            {
                if (owned.TryGetValue(key, out int lvl) && lvl > 0)
                    parts.Add($"{label}:{lvl}");
            }
            return parts.Count == 0 ? "none" : CloneDroneGame.JoinCap64(parts);
        }

        static string Clamp64(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= 64 ? s : s.Substring(0, 64);
        }
    }
}
