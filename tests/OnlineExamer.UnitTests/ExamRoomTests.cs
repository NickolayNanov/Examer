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
        Assert.True(room.TryEnter("first"));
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
            Assert.True(room.TryReserve($"student {i}"));
            Assert.True(room.TryEnter($"student {i}"));
        }

        Assert.False(room.TryReserve("new"));
        Assert.True(room.TryReserve("returning", isReturning: true));
        Assert.False(room.TryReserve("another returning", isReturning: true));
    }

    [Fact]
    public void Two_tabs_of_one_student_share_one_reservation()
    {
        var room = new ExamRoom(1, clock);
        Assert.True(room.TryReserve("student"));
        Assert.True(room.TryReserve("student"));

        Assert.True(room.TryEnter("student"));
        Assert.False(room.TryEnter("student"));

        room.Leave();
        Assert.True(room.TryEnter("student"));
    }

    [Fact]
    public void A_late_browser_does_not_get_a_seat_that_someone_else_took()
    {
        var room = new ExamRoom(1, clock);
        Assert.True(room.TryReserve("late"));
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(room.TryReserve("next"));

        Assert.False(room.TryEnter("late"));
        Assert.True(room.TryEnter("next"));
        Assert.False(room.TryEnter("late"));
    }

    [Fact]
    public void A_late_browser_gets_in_when_there_is_still_a_seat()
    {
        var room = new ExamRoom(1, clock);
        Assert.True(room.TryReserve("late"));
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.True(room.TryEnter("late"));
    }

    [Fact]
    public void Many_students_at_once_get_exactly_the_seats_there_are()
    {
        var room = new ExamRoom(100, clock);
        var admitted = 0;
        Parallel.For(0, 1000, i =>
        {
            if (room.TryReserve($"student {i}") && room.TryEnter($"student {i}"))
            {
                Interlocked.Increment(ref admitted);
            }
        });

        Assert.Equal(100, admitted);
    }
}
