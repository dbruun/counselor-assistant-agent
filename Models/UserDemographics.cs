using System.ComponentModel.DataAnnotations;

namespace AzureAIFoundryChat.Models
{
    public class SendMessageRequest
    {
        [Required]
        public string Message { get; set; } = string.Empty;
    }

    public class UserDemographics
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public int? Age { get; set; }
        
        public string Gender { get; set; } = string.Empty;
        
        public string Location { get; set; } = string.Empty;
        
        public string Education { get; set; } = string.Empty;
        
        public string EmploymentStatus { get; set; } = string.Empty;
        
        [Required]
        public string VocationalGoals { get; set; } = string.Empty;
        
        [Required]
        public List<string> FunctionalLimitations { get; set; } = new List<string>();
        
        public List<string> RelevantCodes { get; set; } = new List<string>();
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class ChatMessage
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Content { get; set; } = string.Empty;
        public bool IsFromUser { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public UserDemographics? UserDemographics { get; set; }
    }

    public class ChatSession
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public List<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
        public UserDemographics? Demographics { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastActivity { get; set; } = DateTime.UtcNow;
    }
}