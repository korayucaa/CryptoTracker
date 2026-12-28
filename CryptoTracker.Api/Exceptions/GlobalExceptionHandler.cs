using CryptoTracker.Application.Models;
using Microsoft.AspNetCore.Diagnostics;

namespace CryptoTracker.Api.Exceptions
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(
            ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, message) = exception switch
            {
                ArgumentException => (
                    StatusCodes.Status400BadRequest,
                    exception.Message),
                UnauthorizedAccessException => (
                    StatusCodes.Status401Unauthorized,
                    exception.Message),
                InvalidOperationException => (
                    StatusCodes.Status409Conflict,
                    exception.Message),
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "İşlem sırasında beklenmeyen bir hata oluştu.")
            };

            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(exception, "Beklenmeyen bir hata oluştu.");
            }
            else
            {
                _logger.LogWarning(exception, "İşlenen bir uygulama hatası oluştu.");
            }

            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response.WriteAsJsonAsync(
                ApiResponse<object?>.Fail(message),
                cancellationToken);

            return true;
        }
    }
}
