namespace SkillPledge.Models;

// Stored as text. The project owner accepts or declines a pledge.
// Pledges made before this feature existed get Accepted (database default).
public enum PledgeStatus
{
    Pending,
    Accepted,
    Declined
}
