using System.ComponentModel.DataAnnotations;

namespace SkillPledge.Models;

// A skill a project can need and a student can offer (name is unique)
public class Skill
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Name { get; set; } = string.Empty;

    public List<Project> Projects { get; set; } = [];
}
