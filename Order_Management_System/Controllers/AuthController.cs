using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.Assist.interfaces_service;
using Order_Management_System.DTOs;
using Order_Management_System.Entity;
using Order_Management_System.Service.IService;

namespace Order_Management_System.Controllers
{
    [Route("api/users")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<Application_user> _userManager;
        private readonly IJwtService _jwtService;
        private readonly ICustomerService _customerService;
        private readonly IConfiguration _configuration;

        public AuthController(
            UserManager<Application_user> userManager,
            IJwtService jwtService,
            ICustomerService customerService,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _jwtService = jwtService;
            _customerService = customerService;
            _configuration = configuration;
        }

        /// <summary>Public registration. Always creates a Customer (never an Admin) with its profile.</summary>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDTO model)
        {
            var created = await _customerService.RegisterAsync(model);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null || !await _userManager.CheckPasswordAsync(user, model.Password))
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized", detail: "Invalid email or password.");

            var token = await _jwtService.GenerateToken(user);
            return Ok(new { Message = "Login Successful", Token = token });
        }

        [HttpPost("google-login")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDTO model)
        {
            var clientId = _configuration["Google:ClientId"];
            if (string.IsNullOrWhiteSpace(clientId))
                return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Internal Server Error", detail: "Google sign-in is not configured.");

            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { clientId }
            };

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(model.IdToken, settings);
            }
            catch (InvalidJwtException)
            {
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized", detail: "Invalid Google token.");
            }

            if (!payload.EmailVerified || string.IsNullOrWhiteSpace(payload.Email))
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized", detail: "Google email is not verified.");

            var displayName = string.IsNullOrWhiteSpace(payload.Name) ? payload.Email : payload.Name;

            var user = await _userManager.FindByLoginAsync("Google", payload.Subject);
            if (user == null)
            {
                user = await _userManager.FindByEmailAsync(payload.Email);
                if (user != null)
                {
                    if (!user.EmailConfirmed)
                        return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                            detail: "An account with this email already exists. Please use your existing login method.");

                    var linked = await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", payload.Subject, "Google"));
                    if (!linked.Succeeded)
                        return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                            detail: string.Join(" | ", linked.Errors.Select(e => e.Description)));
                }
                else
                {
                    // new user: Identity user + Customer role + login + profile in one transaction
                    user = await _customerService.RegisterExternalAsync(payload.Email, displayName, "Google", payload.Subject);
                }
            }

            await _customerService.EnsureCustomerProfileAsync(user, displayName);

            var token = await _jwtService.GenerateToken(user);
            return Ok(new
            {
                Message = "Google Login Successful",
                Token = token,
                Email = user.Email,
                UserName = user.UserName
            });
        }
    }
}
