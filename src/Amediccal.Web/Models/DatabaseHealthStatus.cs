namespace Amediccal.Web.Models;

public sealed record DatabaseHealthStatus(
    bool IsConfigured,
    bool IsConnected,
    string Message);
