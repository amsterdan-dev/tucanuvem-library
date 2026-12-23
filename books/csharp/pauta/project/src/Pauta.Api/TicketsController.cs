using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("chamados")]
public sealed class TicketsController(Actions service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<Page>(200)]
    [ProducesResponseType(400)]
    public Task<IResult> List([FromQuery] int? after, [FromQuery] int? limit, [FromQuery] string? priority, CancellationToken ct) =>
        service.List(after, limit, priority, Request.Query, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<Ticket>(200)]
    [ProducesResponseType(304), ProducesResponseType(400)]
    [ProducesResponseType(404), ProducesResponseType(412)]
    public Task<IResult> Get(int id) => service.Get(id, HttpContext);

    [TraceAction]
    [HttpPost]
    [ProducesResponseType<Ticket>(201)]
    [ProducesResponseType(400), ProducesResponseType(409)]
    [ProducesResponseType(415), ProducesResponseType(422)]
    public Task<IResult> Create([FromBody] Edit edit) => service.Create(edit, HttpContext);

    [HttpPut("{id:int}")]
    [ProducesResponseType(204), ProducesResponseType(400)]
    [ProducesResponseType(404), ProducesResponseType(409), ProducesResponseType(412)]
    [ProducesResponseType(415), ProducesResponseType(422), ProducesResponseType(428)]
    public Task<IResult> Replace(int id, [FromBody] Edit edit) => service.Replace(id, edit, HttpContext);

    [HttpPost("{id:int}/encerramento")]
    [Authorize(Policy = "encerrar")]
    [ProducesResponseType(204), ProducesResponseType(401)]
    [ProducesResponseType(403), ProducesResponseType(404)]
    public Task<IResult> Close(int id, CancellationToken ct) => service.Close(id, ct);
}
