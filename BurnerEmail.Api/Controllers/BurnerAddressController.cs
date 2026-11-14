using BurnerEmail.Api.DTOs.Responses;
using BurnerEmail.Application.Features.Email.Commands.CreateEmail;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BurnerEmail.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/burner-addresses")]
public sealed class BurnerAddressesController(
    ISender sender)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(
        typeof(ApiResponse<BurnerAddressResponse>),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateBurnerAddressCommand(),
            cancellationToken);

        var response = new BurnerAddressResponse(
            result.Id,
            result.EmailAddress,
            result.Status,
            result.CreatedAtUtc);

        return Ok();
        // return StatusCode(
        //     StatusCodes.Status201Created,
        //     ApiResponse<BurnerAddressResponse>.Success(response));
    }
}