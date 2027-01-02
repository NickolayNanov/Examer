using System.ComponentModel.DataAnnotations;

namespace OnlineExamer.Web.Features.Account.Models;

public sealed class ChangePasswordModel : NewPasswordModel
{
    [Required(ErrorMessage = "Въведете текущата си парола.")]
    public string? CurrentPassword { get; set; }
}
