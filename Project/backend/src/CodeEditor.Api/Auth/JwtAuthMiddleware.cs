using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
public class JwtAuthMiddleware : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var httpContext = context.GetHttpContext();

        if(httpContext != null)
        {
            var result = await httpContext.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);

            if(!result.Succeeded || result.Principal == null)
            {
                httpContext.Response.StatusCode = 401;
                return;
            }

            var scopes = result.Principal.FindFirst("scp")?.Value.Split(' ');
            if (scopes == null || !scopes.Contains("access_as_user"))
            {
                httpContext.Response.StatusCode = 403;
                return;
            }

            httpContext.User = result.Principal;

        }

        await next(context);
    }
}