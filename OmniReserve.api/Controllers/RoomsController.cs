using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OmniReserve.Application.Rooms.Commands.CreateRoom;
using OmniReserve.Application.Rooms.Queries.GetRoomById;

namespace OmniReserve.Api.Controllers;

/// <summary>
/// Administra las operaciones relacionadas con las habitaciones del hotel.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("GlobalLimit")]
public class RoomsController : ControllerBase
{
    private readonly ISender _sender;

    public RoomsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Obtiene el catálogo de habitaciones del hotel.
    /// </summary>
    /// <returns>Lista de habitaciones registradas.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetRooms()
    {
        return Ok(Array.Empty<object>());
    }

    /// <summary>
    /// Crea una nueva habitación en el sistema.
    /// </summary>
    /// <param name="command">Datos de la habitación a registrar.</param>
    /// <returns>Identificador de la habitación creada.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomCommand command)
    {
        var roomId = await _sender.Send(command);
        return CreatedAtAction(nameof(GetRoom), new { id = roomId }, roomId);
    }

    /// <summary>
    /// Obtiene el detalle de una habitación por su identificador.
    /// </summary>
    /// <param name="id">Identificador único (GUID) de la habitación.</param>
    /// <returns>Información de la habitación solicitada.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetRoom(Guid id)
    {
        var query = new GetRoomByIdQuery(id);
        var result = await _sender.Send(query);

        if (result is null)
            return NotFound();

        return Ok(result);
    }
}