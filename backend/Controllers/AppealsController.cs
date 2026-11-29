using System.Security.Claims;
using Backend.Dtos;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppealsController : ControllerBase
{
    private readonly IAppealService _appealService;
    private readonly ILogger<AppealsController> _logger;
    private readonly IWebHostEnvironment _env;

    public AppealsController(
        IAppealService appealService,
        ILogger<AppealsController> logger,
        IWebHostEnvironment env)
    {
        _appealService = appealService;
        _logger = logger;
        _env = env;
    }

    /// <summary>
    /// Получить список обращений (студент видит только свои; заместитель декана и сотрудник — все).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppealResponse>>> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] int? serviceTypeId = null)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        int? authorFilter = User.IsInRole("Student") ? currentUserId : null;
        var items = await _appealService.GetAllAsync(status, serviceTypeId, authorFilter);
        return Ok(items);
    }

    /// <summary>
    /// Получить одну карточку обращения по идентификатору.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppealResponse>> GetById(int id)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var appeal = await _appealService.GetByIdAsync(id);
        if (appeal is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Обращение не найдено",
                detail: $"Обращение с id={id} не существует.");
        }

        if (User.IsInRole("Student") && appeal.CreatedByUserId != currentUserId)
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Доступ запрещён",
                detail: "Студент может просматривать только собственные обращения.");
        }

        return Ok(appeal);
    }

    /// <summary>
    /// Создать новое обращение (только роль Student, всегда со статусом New).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<AppealResponse>> Create([FromBody] CreateAppealRequest request)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            if (_env.IsDevelopment() &&
                string.Equals(Request.Headers["X-Simulate-Error"], "true", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Учебная симуляция сбоя после валидации");
            }

            var result = await _appealService.CreateAsync(request, currentUserId);

            if (result.Status == AppealOperationStatus.Success && result.Data is not null)
            {
                return CreatedAtAction(nameof(GetById), new { id = result.Data.Id }, result.Data);
            }

            return ToActionResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "CreateAppeal failed; serviceTypeId={ServiceTypeId}; error={ErrorType}",
                request.ServiceTypeId,
                ex.GetType().Name);

            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Не удалось обработать запрос");
        }
    }

    /// <summary>
    /// Назначить ответственного сотрудника деканата (только роль ViceDean, статус не меняется).
    /// </summary>
    [HttpPatch("{id:int}/assignee")]
    [Authorize(Roles = "ViceDean")]
    public async Task<ActionResult<AppealResponse>> Assign(int id, [FromBody] AssignAppealRequest request)
    {
        var result = await _appealService.AssignAsync(id, request.AssigneeUserId);
        return ToActionResult(result);
    }

    /// <summary>
    /// Изменить статус обращения (только роль Staff и только для назначенного себе обращения).
    /// </summary>
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Staff")]
    public async Task<ActionResult<AppealResponse>> UpdateStatus(
        int id,
        [FromBody] UpdateAppealStatusRequest request)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var result = await _appealService.UpdateStatusAsync(id, request.Status, currentUserId);
        return ToActionResult(result);
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out userId) && userId > 0;
    }

    private ActionResult<AppealResponse> ToActionResult(AppealOperationResult<AppealResponse> result)
    {
        return result.Status switch
        {
            AppealOperationStatus.Success => Ok(result.Data),
            AppealOperationStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Обращение не найдено",
                detail: result.ErrorMessage),
            AppealOperationStatus.ValidationError => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Некорректные данные запроса",
                detail: result.ErrorMessage),
            AppealOperationStatus.Forbidden => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Доступ запрещён",
                detail: result.ErrorMessage),
            AppealOperationStatus.Conflict => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Нарушение правил процесса",
                detail: result.ErrorMessage),
            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Не удалось обработать запрос")
        };
    }
}
