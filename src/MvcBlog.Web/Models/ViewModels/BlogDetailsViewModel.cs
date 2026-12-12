using System.ComponentModel.DataAnnotations;
using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Models.ViewModels;

public class BlogDetailsViewModel
{
    public required BlogPost Post { get; init; }

    public int TotalLikes { get; init; }

    public bool Liked { get; init; }

    public IReadOnlyList<CommentViewModel> Comments { get; init; } = [];

    public CommentForm NewComment { get; init; } = new();
}

public sealed record CommentViewModel(string Description, DateTime DateAdded, string Username);

public class CommentForm
{
    [Required(ErrorMessage = "Write a comment first.")]
    [StringLength(1000)]
    [Display(Name = "Comment")]
    public string Description { get; set; } = string.Empty;
}
