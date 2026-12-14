using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using AIPoweredOnlineShop.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace AIPoweredOnlineShop.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(
    ApplicationDbContext db,
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    IEmailSender<IdentityUser> emailSender,
    ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; private set; }
    public IList<AuthenticationScheme> ExternalLogins { get; private set; } = [];

    public class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "The {0} must be between {2} and {1} characters long.")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password), Display(Name = "Confirm password")]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        public string? ConfirmPassword { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
        ExternalLogins = (await signIn.GetExternalAuthenticationSchemesAsync()).ToList();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
        await OnGetAsync(returnUrl);
        if (!ModelState.IsValid)
            return Page();

        var user = new IdentityUser { UserName = Input.Email, Email = Input.Email };
        // Identity's EF stores share this scoped context. Disposal rolls back either failed step.
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            var creation = await users.CreateAsync(user, Input.Password);
            if (!creation.Succeeded)
            {
                foreach (var error in creation.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }

            var assignment = await users.AddToRoleAsync(user, "Customer");
            if (!assignment.Succeeded)
            {
                logger.LogWarning("Customer role assignment failed during registration: {Codes}",
                    string.Join(", ", assignment.Errors.Select(error => error.Code)));
                ModelState.AddModelError(string.Empty, "Registration could not be completed. Please try again later.");
                return Page();
            }

            await transaction.CommitAsync();
        }

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = Url.Page("/Account/ConfirmEmail", null,
            new { area = "Identity", userId = user.Id, code, returnUrl }, Request.Scheme)
            ?? throw new InvalidOperationException("Unable to generate the confirmation link.");
        await emailSender.SendConfirmationLinkAsync(user, Input.Email, HtmlEncoder.Default.Encode(link));

        if (users.Options.SignIn.RequireConfirmedAccount)
            return RedirectToPage("./RegisterConfirmation", new { email = Input.Email, returnUrl });

        await signIn.SignInAsync(user, isPersistent: false);
        return LocalRedirect(returnUrl!);
    }
}
