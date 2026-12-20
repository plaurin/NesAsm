using System.Net;

namespace NesAsm.RetroAchievements;

public sealed class RetroAchievementsApiException : Exception
{
    public RetroAchievementsApiException(string endpoint, string message, HttpStatusCode? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        Endpoint = endpoint;
        StatusCode = statusCode;
    }

    public string Endpoint { get; }

    public HttpStatusCode? StatusCode { get; }
}
