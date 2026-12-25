// The rows the grouping, joining and sorting chains read. Built without a query, so no chain of a scenario is added.
sealed class LaterUser(int id)
{
    public int Id { get; } = id;
}

sealed class LaterOrder(int id, int user, int total)
{
    public int Id { get; } = id;

    public int User { get; } = user;

    public int Total { get; } = total;
}

static class LaterData
{
    public static List<LaterUser> Users(int count)
    {
        var users = new List<LaterUser>(count);
        for (var id = 0; id < count; id++) users.Add(new LaterUser(id));
        return users;
    }

    public static List<LaterOrder> Orders(int count)
    {
        var orders = new List<LaterOrder>(count);
        for (var id = 0; id < count; id++) orders.Add(new LaterOrder(id, 1 + (id * 3 % 7), id * 13 % 97));
        return orders;
    }
}
