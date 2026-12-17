var shelf = new Shelf();
shelf.Label = "  infantil  ";

Shelf? missing = null;
missing?.Label = MakeLabel();

Console.WriteLine(shelf.Label.Printable);

static string MakeLabel()
{
    Console.WriteLine("O lado direito foi avaliado.");
    return "  juvenil  ";
}

sealed class Shelf
{
    public string Label
    {
        get;
        set => field = value.Trim();
    } = "";
}

static class ShelfText
{
    extension(string value)
    {
        public string Printable => $"[{value}]";
    }
}
