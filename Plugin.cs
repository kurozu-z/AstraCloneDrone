using System.Collections.Generic;
using Astra.Bridge;
using Astra.Sdk;
using BepInEx;

namespace AstraCloneDrone
{
    /// <summary>
    /// Astra integration for Clone Drone in the Danger Zone: tracks the local player robot,
    /// avoids title-screen dummy mechs, feeds movement/combat states, and exposes level and upgrade
    /// data to Astra Link.
    /// </summary>
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency(AstraSdk.Guid, AstraSdk.Dependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        bool loggedMissing;
        bool wasDead;
        int lastEnvMask;

        void Awake()
        {
            var astra = AstraSdk.Register(MyPluginInfo.PLUGIN_GUID, "Clone Drone in the Danger Zone")
                .DeclareParam("jetpack", ParamType.Bool)
                .DeclareParam("crawling", ParamType.Bool)
                .DeclareParam("falling", ParamType.Bool)
                .DeclareParam("jumping", ParamType.Bool)
                .DeclareParam("aiming", ParamType.Bool)
                .DeclareParam("in_upgrade_room", ParamType.Bool);

            astra.Defaults.MatchPlayerHeight = 0.85f;
            astra.Defaults.KeepDistance = 1.8f;
            astra.Defaults.FollowStart = 3.5f;
            astra.Defaults.TeleportDistance = 26f;

            var brain = new CloneDroneBrain();
            astra.UsePlayer(CloneDroneGame.LocatePlayer);
            astra.UseCamera(CloneDroneGame.LocateCamera);
            astra.UseBrain(brain);

            astra.OnFrame(f =>
            {
                int envMask = CloneDroneGame.EnvironmentMask;
                if (envMask != 0 && envMask != lastEnvMask)
                {
                    lastEnvMask = envMask;
                    astra.Defaults.GroundMask = envMask;
                }

                var player = CloneDroneGame.GetLocalPlayerComponent();
                bool inUpgrade = CloneDroneGame.IsUpgradeUIOpen() || CloneDroneGame.PlayerGrabbedForUpgrade(player);
                f.Params.Set("jetpack", CloneDroneGame.PlayerJetpack(player))
                        .Set("crawling", CloneDroneGame.IsCrawling(player))
                        .Set("falling", CloneDroneGame.PlayerFalling(player))
                        .Set("jumping", CloneDroneGame.PlayerJumping(player))
                        .Set("aiming", CloneDroneGame.PlayerAiming(player))
                        .Set("in_upgrade_room", inUpgrade);

                bool dead = CloneDroneGame.IsPlayerDeadInSession();
                if (dead && !wasDead) f.Cues.Trigger("player_died");
                wasDead = dead;

                if (!loggedMissing && GameType.Missing.Count > 0)
                {
                    loggedMissing = true;
                    Logger.LogWarning("Clone Drone GameType missing members: " + string.Join(", ", GameType.Missing));
                }
            });

            CloneDroneLink.Register(astra, brain);
            Logger.LogInfo("Astra for Clone Drone in the Danger Zone is ready");
        }
    }
}
