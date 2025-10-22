using Azure.AI.Projects;
using Azure.AI.Agents.Persistent;
using Azure.Identity;
using AzureAIFoundryChat.Models;

namespace AzureAIFoundryChat.Services
{
    public interface IAzureAIFoundryService
    {
        Task<string> GetAgentResponseAsync(string userMessage, UserDemographics? demographics = null);
        Task<string> GetPersonalizedResponseAsync(string userMessage, UserDemographics demographics);
    }

    public class AzureAIFoundryService : IAzureAIFoundryService
    {
        private readonly AIProjectClient _projectClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AzureAIFoundryService> _logger;
        private readonly string _agentId;

        public AzureAIFoundryService(IConfiguration configuration, ILogger<AzureAIFoundryService> logger)
        {
            _configuration = configuration;
            _logger = logger;

            var endpoint = _configuration["AzureAIFoundry:Endpoint"];
            _agentId = _configuration["AzureAIFoundry:AgentId"] ?? throw new InvalidOperationException("Agent ID is required");

            if (string.IsNullOrEmpty(endpoint))
            {
                throw new InvalidOperationException("Azure AI Foundry endpoint is not configured. Please set AzureAIFoundry:Endpoint in configuration.");
            }

            if (string.IsNullOrEmpty(_agentId))
            {
                throw new InvalidOperationException("Azure AI Foundry agent ID is not configured. Please set AzureAIFoundry:AgentId in configuration.");
            }

            // Initialize Azure AI Project client
            _projectClient = new AIProjectClient(new Uri(endpoint), new DefaultAzureCredential());

            _logger.LogInformation("Initialized Azure AI Foundry service with endpoint: {Endpoint} and agent ID: {AgentId}", endpoint, _agentId);
        }

        public async Task<string> GetAgentResponseAsync(string userMessage, UserDemographics? demographics = null)
        {
            try
            {
                _logger.LogInformation("Making real call to Azure AI Foundry agent {AgentId} with message: {UserMessage}", _agentId, userMessage);
                
                return await CallAzureAIAgentAsync(userMessage, demographics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while calling Azure AI Foundry agent, falling back to mock response");
                
                // Fallback to mock response if agent call fails
                return GenerateEnhancedMockResponse(userMessage, demographics);
            }
        }

        public async Task<string> GetPersonalizedResponseAsync(string userMessage, UserDemographics demographics)
        {
            try
            {
                _logger.LogInformation("Making personalized call to Azure AI Foundry agent {AgentId} for user {UserName}", _agentId, demographics.Name);
                
                return await CallAzureAIAgentAsync(userMessage, demographics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while calling Azure AI Foundry agent for personalized response, falling back to mock");
                
                // Fallback to mock response if agent call fails
                return GeneratePersonalizedEnhancedResponse(userMessage, demographics);
            }
        }

        private async Task<string> CallAzureAIAgentAsync(string userMessage, UserDemographics? demographics)
        {
            try
            {
                _logger.LogInformation("Making Azure AI Agent API call using PersistentAgentsClient");

                // Build the message with demographics context
                var messageContent = BuildMessageWithContext(userMessage, demographics);

                // Get the PersistentAgentsClient from the project client
                PersistentAgentsClient agentsClient = _projectClient.GetPersistentAgentsClient();
                _logger.LogInformation("Created PersistentAgentsClient");

                // Get the agent
                PersistentAgent agent = agentsClient.Administration.GetAgent(_agentId);
                _logger.LogInformation("Retrieved agent: {AgentId}", _agentId);

                // Create a thread
                PersistentAgentThread thread = agentsClient.Threads.CreateThread();
                _logger.LogInformation("Created thread, ID: {ThreadId}", thread.Id);

                // Create message in the thread
                PersistentThreadMessage messageResponse = agentsClient.Messages.CreateMessage(
                    thread.Id,
                    MessageRole.User,
                    messageContent);
                _logger.LogInformation("Added message to thread");

                // Create and run the agent
                ThreadRun run = agentsClient.Runs.CreateRun(
                    thread.Id,
                    agent.Id);
                _logger.LogInformation("Started run, ID: {RunId}", run.Id);

                // Poll until the run reaches a terminal status
                int pollCount = 0;
                do
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(500));
                    run = agentsClient.Runs.GetRun(thread.Id, run.Id);
                    pollCount++;
                    _logger.LogInformation("Run status (poll {Count}): {Status}", pollCount, run.Status);
                }
                while (run.Status == RunStatus.Queued || run.Status == RunStatus.InProgress);

                if (run.Status != RunStatus.Completed)
                {
                    var errorMessage = run.LastError?.Message ?? "Unknown error";
                    _logger.LogError("Run failed or was canceled: {Error}", errorMessage);
                    throw new InvalidOperationException($"Run failed or was canceled: {errorMessage}");
                }

                _logger.LogInformation("Run completed successfully");

                // Get messages from the thread
                var messages = agentsClient.Messages.GetMessages(thread.Id, order: ListSortOrder.Ascending);
                _logger.LogInformation("Retrieved messages from thread");

                // Find the assistant's response (get the last message which should be from the agent)
                PersistentThreadMessage? lastAssistantMessage = null;
                foreach (PersistentThreadMessage threadMessage in messages)
                {
                    // The agent/assistant messages will have a different role than User
                    if (threadMessage.Role != MessageRole.User)
                    {
                        lastAssistantMessage = threadMessage;
                    }
                }

                if (lastAssistantMessage != null)
                {
                    foreach (MessageContent contentItem in lastAssistantMessage.ContentItems)
                    {
                        if (contentItem is MessageTextContent textItem)
                        {
                            _logger.LogInformation("Successfully retrieved agent response");
                            
                            // Process the text to convert citations to clickable links
                            string processedText = ProcessTextWithCitations(textItem, agentsClient);
                            return processedText;
                        }
                    }
                }

                throw new InvalidOperationException("No assistant response found in messages");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to call Azure AI Foundry agent");
                throw;
            }
        }

        private string ProcessTextWithCitations(MessageTextContent textContent, PersistentAgentsClient agentsClient)
        {
            string text = textContent.Text;
            
            // Check if there are any annotations (citations/references)
            if (textContent.Annotations != null && textContent.Annotations.Count > 0)
            {
                _logger.LogInformation("Processing {Count} annotations/citations", textContent.Annotations.Count);
                
                var citations = new List<(string marker, string fileId, string fileName, string? url)>();
                
                foreach (var annotation in textContent.Annotations)
                {
                    if (annotation is MessageTextFileCitationAnnotation fileCitation)
                    {
                        string citationMarker = fileCitation.Text;
                        string fileId = fileCitation.FileId;
                        string fileName = fileId; // Default to fileId
                        
                        // Try to get the actual file name from the agent
                        try
                        {
                            var fileResponse = agentsClient.Files.GetFile(fileId);
                            if (fileResponse != null && fileResponse.Value != null)
                            {
                                fileName = fileResponse.Value.Filename ?? fileId;
                                _logger.LogInformation("Retrieved file name: {FileName} for FileId: {FileId}", fileName, fileId);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Could not retrieve file name for FileId: {FileId}", fileId);
                        }
                        
                        _logger.LogInformation("Found citation: Marker={Marker}, FileId={FileId}, FileName={FileName}", citationMarker, fileId, fileName);
                        
                        // Try to construct a URL from the file ID
                        string? url = fileId.StartsWith("http") ? fileId : null;
                        
                        citations.Add((citationMarker, fileId, fileName, url));
                    }
                }
                
                // Replace citation markers with numbered links
                int citationNum = 1;
                var citationMap = new Dictionary<string, int>();
                
                foreach (var citation in citations)
                {
                    if (!citationMap.ContainsKey(citation.marker))
                    {
                        citationMap[citation.marker] = citationNum;
                        
                        if (citation.url != null)
                        {
                            // Replace with markdown link
                            text = text.Replace(citation.marker, $" [[{citationNum}]]({citation.url})");
                        }
                        else
                        {
                            // Replace with styled reference
                            text = text.Replace(citation.marker, $" [[{citationNum}]]");
                        }
                        
                        citationNum++;
                    }
                }
                
                // Add sources section at the bottom
                if (citations.Any())
                {
                    text += "\n\n**Sources:**\n";
                    citationNum = 1;
                    
                    var uniqueCitations = citations
                        .GroupBy(c => c.marker)
                        .Select(g => g.First());
                    
                    foreach (var citation in uniqueCitations)
                    {
                        if (citation.url != null)
                        {
                            text += $"{citationNum}. [{citation.fileName}]({citation.url})\n";
                        }
                        else
                        {
                            text += $"{citationNum}. {citation.fileName}\n";
                        }
                        citationNum++;
                    }
                }
            }
            
            return text;
        }

        private string BuildMessageWithContext(string userMessage, UserDemographics? demographics)
        {
            if (demographics == null)
            {
                return userMessage;
            }

            // Build a contextual message that includes relevant demographic information
            var contextBuilder = new System.Text.StringBuilder();
            
            contextBuilder.AppendLine($"User Context:");
            contextBuilder.AppendLine($"- Name: {demographics.Name}");
            
            if (demographics.Age.HasValue)
                contextBuilder.AppendLine($"- Age: {demographics.Age}");
            
            if (!string.IsNullOrEmpty(demographics.Location))
                contextBuilder.AppendLine($"- Location: {demographics.Location}");
                
            if (!string.IsNullOrEmpty(demographics.Education))
                contextBuilder.AppendLine($"- Education: {demographics.Education}");
                
            if (!string.IsNullOrEmpty(demographics.EmploymentStatus))
                contextBuilder.AppendLine($"- Employment Status: {demographics.EmploymentStatus}");
            
            contextBuilder.AppendLine($"- Vocational Goals: {demographics.VocationalGoals}");
            
            if (demographics.FunctionalLimitations.Any())
                contextBuilder.AppendLine($"- Functional Considerations: {string.Join(", ", demographics.FunctionalLimitations)}");
            
            if (demographics.RelevantCodes.Any())
                contextBuilder.AppendLine($"- Relevant Codes: {string.Join(", ", demographics.RelevantCodes)}");
            
            contextBuilder.AppendLine();
            contextBuilder.AppendLine($"User Message: {userMessage}");
            
            return contextBuilder.ToString();
        }

        private string GenerateEnhancedMockResponse(string userMessage, UserDemographics? demographics)
        {
            var message = userMessage.ToLower();
            
            // Analyze the user message for specific topics
            if (message.Contains("job") || message.Contains("work") || message.Contains("career"))
            {
                return GenerateCareerGuidanceResponse(userMessage, demographics);
            }
            else if (message.Contains("skill") || message.Contains("training") || message.Contains("education"))
            {
                return GenerateSkillDevelopmentResponse(userMessage, demographics);
            }
            else if (message.Contains("accommodation") || message.Contains("disability") || message.Contains("limitation"))
            {
                return GenerateAccommodationResponse(userMessage, demographics);
            }
            else if (message.Contains("interview") || message.Contains("resume") || message.Contains("application"))
            {
                return GenerateJobSearchResponse(userMessage, demographics);
            }
            else
            {
                return GenerateGeneralVocationalResponse(userMessage, demographics);
            }
        }

        private string GeneratePersonalizedEnhancedResponse(string userMessage, UserDemographics demographics)
        {
            var personalizedIntro = $"Hi {demographics.Name}, ";
            var contextualResponse = GenerateEnhancedMockResponse(userMessage, demographics);
            
            // Remove generic greeting if present and add personalized one
            if (contextualResponse.StartsWith("Hello") || contextualResponse.StartsWith("Hi"))
            {
                var commaIndex = contextualResponse.IndexOf(',');
                if (commaIndex > 0)
                {
                    contextualResponse = contextualResponse.Substring(commaIndex + 2);
                }
            }
            
            return personalizedIntro + contextualResponse;
        }

        private string GenerateCareerGuidanceResponse(string userMessage, UserDemographics? demographics)
        {
            var responses = new List<string>
            {
                "Career exploration is a crucial step in vocational rehabilitation. I recommend starting with a comprehensive assessment of your interests, values, and transferable skills.",
                "Let's focus on identifying career paths that align with your strengths and accommodate any functional considerations you may have.",
                "The job market has many opportunities for individuals with diverse backgrounds and abilities. I can help you explore options that match your goals.",
                "Career transition can be challenging, but with the right strategy and support, you can achieve your vocational objectives."
            };
            
            var response = GetRandomResponse(responses);
            
            if (demographics != null)
            {
                response += $" Given your goal of {demographics.VocationalGoals}, I'd suggest exploring related fields and identifying specific steps to get there.";
                
                if (demographics.FunctionalLimitations.Any())
                {
                    response += " We can also discuss workplace accommodations that would support your success in your chosen field.";
                }
            }
            
            return response;
        }

        private string GenerateSkillDevelopmentResponse(string userMessage, UserDemographics? demographics)
        {
            var responses = new List<string>
            {
                "Skill development is essential for career advancement. Let's identify the specific competencies that would be most valuable for your career goals.",
                "There are many training programs and educational opportunities available to help you build the skills you need.",
                "Continuous learning is key to staying competitive in today's job market. I can help you create a personalized development plan.",
                "Building on your existing skills while developing new ones is a great approach to career growth."
            };
            
            var response = GetRandomResponse(responses);
            
            if (demographics != null && !string.IsNullOrEmpty(demographics.Education))
            {
                response += $" With your {demographics.Education} background, you already have a strong foundation to build upon.";
            }
            
            return response;
        }

        private string GenerateAccommodationResponse(string userMessage, UserDemographics? demographics)
        {
            var response = "Workplace accommodations are a vital part of ensuring equal employment opportunities. ";
            
            if (demographics?.FunctionalLimitations.Any() == true)
            {
                response += $"For your specific considerations related to {string.Join(", ", demographics.FunctionalLimitations)}, there are many effective accommodation strategies available. ";
            }
            
            response += "The Americans with Disabilities Act (ADA) requires employers to provide reasonable accommodations, and many are simple and cost-effective to implement.";
            
            if (demographics?.RelevantCodes.Any() == true)
            {
                response += " I can help you understand how your relevant codes might inform accommodation discussions with potential employers.";
            }
            
            return response;
        }

        private string GenerateJobSearchResponse(string userMessage, UserDemographics? demographics)
        {
            var responses = new List<string>
            {
                "Job searching can be a full-time job in itself, but with the right approach, you can be successful.",
                "A strong resume and effective interviewing skills are crucial for job search success.",
                "Networking and utilizing various job search strategies can significantly improve your chances of finding the right position.",
                "The job application process has evolved significantly, and I can help you navigate modern job search techniques."
            };
            
            var response = GetRandomResponse(responses);
            
            if (demographics != null)
            {
                if (!string.IsNullOrEmpty(demographics.Location))
                {
                    response += $" I can help you identify opportunities in the {demographics.Location} area that align with your goals.";
                }
                
                if (demographics.FunctionalLimitations.Any())
                {
                    response += " We can also discuss disclosure strategies and how to effectively communicate your value to potential employers.";
                }
            }
            
            return response;
        }

        private string GenerateGeneralVocationalResponse(string userMessage, UserDemographics? demographics)
        {
            var responses = new List<string>
            {
                "Thank you for your question. Vocational rehabilitation is about empowering individuals to achieve their career goals and maintain meaningful employment.",
                "I'm here to support your vocational journey with personalized guidance and evidence-based strategies.",
                "Every person's path to vocational success is unique, and I'm committed to helping you find yours.",
                "Vocational rehabilitation combines your personal strengths with available opportunities to create a pathway to success."
            };
            
            var response = GetRandomResponse(responses);
            
            if (demographics != null)
            {
                response += $" Based on your profile and your goal of {demographics.VocationalGoals}, I can provide more specific guidance. What particular aspect would you like to explore further?";
            }
            
            return response;
        }

        private string GetRandomResponse(List<string> responses)
        {
            var random = new Random();
            return responses[random.Next(responses.Count)];
        }
    }
}