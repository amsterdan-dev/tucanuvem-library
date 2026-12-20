using Microsoft.Extensions.Options;

sealed class Limits
{
    public int MaxTitle { get; set; } = 80;
}

sealed class Rules(IOptions<Limits> options)
{
    public IResult? Check(Edit edit)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(edit.Title) || edit.Title.Length > options.Value.MaxTitle)
            errors["title"] = [$"Informe um título com até {options.Value.MaxTitle} unidades UTF-16."];
        else if (edit.Title.Contains('\0'))
            errors["title"] = ["Retire o caractere nulo do título."];
        if (edit.Priority is not ("normal" or "urgente"))
            errors["priority"] = ["Escolha normal ou urgente."];
        return errors.Count == 0 ? null : Results.Problem(
            title: "Revise os campos.", statusCode: 422,
            extensions: new Dictionary<string, object?> { ["errors"] = errors });
    }
}
