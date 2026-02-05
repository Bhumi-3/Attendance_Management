using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WebApplication10.Models;

namespace WebApplication10.Controllers
{
    public class AccountController : Controller
    {
        private readonly Attendance2Context _context;
        private readonly IConfiguration _configuration;

        public AccountController(Attendance2Context context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // -------------------------------
        // LOGIN PAGE (GET)
        // -------------------------------
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // -------------------------------
        // LOGIN (POST)
        // -------------------------------
        [HttpPost]
        public IActionResult Login(LoginViewModel model)
        {
            // 1. Check if valid model
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 2. Check user in Database
            var user = _context.Employees
                .FirstOrDefault(u => u.Email == model.Email && u.PasswordHash == model.Password);

            var roles = user != null
                ? _context.Roles.FirstOrDefault(r => r.RoleId == user.RoleId)
                : null;

            if (user != null && roles != null)
            {
                // -------------------------------
                // ROLE VALIDATION (IMPORTANT)
                // -------------------------------
                if (roles.RoleName != model.SelectedRole)
                {
                    ModelState.AddModelError("",
                        $"You cannot login as '{model.SelectedRole}'. Your actual role is '{roles.RoleName}'.");
                    return View(model);
                }

                // -------------------------------
                // CREATE JWT TOKEN
                // -------------------------------
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Email),
                    new Claim(ClaimTypes.Role, roles.RoleName),
                    new Claim(ClaimTypes.NameIdentifier, user.EmployeeId.ToString()), 
                    new Claim("RoleId", user.RoleId.ToString())
                };

                var key = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes("ThisIsASecretKey1234567890_VerySecureKeyNeeded")
                );

                var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var token = new JwtSecurityToken(
                    issuer: "https://localhost",
                    audience: "https://localhost",
                    claims: claims,
                    expires: DateTime.Now.AddMinutes(30),
                    signingCredentials: creds
                );

                var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

                // -------------------------------
                // STORE TOKEN IN COOKIE
                // -------------------------------
                Response.Cookies.Append("jwtCookie", tokenString, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTime.Now.AddMinutes(30)
                });

                // Redirect after successful login
                return RedirectToAction("Index", "Employees");
            }

            // Incorrect login
            ModelState.AddModelError("", "Invalid login attempt.");
            return View(model);
        }

        // -------------------------------
        // ACCESS DENIED
        // -------------------------------
        [HttpGet]
        public IActionResult AccessDenied()
        {
            TempData["AuthErrorMessage"] = "You do not have permission to perform this action.";

            string returnUrl = Request.Headers["Referer"].ToString();
            return !string.IsNullOrEmpty(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction("Employee", "Home");
        }

        // -------------------------------
        // LOGOUT
        // -------------------------------
        public IActionResult Logout()
        {
            Response.Cookies.Delete("jwtCookie");
            return RedirectToAction("Login");
        }
    }
}