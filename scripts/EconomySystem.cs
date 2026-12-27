using System;
using UnityEngine;

namespace RaccoonKing
{
    public enum UpgradeType
    {
        Paws,     // Ловкие лапки
        Brother,  // Младший брат (автоклик)
        Shield,   // Крышка-щит с гвоздём (крит)
        Soda,     // Банка газировки (макс. комбо)
        Night,    // Ночная смена (офлайн)
        Gang      // Банда енотов (пассивный доход)
    }

    public class EconomySystem : MonoBehaviour
    {
        public GameData data = new GameData();

        [Header("Базовые цены улучшений")]
        public double pawsBaseCost = 10;
        public double brotherBaseCost = 25;
        public double shieldBaseCost = 50;
        public double sodaBaseCost = 80;
        public double nightBaseCost = 120;
        public double gangBaseCost = 200;

        [Header("Базовые значения")]
        public double baseTapDamage = 1.0;
        public double baseTapCaps = 1.0;
        public float costGrowth = 1.15f;

        [Header("Комбо")]
        public float comboDecayDelay = 1.5f;   // Пауза до начала спада комбо
        public float comboDecaySpeed = 0.35f;  // Скорость спада шкалы в сек
        public float comboFillPerTap = 0.14f;  // Прирост шкалы за тап (0..1+)

        private float _comboMeter = 0f;        // Текущая шкала комбо
        private float _timeSinceLastTap = 0f;
        private System.Random _rng = new System.Random();

        public event Action OnStateChanged;

        private void Update()
        {
            UpdateCombo(Time.deltaTime);
        }

        private void UpdateCombo(float dt)
        {
            if (_comboMeter <= 0f) return;

            _timeSinceLastTap += dt;
            if (_timeSinceLastTap >= comboDecayDelay)
            {
                _comboMeter = Math.Max(0f, _comboMeter - comboDecaySpeed * dt);
            }
        }

        public void RegisterTapActivity()
        {
            _timeSinceLastTap = 0f;
            float maxCombo = GetMaxComboMultiplier();
            float targetMeter = (maxCombo - 1f) / 2f;
            _comboMeter = Mathf.Clamp(_comboMeter + comboFillPerTap, 0f, Mathf.Max(0.25f, targetMeter));
        }

        public void ExtendCombo()
        {
            _timeSinceLastTap = 0f;
            float maxCombo = GetMaxComboMultiplier();
            float targetMeter = (maxCombo - 1f) / 2f;
            _comboMeter = Mathf.Clamp(_comboMeter + comboFillPerTap * 1.5f, 0f, Mathf.Max(0.25f, targetMeter));
        }

        public float GetMaxComboMultiplier()
        {
            float bonus = data.sodaLevel * 0.25f;
            return Mathf.Clamp(2.0f + bonus, 1.5f, 3.0f);
        }

        public float GetCurrentComboMultiplier()
        {
            float mult = 1.0f + _comboMeter * 2.0f;
            float maxMult = GetMaxComboMultiplier();
            return Mathf.Clamp(mult, 1.0f, maxMult);
        }

        public double GetGoldenMultiplier()
        {
            return 1.0 + (data.goldenCaps * 0.02);
        }

        public double GetTapDamage(bool allowCrit = true, float externalMultiplier = 1f)
        {
            double raw = baseTapDamage + (data.pawLevel * 1.5);

            if (allowCrit)
            {
                double critChance = Math.Min(0.75, data.shieldLevel * 0.05);
                if (_rng.NextDouble() < critChance)
                {
                    raw *= 2.5;
                }
            }

            double total = raw * GetCurrentComboMultiplier() * GetGoldenMultiplier() * externalMultiplier;
            return Math.Max(1.0, Math.Floor(total));
        }

        public void ApplyNormalTap(float externalMultiplier = 1f)
        {
            RegisterTapActivity();
            double capsGain = (baseTapCaps + data.pawLevel * 1.0) * GetCurrentComboMultiplier() * GetGoldenMultiplier() * externalMultiplier;
            data.caps += Math.Max(1.0, Math.Floor(capsGain));
            OnStateChanged?.Invoke();
        }

        public double GetAutoCps()
        {
            return data.brotherLevel * 1.0 * GetGoldenMultiplier();
        }

        public double GetGangCps()
        {
            return data.gangLevel * 3.0 * GetGoldenMultiplier();
        }

        // Единый расчёт пассивного дохода в секунду с учётом боя и внешних множителей (например, «Пир» x3)
        public double GetPassiveIncomePerSecond(bool isInBossFight, float externalMultiplier = 1f)
        {
            double incomePerSec = GetGangCps();
            if (!isInBossFight)
            {
                incomePerSec += GetAutoCps();
            }
            return incomePerSec * Math.Max(1f, externalMultiplier);
        }

        public void TickPassiveIncome(float dt, bool isInBossFight, float externalMultiplier = 1f)
        {
            double incomePerSec = GetPassiveIncomePerSecond(isInBossFight, externalMultiplier);
            if (incomePerSec > 0)
            {
                data.caps += incomePerSec * dt;
                OnStateChanged?.Invoke();
            }
        }

        public double GetBaseCost(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Paws: return pawsBaseCost;
                case UpgradeType.Brother: return brotherBaseCost;
                case UpgradeType.Shield: return shieldBaseCost;
                case UpgradeType.Soda: return sodaBaseCost;
                case UpgradeType.Night: return nightBaseCost;
                case UpgradeType.Gang: return gangBaseCost;
                default: return 10;
            }
        }

        public int GetLevel(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Paws: return data.pawLevel;
                case UpgradeType.Brother: return data.brotherLevel;
                case UpgradeType.Shield: return data.shieldLevel;
                case UpgradeType.Soda: return data.sodaLevel;
                case UpgradeType.Night: return data.nightLevel;
                case UpgradeType.Gang: return data.gangLevel;
                default: return 0;
            }
        }

        private void SetLevel(UpgradeType type, int newLevel)
        {
            switch (type)
            {
                case UpgradeType.Paws: data.pawLevel = newLevel; break;
                case UpgradeType.Brother: data.brotherLevel = newLevel; break;
                case UpgradeType.Shield: data.shieldLevel = newLevel; break;
                case UpgradeType.Soda: data.sodaLevel = newLevel; break;
                case UpgradeType.Night: data.nightLevel = newLevel; break;
                case UpgradeType.Gang: data.gangLevel = newLevel; break;
            }
        }

        public double GetUpgradeCost(UpgradeType type)
        {
            double baseCost = GetBaseCost(type);
            int level = GetLevel(type);
            return Math.Floor(baseCost * Math.Pow(costGrowth, level));
        }

        public bool TryBuyUpgrade(UpgradeType type)
        {
            double cost = GetUpgradeCost(type);
            if (data.caps < cost) return false;

            data.caps -= cost;
            int nextLevel = GetLevel(type) + 1;
            SetLevel(type, nextLevel);

            if (type == UpgradeType.Paws || type == UpgradeType.Brother || type == UpgradeType.Shield)
            {
                data.raccoonLevel++;
            }

            OnStateChanged?.Invoke();
            return true;
        }
    }
}

