record Page(Ticket[] Items, int? Next)
{
    public static Page From(Ticket[] rows, int limit)
    {
        var items = rows.Take(limit).ToArray();
        return new(items, rows.Length > limit ? items[^1].Id : null);
    }
}
