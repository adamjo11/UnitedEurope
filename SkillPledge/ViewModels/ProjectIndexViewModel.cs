using SkillPledge.Models;

namespace SkillPledge.ViewModels;

// Projects list with the search text, category and skill filter and sort
public class ProjectIndexViewModel
{
    public List<Project> Projects { get; set; } = [];
    public string? Search { get; set; }
    public int? SkillId { get; set; }
    public ProjectCategory? Category { get; set; }
    public string Sort { get; set; } = "newest";
    public List<Skill> Skills { get; set; } = [];
}
