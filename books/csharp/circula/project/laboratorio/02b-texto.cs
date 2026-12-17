using System.Globalization;
using System.Text;

string original = "  Café 📚  ";
string title = original.Trim();
char firstUnit = title[0];

Console.WriteLine($"Original: [{original}]");
Console.WriteLine($"Título: [{title}], primeira unidade: {firstUnit}");
Console.WriteLine($"Título: {title.Length} unidades UTF-16");
Console.WriteLine($"Título: {Encoding.UTF8.GetByteCount(title)} bytes em UTF-8");

string composed = "é";
string decomposed = "e\u0301";
Console.WriteLine($"Comprimentos: {composed.Length} e {decomposed.Length}");
Console.WriteLine($"Iguais em comparação ordinal: {composed == decomposed}");
Console.WriteLine($"Iguais após normalização: {composed.Normalize() == decomposed.Normalize()}");
Console.WriteLine($"Elementos de texto em e + acento: {new StringInfo(decomposed).LengthInTextElements}");
