using System.Net;
using Microsoft.Extensions.Options;

namespace OpenHardwareMonitor.Api;

public sealed class ApiAccessOptions {

  public const string SectionName = "Api";

  /// <summary>
  /// Shared secret callers send in <c>X-Api-Key</c>. When empty the telemetry endpoints
  /// only answer requests from the loopback interface.
  /// </summary>
  public string? Key { get; set; }
}

/// <summary>
/// Telemetry describes the machine it runs on, so it is never served anonymously to a
/// remote caller: either an API key is configured and required, or the endpoints stay
/// local to the machine.
/// </summary>
public sealed class ApiAccessFilter : IEndpointFilter {

  private const string HeaderName = "X-Api-Key";

  private readonly ApiAccessOptions options;

  public ApiAccessFilter(IOptions<ApiAccessOptions> options) => this.options = options.Value;

  public ValueTask<object?> InvokeAsync(
    EndpointFilterInvocationContext context, EndpointFilterDelegate next) {
    HttpContext http = context.HttpContext;

    if (!string.IsNullOrEmpty(options.Key)) {
      string? presented = http.Request.Headers[HeaderName];
      if (!string.Equals(presented, options.Key, StringComparison.Ordinal))
        return new ValueTask<object?>(Results.StatusCode((int)HttpStatusCode.Unauthorized));

      return next(context);
    }

    if (!IsLoopback(http.Connection.RemoteIpAddress))
      return new ValueTask<object?>(Results.StatusCode((int)HttpStatusCode.Forbidden));

    return next(context);
  }

  private static bool IsLoopback(IPAddress? address) =>
    address is not null &&
    (IPAddress.IsLoopback(address) ||
      (address.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(address.MapToIPv4())));
}
