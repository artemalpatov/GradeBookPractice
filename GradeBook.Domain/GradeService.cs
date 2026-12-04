using System;
using System.Collections.Generic;
using System.Text;

namespace GradeBook.Domain
{
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message) : base(message) { }
    }

    public class GradeService
    {
        public const int LowGradeThreshold = 4;

        private readonly IGradeRepository _grades;
        private readonly IUserRepository _users;
        private readonly ITeachingAssignmentRepository _assignments;

        public event EventHandler<Grade>? LowGradeAdded;

        public GradeService(IGradeRepository grades, IUserRepository users, ITeachingAssignmentRepository assignments)
        {
            _grades = grades;
            _users = users;
            _assignments = assignments;
        }

        public async Task<IReadOnlyList<Grade>> GetVisibleAsync(User actor, string? studentName, Guid? subjectId)
        {
            IEnumerable<Grade> grades = await _grades.GetAllAsync();

            if (actor.Role == Role.Student) grades = grades.Where(g => g.StudentId == actor.Id);
            if (actor.Role == Role.Teacher) grades = grades.Where(g => g.TeacherId == actor.Id);

            var name = studentName?.Trim();
            if (!string.IsNullOrEmpty(name))
                grades = grades.Where(g => g.Student != null && g.Student.FullName.Contains(name, StringComparison.OrdinalIgnoreCase));

            if (subjectId is Guid id)
                grades = grades.Where(g => g.SubjectId == id);

            return grades.ToList();
        }

        public bool CanModify(User actor, Grade grade) =>
            actor.CanEditGrades && (actor.Role == Role.Admin || grade.TeacherId == actor.Id);

        public async Task AddAsync(User actor, Grade grade)
        {
            if (!actor.CanEditGrades)
                throw new BusinessRuleException("You do not have permission to add grades.");

            if (actor.Role == Role.Teacher && !await MayGradeAsync(actor.Id, grade.StudentId, grade.SubjectId))
            {
                throw new BusinessRuleException("You are not assigned to teach this student in this subject.");
            }

            grade.TeacherId = actor.Id;
            await _grades.AddAsync(grade);

            if (grade.Value < LowGradeThreshold)
                LowGradeAdded?.Invoke(this, grade);
        }

        public async Task UpdateAsync(User actor, Grade existing, Grade updated)
        {
            EnsureCanModify(actor, existing, "change");
            await _grades.UpdateAsync(updated);

            if (updated.Value < LowGradeThreshold && updated.Value != existing.Value)
                LowGradeAdded?.Invoke(this, updated);
        }

        public async Task DeleteAsync(User actor, Grade grade)
        {
            EnsureCanModify(actor, grade, "delete");
            await _grades.DeleteAsync(grade);
        }

        private void EnsureCanModify(User actor, Grade grade, string verb)
        {
            if (!CanModify(actor, grade))
                throw new BusinessRuleException($"You do not have permission to {verb} this grade.");
        }

        private async Task<bool> MayGradeAsync(Guid teacherId, Guid studentId, Guid subjectId)
        {
            var student = (await _users.GetStudentsAsync()).FirstOrDefault(s => s.Id == studentId);
            if (student?.ClassId is not Guid classId) return false;
            return await _assignments.ExistsAsync(teacherId, subjectId, classId);
        }




    }
}
