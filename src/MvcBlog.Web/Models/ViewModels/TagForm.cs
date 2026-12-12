using System.ComponentModel.DataAnnotations;

namespace MvcBlog.Web.Models.ViewModels;

/// <summary>The add and edit form for a tag. <see cref="Id"/> is null when adding.</summary>
public class TagForm
{
    public Guid? Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;
}
