using System;

namespace RaccoonKing
{
    [Serializable]
    public class GameData
    {
        public double caps = 0;
        public double goldenCaps = 0;
        public int raccoonLevel = 1;

        public int pawLevel = 0;      // Ловкие лапки
        public int brotherLevel = 0;  // Младший брат (автоклик)
        public int shieldLevel = 0;   // Крышка-щит с гвоздём (крит)
        public int sodaLevel = 0;     // Банка газировки (макс. комбо)
        public int nightLevel = 0;    // Ночная смена (офлайн)
        public int gangLevel = 0;     // Банда енотов (пассивный доход)

        public int currentBossIndex = 0;
        public int season = 1;
    }
}
