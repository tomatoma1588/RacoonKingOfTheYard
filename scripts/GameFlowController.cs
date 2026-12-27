using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaccoonKing
{
    [Serializable]
    public class BossEntry
    {
        public int id;
        public string name;
        public string zone;
        public string mechanic;
        public string mechanicDescription;
        public double hp;
        public float timeLimitSec = 45f;
        public string[] preBattleLines;
        public string defeatLine;
    }

    [Serializable]
    public class BossListWrapper
    {
        public List<BossEntry> bosses = new List<BossEntry>();
    }

    public class GameFlowController : MonoBehaviour
    {
        private const string SaveKey = "RaccoonKing_GameData_v1";

        [Header("Системы")]
        public EconomySystem economy;
        public BossFightSystem bossFight;
        public AbilitiesAndOfflineSystem abilities;

        [Header("Данные боссов (JSON)")]
        public TextAsset bossesJsonAsset;

        public List<BossEntry> bosses = new List<BossEntry>();

        public event Action<BossEntry> OnBossPrepared;
        public event Action<string> OnBossDefeatMessage;

        private void Start()
        {
            LoadBossesFromJson();
            LoadProgress();
            PrepareCurrentBoss(resetHp: false);

            if (bossFight != null)
            {
                bossFight.OnBossDefeated += HandleBossDefeated;
            }
        }

        private void OnDestroy()
        {
            if (bossFight != null)
            {
                bossFight.OnBossDefeated -= HandleBossDefeated;
            }
        }

        private void Update()
        {
            if (economy == null) return;

            bool inFight = bossFight != null && bossFight.IsInBossFight;
            if (!inFight)
            {
                float feastMult = abilities != null ? abilities.FeastIncomeMultiplier : 1f;
                economy.TickPassiveIncome(Time.deltaTime, isInBossFight: false, externalMultiplier: feastMult);
            }
        }

        public void LoadBossesFromJson()
        {
            if (bossesJsonAsset == null || string.IsNullOrEmpty(bossesJsonAsset.text)) return;

            BossListWrapper wrapper = JsonUtility.FromJson<BossListWrapper>(bossesJsonAsset.text);
            if (wrapper != null && wrapper.bosses != null && wrapper.bosses.Count > 0)
            {
                bosses = wrapper.bosses;
            }
        }

        public BossEntry GetCurrentBoss()
        {
            if (bosses == null || bosses.Count == 0 || economy == null)
            {
                return new BossEntry
                {
                    id = 1,
                    name = "Голубь-попрошайка",
                    hp = 100,
                    timeLimitSec = 45f
                };
            }

            int idx = Mathf.Clamp(economy.data.currentBossIndex, 0, bosses.Count - 1);
            return bosses[idx];
        }

        public void PrepareCurrentBoss(bool resetHp)
        {
            if (bossFight == null) return;

            BossEntry current = GetCurrentBoss();
            double scaledHp = abilities != null
                ? abilities.GetSeasonScaledBossHp(current.hp)
                : current.hp;

            float duration = current.timeLimitSec > 0 ? current.timeLimitSec : 45f;
            bossFight.SetupBoss(current.id, current.name, scaledHp, duration, resetHp);
            OnBossPrepared?.Invoke(current);
        }

        private void HandleBossDefeated(int defeatedBossId)
        {
            BossEntry defeated = bosses.Find(b => b.id == defeatedBossId);
            if (defeated != null && !string.IsNullOrEmpty(defeated.defeatLine))
            {
                OnBossDefeatMessage?.Invoke(defeated.defeatLine);
            }

            SaveProgress();
            PrepareCurrentBoss(resetHp: true);
        }

        public void SaveProgress()
        {
            if (economy == null) return;
            string json = JsonUtility.ToJson(economy.data);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        public void LoadProgress()
        {
            if (economy == null) return;
            if (!PlayerPrefs.HasKey(SaveKey)) return;

            string json = PlayerPrefs.GetString(SaveKey);
            if (!string.IsNullOrEmpty(json))
            {
                GameData loaded = JsonUtility.FromJson<GameData>(json);
                if (loaded != null)
                {
                    economy.data = loaded;
                }
            }
        }
    }
}

