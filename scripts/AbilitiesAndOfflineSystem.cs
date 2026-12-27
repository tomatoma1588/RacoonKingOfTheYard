using System;
using UnityEngine;

namespace RaccoonKing
{
    public enum ActiveAbilityType
    {
        FrenzyPaws, // Бешеные лапы: урон x2 на 10 сек
        BinLid,     // Крышка от бака: оглушение и стоп-таймер на 5 сек
        Feast       // Пир: доход x3 на 30 сек
    }

    public class AbilitiesAndOfflineSystem : MonoBehaviour
    {
        [Header("Связи")]
        public EconomySystem economy;
        public BossFightSystem bossFight;

        [Header("Перезарядки способностей (сек)")]
        public float frenzyCooldown = 25f;
        public float lidCooldown = 30f;
        public float feastCooldown = 45f;

        private float _frenzyCdTimer = 0f;
        private float _lidCdTimer = 0f;
        private float _feastCdTimer = 0f;

        private float _feastActiveTimer = 0f;

        public float FeastIncomeMultiplier => _feastActiveTimer > 0f ? 3f : 1f;

        public event Action OnAbilitiesUpdated;

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_frenzyCdTimer > 0f) _frenzyCdTimer = Math.Max(0f, _frenzyCdTimer - dt);
            if (_lidCdTimer > 0f) _lidCdTimer = Math.Max(0f, _lidCdTimer - dt);
            if (_feastCdTimer > 0f) _feastCdTimer = Math.Max(0f, _feastCdTimer - dt);

            if (_feastActiveTimer > 0f)
            {
                _feastActiveTimer = Math.Max(0f, _feastActiveTimer - dt);
                OnAbilitiesUpdated?.Invoke();
            }
        }

        public float GetCooldownRemaining(ActiveAbilityType ability)
        {
            switch (ability)
            {
                case ActiveAbilityType.FrenzyPaws: return _frenzyCdTimer;
                case ActiveAbilityType.BinLid: return _lidCdTimer;
                case ActiveAbilityType.Feast: return _feastCdTimer;
                default: return 0f;
            }
        }

        public bool CanUseAbility(ActiveAbilityType ability)
        {
            if (GetCooldownRemaining(ability) > 0f) return false;
            if (ability == ActiveAbilityType.BinLid)
            {
                return bossFight != null && bossFight.IsInBossFight;
            }
            return true;
        }

        public bool TryUseAbility(ActiveAbilityType ability)
        {
            if (!CanUseAbility(ability)) return false;

            switch (ability)
            {
                case ActiveAbilityType.FrenzyPaws:
                    _frenzyCdTimer = frenzyCooldown;
                    if (bossFight != null)
                    {
                        bossFight.ActivateFrenzy(10f);
                    }
                    break;

                case ActiveAbilityType.BinLid:
                    _lidCdTimer = lidCooldown;
                    if (bossFight != null)
                    {
                        bossFight.StunBoss(5f);
                    }
                    break;

                case ActiveAbilityType.Feast:
                    _feastCdTimer = feastCooldown;
                    _feastActiveTimer = 30f;
                    break;
            }

            OnAbilitiesUpdated?.Invoke();
            return true;
        }

        // Расчёт офлайн-дохода: от 1 часа (50% от автоклика) до 8 часов с «Ночной сменой»
        public double CalculateOfflineCaps(double secondsAway, float rewardMultiplier = 1f)
        {
            if (economy == null || secondsAway <= 0) return 0;

            int nightLevel = economy.data.nightLevel;
            // Каждые 10 уровней «Ночной смены» добавляют 1 час, максимум до 8 часов (28800 сек)
            double maxHours = Math.Min(8.0, 1.0 + nightLevel * 0.5);
            double maxSeconds = maxHours * 3600.0;

            double effectiveSeconds = Math.Min(secondsAway, maxSeconds);
            double baseAutoPerSec = economy.data.brotherLevel * 1.0 * economy.GetGoldenMultiplier();
            double offlineRate = 0.5; // 50% от автоклика

            return Math.Floor(effectiveSeconds * baseAutoPerSec * offlineRate * rewardMultiplier);
        }

        public void ClaimOfflineCaps(double secondsAway, bool doubleWithAd = false)
        {
            if (economy == null) return;
            float mult = doubleWithAd ? 2f : 1f;
            double gained = CalculateOfflineCaps(secondsAway, mult);
            economy.data.caps += gained;
            economy.Tap(); // Триггерит обновление состояния через событие экономики
        }

        // Здоровье босса с учётом текущего сезона (рост в 3 раза за сезон)
        public double GetSeasonScaledBossHp(double baseHp)
        {
            if (economy == null) return baseHp;
            int seasonOffset = Math.Max(0, economy.data.season - 1);
            return baseHp * Math.Pow(3.0, seasonOffset);
        }

        // Новый сезон после победы над Медведем: сбрасываем прогресс цикла, оставляем золотые крышки и сезон
        public void StartNextSeason(double earnedGoldenCaps)
        {
            if (economy == null) return;

            GameData d = economy.data;
            d.goldenCaps += Math.Max(0, earnedGoldenCaps);
            d.season++;

            d.caps = 0;
            d.raccoonLevel = 1;
            d.pawLevel = 0;
            d.brotherLevel = 0;
            d.shieldLevel = 0;
            d.sodaLevel = 0;
            d.nightLevel = 0;
            d.gangLevel = 0;
            d.currentBossIndex = 0;

            _frenzyCdTimer = 0f;
            _lidCdTimer = 0f;
            _feastCdTimer = 0f;
            _feastActiveTimer = 0f;

            if (bossFight != null)
            {
                bossFight.SetupBoss(1, "Голубь-попрошайка", GetSeasonScaledBossHp(100), 45f, resetHp: true);
            }

            economy.Tap();
            OnAbilitiesUpdated?.Invoke();
        }
    }
}
