namespace Apia.Tests.Entities;

/// <summary>A questionnaire whose names are longer than Postgres keeps them.</summary>
public sealed record InternationalTelecommunicationInfrastructureQuestionnaire(
    Guid QuestionnaireId,
    Guid ResponsibleDepartmentId,
    Guid AnsweringDepartmentId
);
