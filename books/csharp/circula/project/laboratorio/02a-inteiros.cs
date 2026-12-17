short firstShelf = 200;
int shelfAsInt = firstShelf;
long totalAcrossBranches = 3_000_000_000L;

int shelfNumber = 260;
byte wrapped = unchecked((byte)shelfNumber);

byte first = 200;
byte second = 100;
var total = first + second;

Console.WriteLine($"int: {int.MinValue} a {int.MaxValue}");
Console.WriteLine($"nint: {IntPtr.Size * 8} bits");
Console.WriteLine($"Prateleira {shelfAsInt}, rede {totalAcrossBranches}");
Console.WriteLine($"{shelfNumber} em byte sem checagem: {wrapped}");
Console.WriteLine($"{first} + {second}: {total} ({total.GetType().Name})");

try
{
    Console.WriteLine(checked((byte)shelfNumber));
}
catch (OverflowException)
{
    Console.WriteLine($"{shelfNumber} não cabe em byte.");
}

int maximum = int.MaxValue;
Console.WriteLine($"Próximo valor sem checagem: {unchecked(maximum + 1)}");

try
{
    Console.WriteLine(checked(maximum + 1));
}
catch (OverflowException)
{
    Console.WriteLine("O total ultrapassou int.MaxValue.");
}
