using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Waybill.SharedKernel;
using MissingResource = Waybill.SharedKernel.NotFound;

namespace Waybill.BuildingBlocks.Api;

/// <summary>
/// How outcomes become HTTP responses, the same for every endpoint: a malformed request is 400, a
/// missing resource 404, a refused state change 409, and a well-formed request that a business
/// rule refuses 422. Every error body is a problem details document.
/// </summary>
public static class ApiResults
{
    public static ValidationProblem Invalid(RequestErrors errors) =>
        TypedResults.ValidationProblem(errors.ToDictionary());

    public static NotFound<ProblemDetails> NotFound(MissingResource notFound) =>
        TypedResults.NotFound(
            new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = $"{notFound.Resource} not found",
                Detail = $"{notFound.Resource} {notFound.Key} does not exist.",
            }
        );

    public static NotFound<ProblemDetails> NotFound(string resource, string key) =>
        NotFound(new MissingResource(resource, key));

    public static Conflict<ProblemDetails> Conflict(RuleViolation violation) =>
        TypedResults.Conflict(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The change is not allowed in the current state",
                Detail = violation.Reason,
            }
        );

    public static UnprocessableEntity<ProblemDetails> Unprocessable(RuleViolation violation) =>
        TypedResults.UnprocessableEntity(
            new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "The request was refused by a business rule",
                Detail = violation.Reason,
            }
        );
}
