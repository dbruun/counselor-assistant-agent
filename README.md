# Azure AI Foundry Chat - Vocational Rehabilitation Assistant

A .NET web application that provides a chat interface connecting to Azure AI Foundry agents for vocational rehabilitation and career guidance. The application features a comprehensive demographic collection system and personalized AI responses.

## Features

- **Web-based Chat Interface**: Modern, responsive chat UI with real-time messaging
- **Demographic Collection**: Comprehensive form for collecting user information including:
  - Demographics (name, age, gender, location)
  - Vocational goals and aspirations
  - Functional limitations/considerations
  - Relevant medical/disability codes
  - Education and employment status
- **Personalized AI Responses**: AI responses tailored based on user demographics
- **SignalR Integration**: Real-time chat functionality
- **Azure AI Foundry Integration**: Ready to connect to your Azure AI Foundry agent
- **RESTful API**: Full REST API for chat sessions and messaging

## Architecture

### Backend (.NET 9)
- **ASP.NET Core Web API**: RESTful API endpoints
- **SignalR Hub**: Real-time communication
- **Azure AI Integration**: Service layer for AI Foundry connectivity
- **In-memory Session Storage**: Chat session management

### Frontend
- **Pure HTML/CSS/JavaScript**: No framework dependencies
- **Responsive Design**: Works on desktop and mobile
- **Real-time UI Updates**: Dynamic message display

## Project Structure

```
/
├── Controllers/
│   ├── ChatController.cs          # REST API endpoints
│   └── WeatherForecastController.cs # Default template controller
├── Hubs/
│   └── ChatHub.cs                 # SignalR hub for real-time chat
├── Models/
│   └── UserDemographics.cs        # Data models
├── Services/
│   └── AzureAIFoundryService.cs   # AI service integration
├── wwwroot/
│   └── index.html                 # Frontend application
├── Program.cs                     # Application configuration
├── appsettings.json              # Configuration settings
└── AzureAIFoundryChat.csproj     # Project file
```

## Getting Started

### Prerequisites
- .NET 9.0 SDK
- Azure AI Foundry resource (optional - currently uses mock responses)
- Visual Studio Code or Visual Studio

### Installation

1. **Clone or download the project**
2. **Restore NuGet packages**:
   ```bash
   dotnet restore
   ```

3. **Configure Azure AI Foundry (Optional)**:
   Update `appsettings.json` with your Azure AI Foundry details:
   ```json
   {
     "AzureAIFoundry": {
       "Endpoint": "https://your-ai-foundry-endpoint.openai.azure.com/",
       "DeploymentName": "your-deployment-name",
       "ApiKey": "your-api-key"
     }
   }
   ```

4. **Build the project**:
   ```bash
   dotnet build
   ```

5. **Run the application**:
   ```bash
   dotnet run --project AzureAIFoundryChat.csproj
   ```

6. **Access the application**:
   Open your browser and navigate to `http://localhost:5000` (or the port specified in the console output)

### Development

To run in development mode with hot reload:
```bash
dotnet watch run --project AzureAIFoundryChat.csproj
```

## API Endpoints

### Chat Session Management
- `POST /api/chat/session` - Create a new chat session
- `GET /api/chat/session/{sessionId}` - Get session details
- `DELETE /api/chat/session/{sessionId}` - Delete a session

### Demographics
- `POST /api/chat/session/{sessionId}/demographics` - Update user demographics

### Messaging
- `POST /api/chat/session/{sessionId}/message` - Send a message
- `GET /api/chat/session/{sessionId}/messages` - Get all messages

### SignalR Hub
- **Hub URL**: `/chatHub`
- **Methods**:
  - `JoinSession(sessionId)` - Join a chat session
  - `LeaveSession(sessionId)` - Leave a chat session  
  - `SendMessage(sessionId, message, demographics)` - Send a message

## Configuration

### Azure AI Foundry Setup

To connect to an actual Azure AI Foundry agent:

1. **Create an Azure AI Foundry resource** in the Azure portal
2. **Deploy a model** (e.g., GPT-4, GPT-3.5-turbo)
3. **Update the configuration** in `appsettings.json`:
   ```json
   {
     "AzureAIFoundry": {
       "Endpoint": "https://your-resource-name.openai.azure.com/",
       "DeploymentName": "your-deployment-name",
       "ApiKey": "your-api-key-or-leave-empty-for-managed-identity"
     }
   }
   ```

4. **Update the service implementation** in `AzureAIFoundryService.cs` to use the actual Azure OpenAI client instead of mock responses

### Authentication

The current implementation uses API keys or Azure Managed Identity. For production:
- Use Azure Managed Identity when possible
- Store API keys in Azure Key Vault
- Implement proper authentication and authorization

## Customization

### Adding New Demographic Fields
1. Update the `UserDemographics` model in `Models/UserDemographics.cs`
2. Update the HTML form in `wwwroot/index.html`
3. Update the JavaScript form handling

### Modifying AI Prompts
Edit the prompt generation methods in `AzureAIFoundryService.cs` to customize how user demographics are incorporated into AI requests.

### Styling
The application uses pure CSS. Modify the styles in `wwwroot/index.html` to match your brand or requirements.

## Current Status

- ✅ **Core functionality implemented**: Chat interface, demographic collection, session management
- ✅ **Azure AI Integration**: Connected to Azure AI Foundry using PersistentAgentsClient
- ✅ **Automatic initial response**: Agent responds when demographics are submitted
- ✅ **Formatted list responses**: Proper line breaks and list formatting preserved
- ✅ **Responsive design**: Works on desktop and mobile devices
- ✅ **Mock fallbacks**: Graceful fallback to mock responses on errors

## Next Steps

1. **Configure Azure AI Foundry**: Connect to your actual AI agent
2. **Implement authentication**: Add user authentication and authorization
3. **Add data persistence**: Replace in-memory storage with a database
4. **Enhanced error handling**: Add comprehensive error handling and logging
5. **Testing**: Add unit and integration tests
6. **Deployment**: Deploy to Azure App Service or other hosting platform

## Troubleshooting

### Port Already in Use
If you get a "port already in use" error, run with a different port:
```bash
dotnet run --project AzureAIFoundryChat.csproj --urls "http://localhost:5050"
```

### Azure AI Connection Issues
1. Verify your endpoint URL and API key
2. Check that your Azure AI resource is properly configured
3. Ensure the deployment name matches your Azure setup
4. Review the logs for detailed error messages

## License

This project is provided as-is for educational and development purposes.

## Support

For issues and questions:
1. Review the troubleshooting section
2. Check the console logs for error details
3. Verify your Azure AI Foundry configuration
4. Ensure all NuGet packages are properly restored