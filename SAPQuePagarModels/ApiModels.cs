using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace SAPQuePagarModels
{
    /// <summary>
    /// Request model for token generation
    /// </summary>
    public class TokenRequest
    {
        [JsonProperty("username")]
        [Required]
        public string Username { get; set; } = string.Empty;

        [JsonProperty("password")]
        [Required]
        public string Password { get; set; } = string.Empty;

        [JsonProperty("company")]
        public string Company { get; set; } = string.Empty;
    }

    /// <summary>
    /// Response model for token generation
    /// </summary>
    public class TokenResponse
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("token")]
        public string Token { get; set; } = string.Empty;

        [JsonProperty("expiresAt")]
        public DateTime ExpiresAt { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Request model for querying documents
    /// </summary>
    public class QueryDocumentsRequest
    {
        [JsonProperty("docIds")]
        [Required]
        public List<string> DocIds { get; set; } = new List<string>();
    }

    /// <summary>
    /// Response model for querying documents
    /// </summary>
    public class QueryDocumentsResponse
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("documents")]
        public List<QuePagarDocument> Documents { get; set; } = new List<QuePagarDocument>();

        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;

        [JsonProperty("count")]
        public int Count { get; set; }
    }

    /// <summary>
    /// Generic API response wrapper
    /// </summary>
    /// <typeparam name="T">Type of data being returned</typeparam>
    public class ApiResponse<T>
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("data")]
        public T? Data { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;

        [JsonProperty("errors")]
        public List<string> Errors { get; set; } = new List<string>();

        [JsonProperty("timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// JWT token payload
    /// </summary>
    public class JwtPayload
    {
        [JsonProperty("sub")]
        public string Subject { get; set; } = string.Empty;

        [JsonProperty("username")]
        public string Username { get; set; } = string.Empty;

        [JsonProperty("company")]
        public string Company { get; set; } = string.Empty;

        [JsonProperty("iat")]
        public long IssuedAt { get; set; }

        [JsonProperty("exp")]
        public long ExpiresAt { get; set; }
    }
}
