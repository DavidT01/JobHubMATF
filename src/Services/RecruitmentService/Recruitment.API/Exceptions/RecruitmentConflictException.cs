namespace Recruitment.API.Exceptions;

public sealed class RecruitmentConflictException(string message) : Exception(message);
