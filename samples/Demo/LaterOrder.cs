// An order of the grouping, joining and sorting chains.
sealed class LaterOrder(int id, int user, int total)
{
    public int Id { get; } = id;

    public int User { get; } = user;

    public int Total { get; } = total;
}
