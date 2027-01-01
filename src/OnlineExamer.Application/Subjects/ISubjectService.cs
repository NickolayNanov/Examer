using OnlineExamer.Application.Common;
using OnlineExamer.Application.Subjects.Models;

namespace OnlineExamer.Application.Subjects;

public interface ISubjectService
{
    /// <summary>All subjects by name. The count leaves out exams that have no questions.</summary>
    Task<IReadOnlyList<SubjectSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<SubjectSummary?> FindAsync(string slug, CancellationToken cancellationToken = default);

    Task<Result> CreateAsync(string name, CancellationToken cancellationToken = default);
}
