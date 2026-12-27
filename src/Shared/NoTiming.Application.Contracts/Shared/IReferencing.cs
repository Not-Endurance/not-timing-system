namespace NoTiming.Application.Contracts.Shared;

/// <summary>
/// Holds a document that is stored in its own collection. Only its id is stored here, and the API fills in the current
/// document on read.
/// </summary>
public interface IReferencing<TReference>
{
    TReference Reference { get; set; }
}
