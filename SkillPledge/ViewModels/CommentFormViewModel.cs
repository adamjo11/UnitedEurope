using System.ComponentModel.DataAnnotations;

namespace SkillPledge.ViewModels;

// Data of the comment form under a project
public class CommentFormViewModel
{
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Write a comment first.")]
    [MaxLength(1000)]
    public string Text { get; set; } = string.Empty;
}
