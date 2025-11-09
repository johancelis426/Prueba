using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Registers a new user
        /// </summary>
        /// <returns>Authentication tokens and user information</returns>
        /// <response code="200">User registered successfully</response>
        /// <response code="400">Bad request - User already exists or invalid data</response>
        [HttpPost("Register")]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto registerDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _authService.RegisterAsync(registerDto);
            if (result == null)
            {
                return BadRequest(new { message = "User already exists or invalid data" });
            }

            return Ok(result);
        }

        /// <summary>
        /// Logs in and returns a JWT token and refresh token
        /// </summary>
        /// <returns>Authentication tokens and user information</returns>
        /// <response code="200">Login successful</response>
        /// <response code="400">Bad request - Invalid input data</response>
        /// <response code="401">Unauthorized - Invalid credentials</response>
        [HttpPost("Login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto loginDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _authService.LoginAsync(loginDto);
            if (result == null)
            {
                return Unauthorized(new { message = "Invalid credentials" });
            }

            return Ok(result);
        }

    }
}

