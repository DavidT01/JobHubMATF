using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Recruitment.API.DTOs;
using Recruitment.API.Features.Commands.CreateRecruitmentProcess;
using Recruitment.API.Features.Commands.UpdateSelectionRounds;
using Recruitment.API.Features.Queries.GetProcessByJobId;
using Recruitment.API.Infrastructure;
using Recruitment.API.Exceptions;
using Recruitment.API.Features.Commands.ActivateRecruitmentProcess;

namespace Recruitment.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class RecruitmentController(IMediator mediator, ILogger<RecruitmentController> logger, IRecruitmentAuthorization authorization) : ControllerBase
    {
        [Authorize(Policy = "EmployerOrAdmin")]
        [HttpGet("job/{jobId}")]
        [ProducesResponseType(typeof(RecruitmentProcessDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetProcessByJobId(string jobId)
        {
            await authorization.EnsureProcessOwnerByJobIdAsync(jobId, HttpContext.RequestAborted);
            logger.LogInformation("Received GetProcessByJobId request for JobId {JobId}", jobId);
            var result = await mediator.Send(new GetProcessByJobIdQuery(jobId));
            return result != null ? Ok(result) : NotFound();
        }

        [Authorize(Policy = "EmployerOrAdmin")]
        [HttpPost]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CreateProcess([FromBody] CreateRecruitmentProcessCommand command)
        {
            var companyId = await authorization.EnsureJobOwnerAsync(command.JobId, HttpContext.RequestAborted);
            command.CompanyId = companyId;

            if (await mediator.Send(new GetProcessByJobIdQuery(command.JobId)) is not null)
            {
                throw new RecruitmentConflictException($"Recruitment process for job {command.JobId} already exists.");
            }

            logger.LogInformation("Received CreateProcess request for JobId {JobId}", command.JobId);
            var processId = await mediator.Send(command);
            return CreatedAtAction(nameof(GetProcessByJobId), new { jobId = command.JobId }, new { Id = processId });

        }

        [Authorize(Policy = "EmployerOrAdmin")]
        [HttpPut("{processId}/rounds")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateRounds(Guid processId, [FromBody] List<SelectionRoundInsertDto> rounds)
        {
            await authorization.EnsureProcessOwnerAsync(processId, HttpContext.RequestAborted);
            logger.LogInformation("Received UpdateRounds request for ProcessId {ProcessId}", processId);
            var success = await mediator.Send(new UpdateSelectionRoundsCommand { ProcessId = processId, Rounds = rounds });
            return success ? NoContent() : NotFound("Process not found");
        }

        [Authorize(Policy = "EmployerOrAdmin")]
        [HttpPost("{processId}/activate")]
        [ProducesResponseType(typeof(RecruitmentProcessDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ActivateProcess(Guid processId)
        {
            await authorization.EnsureJobOwnerByProcessIdAsync(processId, HttpContext.RequestAborted);
            var process = await mediator.Send(
                new ActivateRecruitmentProcessCommand(processId),
                HttpContext.RequestAborted);
            return Ok(process);
        }
    }
}
