namespace Recruitment.API.Exceptions;

public sealed class RecruitmentNotFoundException(string message) : Exception(message);
