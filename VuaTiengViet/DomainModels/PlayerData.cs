// DomainModels/PlayerData.cs
using System;
using System.Text.Json.Serialization;

namespace VuaTiengViet.DomainModels
{
    public class PlayerData
    {
        public string Email { get; set; } = "";
        public string Username { get; set; } = "";   // <-- code của bạn đang dùng tên này
        public int Coins { get; set; }
        public int HighestScore { get; set; }
        
        // Điểm cao nhất theo từng mức độ
        public int HighestScoreEasy { get; set; }
        public int HighestScoreNormal { get; set; }
        public int HighestScoreHard { get; set; }
        
        public DateTime CreatedUtc { get; set; }     // <-- dùng trong PlayerDataStore
        public DateTime UpdatedUtc { get; set; }

        // Alias để tương thích nếu nơi khác lỡ dùng UserName
        [JsonIgnore]                                   // tránh ghi đè key khi serialize
        public string UserName
        {
            get => Username;
            set => Username = value;
        }
    }
}
