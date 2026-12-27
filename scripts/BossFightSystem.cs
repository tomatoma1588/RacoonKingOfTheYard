using System;
using UnityEngine;

namespace RaccoonKing
{
    public enum BossFightState
    {
        Idle,
        Fighting,
        Victory,
        Defeat
    }

    public class BossFightSystem : MonoBehaviour
    {
        [Header("Связи")]
        public EconomySystem economy;

        [Header("Параметры текущего босса")]
        public int bossId = 1;
        public string bossName = "Голубь-попрошайка";
        public double maxHp = 100;
        public double currentHp = 100;
        public float fightDuration = 45f;
        public float remainingTime = 45f;

        [Header("Состояние боя и спецэффекты")]
        public BossFightState state = BossFightState.Idle;
        public float stunTimer = 0f; // Например, «Крышка от бака» на 5 сек
        public float frenzyTimer = 0f; // Например, «Бешеные лапы» (x2 урон на 10 сек)
        public float weakSpotMultiplier = 3f; // Светящиеся точки дают x3 урон

        public bool IsInBossFight => state == BossFightState.Fighting;

        public event Action OnFightUpdated;
        public event Action<int> OnBossDefeated;
        public event Action<int> OnBossFailed;

        private void Update()
        {
            if (state != BossFightState.Fighting) return;

            float dt = Time.deltaTime;

            if (frenzyTimer > 0f)
            {
                frenzyTimer = Math.Max(0f, frenzyTimer - dt);
            }

            // Пока босс оглушён, таймер боя не идёт
            if (stunTimer > 0f)
            {
                stunTimer = Math.Max(0f, stunTimer - dt);
            }
            else
            {
                remainingTime -= dt;
                if (remainingTime <= 0f)
                {
                    remainingTime = 0f;
                    HandleDefeat();
                }
            }

            // Пассивный доход от банды енотов может идти, а автоклик в бою отключён
            if (economy != null)
            {
                economy.TickPassiveIncome(dt, isInBossFight: true);
            }

            OnFightUpdated?.Invoke();
        }

        public void SetupBoss(int id, string name, double hp, float duration = 45f, bool resetHp = false)
        {
            bossId = id;
            bossName = name;
            maxHp = Math.Max(1.0, hp);
            if (resetHp || currentHp <= 0 || currentHp > maxHp)
            {
                currentHp = maxHp;
            }
            fightDuration = duration;
            remainingTime = duration;
            stunTimer = 0f;
            frenzyTimer = 0f;
            state = BossFightState.Idle;
            OnFightUpdated?.Invoke();
        }

        public void StartFight()
        {
            if (currentHp <= 0)
            {
                currentHp = maxHp;
            }
            remainingTime = fightDuration;
            stunTimer = 0f;
            state = BossFightState.Fighting;
            OnFightUpdated?.Invoke();
        }

        public void HitBoss(bool isWeakSpot = false)
        {
            if (state != BossFightState.Fighting || economy == null) return;

            economy.RegisterTapActivity();
            if (isWeakSpot)
            {
                economy.ExtendCombo();
            }

            float frenzyMult = frenzyTimer > 0f ? 2f : 1f;
            float spotMult = isWeakSpot ? weakSpotMultiplier : 1f;
            double damage = economy.GetTapDamage(allowCrit: true, externalMultiplier: frenzyMult * spotMult);

            currentHp = Math.Max(0.0, currentHp - damage);

            if (currentHp <= 0.0)
            {
                HandleVictory();
            }
            else
            {
                OnFightUpdated?.Invoke();
            }
        }

        public void ActivateFrenzy(float duration = 10f)
        {
            frenzyTimer = Math.Max(frenzyTimer, duration);
            OnFightUpdated?.Invoke();
        }

        public void StunBoss(float duration = 5f)
        {
            stunTimer = Math.Max(stunTimer, duration);
            OnFightUpdated?.Invoke();
        }

        private void HandleVictory()
        {
            state = BossFightState.Victory;
            if (economy != null)
            {
                economy.data.currentBossIndex++;
            }
            OnFightUpdated?.Invoke();
            OnBossDefeated?.Invoke(bossId);
        }

        private void HandleDefeat()
        {
            // Поражение ничего не отнимает: остаток HP сохраняется, игрок может пойти качаться
            state = BossFightState.Defeat;
            OnFightUpdated?.Invoke();
            OnBossFailed?.Invoke(bossId);
        }
    }
}
