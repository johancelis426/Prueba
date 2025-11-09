using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TokenController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IConfiguration _configuration;

        public TokenController(IAuthService authService, IConfiguration configuration)
        {
            _authService = authService;
            _configuration = configuration;
        }

        /// <summary>
        /// Generates a new access token using an API key.
        /// </summary>
        /// <param name="request">JSON object with property "key": { "key": "your-api-key" }</param>
        [HttpPost("generate")]
        public ActionResult<object> GenerateToken([FromBody] ApiKeyRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Key))
                return BadRequest(new { message = "The property 'key' is required." });

            var validationResult = ValidateApiKey(request.Key);
            if (validationResult != null)
                return validationResult;

            var token = GenerateSystemToken();
            return Ok(new { token });
        }

        /// <summary>
        /// Refreshes the access token (using either a refresh token or an API key).
        /// </summary>
        [HttpPost("refresh")]
        public async Task<ActionResult<object>> RefreshToken([FromBody] ApiKeyRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Key))
                return BadRequest(new { message = "The property 'key' is required." });

            var configuredApiKey = _configuration["ApiSettings:ApiKey"];
            if (!string.IsNullOrEmpty(configuredApiKey) && request.Key == configuredApiKey)
            {
                // Valid API key
                var token = GenerateSystemToken();
                return Ok(new { token });
            }

            // Otherwise, try to use it as a refresh token
            var result = await _authService.RefreshTokenAsync(request.Key);
            if (result == null)
                return Unauthorized(new { message = "Invalid or expired refresh token. Please log in again." });

            return Ok(new { token = result.Token });
        }

        private ActionResult? ValidateApiKey(string apiKey)
        {
            var configuredApiKey = _configuration["ApiSettings:ApiKey"];
            if (string.IsNullOrEmpty(configuredApiKey))
                return StatusCode(500, new { message = "API key is not configured on the server." });

            if (apiKey != configuredApiKey)
                return Unauthorized(new { message = "Invalid API key." });

            return null;
        }

        private string GenerateSystemToken()
        {
            var systemUserId = "system";
            var systemEmail = "system@backend.com";
            return _authService.GenerateToken(systemUserId, systemEmail);
        }
    }

    /// <summary>
    /// Represents a request body that contains an API key or refresh token.
    /// </summary>
    public class ApiKeyRequestDto
    {
        public string Key { get; set; } = string.Empty;
    }
}