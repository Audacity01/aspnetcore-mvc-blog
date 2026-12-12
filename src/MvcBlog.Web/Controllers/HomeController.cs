using Microsoft.AspNetCore.Mvc;
using MvcBlog.Web.Models.ViewModels;
using MvcBlog.Web.Repositories;

namespace MvcBlog.Web.Controllers;

public class HomeController(IBlogPostRepository posts) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(new HomeViewModel { Posts = await posts.GetAllAsync(includeHidden: false, cancellationToken) });

    public IActionResult Privacy() => View();
}
