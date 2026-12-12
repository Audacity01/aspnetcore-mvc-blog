using System.ComponentModel.DataAnnotations;
using MvcBlog.Web.Repositories;

namespace MvcBlog.Web.Models.ViewModels;

public class UsersViewModel
{
    public IReadOnlyList<UserSummary> Users { get; init; } = [];

    public string? CurrentUserId { get; init; }

    public CreateUserForm NewUser { get; init; } = new();
}

public class CreateUserForm
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "Use letters, digits, dots, dashes or underscores.")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Also make this user an Admin")]
    public bool GrantAdmin { get; set; }
}
