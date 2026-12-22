namespace WSApi.Client.Models.Constants;

/// <summary>
/// Known values of <c>AccountInstance.ConnectionStatus</c> and <c>AccountInstanceDetail.ConnectionStatus</c>.
/// </summary>
public class ConnectionStatuses
{
    /// <summary>The instance is connected to WhatsApp.</summary>
    public const string Connected = "connected";

    /// <summary>The instance is paired but not connected to WhatsApp.</summary>
    public const string Disconnected = "disconnected";

    /// <summary>The connection could not be checked.</summary>
    public const string Unknown = "unknown";
}
