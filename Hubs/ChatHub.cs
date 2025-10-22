using Microsoft.AspNetCore.SignalR;
using AzureAIFoundryChat.Models;
using AzureAIFoundryChat.Services;

namespace AzureAIFoundryChat.Hubs
{
    public class ChatHub : Hub
    {
        private readonly IAzureAIFoundryService _aiService;
        private readonly ILogger<ChatHub> _logger;

        public ChatHub(IAzureAIFoundryService aiService, ILogger<ChatHub> logger)
        {
            _aiService = aiService;
            _logger = logger;
        }

        public async Task JoinSession(string sessionId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
            _logger.LogInformation("User {ConnectionId} joined session {SessionId}", Context.ConnectionId, sessionId);
        }

        public async Task LeaveSession(string sessionId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);
            _logger.LogInformation("User {ConnectionId} left session {SessionId}", Context.ConnectionId, sessionId);
        }

        public async Task SendMessage(string sessionId, string message, UserDemographics? demographics = null)
        {
            try
            {
                // Broadcast user message to all clients in the session
                await Clients.Group(sessionId).SendAsync("ReceiveMessage", new ChatMessage
                {
                    Content = message,
                    IsFromUser = true,
                    UserDemographics = demographics
                });

                // Get AI response
                string aiResponse;
                if (demographics != null)
                {
                    aiResponse = await _aiService.GetPersonalizedResponseAsync(message, demographics);
                }
                else
                {
                    aiResponse = await _aiService.GetAgentResponseAsync(message, demographics);
                }

                // Broadcast AI response to all clients in the session
                await Clients.Group(sessionId).SendAsync("ReceiveMessage", new ChatMessage
                {
                    Content = aiResponse,
                    IsFromUser = false,
                    UserDemographics = demographics
                });

                _logger.LogInformation("Processed SignalR message for session: {SessionId}", sessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing SignalR message for session: {SessionId}", sessionId);
                
                await Clients.Group(sessionId).SendAsync("ReceiveMessage", new ChatMessage
                {
                    Content = "I'm experiencing technical difficulties. Please try again later.",
                    IsFromUser = false
                });
            }
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            _logger.LogInformation("User {ConnectionId} disconnected", Context.ConnectionId);
            await base.OnDisconnectedAsync(exception);
        }
    }
}