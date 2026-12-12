using MvcBlog.Web.Services;

namespace MvcBlog.Web.Tests;

public class TagRulesTests
{
    [Theory]
    [InlineData("dotnet", "dotnet")]
    [InlineData("dotnet", "DotNet")]
    [InlineData(" azure", "azure ")]
    public void Display_name_equal_to_the_name_is_rejected(string name, string displayName)
    {
        TagRules.Validate(name, displayName).ShouldBe(TagRules.SameNameError);
    }

    [Theory]
    [InlineData("dotnet", ".NET")]
    [InlineData("azure", "Microsoft Azure")]
    public void Different_display_name_is_accepted(string name, string displayName)
    {
        TagRules.Validate(name, displayName).ShouldBeNull();
    }

    [Theory]
    [InlineData(null, "x")]
    [InlineData("x", null)]
    [InlineData("", "")]
    public void Missing_values_are_left_to_the_required_attribute(string? name, string? displayName)
    {
        TagRules.Validate(name, displayName).ShouldBeNull();
    }
}
