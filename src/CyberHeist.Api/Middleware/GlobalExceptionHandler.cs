using CyberHeist.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CyberHeist.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            DomainException domainEx => (
                StatusCodes.Status400BadRequest,
                "İş Kuralı İhlali",
                domainEx.Message),
            KeyNotFoundException notFoundEx => (
                StatusCodes.Status404NotFound,
                "Kayıt Bulunamadı",
                notFoundEx.Message),
            UnauthorizedAccessException => (
                StatusCodes.Status403Forbidden,
                "Erişim Reddedildi",
                "Bu işlem için yetkiniz bulunmuyor."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Sunucu Hatası",
                _environment.IsDevelopment()
                    ? exception.Message
                    : "İstek işlenirken beklenmeyen bir hata oluştu.")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Beklenmeyen sunucu hatası. Path: {Path}, TraceId: {TraceId}",
                httpContext.Request.Path,
                httpContext.TraceIdentifier);
        }
        else
        {
            _logger.LogWarning(
                "İstek hatası ({StatusCode}). Path: {Path}, Mesaj: {Message}",
                statusCode,
                httpContext.Request.Path,
                exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }
}
