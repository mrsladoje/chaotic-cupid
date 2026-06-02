namespace Shared;

/// <summary>
/// Hub method names the client invokes on the server. The string values must match the public
/// method names on the server's CupidHub.
/// </summary>
public static class ServerMethods
{
    public const string InitSinglePerson = "InitSinglePerson";
    public const string ConfirmReceipt = "ConfirmReceipt";
    public const string BlockUser = "BlockUser";
}

/// <summary>Client method names the server pushes to. Must match the client's connection.On handlers.</summary>
public static class ClientMethods
{
    public const string ReceiveLetter = "ReceiveLetter";
}
