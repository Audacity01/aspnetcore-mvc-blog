using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MvcBlog.Web.Models.ViewModels;

/// <summary>The add and edit form for a post. <see cref="Id"/> is null when adding.</summary>
public class BlogPostForm
{
    public Guid? Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Heading { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    [Display(Name = "Page title")]
    public string PageTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "The post needs some content.")]
    public string Content { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    [Display(Name = "Short description")]
    public string ShortDescription { get; set; } = string.Empty;

    [StringLength(500)]
    [RegularExpression(
        @"^(/media/[0-9a-f]{32}\.(jpg|png|gif|webp)|https://\S+)$",
        ErrorMessage = "Upload an image, or use an https:// URL.")]
    [Display(Name = "Featured image URL")]
    public string? FeaturedImageUrl { get; set; }

    [Required]
    [StringLength(200)]
    [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "Use lowercase letters, digits and single dashes, e.g. my-first-post.")]
    [Display(Name = "URL handle")]
    public string UrlHandle { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Published date")]
    public DateTime PublishedDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [StringLength(100)]
    public string Author { get; set; } = string.Empty;

    [Display(Name = "Visible to readers")]
    public bool Visible { get; set; } = true;

    [Display(Name = "Tags")]
    public List<Guid> SelectedTagIds { get; set; } = [];

    [ValidateNever]
    public IEnumerable<SelectListItem> AvailableTags { get; set; } = [];
}
