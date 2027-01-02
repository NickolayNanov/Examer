using OnlineExamer.Application.Exams.Models;

namespace OnlineExamer.Application.Exams;

public interface IExamCatalogService
{
    /// <summary>The exams of a subject that have questions, newest first.</summary>
    Task<IReadOnlyList<ExamSummary>> ListBySubjectAsync(string subjectSlug, CancellationToken cancellationToken = default);

    /// <summary>All exams that have questions.</summary>
    Task<IReadOnlyList<ExamSummary>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>The public description of an exam. Null when there is no such exam.</summary>
    Task<ExamPreview?> FindPreviewAsync(string subjectSlug, string examSlug, CancellationToken cancellationToken = default);
}
