using System.ComponentModel.DataAnnotations;

namespace SkillPledge.Models;

// Stored as text. Other = 0 is also the database default for projects created before categories existed.
public enum ProjectCategory
{
    Other,
    Tech,
    Business,
    Creative,
    Social,
    Event,
    Education
}

// How a category looks: an emoji and a CSS class for the project cover
public static class ProjectCategoryStyle
{
    public static string Emoji(this ProjectCategory category) => category switch
    {
        ProjectCategory.Tech => "💻",
        ProjectCategory.Business => "📈",
        ProjectCategory.Creative => "🎨",
        ProjectCategory.Social => "🤝",
        ProjectCategory.Event => "🎉",
        ProjectCategory.Education => "🎓",
        _ => "✨"
    };

    public static string CssClass(this ProjectCategory category) => "sp-cat-" + category.ToString().ToLowerInvariant();

    public static string DisplayName(this ProjectCategory category) =>
        category == ProjectCategory.Other ? "Other" : category.ToString();
}
