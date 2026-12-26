using Microsoft.AspNetCore.Components;
using NC.Async.Extensions;
using NC.Blazor.Components.Abstractions;
using NC.Blazor.Navigation.Abstractions;
using NC.Collections;
using NC.Domain;
using NC.Exceptions;
using NC.Krud.Abstractions;
using NC.Krud.Blazor.Components.Abstractions;
using NC.Krud.Models;

namespace NC.Krud.Blazor.Components;

public class KrudListBehind<T, TModel, TShell> : NStatefulComponent
    where T : Entity
    where TModel : IKrudModel<T>, IKrudFormModel, new()
    where TShell : KrudShell<TModel>
{
    Type? _aggregateType;
    List<T> _entities = [];

    [Inject]
    ICrumbsNavigator Navigator { get; set; } = default!;

    [Inject]
    KrudDialogService<TModel, TShell> KrudDialogs { get; set; } = default!;

    [Inject]
    IEnumerable<IKrudNodeSetter> ParentContexts { get; set; } = default!;

    [Inject]
    IKrudListBehind<T> Service { get; set; } = default!;

    bool EffectiveAllowCreate => ReadOnly.HasValue ? !ReadOnly.Value : AllowCreate;
    bool EffectiveAllowView => ReadOnly.HasValue ? ReadOnly.Value : AllowView;
    bool EffectiveAllowUpdate => ReadOnly.HasValue ? !ReadOnly.Value : AllowUpdate;
    bool EffectiveAllowDelete => ReadOnly.HasValue ? !ReadOnly.Value : AllowDelete;

    protected IReadOnlyList<T> Entities => _entities.AsReadOnly();
    protected Func<Task>? CreateAction => EffectiveAllowCreate ? CreateSafe : null;
    protected Func<T, Task>? ViewAction => EffectiveAllowView ? ViewSafe : null;
    protected Func<T, Task>? UpdateAction => EffectiveAllowUpdate ? UpdateSafe : null;
    protected Func<T, Task>? DeleteAction => EffectiveAllowDelete ? DeleteSafe : null;

    [Parameter, EditorRequired]
    public string Name { get; set; } = default!;

    [Parameter]
    public string UpdateRoute { get; set; } = default!;

    [Parameter]
    public Func<T, string>? ViewRouteFactory { get; set; }

    [Parameter]
    public bool? ReadOnly { get; set; }

    [Parameter]
    public bool AllowCreate { get; set; }

    [Parameter]
    public bool AllowView { get; set; }

    [Parameter]
    public bool AllowUpdate { get; set; }

    [Parameter]
    public bool AllowDelete { get; set; }

    [Parameter]
    public bool NoScroll { get; set; }

    [Parameter]
    public RenderFragment<T>? CustomAction1 { get; set; }

    [Parameter]
    public RenderFragment<T>? CustomAction2 { get; set; }

    [Parameter]
    public Func<T, bool>? CanUpdate { get; set; }

    [Parameter]
    public Func<T, bool>? CanView { get; set; }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _entities = await Service.ReadMany().ToList();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected override void OnParametersSet()
    {
        if (UpdateRoute == null)
        {
            var aggregate = (_aggregateType ??= typeof(T)).Name.ToLower();
            UpdateRoute = $"/{aggregate}-krud-update-route";
        }
    }

    protected async Task CreateSafe()
    {
        var model = await KrudDialogs.ShowCreateForm();
        if (model == null)
        {
            return;
        }
        _entities.Add(MapEntity(model));
    }

    protected Task UpdateSafe(T entity)
    {
        SetKrudNodeValue(entity);
        var model = CreateModel(entity);
        Navigator.NavigateTo(UpdateRoute, new KrudFormRouteParameter<TModel>(model, false));
        _entities.Update(entity, NCollectionAction.AddOrUpdate);
        return Task.CompletedTask;
    }

    protected Task ViewSafe(T entity)
    {
        if (ViewRouteFactory != null)
        {
            Navigator.NavigateTo(ViewRouteFactory(entity));
            return Task.CompletedTask;
        }

        SetKrudNodeValue(entity);
        var model = CreateModel(entity);
        Navigator.NavigateTo(UpdateRoute, new KrudFormRouteParameter<TModel>(model, true));
        return Task.CompletedTask;
    }

    protected async Task DeleteSafe(T entity)
    {
        try
        {
            var impact = await Service.PreviewDelete(entity);
            if (impact.HasUsages)
            {
                if (!await KrudDialogs.ShowCascadingDeleteConfirmation(impact))
                {
                    return;
                }
                await Service.DeleteCascade(entity);
            }
            else
            {
                if (!await KrudDialogs.ShowDeleteConfirmation(entity.ToString()))
                {
                    return;
                }
                await Service.Delete(entity);
            }

            // Removed only once the store has confirmed the delete: a failed delete leaves the row in place.
            _entities.Remove(entity);
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected bool SearchEntity(T entity, string term)
    {
        return entity.ToString().Contains(term, StringComparison.InvariantCultureIgnoreCase);
    }

    void SetKrudNodeValue(T entity)
    {
        foreach (var context in ParentContexts)
        {
            context.SetParent(entity);
        }
    }

    TModel CreateModel(T entity)
    {
        var model = new TModel();
        model.MapFrom(entity);
        return model;
    }

    T MapEntity(TModel model)
    {
        return model.MapToEntity();
    }
}
