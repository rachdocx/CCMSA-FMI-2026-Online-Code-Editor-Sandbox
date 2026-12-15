using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CodeEditor_Api.Auth;

public static class UserContext
{
    public static string GetUserId(HttpRequest req)
    {
        var user = req.HttpContext.User;

        if(user.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("User is not authenticated!");
        }

        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? user.FindFirst("sub")?.Value
                  ?? user.FindFirst("oid")?.Value;

        return userId ?? throw new UnauthorizedAccessException("User ID claim not found in token.");
    }
}
