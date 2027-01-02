using OnlineExamer.Application.Common;
using OnlineExamer.Application.Exams.Models;

namespace OnlineExamer.Application.Exams;

public interface IExamAdminService
{
    Task<IReadOnlyList<ExamSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<Result> CreateAsync(ExamDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Deletes the exam with its questions and every student's attempts at it.</summary>
    Task<Result> DeleteAsync(int examId, CancellationToken cancellationToken = default);

    Task<ImportResult> ImportAsync(Stream workbook, string fileName, bool replaceExisting, CancellationToken cancellationToken = default);
}
