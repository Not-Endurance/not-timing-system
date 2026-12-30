using NoTiming.Application.Contracts.Core.Models;

namespace NoTiming.Application.Contracts.Core.Commands;

public class RecordVetGateModel
{
    public int PhaseId { get; set; }
    public VetGateExamModel Exam { get; set; } = new();
}
