namespace VuaTiengViet.DomainModels
{
    public class PlayerStats
    {
        public string PlayerName { get; set; } = "Player";
        public int Coins { get; set; } = 0;
        public int HighestScore { get; set; } = 0;
        public int CorrectStreak { get; set; } = 0;
        public void ResetForNewGame(bool resetCoins = false)
        {
            CorrectStreak = 0;
            if (resetCoins) Coins = 0;
        }
    }
}
