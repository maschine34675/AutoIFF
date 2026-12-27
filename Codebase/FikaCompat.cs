using System;
using System.Runtime.CompilerServices;
using EFT;
using Fika.Core.Main.Players;
using HarmonyLib;

namespace AutoIFF.Codebase
{
    internal static class FikaCompat
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Probe()
        {
            if (AccessTools.Field(typeof(FikaPlayer), nameof(FikaPlayer.IsObservedAI)) == null)
                throw new MissingFieldException(nameof(FikaPlayer), nameof(FikaPlayer.IsObservedAI));
            if (AccessTools.Method(typeof(ObservedPlayer), nameof(ObservedPlayer.ApplyClientShot)) == null)
                throw new MissingMethodException(nameof(ObservedPlayer), nameof(ObservedPlayer.ApplyClientShot));
            if (AccessTools.Method(typeof(ObservedPlayer), nameof(ObservedPlayer.ApplyDamageInfo)) == null)
                throw new MissingMethodException(nameof(ObservedPlayer), nameof(ObservedPlayer.ApplyDamageInfo));
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool IsObserved(Player target)
        {
            return target is ObservedPlayer;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool TryClassify(Player localPlayer, Player target, bool selfTraitor, out TargetClassification result)
        {
            result = default;
            result.Stance = ETargetStance.Wary;

            if (!(target is ObservedPlayer observed))
                return false;

            if (!observed.IsObservedAI)
            {
                result.Stance = ETargetStance.Friendly;
                result.RoleLabel = "Player";
                result.IsTeammate = true;
                return true;
            }

            var settings = observed.Profile?.Info?.Settings;
            if (settings == null)
                return false;

            result.RoleLabel = IdentifierManager.GetBotRoleLabel(observed);
            result.Stance = localPlayer.Side == EPlayerSide.Savage
                ? ClassifyBotForScav(settings.Role, selfTraitor || IsHostileToAllScavBots(localPlayer))
                : ClassifyBotForPmc(settings.Role, localPlayer.Side);
            return true;
        }
        private static ETargetStance ClassifyBotForPmc(WildSpawnType role, EPlayerSide localSide)
        {
            switch (role)
            {
                case WildSpawnType.gifter:
                case WildSpawnType.peacefullZryachiyEvent:
                    return ETargetStance.Friendly;
                case WildSpawnType.exUsec:
                    return localSide == EPlayerSide.Usec ? ETargetStance.Wary : ETargetStance.Hostile;

                case WildSpawnType.shooterBTR:
#if SPT50
                case WildSpawnType.sentry:
#endif
                    return ETargetStance.Wary;

                default:
                    return ETargetStance.Hostile;
            }
        }
        private static bool IsHostileToAllScavBots(Player localPlayer)
        {
            return localPlayer.Loyalty?.HostileScavs ?? false;
        }
        private static ETargetStance ClassifyBotForScav(WildSpawnType role, bool alwaysHostile)
        {
            if (alwaysHostile)
                return ETargetStance.Hostile;

            switch (role)
            {
                case WildSpawnType.assault:
                case WildSpawnType.assaultGroup:
                case WildSpawnType.cursedAssault:
                case WildSpawnType.marksman:
                case WildSpawnType.crazyAssaultEvent:
                case WildSpawnType.gifter:
                case WildSpawnType.peacefullZryachiyEvent:
                    return ETargetStance.Friendly;
                case WildSpawnType.sectantWarrior:
                case WildSpawnType.sectantPredvestnik:
                case WildSpawnType.sectantPrizrak:
                case WildSpawnType.sectantOni:
                case WildSpawnType.sectantPriest:
                case WildSpawnType.sectactPriestEvent:
#if SPT50
                case WildSpawnType.bossKnight:
                case WildSpawnType.pmcBotBlackDivSeason:
#else
                case WildSpawnType.bossKilla:
                case WildSpawnType.bossKillaAgro:
                case WildSpawnType.bossKojaniy:
#endif
                case WildSpawnType.followerBigPipe:
                case WildSpawnType.followerBirdEye:
                case WildSpawnType.bossZryachiy:
                case WildSpawnType.followerZryachiy:
                case WildSpawnType.ravangeZryachiyEvent:
                case WildSpawnType.infectedAssault:
                case WildSpawnType.infectedPmc:
                case WildSpawnType.infectedCivil:
                case WildSpawnType.infectedLaborant:
                case WildSpawnType.infectedTagilla:
#if SPT50
                case WildSpawnType.infectedScreamer:
#endif
                    return ETargetStance.Hostile;
                default:
                    return ETargetStance.Wary;
            }
        }
    }
}
