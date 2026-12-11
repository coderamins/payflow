namespace PayFlow.Api.Endpoints;

internal sealed class RawJsonResult(int statusCode, string body, bool replayed = false) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/json";
        if (replayed) httpContext.Response.Headers["Idempotent-Replayed"] = "true";
        await httpContext.Response.WriteAsync(body, httpContext.RequestAborted);
    }
}
