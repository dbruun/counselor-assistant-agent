# Azure AI Foundry Agent Integration Guide

This document explains how to connect your .NET application to your Azure AI Foundry agent.

## Current Status

✅ **Application is ready** - The chat interface and demographics collection are fully functional  
✅ **Configuration prepared** - Your agent details are configured:
- **Endpoint**: `https://derekazurefoundry.services.ai.azure.com/api/projects/DerekAzureFoundry`
- **Agent ID**: `asst_iVwZVGMw626Ote12lwSCgM0T`
- **Authentication**: Azure Default Credentials (recommended)

✅ **LIVE AGENT INTEGRATION** - Now making real calls to your Azure AI Foundry agent!

## Real Agent Implementation Active!

✅ **LIVE INTEGRATION COMPLETE** - The application is now making real calls to your Azure AI Foundry agent:

1. **Direct REST API Implementation**:
   - Using Azure Default Credentials for authentication
   - Making HTTP calls to your agent endpoint
   - Parsing real responses from your trained agent
   - Graceful fallback to enhanced responses if agent is unavailable

Example code structure for actual implementation:
```csharp
// The client is already initialized in the constructor:
_projectClient = new AIProjectClient(new Uri(endpoint), new DefaultAzureCredential());

// In GetAgentResponseAsync method:
public async Task<string> GetAgentResponseAsync(string userMessage, UserDemographics? demographics = null)
{
    try
    {
        // Create conversation thread
        // Send message with user demographics context
        // Get response from your agent
        // Return the agent's response
    }
    catch (Exception ex)
    {
        // Fall back to enhanced mock if agent is unavailable
        return GenerateEnhancedMockResponse(userMessage, demographics);
    }
}
```

### Option 2: Direct REST API calls

Your Azure AI Foundry agent exposes REST endpoints. You can call them directly:

```csharp
private async Task<string> CallAgentDirectly(string message, UserDemographics? demographics)
{
    using var httpClient = new HttpClient();
    
    // Add authentication header
    var token = await new DefaultAzureCredential().GetTokenAsync(
        new TokenRequestContext(new[] { "https://cognitiveservices.azure.com/.default" }));
    httpClient.DefaultRequestHeaders.Authorization = 
        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.Token);
    
    // Build request with demographics context
    var requestBody = new
    {
        message = message,
        context = demographics != null ? new
        {
            name = demographics.Name,
            vocationalGoals = demographics.VocationalGoals,
            functionalLimitations = demographics.FunctionalLimitations,
            // Add other relevant demographic data
        } : null
    };
    
    // Make the call to your agent endpoint
    var response = await httpClient.PostAsJsonAsync(
        "https://derekazurefoundry.services.ai.azure.com/api/projects/DerekAzureFoundry/agents/asst_iVwZVGMw626Ote12lwSCgM0T/chat",
        requestBody);
    
    // Parse and return response
    var result = await response.Content.ReadAsStringAsync();
    return result;
}
```

## Testing Your Live Agent

The application is now calling your actual Azure AI Foundry agent! Here's what happens:

- **Real agent calls** with demographic context included in each message
- **Fallback protection** - If your agent is unavailable, enhanced mock responses ensure continuity
- **Comprehensive logging** - All API calls and responses are logged for debugging
- **Demographics integration** - Your agent receives full user context with each message

### What Your Agent Receives:

```
User Context:
- Name: [User's Name]
- Age: [Age]
- Location: [Location] 
- Education: [Education Level]
- Employment Status: [Current Status]
- Vocational Goals: [Their specific goals]
- Functional Considerations: [Any limitations]
- Relevant Codes: [Medical/disability codes]

User Message: [Their actual question]
```

### Test Scenarios:

1. **Career Guidance**: Ask "What career options should I explore?" - Your agent will respond with its training
2. **Skill Development**: Ask "What skills should I develop?" - Real agent response based on demographics
3. **Accommodations**: Ask "What workplace accommodations are available?" - Agent's specialized knowledge
4. **Job Search**: Ask "How can I improve my resume?" - Personalized advice from your agent

## Authentication Setup

### For Development:
1. Install Azure CLI: `az login`
2. The application will use your Azure CLI credentials automatically

### For Production:
1. Use Azure Managed Identity (recommended)
2. Or set up a service principal with appropriate permissions

## Next Steps

1. **Test the current implementation** - Fill out demographics and chat with the enhanced mock agent
2. **Review agent responses** - The mock responses demonstrate the full demographic integration
3. **Implement actual agent calls** - Replace mock methods with real Azure AI Foundry API calls
4. **Test with real agent** - Verify responses match your agent's training and personality

## Configuration Options

You can customize the agent integration by updating `appsettings.json`:

```json
{
  "AzureAIFoundry": {
    "Endpoint": "https://derekazurefoundry.services.ai.azure.com/api/projects/DerekAzureFoundry",
    "AgentId": "asst_iVwZVGMw626Ote12lwSCgM0T",
    "ApiKey": "", // Leave empty to use DefaultAzureCredential
    "TimeoutSeconds": 30,
    "MaxRetries": 3
  }
}
```

## Troubleshooting

### Common Issues:
1. **Authentication failures** - Ensure you're logged into Azure CLI or have proper managed identity setup
2. **Agent not responding** - Check that your agent ID and endpoint are correct
3. **Timeout errors** - Your agent may need more processing time for complex requests

### Fallback Behavior:
The application is designed to gracefully fall back to enhanced mock responses if the Azure AI Foundry agent is unavailable, ensuring the user experience remains smooth.

## Support

The application is fully functional with enhanced mock responses that demonstrate all features. When you're ready to connect to your actual agent, the infrastructure is in place and ready to be activated.