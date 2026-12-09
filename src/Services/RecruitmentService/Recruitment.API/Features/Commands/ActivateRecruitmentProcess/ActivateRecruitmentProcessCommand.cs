using MediatR;
using Recruitment.API.DTOs;

namespace Recruitment.API.Features.Commands.ActivateRecruitmentProcess;

public sealed record ActivateRecruitmentProcessCommand(Guid ProcessId) : IRequest<RecruitmentProcessDto>;
