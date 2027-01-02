namespace OnlineExamer.Web.Features.Exams;

/// <summary>
/// Counts the exams that are open on live connections. Each one stays in the memory of the server, so without a limit too
/// many of them would stop the site for everyone.
/// </summary>
public sealed class ExamRoom(int seats, TimeProvider timeProvider)
{
    private const double MegabytesPerExam = 1.25;

    /// <summary>How long a seat waits for the browser to connect.</summary>
    private static readonly TimeSpan ReservationTime = TimeSpan.FromMinutes(1);

    private readonly Lock padlock = new();
    private readonly Dictionary<string, DateTimeOffset> reservations = [];
    private int openExams;

    /// <summary>The few extra seats let students come back to an exam that they started, such as after a reload.</summary>
    private int SeatsForReturning => seats + (seats / 10);

    /// <summary>The number of exams that fit in the memory that the app may use.</summary>
    public static int SeatsInMemory() =>
        (int)(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (MegabytesPerExam * 1024 * 1024));

    /// <summary>Keeps a seat until the student's browser connects. False when the room is full.</summary>
    public bool TryReserve(string userId, bool isReturning = false)
    {
        lock (padlock)
        {
            var now = timeProvider.GetUtcNow();
            foreach (var (otherId, expiresAt) in reservations)
            {
                if (expiresAt <= now)
                {
                    reservations.Remove(otherId);
                }
            }

            // A student who loads the page again keeps the same reservation.
            reservations.Remove(userId);
            if (openExams + reservations.Count >= (isReturning ? SeatsForReturning : seats))
            {
                return false;
            }

            reservations[userId] = now + ReservationTime;
            return true;
        }
    }

    /// <summary>The browser connected, so the reservation becomes an open exam.</summary>
    public void Enter(string userId)
    {
        lock (padlock)
        {
            reservations.Remove(userId);
            openExams++;
        }
    }

    public void Leave()
    {
        lock (padlock)
        {
            openExams--;
        }
    }
}
