using Astra.Sdk;
using UnityEngine;

namespace AstraCloneDrone
{
    /// <summary>
    /// Walks Astra beside the local robot, holds still when the Upgrade UI is open, and handles
    /// explicit "come_here" walks via <see cref="Gait"/> and <see cref="Footing"/>.
    /// </summary>
    internal sealed class CloneDroneBrain : IBrain
    {
        readonly Footing feet = new Footing();
        Gait gait;
        bool walkingToPlayer;
        float walkTimeLeft;
        Vector3 lastHerPos;
        bool hasLastHerPos;

        public Vector3? LastPosition => hasLastHerPos ? lastHerPos : (Vector3?)null;

        public void RequestComeHere(float durationSeconds = 4f)
        {
            walkingToPlayer = true;
            walkTimeLeft = durationSeconds;
        }

        public void Step(FrameContext f)
        {
            if (f.Her.Placed)
            {
                lastHerPos = f.Her.Position;
                hasLastHerPos = true;
            }

            if (!(f.Player is PlayerInfo p))
            {
                walkingToPlayer = false;
                f.Default.Step(f);
                return;
            }

            var playerComp = CloneDroneGame.GetLocalPlayerComponent();
            bool atUpgradeStation = CloneDroneGame.IsUpgradeUIOpen() || CloneDroneGame.PlayerGrabbedForUpgrade(playerComp);

            if (walkingToPlayer && f.Her.Placed)
            {
                walkTimeLeft -= f.DeltaTime;
                if (walkTimeLeft <= 0f)
                {
                    walkingToPlayer = false;
                    feet.Reset();
                }
                else
                {
                    if (StepWalkToPlayer(f, p))
                        return;
                    walkingToPlayer = false;
                    feet.Reset();
                }
            }

            if (atUpgradeStation && f.Her.Placed)
            {
                f.Hold(p.Feet);
                return;
            }

            f.Default.Step(f);
            if (f.Her.Placed)
            {
                lastHerPos = f.Her.Position;
                hasLastHerPos = true;
            }
        }

        bool StepWalkToPlayer(FrameContext f, PlayerInfo p)
        {
            float targetDist = Mathf.Max(1.2f, f.Follow.KeepDistance);
            if (!f.TrySpotNear(p.Feet, p.Forward, targetDist, out var spot))
                spot = p.Feet;

            Vector3 flatDelta = spot - f.Her.Position;
            flatDelta.y = 0f;
            float dist = flatDelta.magnitude;
            if (dist <= 0.35f)
            {
                f.Hold(p.Feet);
                return false;
            }

            if (gait.Speed <= 0.01f && Vector3.Angle(gait.Direction, flatDelta) > 90f)
                gait = Gait.Standing(f.Her.Facing);

            float maxSpeed = Mathf.Clamp(f.Follow.MaxSpeed, 2.5f, 7f);
            float pace = Mathf.Min(maxSpeed, Mathf.Max(1.8f, gait.ArriveSpeed(dist)));
            Vector3 step = gait.Walk(f.Her.Position, spot, pace, f.DeltaTime);
            Vector3 next = f.Her.Position + step;
            next.y = spot.y;

            feet.Step(f, next, gait.Direction);
            if (gait.Speed > 0.05f)
            {
                f.Her.Facing = Vector3.RotateTowards(f.Her.Facing, gait.Direction, 4.7f * f.DeltaTime, 0f);
            }
            else
            {
                Vector3 look = p.Feet - f.Her.Position;
                look.y = 0f;
                if (look.sqrMagnitude > 1e-4f)
                    f.Her.Facing = Vector3.RotateTowards(f.Her.Facing, look.normalized, 4.7f * f.DeltaTime, 0f);
            }

            lastHerPos = f.Her.Position;
            hasLastHerPos = true;
            return true;
        }
    }
}
