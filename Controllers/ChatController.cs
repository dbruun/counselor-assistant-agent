using Microsoft.AspNetCore.Mvc;
using AzureAIFoundryChat.Models;
using AzureAIFoundryChat.Services;
using System.Collections.Concurrent;

namespace AzureAIFoundryChat.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IAzureAIFoundryService _aiService;
        private readonly ILogger<ChatController> _logger;
        private static readonly ConcurrentDictionary<string, ChatSession> _chatSessions = new();

        public ChatController(IAzureAIFoundryService aiService, ILogger<ChatController> logger)
        {
            _aiService = aiService;
            _logger = logger;
        }

        [HttpPost("session")]
        public ActionResult<ChatSession> CreateSession()
        {
            var session = new ChatSession();
            _chatSessions[session.Id] = session;
            
            _logger.LogInformation("Created new chat session: {SessionId}", session.Id);
            return Ok(session);
        }

        [HttpGet("session/{sessionId}")]
        public ActionResult<ChatSession> GetSession(string sessionId)
        {
            if (_chatSessions.TryGetValue(sessionId, out var session))
            {
                return Ok(session);
            }
            
            return NotFound("Session not found");
        }

        [HttpPost("session/{sessionId}/demographics")]
        public async Task<ActionResult> UpdateDemographics(string sessionId, [FromBody] UserDemographics demographics)
        {
            if (!_chatSessions.TryGetValue(sessionId, out var session))
            {
                return NotFound("Session not found");
            }

            session.Demographics = demographics;
            session.LastActivity = DateTime.UtcNow;
            
            _logger.LogInformation("Updated demographics for session: {SessionId}, User: {UserName}", sessionId, demographics.Name);
            
            // Automatically send demographics to agent and get initial response
            var initialMessage = "Hello! I've just provided my information and I'm looking for vocational rehabilitation guidance.";
            
            // Add user's initial context message
            var userMessage = new ChatMessage
            {
                Content = initialMessage,
                IsFromUser = true,
                UserDemographics = demographics
            };
            session.Messages.Add(userMessage);
            
            // Get AI response with demographics context
            _logger.LogInformation("Sending initial demographics to agent for session: {SessionId}", sessionId);
            var aiResponse = await _aiService.GetPersonalizedResponseAsync(initialMessage, demographics);
            
            // Add AI response
            var aiMessage = new ChatMessage
            {
                Content = aiResponse,
                IsFromUser = false,
                UserDemographics = demographics
            };
            session.Messages.Add(aiMessage);
            
            _logger.LogInformation("Received initial agent response for session: {SessionId}", sessionId);
            return Ok(session);
        }

        [HttpPost("session/{sessionId}/message")]
        public async Task<ActionResult<ChatMessage>> SendMessage(string sessionId, [FromBody] SendMessageRequest request)
        {
            if (!_chatSessions.TryGetValue(sessionId, out var session))
            {
                return NotFound("Session not found");
            }

            // Add user message
            var userMessage = new ChatMessage
            {
                Content = request.Message,
                IsFromUser = true,
                UserDemographics = session.Demographics
            };
            
            session.Messages.Add(userMessage);

            // Get AI response
            string aiResponse;
            if (session.Demographics != null)
            {
                aiResponse = await _aiService.GetPersonalizedResponseAsync(request.Message, session.Demographics);
            }
            else
            {
                aiResponse = await _aiService.GetAgentResponseAsync(request.Message);
            }

            // Add AI response
            var aiMessage = new ChatMessage
            {
                Content = aiResponse,
                IsFromUser = false,
                UserDemographics = session.Demographics
            };
            
            session.Messages.Add(aiMessage);
            session.LastActivity = DateTime.UtcNow;

            _logger.LogInformation("Processed message for session: {SessionId}", sessionId);
            return Ok(aiMessage);
        }

        [HttpGet("session/{sessionId}/messages")]
        public ActionResult<List<ChatMessage>> GetMessages(string sessionId)
        {
            if (!_chatSessions.TryGetValue(sessionId, out var session))
            {
                return NotFound("Session not found");
            }

            return Ok(session.Messages);
        }

        [HttpDelete("session/{sessionId}")]
        public ActionResult DeleteSession(string sessionId)
        {
            if (_chatSessions.TryRemove(sessionId, out var session))
            {
                _logger.LogInformation("Deleted chat session: {SessionId}", sessionId);
                return Ok("Session deleted successfully");
            }
            
            return NotFound("Session not found");
        }
    }
}