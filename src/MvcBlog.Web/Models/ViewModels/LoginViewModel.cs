using System.ComponentModel.DataAnnotations;

namespace MvcBlog.Web.Models.ViewModels;

public class LoginViewModel
{
    [Required]
    [StringLength(256)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Where to go after signing in. Only local URLs are followed.</summary>
    public string? ReturnUrl { get; set; }
}
