using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SmartStudy.Domain.Exceptions;
using SmartStudy.Infrastructure.ExternalServices;
using Xunit;

namespace SmartStudy.UnitTests;

/// <summary>
/// Kiểm thử thứ tự ưu tiên, cơ chế tự động chuyển kênh dự phòng (Resend -> Brevo -> HTTPS Relay)
/// và xử lý lỗi giới hạn tốc độ trong GoogleSmtpEmailSender.
/// </summary>
public class GoogleSmtpEmailSenderTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        public List<(Uri? Uri, string? ApiKey, string? AuthScheme, long? ContentLength)> Calls { get; } = new();

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string? apiKey = request.Headers.TryGetValues("api-key", out var values) ? values.FirstOrDefault() : null;
            Calls.Add((request.RequestUri, apiKey, request.Headers.Authorization?.Scheme, request.Content?.Headers.ContentLength));
            return Task.FromResult(_responder(request));
        }
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public StubHttpClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    private sealed class StaticOptionsSnapshot<T> : IOptionsSnapshot<T> where T : class
    {
        public StaticOptionsSnapshot(T value) => Value = value;
        public T Value { get; }
        public T Get(string? name) => Value;
    }

    [Fact]
    public async Task SendRegistrationOtpAsync_ShouldPrioritizeResend_OverBrevoAndRelay()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"id\":\"re_123\"}", Encoding.UTF8, "application/json")
        });

        var settings = new GoogleSmtpSettings
        {
            ResendApiKey = "re_test_key",
            ResendFromEmail = "noreply@annguyen04it.id.vn",
            BrevoApiKey = "xkeysib-test",
            BrevoSenderEmail = "otp@annguyen04it.id.vn",
            RelayUrl = "https://script.google.com/macros/s/test/exec",
            RelaySecret = "secret"
        };

        var sender = new GoogleSmtpEmailSender(
            new StaticOptionsSnapshot<GoogleSmtpSettings>(settings),
            new StubHttpClientFactory(handler),
            NullLogger<GoogleSmtpEmailSender>.Instance);

        var result = await sender.SendRegistrationOtpAsync("student@gmail.com", "Sinh viên A", "123456");

        Assert.True(result.SentViaSmtp);
        Assert.Single(handler.Calls);
        Assert.Equal("api.resend.com", handler.Calls[0].Uri?.Host);
        Assert.Equal("Bearer", handler.Calls[0].AuthScheme);
    }

    [Fact]
    public async Task SendPasswordResetOtpAsync_ShouldFallbackFromResendToBrevo_ThenRelayWithContentLength()
    {
        var handler = new StubHttpMessageHandler(req =>
        {
            if (req.RequestUri?.Host == "api.resend.com")
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden)
                {
                    Content = new StringContent("{\"message\":\"Domain not verified\"}", Encoding.UTF8, "application/json")
                };
            }

            if (req.RequestUri?.Host == "api.brevo.com")
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("{\"message\":\"Temporary outage\"}", Encoding.UTF8, "application/json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":true}", Encoding.UTF8, "application/json")
            };
        });

        var settings = new GoogleSmtpSettings
        {
            ResendApiKey = "re_test_key",
            ResendFromEmail = "noreply@annguyen04it.id.vn",
            BrevoApiKey = "xkeysib-test",
            BrevoSenderEmail = "otp@annguyen04it.id.vn",
            RelayUrl = "https://script.google.com/macros/s/test/exec",
            RelaySecret = "secret"
        };

        var sender = new GoogleSmtpEmailSender(
            new StaticOptionsSnapshot<GoogleSmtpSettings>(settings),
            new StubHttpClientFactory(handler),
            NullLogger<GoogleSmtpEmailSender>.Instance);

        var result = await sender.SendPasswordResetOtpAsync("student@gmail.com", "Sinh viên B", "654321");

        Assert.True(result.SentViaSmtp);
        Assert.Equal(3, handler.Calls.Count);
        Assert.Equal("api.resend.com", handler.Calls[0].Uri?.Host);
        Assert.Equal("api.brevo.com", handler.Calls[1].Uri?.Host);
        Assert.Equal("xkeysib-test", handler.Calls[1].ApiKey);
        Assert.Equal("script.google.com", handler.Calls[2].Uri?.Host);
        Assert.True(handler.Calls[2].ContentLength > 0);
    }

    [Fact]
    public async Task SendRegistrationOtpAsync_ShouldSurfaceRateLimitMessage_WhenRelayReturnsRateLimitJson()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"ok\":false,\"error\":\"Exception: User-rate limit exceeded\"}", Encoding.UTF8, "application/json")
        });

        var settings = new GoogleSmtpSettings
        {
            RelayUrl = "https://script.google.com/macros/s/test/exec",
            RelaySecret = "secret"
        };

        var sender = new GoogleSmtpEmailSender(
            new StaticOptionsSnapshot<GoogleSmtpSettings>(settings),
            new StubHttpClientFactory(handler),
            NullLogger<GoogleSmtpEmailSender>.Instance);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            sender.SendRegistrationOtpAsync("student@gmail.com", "Sinh viên C", "111222"));

        Assert.Contains("giới hạn tốc độ Gmail", ex.Message);
    }
}
