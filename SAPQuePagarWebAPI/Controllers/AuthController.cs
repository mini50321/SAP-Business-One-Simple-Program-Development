using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAPQuePagarDataAccess;
using SAPQuePagarModels;
using SAPQuePagarWebAPI.Services;

namespace SAPQuePagarWebAPI.Controllers
{
    /// <summary>
    /// Authentication controller for token generation
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ILogger<AuthController> _logger;
        private readonly JwtTokenService _jwtTokenService;
        private readonly SAPConnectionManager _connectionManager;
        private readonly IConfiguration _configuration;

        public AuthController(
            ILogger<AuthController> logger,
            JwtTokenService jwtTokenService,
            SAPConnectionManager connectionManager,
            IConfiguration configuration)
        {
            _logger = logger;
            _jwtTokenService = jwtTokenService;
            _connectionManager = connectionManager;
            _configuration = configuration;
        }

        /// <summary>
        /// Generate authentication token
        /// </summary>
        /// <param name="request">Token request containing SAP credentials</param>
        /// <returns>JWT token for API access</returns>
        [HttpPost("token")]
        [AllowAnonymous]
        public async Task<ActionResult<TokenResponse>> GetToken([FromBody] TokenRequest request)
        {
            try
            {
                _logger.LogInformation("Token request received for user: {Username}", request.Username);

                // Validate request
                if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
                {
                    return BadRequest(new TokenResponse
                    {
                        Success = false,
                        Message = "Username and password are required"
                    });
                }

                // Create SAP config for authentication
                var sapConfig = new IntegrationConfig
                {
                    SAPServer = _configuration["IntegrationConfig:SAPServer"] ?? "",
                    SAPDatabase = _configuration["IntegrationConfig:SAPDatabase"] ?? "",
                    SAPUsername = request.Username,
                    SAPPassword = request.Password
                };

                // Test SAP connection with provided credentials
                if (!_connectionManager.Connect(sapConfig))
                {
                    _logger.LogWarning("Invalid SAP credentials for user: {Username}", request.Username);
                    return Unauthorized(new TokenResponse
                    {
                        Success = false,
                        Message = "Invalid SAP Business One credentials"
                    });
                }

                // Test the connection
                if (!_connectionManager.TestConnection())
                {
                    _logger.LogWarning("SAP connection test failed for user: {Username}", request.Username);
                    return Unauthorized(new TokenResponse
                    {
                        Success = false,
                        Message = "SAP Business One connection test failed"
                    });
                }

                // Generate JWT token
                var token = _jwtTokenService.GenerateToken(request.Username, request.Company ?? "Default");
                var expiresAt = DateTime.UtcNow.AddMinutes(_jwtTokenService.GetTokenExpirationMinutes());

                _logger.LogInformation("Token generated successfully for user: {Username}", request.Username);

                return Ok(new TokenResponse
                {
                    Success = true,
                    Token = token,
                    ExpiresAt = expiresAt,
                    Message = "Token generated successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating token for user: {Username}", request.Username);
                return StatusCode(500, new TokenResponse
                {
                    Success = false,
                    Message = "Internal server error during token generation"
                });
            }
            finally
            {
                _connectionManager.Disconnect();
            }
        }

        /// <summary>
        /// Validate existing token
        /// </summary>
        /// <returns>Token validation result</returns>
        [HttpGet("validate")]
        [Authorize]
        public IActionResult ValidateToken()
        {
            try
            {
                var username = User.Identity?.Name ?? "Unknown";
                _logger.LogInformation("Token validation successful for user: {Username}", username);

                return Ok(new
                {
                    Success = true,
                    Message = "Token is valid",
                    Username = username,
                    ValidatedAt = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating token");
                return StatusCode(500, new
                {
                    Success = false,
                    Message = "Error validating token"
                });
            }
        }

        /// <summary>
        /// Get token information
        /// </summary>
        /// <returns>Current token information</returns>
        [HttpGet("info")]
        [Authorize]
        public IActionResult GetTokenInfo()
        {
            try
            {
                var username = User.Identity?.Name ?? "Unknown";
                var claims = User.Claims.ToDictionary(c => c.Type, c => c.Value);

                return Ok(new
                {
                    Username = username,
                    Claims = claims,
                    IssuedAt = User.FindFirst("iat")?.Value,
                    ExpiresAt = User.FindFirst("exp")?.Value,
                    Company = User.FindFirst("company")?.Value
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting token info");
                return StatusCode(500, new
                {
                    Success = false,
                    Message = "Error getting token information"
                });
            }
        }
    }
}
