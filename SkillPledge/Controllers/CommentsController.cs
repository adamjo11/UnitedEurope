using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillPledge.Data;
using SkillPledge.Models;
using SkillPledge.ViewModels;

namespace SkillPledge.Controllers;

// Questions and comments under a project
[Authorize]
public class CommentsController(ApplicationDbContext context, UserManager<IdentityUser> userManager) : Controller
{
    // POST: /Comments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CommentFormViewModel model)
    {
        var projectExists = await context.Projects.AnyAsync(p => p.Id == model.ProjectId);
        if (!projectExists)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            TempData["Warning"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                                  ?? "Your comment could not be saved.";
            return RedirectToDetails(model.ProjectId);
        }

        context.Comments.Add(new Comment
        {
            ProjectId = model.ProjectId,
            UserId = userManager.GetUserId(User)!,
            Text = model.Text.Trim()
        });
        await context.SaveChangesAsync();

        TempData["Success"] = "Your comment was posted.";
        return RedirectToDetails(model.ProjectId);
    }

    // POST: /Comments/Delete/5 – the author or the project owner
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var comment = await context.Comments
            .Include(c => c.Project)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comment is null)
        {
            return NotFound();
        }

        var userId = userManager.GetUserId(User);
        if (comment.UserId != userId && comment.Project?.OwnerId != userId)
        {
            return Forbid();
        }

        context.Comments.Remove(comment);
        await context.SaveChangesAsync();

        TempData["Success"] = "The comment was deleted.";
        return RedirectToDetails(comment.ProjectId);
    }

    private RedirectToActionResult RedirectToDetails(int projectId) =>
        RedirectToAction("Details", "Projects", new { id = projectId }, "comments");
}
