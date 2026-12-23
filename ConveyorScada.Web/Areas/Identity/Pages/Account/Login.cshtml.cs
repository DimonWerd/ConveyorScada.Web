#nullable disable

using System.ComponentModel.DataAnnotations;
using ConveyorScada.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ConveyorScada.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly ILogger<LoginModel> _logger;
        private readonly ApplicationDbContext _db;

        public LoginModel(SignInManager<IdentityUser> signInManager, ILogger<LoginModel> logger,
            ApplicationDbContext db)
        {
            _signInManager = signInManager;
            _logger = logger;
            _db = db;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        [TempData]
        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            [Display(Name = "Remember me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");

            // очищаємо cookie зовнішнього входу, щоб процес входу починався з чистого аркуша
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            if (ModelState.IsValid)
            {
                // lockoutOnFailure: true - кожна невдала спроба збільшує AccessFailedCount
                var result = await _signInManager.PasswordSignInAsync(
                    Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);

                // журнал входів: фіксуємо і вдалі, і невдалі спроби
                LoginEvent loginEvent = new LoginEvent();
                loginEvent.UserName = Input.Email;
                loginEvent.Succeeded = result.Succeeded;
                loginEvent.Result = GetResultText(result);
                loginEvent.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";
                loginEvent.TimeUtc = DateTimeOffset.UtcNow;
                _db.LoginEvents.Add(loginEvent);
                await _db.SaveChangesAsync();

                if (result.Succeeded)
                {
                    _logger.LogInformation("User logged in.");
                    return LocalRedirect(returnUrl);
                }
                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User account locked out.");
                    return RedirectToPage("./Lockout");
                }

                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return Page();
            }

            return Page();
        }

        // Повна назва типу: у просторі Mvc також є клас SignInResult
        private string GetResultText(Microsoft.AspNetCore.Identity.SignInResult result)
        {
            if (result.Succeeded)
            {
                return "Success";
            }
            if (result.IsLockedOut)
            {
                return "Locked out";
            }
            if (result.IsNotAllowed)
            {
                return "Not allowed";
            }
            return "Wrong email or password";
        }
    }
}
