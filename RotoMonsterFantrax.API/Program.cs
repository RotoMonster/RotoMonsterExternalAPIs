using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using RotoMonsterFantrax.API;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<FantraxOptions>(builder.Configuration.GetSection(FantraxOptions.SectionName));
builder.Services.Configure<ApiKeyOptions>(builder.Configuration.GetSection(ApiKeyOptions.SectionName));

builder.Services.AddHttpClient("fantrax", (sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<FantraxOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", options.UserAgent);
})
.ConfigurePrimaryHttpMessageHandler(sp =>
{
    var options = sp.GetRequiredService<IOptions<FantraxOptions>>().Value;

    var handler = new SocketsHttpHandler
    {
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    };

    if (IPAddress.TryParse(options.LocalIp, out var localIp))
    {
        handler.ConnectCallback = async (context, ct) =>
        {
            var socket = new Socket(localIp.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };

            try
            {
                socket.Bind(new IPEndPoint(localIp, 0));
                var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, localIp.AddressFamily, ct);
                await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        };
    }

    return handler;
});

var app = builder.Build();

app.UseMiddleware<ApiKeyMiddleware>();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/ip", async (IHttpClientFactory factory, IOptions<FantraxOptions> options, CancellationToken ct) =>
{
    var client = factory.CreateClient("fantrax");
    var publicIp = (await client.GetStringAsync(options.Value.IpCheckUrl, ct)).Trim();
    return Results.Ok(new { localIp = options.Value.LocalIp, publicIp });
});

app.MapMethods("/api/fantrax", new[] { "GET", "POST" }, async (
    HttpContext context,
    [FromQuery] string? url,
    IHttpClientFactory factory,
    IOptions<FantraxOptions> options,
    ILogger<Program> logger,
    CancellationToken ct) =>
{
    if (!FantraxUrl.TryBuild(url, options.Value, out var target, out var error))
    {
        return Results.BadRequest(new { success = false, errorMessage = error });
    }

    var method = context.Request.Method;
    var masked = FantraxUrl.Mask(target!, options.Value);
    var caller = context.Items["ApiClient"] as string ?? "dev";

    using var request = new HttpRequestMessage(new HttpMethod(method), target!);

    if (HttpMethods.IsPost(method))
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync(ct);
        var mediaType = context.Request.ContentType?.Split(';')[0].Trim();
        request.Content = new StringContent(body, Encoding.UTF8, string.IsNullOrEmpty(mediaType) ? "application/json" : mediaType);
    }

    var timer = Stopwatch.StartNew();

    try
    {
        var client = factory.CreateClient("fantrax");
        using var response = await client.SendAsync(request, ct);
        var content = await response.Content.ReadAsStringAsync(ct);

        logger.LogInformation("{Caller} {Method} {Url} -> {Status} in {Ms} ms",
            caller, method, masked, (int)response.StatusCode, timer.ElapsedMilliseconds);

        return Results.Content(content,
            response.Content.Headers.ContentType?.ToString() ?? "application/json",
            statusCode: (int)response.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or SocketException)
    {
        logger.LogError(ex, "{Caller} {Method} {Url} failed after {Ms} ms", caller, method, masked, timer.ElapsedMilliseconds);
        return Results.Json(new { success = false, errorMessage = "Fantrax call failed: " + ex.Message },
            statusCode: StatusCodes.Status502BadGateway);
    }
});

app.Run();
