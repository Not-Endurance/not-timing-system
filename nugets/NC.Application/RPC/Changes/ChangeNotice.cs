namespace NC.Application.RPC.Changes;

/// <summary>
/// A change made by some client. It names the aggregate that changed by its type and Id, and carries the writer so
/// each client can tell its own writes from others'.
/// </summary>
public class ChangeNotice
{
    public int Id { get; set; }

    public string Kind { get; set; } = string.Empty;

    public string WriterId { get; set; } = string.Empty;

    public bool IsFrom(string clientId)
    {
        return WriterId == clientId;
    }
}
