using Microsoft.AspNetCore.Http;

namespace CodeEditor_Api.Auth;

public static class UserContext
{
    public static string GetUserId(HttpRequest req)
    {
        return "local-test-user";
    }
}
