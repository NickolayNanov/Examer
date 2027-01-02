using System.ComponentModel.DataAnnotations;

namespace OnlineExamer.Web.Features.Account.Models;

public class NewPasswordModel
{
    [Required(ErrorMessage = "Въведете нова парола.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е от 8 до 100 символа.")]
    public string? NewPassword { get; set; }

    [Required(ErrorMessage = "Потвърдете паролата.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Паролите не съвпадат.")]
    public string? ConfirmPassword { get; set; }
}
