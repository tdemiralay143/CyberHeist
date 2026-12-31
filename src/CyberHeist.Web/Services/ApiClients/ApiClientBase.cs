using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace CyberHeist.Web.Services.ApiClients;

public abstract class ApiClientBase
{
    public const string ClientName = "CyberHeistApi";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger _logger;

    protected ApiClientBase(IHttpClientFactory httpClientFactory, ILogger logger)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected async Task<ApiResult<TResponse>> SendAsync<TResponse>(
        HttpMethod method,
        string relativeUrl,
        object? payload = null,
        string? bearerToken = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = _httpClientFactory.CreateClient(ClientName);
            using var request = CreateRequest(method, relativeUrl, payload, bearerToken);
            using var response = await client.SendAsync(request, cancellationToken);

            int statusCode = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                string error = await ExtractErrorMessageAsync(response, cancellationToken);
                return ApiResult<TResponse>.Failure(statusCode, error);
            }

            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                return ApiResult<TResponse>.Failure(statusCode, "Sunucudan beklenen veri dönmedi.");
            }

            var data = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
            if (data is null)
            {
                return ApiResult<TResponse>.Failure(statusCode, "Sunucu yanıtı çözümlenemedi.");
            }

            return ApiResult<TResponse>.Success(data, statusCode);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "API bağlantı hatası. Method: {Method}, Url: {Url}", method, relativeUrl);
            return ApiResult<TResponse>.Failure(
                StatusCodes.Status503ServiceUnavailable,
                "API sunucusuna bağlanılamadı. Lütfen API servisinin çalıştığından emin olun.");
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "API isteği zaman aşımına uğradı. Method: {Method}, Url: {Url}", method, relativeUrl);
            return ApiResult<TResponse>.Failure(
                StatusCodes.Status504GatewayTimeout,
                "Sunucu yanıt vermedi (zaman aşımı). Lütfen tekrar deneyin.");
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "API yanıtı JSON olarak ayrıştırılamadı. Url: {Url}", relativeUrl);
            return ApiResult<TResponse>.Failure(
                StatusCodes.Status502BadGateway,
                "Sunucudan beklenmeyen bir yanıt biçimi alındı.");
        }
    }

    protected async Task<ApiResult> SendNoContentAsync(
        HttpMethod method,
        string relativeUrl,
        object? payload = null,
        string? bearerToken = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = _httpClientFactory.CreateClient(ClientName);
            using var request = CreateRequest(method, relativeUrl, payload, bearerToken);
            using var response = await client.SendAsync(request, cancellationToken);

            int statusCode = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                string error = await ExtractErrorMessageAsync(response, cancellationToken);
                return ApiResult.Failure(statusCode, error);
            }

            return ApiResult.Success(statusCode);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "API bağlantı hatası. Method: {Method}, Url: {Url}", method, relativeUrl);
            return ApiResult.Failure(
                StatusCodes.Status503ServiceUnavailable,
                "API sunucusuna bağlanılamadı. Lütfen API servisinin çalıştığından emin olun.");
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "API isteği zaman aşımına uğradı. Method: {Method}, Url: {Url}", method, relativeUrl);
            return ApiResult.Failure(
                StatusCodes.Status504GatewayTimeout,
                "Sunucu yanıt vermedi (zaman aşımı). Lütfen tekrar deneyin.");
        }
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string relativeUrl,
        object? payload,
        string? bearerToken)
    {
        var request = new HttpRequestMessage(method, relativeUrl);

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload, options: JsonOptions);
        }

        return request;
    }

    private async Task<string> ExtractErrorMessageAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions, cancellationToken);
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                return problem.Detail;
            }

            if (!string.IsNullOrWhiteSpace(problem?.Title))
            {
                return problem.Title;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogDebug(
                ex,
                "Hata yanıtı ProblemDetails JSON biçiminde değil. StatusCode: {StatusCode}",
                (int)response.StatusCode);
        }
        catch (NotSupportedException ex)
        {
            _logger.LogDebug(
                ex,
                "Hata yanıtı içerik türü JSON olarak desteklenmiyor. StatusCode: {StatusCode}",
                (int)response.StatusCode);
        }

        return response.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Gönderilen bilgiler geçersiz. Lütfen alanları kontrol edin.",
            HttpStatusCode.Unauthorized => "Oturumunuz geçersiz veya süresi dolmuş. Lütfen tekrar giriş yapın.",
            HttpStatusCode.Forbidden => "Bu işlem için yetkiniz bulunmuyor.",
            HttpStatusCode.NotFound => "İstenen kayıt bulunamadı.",
            HttpStatusCode.Conflict => "Bu kayıt zaten mevcut.",
            _ => "İşlem sırasında beklenmeyen bir sunucu hatası oluştu."
        };
    }
}
