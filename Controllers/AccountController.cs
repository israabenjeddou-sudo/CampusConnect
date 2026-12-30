using CampusConnect.Models;
using CampusConnect.Models.Enums;
using CampusConnect.Models.ViewModels;
using CampusConnect.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Controllers;

[AllowAnonymous]
public sealed class AccountController(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    IRoleNotificationService notifications) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Adresse e-mail ou mot de passe incorrect.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            user.UserName!,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Ce compte est temporairement verrouillé après plusieurs tentatives. Réinitialisez le mot de passe ou attendez 15 minutes.");
            return View(model);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Adresse e-mail ou mot de passe incorrect.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return await RedirectToRoleHomeAsync(user);
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new User
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = model.Email.Trim(),
            UserName = model.Email.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            PhoneNumberDisplay = model.PhoneNumber?.Trim()
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, TranslateIdentityPasswordError(error));
            }

            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, Roles.Member);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await notifications.NotifyRoleAsync(
            Roles.Administrator,
            "Nouvelle inscription",
            $"{user.FirstName} {user.LastName} vient de créer un compte membre.",
            "/Admin/Members");
        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Member");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    private static string TranslateIdentityPasswordError(IdentityError error) =>
        error.Code switch
        {
            "PasswordRequiresDigit" => "Le mot de passe doit contenir au moins un chiffre.",
            "PasswordRequiresLowercase" => "Le mot de passe doit contenir au moins une lettre minuscule.",
            "PasswordRequiresUppercase" => "Le mot de passe doit contenir au moins une lettre majuscule.",
            "PasswordRequiresNonAlphanumeric" => "Le mot de passe doit contenir au moins un symbole, comme !, @, # ou $.",
            "PasswordTooShort" => "Le mot de passe doit contenir au moins 10 caractères.",
            "PasswordRequiresUniqueChars" => "Le mot de passe doit contenir suffisamment de caractères différents.",
            "DuplicateUserName" => "Cette adresse e-mail est déjà utilisée.",
            "DuplicateEmail" => "Cette adresse e-mail est déjà utilisée.",
            _ => error.Description
        };

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private async Task<IActionResult> RedirectToRoleHomeAsync(User user)
    {
        if (await userManager.IsInRoleAsync(user, Roles.Administrator))
        {
            return RedirectToAction("Index", "Admin");
        }

        if (await userManager.IsInRoleAsync(user, Roles.Coach))
        {
            return RedirectToAction("Index", "Coach");
        }

        return RedirectToAction("Index", "Member");
    }
}
