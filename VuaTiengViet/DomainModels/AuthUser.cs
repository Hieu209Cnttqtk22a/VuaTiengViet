// DomainModels/AuthUser.cs
using System.Text.Json.Serialization;

namespace VuaTiengViet.DomainModels
{
    public class AuthUser
    {
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public bool IsAdmin { get; set; }

        // Alias cho code cũ gọi UserName
        [JsonIgnore]
        public string UserName
        {
            get => Username;
            set => Username = value;
        }
    }
}
