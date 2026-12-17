int count = 2;
object boxed = count;
object anotherBox = count;
count++;

Console.WriteLine($"Variável: {count}, valor guardado: {(int)boxed}");
Console.WriteLine($"Mesmo objeto: {ReferenceEquals(boxed, anotherBox)}");
Console.WriteLine($"Mesmo valor: {boxed.Equals(anotherBox)}");
