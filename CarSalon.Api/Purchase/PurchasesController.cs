using AutoMapper;
using CarSalon.Api.Purchase.Contract;
using CarSalon.Model.Purchase;
using Microsoft.AspNetCore.Mvc;

namespace CarSalon.Api.Purchase;

[ApiController]
[Route("api/v1/purchases")]
public class PurchasesController : ControllerBase
{
    private readonly IPurchaseOrchestrator _orchestrator;
    private readonly IMapper _mapper;

    public PurchasesController(IPurchaseOrchestrator orchestrator, IMapper mapper)
    {
        _orchestrator = orchestrator;
        _mapper = mapper;
    }

    [HttpGet("{customerId:guid}/cars/{carId:int}")]
    [ProducesResponseType(typeof(GetPurchaseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid customerId, int carId, CancellationToken cancellationToken)
    {
        var purchase = await _orchestrator.GetAsync(customerId, carId, cancellationToken);
        return Ok(_mapper.Map<GetPurchaseResponse>(purchase));
    }

    [HttpGet("{customerId:guid}/cars")]
    [ProducesResponseType(typeof(IEnumerable<GetPurchaseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCustomer(Guid customerId, CancellationToken cancellationToken)
    {
        var purchases = await _orchestrator.GetByCustomerAsync(customerId, cancellationToken);
        return Ok(_mapper.Map<IEnumerable<GetPurchaseResponse>>(purchases));
    }

    [HttpPost("{customerId:guid}/cars/{carId:int}")]
    [ProducesResponseType(typeof(GetPurchaseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(Guid customerId, int carId, [FromBody] CreatePurchaseRequest request, CancellationToken cancellationToken)
    {
        var dto = _mapper.Map<PurchaseDto>(request);
        dto.CustomerId = customerId;
        dto.CarId = carId;
        var created = await _orchestrator.CreateAsync(dto, cancellationToken);
        var response = _mapper.Map<GetPurchaseResponse>(created);
        return CreatedAtAction(nameof(Get), new { customerId = response.CustomerId, carId = response.CarId }, response);
    }

    [HttpPut("{customerId:guid}/cars/{carId:int}")]
    [ProducesResponseType(typeof(GetPurchaseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid customerId, int carId, [FromBody] UpdatePurchaseRequest request, CancellationToken cancellationToken)
    {
        var dto = _mapper.Map<PurchaseDto>(request);
        dto.CustomerId = customerId;
        dto.CarId = carId;
        var updated = await _orchestrator.UpdateAsync(dto, cancellationToken);
        return Ok(_mapper.Map<GetPurchaseResponse>(updated));
    }

    [HttpDelete("{customerId:guid}/cars/{carId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid customerId, int carId, CancellationToken cancellationToken)
    {
        await _orchestrator.DeleteAsync(customerId, carId, cancellationToken);
        return NoContent();
    }
}
