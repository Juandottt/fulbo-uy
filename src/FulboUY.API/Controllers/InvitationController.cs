using System.Security.Claims;
using FulboUY.API.Configuration;
using FulboUY.API.DTOs.Match;
using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FulboUY.API.Controllers;

/// <summary>
/// What the holder of an invite link can do. These are the only match endpoints open without an
/// account, and the token in the route is what grants access.
/// </summary>
[ApiController]
[Route("api/invitations/{token:guid}")]
[Authorize]
public class InvitationController : ControllerBase
{
    private readonly IInvitationService _invitationService;

    public InvitationController(IInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    /// <summary>Ver el partido de una invitación</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(InvitationResponse), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Get(Guid token)
    {
        try
        {
            var result = await _invitationService.GetInvitationAsync(token);
            return Ok(new InvitationResponse
            {
                Location = result.Location,
                Date = result.Date,
                MaxPlayers = result.MaxPlayers,
                ParticipantCount = result.ParticipantCount
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>Anotarse como invitado, solo con el nombre</summary>
    [HttpPost("guests")]
    [AllowAnonymous]
    [LimitAttempts(Attempt.Join)]
    [ProducesResponseType(429)]
    [ProducesResponseType(typeof(MatchParticipantResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public Task<IActionResult> JoinAsGuest(Guid token, [FromBody] JoinAsGuestRequest request) =>
        JoinAsync(() => _invitationService.JoinAsGuestAsync(token, request.Name, request.PrivacyVersion));

    /// <summary>Anotarse con la cuenta propia</summary>
    [HttpPost("players")]
    [ProducesResponseType(typeof(MatchParticipantResponse), 201)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public Task<IActionResult> JoinAsPlayer(Guid token) =>
        JoinAsync(() => _invitationService.JoinAsPlayerAsync(
            token, Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)));

    private async Task<IActionResult> JoinAsync(Func<Task<MatchParticipantDto>> join)
    {
        try
        {
            return StatusCode(201, MatchController.MapToParticipantResponse(await join()));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
