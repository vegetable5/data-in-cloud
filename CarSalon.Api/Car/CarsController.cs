using System.ComponentModel.DataAnnotations;
using AutoMapper;
using CarSalon.Api.Car.Contract;
using CarSalon.Model.Car;
using Microsoft.AspNetCore.Mvc;

namespace CarSalon.Api.Car;

[ApiController]
[Route("api/v1/cars")]
public class CarsController : ControllerBase
{
    private readonly ICarOrchestrator _orchestrator;
    private readonly IMapper _mapper;

    public CarsController(ICarOrchestrator orchestrator, IMapper mapper)
    {
        _orchestrator = orchestrator;
        _mapper = mapper;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(GetCarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var car = await _orchestrator.GetByIdAsync(id, cancellationToken);
        return Ok(_mapper.Map<GetCarResponse>(car));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<GetCarResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var cars = await _orchestrator.GetAllAsync(cancellationToken);
        return Ok(_mapper.Map<IEnumerable<GetCarResponse>>(cars));
    }

    [HttpPost]
    [ProducesResponseType(typeof(GetCarResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCarRequest request, CancellationToken cancellationToken)
    {
        var dto = _mapper.Map<CarDto>(request);
        var created = await _orchestrator.CreateAsync(dto, cancellationToken);
        var response = _mapper.Map<GetCarResponse>(created);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(GetCarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update([Range(1, int.MaxValue)] int id, [FromBody] UpdateCarRequest request, CancellationToken cancellationToken)
    {
        var dto = _mapper.Map<CarDto>(request);
        dto.Id = id;
        var updated = await _orchestrator.UpdateAsync(dto, cancellationToken);
        return Ok(_mapper.Map<GetCarResponse>(updated));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        await _orchestrator.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
