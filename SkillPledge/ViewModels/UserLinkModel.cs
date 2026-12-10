namespace SkillPledge.ViewModels;

// Model of the _UserLink partial: a user id and the name to show when there is no profile
public record UserLinkModel(string? UserId, string? FallbackName);
