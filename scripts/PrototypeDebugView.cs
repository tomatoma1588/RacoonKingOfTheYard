using UnityEngine;

namespace RaccoonKing
{
    public class PrototypeDebugView : MonoBehaviour
    {
        [Header("Системы")]
        public EconomySystem economy;
        public BossFightSystem bossFight;
        public AbilitiesAndOfflineSystem abilities;
        public GameFlowController flow;

        [ContextMenu("Debug: Tap Once")]
        public void DebugTapOnce()
        {
            if (economy == null) return;
            economy.ApplyNormalTap();
            LogStatus("После обычного тапа");
        }

        [ContextMenu("Debug: Buy Paws Upgrade")]
        public void DebugBuyPaws()
        {
            if (economy == null) return;
            bool ok = economy.TryBuyUpgrade(UpgradeType.Paws);
            LogStatus(ok ? "Куплены «Ловкие лапки»" : "Не хватает крышек на «Ловкие лапки»");
        }

        [ContextMenu("Debug: Start Boss Fight")]
        public void DebugStartBossFight()
        {
            if (bossFight == null) return;
            bossFight.StartFight();
            LogStatus("Бой с боссом начат");
        }

        [ContextMenu("Debug: Hit Boss Weak Spot (x3)")]
        public void DebugHitWeakSpot()
        {
            if (bossFight == null) return;
            bossFight.HitBoss(isWeakSpot: true);
            LogStatus("Удар в светящуюся точку (x3)");
        }

        [ContextMenu("Debug: Use Frenzy Ability")]
        public void DebugUseFrenzy()
        {
            if (abilities == null) return;
            bool ok = abilities.TryUseAbility(ActiveAbilityType.FrenzyPaws);
            LogStatus(ok ? "Активированы «Бешеные лапы»" : "«Бешеные лапы» на перезарядке");
        }

        [ContextMenu("Debug: Next Season (+5 Golden Caps)")]
        public void DebugNextSeason()
        {
            if (abilities == null) return;
            abilities.StartNextSeason(5);
            LogStatus("Переход в новый сезон (+5 золотых крышек)");
        }

        public void LogStatus(string label)
        {
            if (economy == null) return;

            string bossInfo = bossFight != null
                ? $"{bossFight.bossName} HP: {bossFight.currentHp}/{bossFight.maxHp} | Time: {bossFight.remainingTime:0.0}s | State: {bossFight.state}"
                : "BossFight не назначен";

            Debug.Log(
                $"[RaccoonKing | {label}] " +
                $"Сезон: {economy.data.season} | Ур. Енота: {economy.data.raccoonLevel} | " +
                $"Крышки: {economy.data.caps:0} | Золотые: {economy.data.goldenCaps:0} | " +
                $"Комбо: x{economy.GetCurrentComboMultiplier():0.00} | {bossInfo}"
            );
        }
    }
}
