namespace Apia.Tests.Entities;

/// <summary>Entity whose names are too long for Postgres.</summary>
public sealed record InternationalTelecommunicationInfrastructureQuestionnaire(
    Guid QuestionnaireId,
    Guid ResponsibleDepartmentId,
    Guid AnsweringDepartmentId
);
