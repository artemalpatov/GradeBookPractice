namespace GradeBook.Domain;

public class TeachingService
{
    private readonly ITeachingAssignmentRepository _assignments;
    public TeachingService(ITeachingAssignmentRepository assignments) => _assignments = assignments;

    /// <summary>Gets all visible teaching assignments for the specified user.</summary>
    public async Task<IReadOnlyList<TeachingAssignment>> GetVisibleAsync(User actor) =>
        (await _assignments.GetAllAsync()).Where(actor.CanSeeAssignment).ToList();

    public async Task AssignAsync(User actor, TeachingAssignment assignment)
    {
        RequireAdmin(actor);
        if (await _assignments.ExistsAsync(assignment.TeacherId, assignment.SubjectId, assignment.ClassId))
            throw new BusinessRuleException("This assignment already exists.");
        await _assignments.AddAsync(assignment);
    }

    public async Task RemoveAsync(User actor, TeachingAssignment assignment)
    {
        RequireAdmin(actor);
        await _assignments.DeleteAsync(assignment);
    }

    private static void RequireAdmin(User actor)
    {
        if (!actor.CanManageUsers)
            throw new BusinessRuleException("Only an administrator can manage teaching assignments.");
    }
}