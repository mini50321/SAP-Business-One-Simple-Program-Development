using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SAPQuePagarModels;

namespace SAPQuePagarService.Services
{
    /// <summary>
    /// Service for communicating with QuePagar API
    /// </summary>
    public class QuePagarApiService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<QuePagarApiService> _logger;
        private readonly IntegrationConfig _config;
        private string? _cachedToken;
        private DateTime _tokenExpiry = DateTime.MinValue;

        public QuePagarApiService(HttpClient httpClient, ILogger<QuePagarApiService> logger, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _config = configuration.GetSection("IntegrationConfig").Get<IntegrationConfig>() ?? new IntegrationConfig();
            
            _httpClient.BaseAddress = new Uri(_config.QuePagarBaseUrl);
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        /// <summary>
        /// Get authentication token from QuePagar API
        /// </summary>
        public async Task<string?> GetTokenAsync()
        {
            try
            {
                // Return cached token if still valid
                if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _tokenExpiry)
                {
                    _logger.LogDebug("Using cached token");
                    return _cachedToken;
                }

                _logger.LogInformation("Requesting new token from QuePagar API");

                var requestUrl = $"/token?APIKEY={_config.QuePagarApiKey}";
                var response = await _httpClient.GetAsync(requestUrl);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var tokenResponse = JsonConvert.DeserializeObject<QuePagarTokenResponse>(content);

                    if (tokenResponse?.Success == true && !string.IsNullOrEmpty(tokenResponse.Token))
                    {
                        _cachedToken = tokenResponse.Token;
                        _tokenExpiry = DateTime.UtcNow.AddMinutes(tokenResponse.ExpiresIn);
                        
                        _logger.LogInformation("Successfully obtained token from QuePagar API");
                        return _cachedToken;
                    }
                    else
                    {
                        _logger.LogError("Failed to get token from QuePagar API: {Message}", tokenResponse?.Message);
                        return null;
                    }
                }
                else
                {
                    _logger.LogError("HTTP error getting token: {StatusCode} - {ReasonPhrase}", 
                        response.StatusCode, response.ReasonPhrase);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception getting token from QuePagar API");
                return null;
            }
        }

        /// <summary>
        /// Send documents to QuePagar API
        /// </summary>
        public async Task<QuePagarResponse> SendDocumentsAsync(List<QuePagarDocument> documents)
        {
            try
            {
                _logger.LogInformation("Sending {Count} documents to QuePagar API", documents.Count);

                var token = await GetTokenAsync();
                if (string.IsNullOrEmpty(token))
                {
                    return new QuePagarResponse
                    {
                        Success = false,
                        Message = "Failed to obtain authentication token",
                        Errors = new List<string> { "Authentication failed" }
                    };
                }

                // Prepare the request
                var json = JsonConvert.SerializeObject(documents, Formatting.Indented);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Add authorization header
                _httpClient.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                var response = await _httpClient.PostAsync("/document", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var quePagarResponse = JsonConvert.DeserializeObject<QuePagarResponse>(responseContent);

                    if (quePagarResponse?.Success == true)
                    {
                        _logger.LogInformation("Successfully sent {Count} documents to QuePagar API", documents.Count);
                    }
                    else
                    {
                        _logger.LogWarning("QuePagar API returned success=false: {Message}", quePagarResponse?.Message);
                    }

                    return quePagarResponse ?? new QuePagarResponse
                    {
                        Success = false,
                        Message = "Invalid response from QuePagar API"
                    };
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError("HTTP error sending documents: {StatusCode} - {ReasonPhrase} - {Content}", 
                        response.StatusCode, response.ReasonPhrase, errorContent);

                    return new QuePagarResponse
                    {
                        Success = false,
                        Message = $"HTTP error: {response.StatusCode}",
                        Errors = new List<string> { errorContent }
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception sending documents to QuePagar API");
                return new QuePagarResponse
                {
                    Success = false,
                    Message = "Exception occurred while sending documents",
                    Errors = new List<string> { ex.Message }
                };
            }
            finally
            {
                // Clear authorization header
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }
        }

        /// <summary>
        /// Test the connection to QuePagar API
        /// </summary>
        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                _logger.LogInformation("Testing connection to QuePagar API");

                var token = await GetTokenAsync();
                return !string.IsNullOrEmpty(token);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception testing connection to QuePagar API");
                return false;
            }
        }

        /// <summary>
        /// Send a single document to QuePagar API
        /// </summary>
        public async Task<QuePagarResponse> SendSingleDocumentAsync(QuePagarDocument document)
        {
            return await SendDocumentsAsync(new List<QuePagarDocument> { document });
        }
    }
}
