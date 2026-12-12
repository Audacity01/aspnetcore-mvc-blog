using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Models.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<BlogPost> Posts { get; init; } = [];
}
