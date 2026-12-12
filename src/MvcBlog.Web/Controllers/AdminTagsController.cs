using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.Models.Domain;
using MvcBlog.Web.Models.ViewModels;
using MvcBlog.Web.Repositories;
using MvcBlog.Web.Services;

namespace MvcBlog.Web.Controllers;

[Authorize(Policy = Policies.ManageContent)]
public class AdminTagsController(ITagRepository tags) : Controller
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) => View(await tags.GetAllAsync(cancellationToken));

    [HttpGet]
    public IActionResult Add() => View(new TagForm());

    [HttpPost]
    public async Task<IActionResult> Add(TagForm form, CancellationToken cancellationToken)
    {
        form.Id = null;
        await ApplyTagRulesAsync(form, cancellationToken);
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        await tags.AddAsync(new Tag { Name = form.Name.Trim(), DisplayName = form.DisplayName.Trim() }, cancellationToken);
        this.SetNotice($"Tag \"{form.Name}\" added.");
        return RedirectToAction(nameof(List));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var tag = await tags.GetAsync(id, cancellationToken);
        return tag is null
            ? NotFound()
            : View(new TagForm { Id = tag.Id, Name = tag.Name, DisplayName = tag.DisplayName });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, TagForm form, CancellationToken cancellationToken)
    {
        form.Id = id;
        await ApplyTagRulesAsync(form, cancellationToken);
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var updated = await tags.UpdateAsync(new Tag { Id = id, Name = form.Name.Trim(), DisplayName = form.DisplayName.Trim() }, cancellationToken);
        if (!updated)
        {
            return NotFound();
        }

        this.SetNotice($"Tag \"{form.Name}\" updated.");
        return RedirectToAction(nameof(List));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await tags.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        this.SetNotice("Tag deleted.");
        return RedirectToAction(nameof(List));
    }

    private async Task ApplyTagRulesAsync(TagForm form, CancellationToken cancellationToken)
    {
        if (TagRules.Validate(form.Name, form.DisplayName) is { } error)
        {
            ModelState.AddModelError(nameof(TagForm.DisplayName), error);
        }

        if (ModelState.IsValid && await tags.NameExistsAsync(form.Name.Trim(), form.Id, cancellationToken))
        {
            ModelState.AddModelError(nameof(TagForm.Name), "Another tag already uses this name.");
        }
    }
}
