using AutoMapper;
using CarSalon.Api.Customer.Contract;
using CarSalon.Model.Customer;
using Microsoft.AspNetCore.Mvc;

namespace CarSalon.Api.Customer;

[ApiController]
[Route("api/v1/customers")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerOrchestrator _orchestrator;
    private readonly IMapper _mapper;

    public CustomersController(ICustomerOrchestrator orchestrator, IMapper mapper)
    {
        _orchestrator = orchestrator;
        _mapper = mapper;
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GetCustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var customer = await _orchestrator.GetByIdAsync(id, cancellationToken);
        return Ok(_mapper.Map<GetCustomerResponse>(customer));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<GetCustomerResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var customers = await _orchestrator.GetAllAsync(cancellationToken);
        return Ok(_mapper.Map<IEnumerable<GetCustomerResponse>>(customers));
    }

    [HttpPost]
    [ProducesResponseType(typeof(GetCustomerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var dto = _mapper.Map<CustomerDto>(request);
        var created = await _orchestrator.CreateAsync(dto, cancellationToken);
        var response = _mapper.Map<GetCustomerResponse>(created);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(GetCustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        var dto = _mapper.Map<CustomerDto>(request);
        dto.Id = id;
        var updated = await _orchestrator.UpdateAsync(dto, cancellationToken);
        return Ok(_mapper.Map<GetCustomerResponse>(updated));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _orchestrator.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
