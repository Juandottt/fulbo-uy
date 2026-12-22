using FulboUY.API.DTOs.Match;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Permissions;
using FulboUY.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FulboUY.API.Controllers;

[ApiController]
[Route("api/matches")]
[Authorize]
public class MatchController : ControllerBase
{
    private readonly IMatchService _matchService;
    private readonly ITeamBalancingService _teamBalancingService;
    private readonly ICostSplitService _costSplitService;
    private readonly IInvitationService _invitationService;

    public MatchController(
        IMatchService matchService,
        ITeamBalancingService teamBalancingService,
        ICostSplitService costSplitService,
        IInvitationService invitationService)
    {
        _matchService = matchService;
        _teamBalancingService = teamBalancingService;
        _costSplitService = costSplitService;
        _invitationService = invitationService;
    }

    /// <summary>Crear un partido; quien lo crea queda como organizador</summary>
    [HttpPost]
    [ProducesResponseType(typeof(MatchResponse), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Create([FromBody] CreateMatchRequest request)
    {
        try
        {
            var result = await _matchService.CreateAsync(
                GetUserId(), request.Location, request.Date, request.FieldCost, request.MaxPlayers);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, MapToResponse(result));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Listar los partidos que el usuario puede ver (todos para un Admin)</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MatchResponse>), 200)]
    public async Task<IActionResult> GetAll()
    {
        var results = await _matchService.GetAllAsync(GetCaller());
        return Ok(results.Select(MapToResponse));
    }

    /// <summary>Obtener partido por ID</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MatchResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _matchService.GetByIdAsync(id, GetCaller());
        return result == null ? NotFound() : Ok(MapToResponse(result));
    }

    /// <summary>Inscribirse a un partido</summary>
    [HttpPost("{id:guid}/join")]
    [ProducesResponseType(typeof(MatchParticipantResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Join(Guid id)
    {
        try
        {
            var result = await _matchService.JoinMatchAsync(id, GetCaller());
            return StatusCode(201, MapToParticipantResponse(result));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            // "Ya estás inscripto" → 409, "partido no disponible" → 400
            if (ex.Message.Contains("inscripto"))
                return Conflict(new { message = ex.Message });
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Listar participantes de un partido</summary>
    [HttpGet("{id:guid}/participants")]
    [ProducesResponseType(typeof(IEnumerable<MatchParticipantResponse>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetParticipants(Guid id)
    {
        try
        {
            var results = await _matchService.GetParticipantsAsync(id, GetCaller());
            return Ok(results.Select(MapToParticipantResponse));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Poner el nivel (1-10) de un participante, incluye su estado físico (organizador o Admin)</summary>
    [HttpPut("{id:guid}/participants/{participantId:guid}/level")]
    [ProducesResponseType(typeof(MatchParticipantResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> SetLevel(Guid id, Guid participantId, [FromBody] SetLevelRequest request)
    {
        try
        {
            var result = await _matchService.SetParticipantLevelAsync(id, participantId, request.Level, GetCaller());
            return Ok(MapToParticipantResponse(result));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Quitar a un participante antes del partido: libera su lugar y borra los equipos armados (organizador o Admin)</summary>
    [HttpDelete("{id:guid}/participants/{participantId:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> RemoveParticipant(Guid id, Guid participantId)
    {
        try
        {
            await _matchService.RemoveParticipantAsync(id, participantId, GetCaller());
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>Crear el link de invitación, o devolver el que está activo (organizador o Admin)</summary>
    [HttpPost("{id:guid}/invite-link")]
    [ProducesResponseType(typeof(InviteLinkResponse), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public Task<IActionResult> CreateInviteLink(Guid id) =>
        ManageInviteLinkAsync(() => _invitationService.GetOrCreateLinkAsync(id, GetCaller())!);

    /// <summary>Ver el link de invitación activo; 204 si no hay (organizador o Admin)</summary>
    [HttpGet("{id:guid}/invite-link")]
    [ProducesResponseType(typeof(InviteLinkResponse), 200)]
    [ProducesResponseType(204)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public Task<IActionResult> GetInviteLink(Guid id) =>
        ManageInviteLinkAsync(() => _invitationService.GetActiveLinkAsync(id, GetCaller()));

    /// <summary>Desactivar el link de invitación (organizador o Admin)</summary>
    [HttpDelete("{id:guid}/invite-link")]
    [ProducesResponseType(204)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public Task<IActionResult> DeactivateInviteLink(Guid id) =>
        ManageInviteLinkAsync(async () =>
        {
            await _invitationService.DeactivateLinkAsync(id, GetCaller());
            return null;
        });

    /// <summary>Balancear equipos (organizador o Admin, partido completo)</summary>
    [HttpPost("{id:guid}/balance-teams")]
    [ProducesResponseType(typeof(TeamsResultResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public Task<IActionResult> BalanceTeams(Guid id) =>
        ChangeTeamsAsync(() => _teamBalancingService.BalanceTeamsAsync(id, GetCaller()));

    /// <summary>Intercambiar dos jugadores de equipos distintos (organizador o Admin)</summary>
    [HttpPost("{id:guid}/teams/swap")]
    [ProducesResponseType(typeof(TeamsResultResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public Task<IActionResult> SwapPlayers(Guid id, [FromBody] SwapPlayersRequest request) =>
        ChangeTeamsAsync(() => _teamBalancingService.SwapPlayersAsync(
            id, request.FirstParticipantId, request.SecondParticipantId, GetCaller()));

    private async Task<IActionResult> ChangeTeamsAsync(Func<Task<Application.DTOs.Match.TeamsResultDto>> change)
    {
        try
        {
            return Ok(MapToTeamsResponse(await change()));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Ver equipos asignados</summary>
    [HttpGet("{id:guid}/teams")]
    [ProducesResponseType(typeof(TeamsResultResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetTeams(Guid id)
    {
        try
        {
            var result = await _teamBalancingService.GetTeamsAsync(id, GetCaller());
            return Ok(MapToTeamsResponse(result));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Ver división de costos del partido</summary>
    [HttpGet("{id:guid}/cost-split")]
    [ProducesResponseType(typeof(CostSplitResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetCostSplit(Guid id)
    {
        try
        {
            var result = await _costSplitService.GetCostSplitAsync(id, GetCaller());
            return Ok(new CostSplitResponse
            {
                MatchId = result.MatchId,
                TotalCost = result.TotalCost,
                PlayerCount = result.PlayerCount,
                CostPerPlayer = result.CostPerPlayer,
                PaidCount = result.PaidCount,
                PendingCount = result.PendingCount
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Confirmar pago de un participante (organizador o Admin)</summary>
    [HttpPost("{id:guid}/participants/{participantId:guid}/pay")]
    [ProducesResponseType(typeof(MatchParticipantResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public Task<IActionResult> ConfirmPayment(Guid id, Guid participantId) =>
        ChangePaymentAsync(() => _costSplitService.ConfirmPaymentAsync(id, participantId, GetCaller()));

    /// <summary>Deshacer un pago marcado por error (organizador o Admin)</summary>
    [HttpDelete("{id:guid}/participants/{participantId:guid}/pay")]
    [ProducesResponseType(typeof(MatchParticipantResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public Task<IActionResult> UndoPayment(Guid id, Guid participantId) =>
        ChangePaymentAsync(() => _costSplitService.UndoPaymentAsync(id, participantId, GetCaller()));

    /// <summary>Ver estado de pagos del partido</summary>
    [HttpGet("{id:guid}/payment-status")]
    [ProducesResponseType(typeof(IEnumerable<PaymentStatusResponse>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetPaymentStatus(Guid id)
    {
        try
        {
            var results = await _costSplitService.GetPaymentStatusAsync(id, GetCaller());
            return Ok(results.Select(r => new PaymentStatusResponse
            {
                ParticipantId = r.ParticipantId,
                PlayerName = r.PlayerName,
                HasPaid = r.HasPaid
            }));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private async Task<IActionResult> ChangePaymentAsync(Func<Task<Application.DTOs.Match.MatchParticipantDto>> change)
    {
        try
        {
            var result = await change();
            return Ok(MapToParticipantResponse(result));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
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

    private async Task<IActionResult> ManageInviteLinkAsync(Func<Task<Application.DTOs.Match.InviteLinkDto?>> action)
    {
        try
        {
            var link = await action();
            return link == null
                ? NoContent()
                : Ok(new InviteLinkResponse { Token = link.Token, ExpiresAt = link.ExpiresAt });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    private MatchCaller GetCaller() => new(GetUserId(), User.IsInRole(nameof(UserRole.Admin)));

    private Guid GetUserId()
    {
        var claim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)
            ?? User.FindFirst("sub")
            ?? throw new UnauthorizedAccessException("No se encontró el ID de usuario en el token.");
        return Guid.Parse(claim.Value);
    }

    internal static MatchParticipantResponse MapToParticipantResponse(Application.DTOs.Match.MatchParticipantDto dto) => new()
    {
        Id = dto.Id,
        MatchId = dto.MatchId,
        UserId = dto.UserId,
        PlayerProfileId = dto.PlayerProfileId,
        PlayerName = dto.PlayerName,
        TeamNumber = dto.TeamNumber,
        Level = dto.Level,
        HasPaid = dto.HasPaid,
        JoinedAt = dto.JoinedAt
    };

    private static TeamsResultResponse MapToTeamsResponse(Application.DTOs.Match.TeamsResultDto dto) => new()
    {
        Team1 = new TeamResponse
        {
            TeamNumber = dto.Team1.TeamNumber,
            Players = dto.Team1.Players.Select(MapToParticipantResponse),
            AverageSkill = dto.Team1.AverageSkill,
            TotalSkill = dto.Team1.TotalSkill
        },
        Team2 = new TeamResponse
        {
            TeamNumber = dto.Team2.TeamNumber,
            Players = dto.Team2.Players.Select(MapToParticipantResponse),
            AverageSkill = dto.Team2.AverageSkill,
            TotalSkill = dto.Team2.TotalSkill
        },
        SkillDifference = dto.SkillDifference,
        ModifiedByOrganizer = dto.ModifiedByOrganizer
    };

    private static MatchResponse MapToResponse(Application.DTOs.Match.MatchDto dto) => new()
    {
        Id = dto.Id,
        Location = dto.Location,
        Date = dto.Date,
        FieldCost = dto.FieldCost,
        MaxPlayers = dto.MaxPlayers,
        Status = dto.Status,
        ParticipantCount = dto.ParticipantCount,
        OrganizerId = dto.OrganizerId,
        CreatedAt = dto.CreatedAt
    };
}
