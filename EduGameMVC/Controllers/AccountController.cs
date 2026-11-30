using EduGameMVC.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EduGameMVC.Controllers;

/// <summary>
/// Handles user registration, sign-in and sign-out with ASP.NET Core Identity.
/// </summary>
public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    /// <summary>
    /// Shows the registration form.
    /// </summary>
    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    /// <summary>
    /// Creates a new user account and signs the user in if it succeeds.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var user = new IdentityUser { UserName = model.Email, Email = model.Email };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: false);
                _logger.LogInformation("A new account was registered with user id {UserId}.", user.Id);
                return RedirectToAction("Index", "Home");
            }

            var errorCodes = string.Join(", ", result.Errors.Select(error => error.Code));
            _logger.LogWarning("Account registration was rejected. Identity error codes: {IdentityErrorCodes}.", errorCodes);
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Account registration failed unexpectedly.");
            ModelState.AddModelError(string.Empty, "Registration could not be completed. Please try again.");
            return View(model);
        }
    }

    /// <summary>
    /// Shows the login form. returnUrl is the page the user tried to open before logging in.
    /// </summary>
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    /// <summary>
    /// Checks the email and password. The account is locked after too many failed attempts.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var result = await _signInManager.PasswordSignInAsync(
                model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                _logger.LogInformation("A user signed in successfully.");
                // Only redirect to local URLs, to prevent open redirect attacks.
                return Url.IsLocalUrl(model.ReturnUrl)
                    ? Redirect(model.ReturnUrl!)
                    : RedirectToAction("Index", "Home");
            }

            _logger.LogWarning(
                "A sign-in attempt failed. LockedOut={LockedOut}; NotAllowed={NotAllowed}.",
                result.IsLockedOut,
                result.IsNotAllowed);
            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Sign-in failed unexpectedly.");
            ModelState.AddModelError(string.Empty, "Sign-in could not be completed. Please try again.");
            return View(model);
        }
    }

    /// <summary>
    /// Signs the user out and returns to the home page.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("A user signed out.");
        return RedirectToAction("Index", "Home");
    }
}
