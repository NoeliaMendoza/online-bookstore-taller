using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace OnlineBookstore.Areas.Identity.Pages.Account;

public sealed class LoginModel(SignInManager<IdentityUser> signInManager) : PageModel
{
    [BindProperty]
    public Credenciales Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var destino = Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Content("~/");
        var resultado = await signInManager.PasswordSignInAsync(
            Input.Correo.Trim(), Input.Contrasena, Input.Recordarme, lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            return LocalRedirect(destino);
        }

        if (resultado.RequiresTwoFactor)
        {
            return RedirectToPage("./LoginWith2fa", new { ReturnUrl = destino, RememberMe = Input.Recordarme });
        }

        ModelState.AddModelError(string.Empty, resultado.IsLockedOut
            ? "La cuenta está bloqueada temporalmente. Inténtalo más tarde."
            : "El correo o la contraseña son incorrectos.");
        return Page();
    }

    public sealed class Credenciales
    {
        [Required(ErrorMessage = "Ingresa tu correo electrónico.")]
        [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; } = "";

        [Required(ErrorMessage = "Ingresa tu contraseña.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Contrasena { get; set; } = "";

        [Display(Name = "Recordarme en este equipo")]
        public bool Recordarme { get; set; }
    }
}
