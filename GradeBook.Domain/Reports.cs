using System;
using System.Collections.Generic;
using System.Text;

namespace GradeBook.Domain
{
    public record AverageLine(string Student, string Subject, double Average, int Count);

    public static class ReportBuilder
    {
        public static List<AverageLine> AvarageBySubject(IEnumerable<Grade> grades) => 
            grades.GroupBy(g => (Student: g.Student?.FullName ?? "?", Subject: g.Subject?.Name ?? "?"))
            .Select(x => new AverageLine(
                x.Key.Student, x.Key.Subject, 
                Math.Round(x.Average(g => g.Value), 2), x.Count())
                )
            .OrderBy(a => a.Student).ThenBy(a => a.Subject)
            .ToList();
    }
}
