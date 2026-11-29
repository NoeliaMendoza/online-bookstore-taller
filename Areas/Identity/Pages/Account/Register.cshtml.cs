using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace OnlineBookstore.Areas.Identity.Pages.Account;

public sealed class RegisterModel(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager) : PageModel
{
    [BindProperty]
    public DatosRegistro Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var correo = Input.Correo.Trim();
        var usuario = new IdentityUser { UserName = correo, Email = correo };
        var resultado = await userManager.CreateAsync(usuario, Input.Contrasena);
        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Code switch
                {
                    "DuplicateEmail" or "DuplicateUserName" => "El correo ya está asociado a una cuenta.",
                    "InvalidEmail" or "InvalidUserName" => "El correo electrónico no es válido.",
                    "PasswordTooShort" => "La contraseña debe tener al menos 6 caracteres.",
                    "PasswordRequiresNonAlphanumeric" => "Incluye un símbolo en la contraseña.",
                    "PasswordRequiresDigit" => "Incluye un número en la contraseña.",
                    "PasswordRequiresLower" => "Incluye una minúscula en la contraseña.",
                    "PasswordRequiresUpper" => "Incluye una mayúscula en la contraseña.",
                    _ => "No se pudo crear la cuenta. Revisa los datos e inténtalo de nuevo."
                });
            }
            return Page();
        }

        // Identity comprueba los requisitos de acceso antes de abrir una sesión.
        if (!await signInManager.CanSignInAsync(usuario))
        {
            return LocalRedirect(Url.Page("./Login")!);
        }

        await signInManager.SignInAsync(usuario, isPersistent: false);
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Content("~/"));
    }

    public sealed class DatosRegistro
    {
        [Required(ErrorMessage = "Ingresa tu correo electrónico.")]
        [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
        [StringLength(256, ErrorMessage = "El correo admite hasta 256 caracteres.")]
        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; } = "";

        [Required(ErrorMessage = "Ingresa una contraseña.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Contrasena { get; set; } = "";

        [Required(ErrorMessage = "Confirma tu contraseña.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden.")]
        [Display(Name = "Confirmar contraseña")]
        public string ConfirmarContrasena { get; set; } = "";
    }
}
