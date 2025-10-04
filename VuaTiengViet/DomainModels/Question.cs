using System.Text.Json.Serialization;

namespace VuaTiengViet.DomainModels
{
    public class Question
    {
        public string? Q { get; set; }
        public string[]? Options { get; set; } 
        
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int AnswerIndex { get; set; }
        
        public string? Tips { get; set; }
        public string? Answer { get; set; }
    }
}