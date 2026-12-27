using System;
using UnityEngine;
using UnityEngine.UI;

namespace RaccoonKing
{
    public class PrototypeHudController : MonoBehaviour
    {
        [Header("Системы")]
        public EconomySystem economy;
        public BossFightSystem bossFight;
        public AbilitiesAndOfflineSystem abilities;
        public GameFlowController flow;

        [Header("Панели (переключение Двор / Бой)")]
        public GameObject yardPanel;       // Основной экран двора
        public GameObject rightShopPanel;  // Правая панель улучшений (скрывается в бою)
        public GameObject bossPanel;       // Панель боя с боссом

        [Header("Тексты двора")]
        public Text capsText;
        public Text cpsText;
        public Text raccoonLevelText;
        public Text seasonText;
        public Text comboText;
        public Slider comboSlider;

        [Header("Тексты и полоса босса")]
        public Text bossNameText;
        public Text bossHpText;
        public Slider bossHpSlider;
        public Text bossTimerText;
        public Text bossMessageText;

        [Header("Кнопки улучшений")]
        public Button buyPawsButton;
        public Text buyPawsText;
        public Button buyBrotherButton;
        public Text buyBrotherText;
        public Button buyShieldButton;
        public Text buyShieldText;
        public Button buySodaButton;
        public Text buySodaText;
        public Button buyNightButton;
        public Text buyNightText;
        public Button buyGangButton;
        public Text buyGangText;

        [Header("Кнопки способностей")]
        public Button frenzyButton;
        public Text frenzyText;
        public Button lidButton;
        public Text lidText;
        public Button feastButton;
        public Text feastText;

        [Header("Подсветка доступности покупок")]
        public Color affordableColor = new Color(1f, 0.85f, 0.25f, 1f);
        public Color unaffordableColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);

        private void OnEnable()
        {
            if (economy != null) economy.OnStateChanged += RefreshUI;
            if (bossFight != null)
            {
                bossFight.OnFightUpdated += RefreshUI;
                bossFight.OnBossDefeated += HandleBossDefeated;
                bossFight.OnBossFailed += HandleBossFailed;
            }
            if (abilities != null) abilities.OnAbilitiesUpdated += RefreshUI;
            if (flow != null)
            {
                flow.OnBossPrepared += HandleBossPrepared;
                flow.OnBossDefeatMessage += ShowBossMessage;
            }
        }

        private void OnDisable()
        {
            if (economy != null) economy.OnStateChanged -= RefreshUI;
            if (bossFight != null)
            {
                bossFight.OnFightUpdated -= RefreshUI;
                bossFight.OnBossDefeated -= HandleBossDefeated;
                bossFight.OnBossFailed -= HandleBossFailed;
            }
            if (abilities != null) abilities.OnAbilitiesUpdated -= RefreshUI;
            if (flow != null)
            {
                flow.OnBossPrepared -= HandleBossPrepared;
                flow.OnBossDefeatMessage -= ShowBossMessage;
            }
        }

        private void Start()
        {
            RefreshUI();
        }

        private void Update()
        {
            // Плавное обновление шкалы комбо и таймеров перезарядки способностей
            RefreshComboUI();
            RefreshAbilityButtons();
        }

        // Методы для привязки к UI-кнопкам в инспекторе Unity
        public void OnClickYardTap()
        {
            if (economy == null) return;
            float feastMult = abilities != null ? abilities.FeastIncomeMultiplier : 1f;
            economy.ApplyNormalTap(feastMult);
        }

        public void OnClickStartBossFight()
        {
            if (bossFight == null) return;
            bossFight.StartFight();
            RefreshUI();
        }

        public void OnClickBossBodyTap()
        {
            if (bossFight == null) return;
            bossFight.HitBoss(isWeakSpot: false);
        }

        public void OnClickBossWeakSpotTap()
        {
            if (bossFight == null) return;
            bossFight.HitBoss(isWeakSpot: true);
        }

        public void OnClickBuyUpgrade(int upgradeTypeIndex)
        {
            if (economy == null) return;
            UpgradeType type = (UpgradeType)upgradeTypeIndex;
            economy.TryBuyUpgrade(type);
        }

        public void OnClickUseAbility(int abilityTypeIndex)
        {
            if (abilities == null) return;
            ActiveAbilityType ability = (ActiveAbilityType)abilityTypeIndex;
            abilities.TryUseAbility(ability);
        }

        public void RefreshUI()
        {
            bool inFight = bossFight != null && bossFight.IsInBossFight;

            if (yardPanel != null) yardPanel.SetActive(!inFight);
            if (rightShopPanel != null) rightShopPanel.SetActive(!inFight);
            if (bossPanel != null) bossPanel.SetActive(inFight);

            if (economy != null)
            {
                if (capsText != null) capsText.text = $"{economy.data.caps:0}";
                float feastMult = abilities != null ? abilities.FeastIncomeMultiplier : 1f;
                double cps = economy.GetPassiveIncomePerSecond(inFight, feastMult);
                if (cpsText != null) cpsText.text = $"+{cps:0.0}/сек";
                if (raccoonLevelText != null) raccoonLevelText.text = $"Ур. {economy.data.raccoonLevel}";
                if (seasonText != null) seasonText.text = $"Сезон {economy.data.season}";
            }

            RefreshComboUI();
            RefreshBossUI();
            RefreshUpgradeButtons();
            RefreshAbilityButtons();
        }

        private void RefreshComboUI()
        {
            if (economy == null) return;
            float current = economy.GetCurrentComboMultiplier();
            float max = economy.GetMaxComboMultiplier();

            if (comboText != null) comboText.text = $"x{current:0.00}";
            if (comboSlider != null)
            {
                comboSlider.minValue = 1f;
                comboSlider.maxValue = Math.Max(1.5f, max);
                comboSlider.value = current;
            }
        }

        private void RefreshBossUI()
        {
            if (bossFight == null) return;
            if (bossNameText != null) bossNameText.text = bossFight.bossName;
            if (bossHpText != null) bossHpText.text = $"{bossFight.currentHp:0} / {bossFight.maxHp:0}";
            if (bossHpSlider != null)
            {
                bossHpSlider.maxValue = (float)Math.Max(1.0, bossFight.maxHp);
                bossHpSlider.value = (float)bossFight.currentHp;
            }
            if (bossTimerText != null)
            {
                bossTimerText.text = bossFight.stunTimer > 0f
                    ? $"ОГЛУШЁН ({bossFight.stunTimer:0.0}с)"
                    : $"{bossFight.remainingTime:0.0}с";
            }
        }

        private void RefreshUpgradeButtons()
        {
            if (economy == null) return;
            UpdateSingleUpgrade(buyPawsButton, buyPawsText, UpgradeType.Paws, "Ловкие лапки");
            UpdateSingleUpgrade(buyBrotherButton, buyBrotherText, UpgradeType.Brother, "Младший брат");
            UpdateSingleUpgrade(buyShieldButton, buyShieldText, UpgradeType.Shield, "Крышка-щит");
            UpdateSingleUpgrade(buySodaButton, buySodaText, UpgradeType.Soda, "Банка газировки");
            UpdateSingleUpgrade(buyNightButton, buyNightText, UpgradeType.Night, "Ночная смена");
            UpdateSingleUpgrade(buyGangButton, buyGangText, UpgradeType.Gang, "Банда енотов");
        }

        private void UpdateSingleUpgrade(Button btn, Text label, UpgradeType type, string title)
        {
            double cost = economy.GetUpgradeCost(type);
            int level = economy.GetLevel(type);
            bool canAfford = economy.data.caps >= cost;

            if (label != null) label.text = $"{title} (ур. {level})\n{cost:0} крышек";
            if (btn != null)
            {
                btn.interactable = canAfford;
                Image img = btn.GetComponent<Image>();
                if (img != null) img.color = canAfford ? affordableColor : unaffordableColor;
            }
        }

        private void RefreshAbilityButtons()
        {
            if (abilities == null) return;
            UpdateSingleAbility(frenzyButton, frenzyText, ActiveAbilityType.FrenzyPaws, "Бешеные лапы");
            UpdateSingleAbility(lidButton, lidText, ActiveAbilityType.BinLid, "Крышка от бака");
            UpdateSingleAbility(feastButton, feastText, ActiveAbilityType.Feast, "Пир");
        }

        private void UpdateSingleAbility(Button btn, Text label, ActiveAbilityType ability, string title)
        {
            float cd = abilities.GetCooldownRemaining(ability);
            bool canUse = abilities.CanUseAbility(ability);

            if (label != null)
            {
                label.text = cd > 0f ? $"{title}\n{cd:0}с" : title;
            }
            if (btn != null) btn.interactable = canUse;
        }

        private void HandleBossPrepared(BossEntry entry)
        {
            ShowBossMessage($"Следующий босс: {entry.name}");
            RefreshUI();
        }

        private void HandleBossDefeated(int bossId)
        {
            RefreshUI();
        }

        private void HandleBossFailed(int bossId)
        {
            ShowBossMessage("Время вышло! Остаток здоровья босса сохранён — можно прокачаться.");
            RefreshUI();
        }

        private void ShowBossMessage(string message)
        {
            if (bossMessageText != null) bossMessageText.text = message;
        }
    }
}
