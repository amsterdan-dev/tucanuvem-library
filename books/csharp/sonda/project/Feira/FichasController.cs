using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("fichas")]
public class FichasController : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult Consultar(int id)
    {
        Response.Headers.Vary = "Accept";
        if (id != 42)
            return Problem(statusCode: 404, title: "Ficha ausente",
                type: "https://feira.test/problemas/ficha-ausente");
        return Ok(new { id, titulo = "A terceira margem" });
    }

    [HttpPost("conferir")]
    [Consumes("application/json")]
    public IActionResult Conferir(Consulta entrada) => Consultar(entrada.Id);

    public record Consulta(int Id);
}
