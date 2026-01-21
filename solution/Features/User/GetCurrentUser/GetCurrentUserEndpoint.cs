using MediatR;

namespace csharp.Features.User.GetCurrentUser;

public static class GetCurrentUserEndpoint
{
    public static void GetCurrentUserMap(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/users/{id}", async (
            Guid id,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var request = new GetCurrentUserRequest(id);
                var response = await mediator.Send(request, cancellationToken);
                return Results.Ok(response);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        });
    }
}