using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AppDbContext db,
    AuditService audit) : Controller
{
    private static readonly string[] AllowedSexValues = ["Male", "Female"];
    private static readonly string[] AllowedCivilStatuses = ["Single", "Married", "Widowed", "Separated"];

    [HttpGet("/account/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToRoleHome();
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/account/login"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "This account is deactivated. Please contact the barangay hall.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Account temporarily locked due to failed sign-in attempts. Please wait a few minutes.");
            return View(model);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        await audit.LogAsync("Login", "ApplicationUser", user.Id, "User signed in.", HttpContext, user.Id, user.Email);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        if (await userManager.IsInRoleAsync(user, "Admin") || await userManager.IsInRoleAsync(user, "Staff"))
        {
            return Redirect("/portal/staff");
        }

        return Redirect("/portal/resident");
    }

    [HttpGet("/account/register")]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToRoleHome();
        }

        var model = new RegisterViewModel
        {
            Puroks = await GetActivePuroksAsync()
        };
        return View(model);
    }

    [HttpPost("/account/register"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        var email = model.Email.Trim();

        if (model.BirthDate.HasValue && model.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(model.BirthDate), "Birthdate cannot be in the future.");
        }

        if (!AllowedSexValues.Contains(model.Sex))
        {
            ModelState.AddModelError(nameof(model.Sex), "Please select Male or Female.");
        }

        if (!AllowedCivilStatuses.Contains(model.CivilStatus))
        {
            ModelState.AddModelError(nameof(model.CivilStatus), "Please select a valid civil status.");
        }

        var purokExists = await db.Puroks.AnyAsync(p => p.Id == model.PurokId && !p.IsArchived);
        if (!purokExists)
        {
            ModelState.AddModelError(nameof(model.PurokId), "Selected purok is not valid.");
        }

        if (await userManager.FindByEmailAsync(email) != null)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            model.Puroks = await GetActivePuroksAsync();
            return View(model);
        }

        var fullName = string.Join(" ", new[]
        {
            model.FirstName.Trim(),
            string.IsNullOrWhiteSpace(model.MiddleName) ? null : model.MiddleName.Trim(),
            model.LastName.Trim(),
            string.IsNullOrWhiteSpace(model.Suffix) ? null : model.Suffix.Trim()
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            model.Puroks = await GetActivePuroksAsync();
            return View(model);
        }

        await userManager.AddToRoleAsync(user, "Resident");

        var now = DateTime.UtcNow;
        var resident = new Resident
        {
            UserId = user.Id,
            PurokId = model.PurokId,
            FirstName = model.FirstName.Trim(),
            MiddleName = model.MiddleName.Trim(),
            LastName = model.LastName.Trim(),
            Suffix = model.Suffix.Trim(),
            BirthDate = model.BirthDate!.Value,
            Sex = model.Sex,
            CivilStatus = model.CivilStatus,
            ContactNumber = model.ContactNumber.Trim(),
            Occupation = model.Occupation.Trim(),
            IsVerified = false,
            PrivacyConsentGiven = true,
            PrivacyConsentAt = now,
            CreatedAt = now
        };

        db.Residents.Add(resident);
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "Register",
            "Resident",
            resident.Id.ToString(),
            $"Resident account registered with RA 10173 consent: {resident.FullName}",
            HttpContext,
            user.Id,
            user.Email);

        await signInManager.SignInAsync(user, isPersistent: false);
        TempData["message"] = "Account created. Your residency profile is pending staff verification.";
        return Redirect("/portal/resident");
    }

    [HttpPost("/account/logout"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userId = userManager.GetUserId(User);
        var email = User.Identity?.Name ?? "";
        await audit.LogAsync("Logout", "ApplicationUser", userId ?? "", "User signed out.", HttpContext, userId, email);

        await signInManager.SignOutAsync();
        TempData["message"] = "You have signed out.";
        return Redirect("/");
    }

    [HttpGet("/account/access-denied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private Task<List<Purok>> GetActivePuroksAsync() =>
        db.Puroks.Where(p => !p.IsArchived).OrderBy(p => p.Name).ToListAsync();

    private IActionResult RedirectToRoleHome()
    {
        if (User.IsInRole("Admin") || User.IsInRole("Staff"))
        {
            return Redirect("/portal/staff");
        }
        return Redirect("/portal/resident");
    }
}
