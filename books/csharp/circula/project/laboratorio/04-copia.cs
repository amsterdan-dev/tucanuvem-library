var counter = new MutableCounter { Value = 1 };
var alias = counter;
alias.Value = 2;
Console.WriteLine($"Classe compartilhada: {counter.Value}");
Console.WriteLine($"É a mesma instância: {ReferenceEquals(counter, alias)}");

var shelf = new ShelfNumber(3);
var anotherShelf = shelf;
anotherShelf = new ShelfNumber(4);
Console.WriteLine($"Struct original: {shelf.Value}, cópia reatribuída: {anotherShelf.Value}");

var first = new TitleLabel("O mapa da lua");
var second = new TitleLabel("O mapa da lua");
Console.WriteLine($"Records iguais por valor: {first == second}");
Console.WriteLine($"É a mesma instância: {ReferenceEquals(first, second)}");

sealed class MutableCounter
{
    public int Value { get; set; }
}

readonly struct ShelfNumber(int value)
{
    public int Value { get; } = value;
}

sealed record TitleLabel(string Title);
