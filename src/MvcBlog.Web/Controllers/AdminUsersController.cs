using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.Models.ViewModels;
using MvcBlog.Web.Repositories;

namespace MvcBlog.Web.Controllers;

/// <summary>User management. SuperAdmin only: an Admin can write posts but cannot create or delete accounts.</summary>
[Authorize(Policy = Policies.ManageUsers)]
public class AdminUsersController(IUserRepository users, UserManager<IdentityUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        View(await BuildModelAsync(new CreateUserForm(), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([Bind(Prefix = nameof(UsersViewModel.NewUser))] CreateUserForm form, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var user = new IdentityUser { UserName = form.Username, Email = form.Email };
            var result = await userManager.CreateAsync(user, form.Password);
            if (result.Succeeded)
            {
                string[] roles = form.GrantAdmin ? [RoleNames.User, RoleNames.Admin] : [RoleNames.User];
                result = await userManager.AddToRolesAsync(user, roles);
            }

            if (result.Succeeded)
            {
                this.SetNotice($"User \"{form.Username}\" created.");
                return RedirectToAction(nameof(List));
            }

            ModelState.AddErrors(result);
        }

        return View(nameof(List), await BuildModelAsync(form, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (user.Id == userManager.GetUserId(User) || await userManager.IsInRoleAsync(user, RoleNames.SuperAdmin))
        {
            this.SetNotice("SuperAdmin accounts, including your own, cannot be deleted here.");
            return RedirectToAction(nameof(List));
        }

        var result = await userManager.DeleteAsync(user);
        this.SetNotice(result.Succeeded ? $"User \"{user.UserName}\" deleted." : "The user could not be deleted.");
        return RedirectToAction(nameof(List));
    }

    private async Task<UsersViewModel> BuildModelAsync(CreateUserForm form, CancellationToken cancellationToken) => new()
    {
        Users = await users.GetAllWithRolesAsync(cancellationToken),
        CurrentUserId = userManager.GetUserId(User),
        NewUser = form,
    };
}
