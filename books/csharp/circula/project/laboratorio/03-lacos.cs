string[] queue = ["LEITOR-42", "LEITOR-99"];

foreach (string reader in queue)
{
    Console.WriteLine($"Na fila: {reader}");
}

for (int i = 0; i < queue.Length; i++)
{
    Console.WriteLine($"Posição {i + 1}: {queue[i]}");
}

int available = 2;
while (available > 0)
{
    available--;
    Console.WriteLine($"Restam {available}");
}
