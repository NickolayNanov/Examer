using OnlineExamer.Web.Features.Exams;

namespace OnlineExamer.UnitTests;

public class ExamRoomTests
{
    private readonly ManualClock clock = new();

    [Fact]
    public void A_full_room_takes_the_next_student_when_someone_leaves()
    {
        var room = new ExamRoom(1, clock);
        Assert.True(room.TryReserve("first"));
        room.Enter("first");
        Assert.False(room.TryReserve("second"));

        room.Leave();
        Assert.True(room.TryReserve("second"));
    }

    [Fact]
    public void Reservations_count_until_they_expire()
    {
        var room = new ExamRoom(1, clock);
        Assert.True(room.TryReserve("first"));
        Assert.True(room.TryReserve("first"));
        Assert.False(room.TryReserve("second"));

        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(room.TryReserve("second"));
    }

    [Fact]
    public void Students_who_come_back_have_a_few_more_seats()
    {
        var room = new ExamRoom(10, clock);
        for (var i = 0; i < 10; i++)
        {
            room.Enter($"student {i}");
        }

        Assert.False(room.TryReserve("new"));
        Assert.True(room.TryReserve("returning", isReturning: true));
        Assert.False(room.TryReserve("another returning", isReturning: true));
    }

    [Fact]
    public void Many_students_at_once_get_exactly_the_seats_there_are()
    {
        var room = new ExamRoom(100, clock);
        var admitted = 0;
        Parallel.For(0, 1000, i =>
        {
            if (room.TryReserve($"student {i}"))
            {
                room.Enter($"student {i}");
                Interlocked.Increment(ref admitted);
            }
        });

        Assert.Equal(100, admitted);
    }
}
