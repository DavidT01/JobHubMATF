namespace Recruitment.API.Exceptions;

public sealed class RecruitmentDependencyUnavailableException(string dependency)
    : Exception($"{dependency} service is temporarily unavailable.");
