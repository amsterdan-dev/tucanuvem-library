int balance = 2;

DecrementCopy(balance);
Console.WriteLine($"Após cópia: {balance}");

DecrementReference(ref balance);
Console.WriteLine($"Após ref: {balance}");

bool parsed = int.TryParse("12", out int read);
Console.WriteLine($"Após out: {parsed}, {read}");

static void DecrementCopy(int number)
{
    number--;
}

static void DecrementReference(ref int number)
{
    number--;
}
