using Microsoft.AspNetCore.Components;
using NC.Blazor.Components.Abstractions;
using NC.Krud.Blazor;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Blazor.Components.ParticipationTable.Phases;
using NoTiming.Blazor.Components.VetGate;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;

namespace NoTiming.Blazor.Components.ParticipationTable;

public class ParticipationTableBehind : NComponent
{
    protected const string TableClass = "participation-table";

    [Inject]
    KrudDialogService<PhaseUpdateModel, PhaseUpdateShell> Dialog { get; set; } = default!;

    [Inject]
    KrudDialogService<VetGateFormModel, VetGateShell> VetGateDialog { get; set; } = default!;

    protected IReadOnlyList<ParticipationTableRow> Rows { get; private set; } = [];

    /// <summary>The vet's findings at each gate, when they have a table of their own below the times.</summary>
    protected IReadOnlyList<ParticipationTableRow> VetRows { get; private set; } = [];

    /// <summary>The columns of <see cref="VetRows"/>.</summary>
    protected IReadOnlyList<ParticipationTableRow> VetColumns { get; private set; } = [];

    protected IReadOnlyList<Phase> DisplayPhases { get; private set; } = [];

    protected string[] PhaseHeadings { get; private set; } = [];

    protected override bool ObserveBreakpointChanges => true;

    protected bool UseVerticalLayout => IsMdAndDown || Vertical;
    protected bool CanEditVetData => VetDataEditable && ParticipationId != null;
    protected string LeadingHeaderText => Number?.ToString() ?? Number_string;

    [Parameter]
    public PhaseCollection? Phases { get; set; }

    [Parameter]
    public int? Number { get; set; }

    [Parameter]
    public SpeedRestrictions? Restrictions { get; set; }

    [Parameter]
    public bool Editable { get; set; }

    [Parameter]
    public bool Vertical { get; set; }

    /// <summary>Adds the vet's findings, once there are any: as more rows, or in a table below the one with a row for each gate.</summary>
    [Parameter]
    public bool RenderVetData { get; set; }

    /// <summary>Shows the control that opens the vet-gate form. It needs <see cref="ParticipationId"/>.</summary>
    [Parameter]
    public bool VetDataEditable { get; set; }

    [Parameter]
    public int? ParticipationId { get; set; }

    protected override void OnParametersSet()
    {
        try
        {
            DisplayPhases = Phases?.ToArray() ?? [];
            RebuildRows();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected override void OnBeforeRender()
    {
        RebuildRows();
    }

    protected async Task ShowUpdate(Phase phase)
    {
        try
        {
            var model = new PhaseUpdateModel(phase);
            await Dialog.ShowUpdateForm(model);
            await InvokeRender();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task ShowVetGate(Phase phase)
    {
        if (ParticipationId is not { } participationId)
        {
            return;
        }

        try
        {
            await VetGateDialog.ShowUpdateForm(new VetGateFormModel(participationId, phase));
            await InvokeRender();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected static bool IsHighlighted(object item, int index)
    {
        return ((ParticipationTableRow)item).Highlights[index];
    }

    protected IEnumerable<string> GetRowValues(object item)
    {
        return ((ParticipationTableRow)item).Values;
    }

    void RebuildRows()
    {
        var verticalRows = BuildRows(DisplayPhases);
        var vetRows = RenderVetData ? BuildVetRows(DisplayPhases) : [];
        if (UseVerticalLayout)
        {
            PhaseHeadings = DisplayPhases.Select(x => x.Gate).ToArray();
            Rows = [.. verticalRows, .. vetRows];
            VetColumns = [];
            VetRows = [];
            return;
        }

        // As more columns the findings would make the table too wide, so they go in a second one below it.
        VetColumns = vetRows;
        VetRows = vetRows.Count == 0 ? [] : BuildPhaseRows(DisplayPhases, vetRows);

        PhaseHeadings = verticalRows.Select(x => x.Label).ToArray();
        Rows = BuildPhaseRows(DisplayPhases, verticalRows);
    }

    IReadOnlyList<ParticipationTableRow> BuildRows(IReadOnlyList<Phase> phases)
    {
        if (phases.Count == 0)
        {
            return [];
        }

        var anyRepresentation = phases.Any(x => x.IsReinspectionRequested);
        var anyRequiredInspection = phases.Any(x => x.IsRequiredInspectionRequested);
        var anyCompulsoryRequiredInspection = phases.Any(x => x.IsRequiredInspectionCompulsory);

        var rows = new List<ParticipationTableRow>
        {
            CreateRow(Start_Time_string, phases, x => x.StartTime),
            CreateRow(Arrive_string, phases, x => x.ArriveTime),
            CreateRow(Presentation_string, phases, x => x.PresentTime),
        };

        if (anyRepresentation)
        {
            rows.Add(CreateRow(Represent_string, phases, x => x.RepresentTime));
        }

        if (anyRequiredInspection)
        {
            rows.Add(
                CreateRow(
                    RI_Time_string,
                    phases,
                    x => x.IsRequiredInspectionRequested ? x.GetRequiredInspectionTime() : null
                )
            );
        }

        if (anyCompulsoryRequiredInspection)
        {
            rows.Add(
                CreateRow(
                    CRI_Time_string,
                    phases,
                    x => x.IsRequiredInspectionCompulsory ? x.GetRequiredInspectionTime() : null
                )
            );
        }

        rows.Add(CreateRow(Recovery_string, phases, x => x.GetRecoveryInterval()));
        rows.Add(CreateRow(Loop_T_string, phases, x => x.GetLoopInterval()));
        rows.Add(CreateRow(Phase_T_string, phases, x => x.GetPhaseInterval()));
        rows.Add(
            CreateSpeedRow(
                Loop_S_string,
                phases,
                index => phases[index].GetAverageLoopSpeed()?.ToDouble(),
                x => (x.LoopSpeedMin, x.LoopSpeedMax)
            )
        );
        rows.Add(
            CreateSpeedRow(
                Phase_S_string,
                phases,
                index => phases[index].GetAveragePhaseSpeed()?.ToDouble(),
                x => (x.PhaseSpeedMin, x.PhaseSpeedMax)
            )
        );
        rows.Add(
            CreateSpeedRow(
                Loop_average_S_string,
                phases,
                index => SpeedAverages.Loop(phases.Take(index + 1)),
                x => (x.LoopAverageSpeedMin, x.LoopAverageSpeedMax)
            )
        );
        rows.Add(
            CreateSpeedRow(
                Phase_average_S_string,
                phases,
                index => SpeedAverages.Phase(phases.Take(index + 1)),
                x => (x.PhaseAverageSpeedMin, x.PhaseAverageSpeedMax)
            )
        );

        return rows;
    }

    // Only the findings that at least one phase has, so a table without vet data looks the same as before.
    static IReadOnlyList<ParticipationTableRow> BuildVetRows(IReadOnlyList<Phase> phases)
    {
        var rows = new[]
        {
            CreateVetRow(Heart_rate_string, Heart_rate_short_string, phases, x => x.HeartRate),
            CreateVetRow(Second_heart_rate_string, Second_heart_rate_short_string, phases, x => x.SecondHeartRate),
            CreateVetRow(
                Heart_rate_after_trot_string,
                Heart_rate_after_trot_short_string,
                phases,
                x => x.HeartRateAfterTrot
            ),
            CreateVetRow(
                Cardiac_recovery_string,
                Cardiac_recovery_short_string,
                phases,
                x => x.CardiacRecovery?.ToString("+0;-0;0")
            ),
            CreateVetRow(Mucous_membranes_string, Mucous_membranes_short_string, phases, x => x.MucousMembranes),
            CreateVetRow(
                Capillary_refill_string,
                Capillary_refill_short_string,
                phases,
                x => FormatSeconds(x.CapillaryRefill)
            ),
            CreateVetRow(Skin_turgor_string, Skin_turgor_short_string, phases, x => FormatSeconds(x.SkinTurgor)),
            CreateVetRow(Gut_sounds_string, Gut_sounds_short_string, phases, x => x.GutSounds),
            CreateVetRow(Girth_back_withers_string, Girth_back_withers_short_string, phases, x => x.GirthBackWithers),
            CreateVetRow(Muscle_tone_string, Muscle_tone_short_string, phases, x => x.MuscleTone),
            CreateVetRow(Gait_string, Gait_string, phases, x => x.Gait),
            CreateVetRow(Remarks_string, Remarks_string, phases, x => x.Remarks),
            CreateVetRow(
                Reinspection_heart_rate_string,
                Reinspection_heart_rate_short_string,
                phases,
                x => x.ReinspectionHeartRate
            ),
            CreateVetRow(
                Vet_gate_result_string,
                Vet_gate_result_string,
                phases,
                x => x.Result is { } result ? VetGateTexts.Result(result) : null,
                x => x.Result == VetGateResult.Fail
            ),
            CreateVetRow(Vet_initials_string, Vet_initials_short_string, phases, x => x.VetInitials),
        };
        return rows.OfType<ParticipationTableRow>().ToArray();
    }

    static ParticipationTableRow? CreateVetRow(
        string label,
        string shortLabel,
        IReadOnlyList<Phase> phases,
        Func<VetGateExam, object?> selector,
        Func<VetGateExam, bool>? isFailed = null
    )
    {
        var values = phases.Select(x => x.VetGate == null ? null : selector(x.VetGate)).ToArray();
        if (values.All(x => x == null))
        {
            return null;
        }

        var failed = phases.Select(x => x.VetGate != null && isFailed?.Invoke(x.VetGate) == true).ToArray();
        return new ParticipationTableRow(
            label,
            values.Select(FormatValue).ToArray(),
            failed,
            failed,
            shortLabel: shortLabel
        );
    }

    ParticipationTableRow CreateRow(string label, IReadOnlyList<Phase> phases, Func<Phase, object?> selector)
    {
        return new ParticipationTableRow(label, phases.Select(x => FormatValue(selector(x))).ToArray());
    }

    // A speed that is below its minimum is marked with a down arrow, and one above its maximum with an up arrow.
    // The row is highlighted when any of its speeds break a limit.
    ParticipationTableRow CreateSpeedRow(
        string label,
        IReadOnlyList<Phase> phases,
        Func<int, double?> speed,
        Func<SpeedRestrictions, (double? Min, double? Max)> limits
    )
    {
        var (min, max) = limits(Restrictions ?? SpeedRestrictions.None);
        var values = new string[phases.Count];
        var breaches = new bool[phases.Count];
        for (var index = 0; index < phases.Count; index++)
        {
            var value = speed(index);
            values[index] = FormatSpeed(value, min, max);
            breaches[index] = Breaks(value, min, max);
        }
        return new ParticipationTableRow(label, values, breaches);
    }

    static IReadOnlyList<ParticipationTableRow> BuildPhaseRows(
        IReadOnlyList<Phase> phases,
        IReadOnlyList<ParticipationTableRow> rows
    )
    {
        return phases
            .Select(
                (phase, index) =>
                    new ParticipationTableRow(
                        phase.Gate,
                        rows.Select(row => row.Values[index]).ToArray(),
                        rows.Select(row => row.Breaches[index]).ToArray(),
                        rows.Select(row => row.Highlights[index]).ToArray(),
                        phase: phase
                    )
            )
            .ToArray();
    }

    static string? FormatSeconds(int? value)
    {
        return value == null ? null : $"{value} {seconds_string}";
    }

    static string FormatValue(object? value)
    {
        return value?.ToString() ?? "-";
    }

    // Limits are compared at the precision the speed is shown with, so a value that displays as the limit is not marked.
    static bool Breaks(double? value, double? min, double? max)
    {
        var shown = value == null ? (double?)null : Math.Round(value.Value, 2);
        return shown < min || shown > max;
    }

    static string FormatSpeed(double? value, double? min, double? max)
    {
        if (value == null)
        {
            return "-";
        }
        var shown = Math.Round(value.Value, 2);
        if (shown < min)
        {
            return $"{shown:0.00} ▼";
        }
        if (shown > max)
        {
            return $"{shown:0.00} ▲";
        }
        return $"{shown:0.00}";
    }

    protected sealed record ParticipationTableRow
    {
        public ParticipationTableRow(
            string label,
            IReadOnlyList<string> values,
            IReadOnlyList<bool>? breaches = null,
            IReadOnlyList<bool>? highlights = null,
            Phase? phase = null,
            string? shortLabel = null
        )
        {
            Label = label;
            ShortLabel = shortLabel ?? label;
            Values = values;
            Breaches = breaches ?? new bool[values.Count];
            Highlights = highlights ?? new bool[values.Count];
            Phase = phase;
        }

        public string Label { get; }

        /// <summary>The label as the head of a column.</summary>
        public string ShortLabel { get; }
        public IReadOnlyList<string> Values { get; }
        public IReadOnlyList<bool> Breaches { get; }

        /// <summary>The values that are shown in red themselves, not only through the label of their row.</summary>
        public IReadOnlyList<bool> Highlights { get; }

        /// <summary>The phase that the row is about, in the layout with one row for each phase.</summary>
        public Phase? Phase { get; }
        public bool HasBreach => Breaches.Any(x => x);
    }
}
