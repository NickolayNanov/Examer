using System.ComponentModel.DataAnnotations;

namespace OnlineExamer.Web.Features.Admin.Models;

public sealed class SubjectFormModel
{
    [Required(ErrorMessage = "Въведете име на предмета.")]
    public string? Name { get; set; }
}
