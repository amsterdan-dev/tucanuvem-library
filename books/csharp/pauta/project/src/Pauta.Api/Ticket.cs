using System.Text.Json.Serialization;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record Edit(string? Title, string? Priority);
record Ticket(int Id, string Title, string Priority, bool Closed = false)
{
    public string Summary => $"#{Id} · {Title}";
}
