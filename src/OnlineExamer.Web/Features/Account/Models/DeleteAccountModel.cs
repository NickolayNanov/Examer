using System.ComponentModel.DataAnnotations;

namespace OnlineExamer.Web.Features.Account.Models;

public sealed class DeleteAccountModel
{
    [Required(ErrorMessage = "Въведете паролата си.")]
    public string? Password { get; set; }
}
