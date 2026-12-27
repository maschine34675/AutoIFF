#if SPT50
using AutoIFF.Codebase;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace AutoIFF.Patches
{
    internal class TraitorDetectionPatch : ModulePatch
    {
        private static readonly HashSet<string> ProvokedRules = new HashSet<string>
        {
            "ByHit", "Revenge", "Call", "Warn", "Gesture", "Pairs", "ByFollow", "Khorovod"
        };
        private static readonly HashSet<int> alertedGroups = new HashSet<int>();
        private static GameWorld alertedWorld;

        private static bool failureLogged;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotGroupHostility), nameof(BotGroupHostility.UpdatePlayerHostilityCollection));
        }
        [PatchPrefix]
        private static void Prefix(BotGroupHostility __instance, IPlayer player, out bool __state)
        {
            __state = false;

            try
            {
                var mainPlayer = Singleton<GameWorld>.Instance?.MainPlayer;
                if (mainPlayer == null || !GameObjects.Same(player, mainPlayer)) return;
                if (mainPlayer.Side != EPlayerSide.Savage) return;

                var enemies = __instance.Enemies;
                __state = enemies != null && !enemies.ContainsKey(player);
            }
            catch (Exception ex)
            {
                LogFailure(ex);
            }
        }

        [PatchPostfix]
        private static void Postfix(BotGroupHostility __instance, IPlayer player, HostilityEvaluationResult status, bool __state)
        {
            if (!__state) return;

            try
            {
                if (!__instance.Enemies.ContainsKey(player)) return;

                var group = __instance.OwnedGroup;
                if (group == null) return;

                WildSpawnType role = group.InitialBotType;
                string rule = status?.Rule;
                bool scavGroup = IsScavRole(role);
                bool traitor = scavGroup && rule != null && ProvokedRules.Contains(rule);

                Plugin.Log.LogDebug($"Group of {role} listed the player as an enemy (rule {rule}): "
                    + (traitor ? "counted as traitor alert." : scavGroup ? "ignored, not provoked in this raid." : "ignored, not a Scav group."));

                if (!traitor) return;

                var world = Singleton<GameWorld>.Instance;
                if (!GameObjects.Same(world, alertedWorld))
                {
                    alertedWorld = world;
                    alertedGroups.Clear();
                }

                if (!alertedGroups.Add(group.Id)) return;

                var manager = world.MainPlayer.GetComponent<IdentifierManager>();
                if (manager != null)
                    manager.SetTraitor();
            }
            catch (Exception ex)
            {
                LogFailure(ex);
            }
        }
        private static void LogFailure(Exception ex)
        {
            if (failureLogged) return;
            failureLogged = true;
            Plugin.Log.LogWarning($"Traitor check failed (logged once): {ex}");
        }

        private static bool IsScavRole(WildSpawnType role)
        {
            switch (role)
            {
                case WildSpawnType.assault:
                case WildSpawnType.assaultGroup:
                case WildSpawnType.marksman:
                case WildSpawnType.cursedAssault:
                case WildSpawnType.crazyAssaultEvent:
                    return true;
                default:
                    return false;
            }
        }
    }
}
#else
using AutoIFF.Codebase;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using System.Reflection;

namespace AutoIFF.Patches
{
    internal class TraitorDetectionPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotsGroup), nameof(BotsGroup.AddEnemy),
                new[] { typeof(IPlayer), typeof(EBotEnemyCause) });
        }

        private static bool failureLogged;

        [PatchPrefix]
        private static void Prefix(BotsGroup __instance, IPlayer person, out bool __state)
        {
            __state = person != null && __instance.Enemies != null && __instance.Enemies.ContainsKey(person);
        }

        [PatchPostfix]
        private static void Postfix(BotsGroup __instance, IPlayer person, EBotEnemyCause cause, bool __result, bool __state)
        {
            if (!__result || __state) return;

            try
            {
                var mainPlayer = Singleton<GameWorld>.Instance?.MainPlayer;
                if (mainPlayer == null) return;
                if (mainPlayer.Side != EPlayerSide.Savage) return;
                if (!ReferenceEquals(person, mainPlayer)) return;

                WildSpawnType role = __instance.InitialBotType;
                bool scavGroup = IsScavRole(role);
                bool arrival = IsArrivalCause(cause);
                bool traitor = scavGroup && !arrival;
                Plugin.Log.LogDebug($"Group of {role} listed the player as an enemy (cause {cause}): "
                    + (traitor ? "counted as traitor alert." : scavGroup ? "ignored, hostile on arrival." : "ignored, not a Scav group."));

                if (traitor)
                    mainPlayer.GetComponent<IdentifierManager>()?.SetTraitor();
            }
            catch (System.Exception ex)
            {
                if (!failureLogged)
                {
                    failureLogged = true;
                    Plugin.Log.LogWarning($"Traitor check failed (logged once): {ex}");
                }
            }
        }

        private static bool IsScavRole(WildSpawnType role)
        {
            switch (role)
            {
                case WildSpawnType.assault:
                case WildSpawnType.assaultGroup:
                case WildSpawnType.marksman:
                case WildSpawnType.cursedAssault:
                case WildSpawnType.crazyAssaultEvent:
                    return true;
                default:
                    return false;
            }
        }
        private static bool IsArrivalCause(EBotEnemyCause cause)
        {
            switch (cause)
            {
                case EBotEnemyCause.initial:
                case EBotEnemyCause.AddNewMember:
                case EBotEnemyCause.addPlayer:
                case EBotEnemyCause.addPlayerToBoss:
                case EBotEnemyCause.addCauseGroup:
                    return true;
                default:
                    return false;
            }
        }
    }
}
#endif
