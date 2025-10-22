# Azure AI Foundry Chat - Vocational Rehabilitation Assistant

This is a .NET 9 web application that provides a chat interface connecting to Azure AI Foundry agents for vocational rehabilitation and career guidance.

## Project Overview

- **Backend**: ASP.NET Core Web API with SignalR for real-time chat
- **Frontend**: Pure HTML/CSS/JavaScript responsive web interface  
- **AI Integration**: Azure AI Foundry service layer (currently with mock responses)
- **Features**: Demographic collection, personalized AI responses, session management

## Development Notes

- The application is currently running with mock AI responses
- To connect to actual Azure AI Foundry, update the configuration in `appsettings.json`
- Uses in-memory session storage (consider database for production)
- SignalR hub provides real-time chat functionality
- Responsive design works on desktop and mobile

## Quick Start

1. Run: `dotnet run --project AzureAIFoundryChat.csproj`
2. Open: `http://localhost:5000` (or port shown in console)
3. Fill out demographic form to start chatting

## Key Files

- `Controllers/ChatController.cs` - REST API endpoints
- `Hubs/ChatHub.cs` - SignalR real-time communication
- `Services/AzureAIFoundryService.cs` - AI service integration
- `Models/UserDemographics.cs` - Data models
- `wwwroot/index.html` - Complete frontend application