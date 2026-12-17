using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

int items = 7;
int desks = 2;
Console.WriteLine($"{items / desks} por balcão, sobra {items % desks}");
Console.WriteLine($"Média: {(double)items / desks}");
Console.WriteLine($"Conversão depois da divisão: {(double)(items / desks)}");

float smallMeasurement = 0.1f;
double measurement = 0.1 + 0.2;
decimal totalFee = 0.1m + 0.2m;

Console.WriteLine($"float: {smallMeasurement:G9}");
Console.WriteLine($"double: {measurement:G17}");
Console.WriteLine($"decimal: {totalFee}");
Console.WriteLine($"Multa arredondada: {Math.Round(1.245m, 2, MidpointRounding.ToEven):0.00}");
