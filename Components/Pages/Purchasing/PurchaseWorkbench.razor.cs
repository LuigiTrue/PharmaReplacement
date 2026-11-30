using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop;
using RepyPharma.Domain.Entities;
using RepyPharma.Infrastructure.Identity;
using RepyPharma.Models.Purchasing;
using RepyPharma.Services.Interfaces;

namespace RepyPharma.Components.Pages.Purchasing;

public partial class PurchaseWorkbench
{
    [Parameter] public Guid? SelectedId { get; set; }
    [Parameter] public EventCallback OnChanged { get; set; }
    [Parameter] public EventCallback OnBack { get; set; }

    private static readonly CultureInfo Br = CultureInfo.GetCultureInfo("pt-BR");
    private PurchaseRequest _draft = new() { Id = Guid.NewGuid() };
    private RequestView? _view;
    private Coverage? _stagePolicy;
    [Inject] private IJSRuntime JS { get; set; } = null!;
    private int? _expandedItem;
    private int? _itemToFocus;
    private Guid? _loaded;
    private string _actor = "", _search = "", _catalogSearch = "";
    private string? _error;
    private int _section = -2, _unclassified, _classification, _page;
    private bool _canEdit, _busy;
    private readonly Dictionary<int, decimal?> _edits = new();
    private int _pendingItem;
    private int? _reviewItem;
    private string _pendingSearch = "";
    private bool CurrentProjection => _view!.CurrentProjection;
    private bool InvalidQuantity => _edits.Values.Any(q => q is null or < 0);
    private IEnumerable<PurchaseLine> Pending => _view!.Lines.Where(l => l.Suggested == null && _view.Header.Stages.Any(s => s.Section == l.Section && s.Generated.HasValue));
    private IEnumerable<PurchaseLine> ReviewableLines => Editable
        ? Pending.Concat(_view!.Lines.Where(l => l.Suggested > 0))
        : Pending;
    private decimal? Quantity(PurchaseLine line) => _edits.GetValueOrDefault(line.ItemId, line.Approved);
    private void EditQuantity(PurchaseLine line, ChangeEventArgs e)
    {
        var valid = decimal.TryParse(e.Value?.ToString(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var quantity);
        if (valid && quantity == line.Approved) _edits.Remove(line.ItemId);
        else _edits[line.ItemId] = valid ? quantity : null;
    }
    private string StageSafety { get => _stagePolicy!.Percent ? "percent" : "days"; set => _stagePolicy!.Percent = value == "percent"; }
    private bool Editable => _canEdit && _view?.Header.Complete == false;
    private List<PurchaseLine> Unclassified => _view!.Lines.Where(l => l.Section < 0).ToList();
    private List<PurchaseLine> FilteredLines => _view!.Lines.Where(l => (_view.Header.Complete ? l.Approved > 0 : l.Suggested > 0) && (_section == -2 || l.Section == _section) &&
        (l.Name.Contains(_search.Trim(), StringComparison.CurrentCultureIgnoreCase) ||
         l.Code.Contains(_search.Trim(), StringComparison.OrdinalIgnoreCase))).ToList();
    private int Pages => Math.Max(1, (FilteredLines.Count + 39) / 40);
    private IEnumerable<PurchaseLine> PageLines => FilteredLines.Skip(_page * 40).Take(40);
    private void ResetPage() { _page = 0; _expandedItem = null; }
    private void ChangePage(int page) { _page = page; _expandedItem = null; }
    private void ToggleItem(int item, bool focusPanel = true)
    {
        _expandedItem = _expandedItem == item ? null : item;
        _itemToFocus = focusPanel ? _expandedItem : null;
    }

    private async Task FocusPanelAsync(int item, ElementReference panel)
    {
        if (_expandedItem != item || _itemToFocus != item) return;
        _itemToFocus = null;
        try
        {
            await using var module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/purchase-analysis-focus.js");
            if (_expandedItem == item) await module.InvokeVoidAsync("focusPanel", panel);
        }
        catch (JSDisconnectedException) { }
    }
    private static string Status(PurchaseLine line) => line.Recheck ? "Ajuste requer conferência" :
        line.Reason != null ? (line.Approved == 0 ? "Excluído" : "Ajustado") :
        line.Suggested == null ? "Conferência pendente" :
        line.Shortage.HasValue ? "Risco de ruptura" :
        line.Suggested > 0 ? "Compra sugerida" : "Sem necessidade";
    private static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", Br);
    private static string Num(decimal? n) => n?.ToString("#,##0.######", Br) ?? "—";
    private static string Money(decimal? n) => n?.ToString("C2", Br) ?? "Indisponível";

    private string Total(IEnumerable<PurchaseLine> source)
    {
        var selected = source.Where(l => Quantity(l) > 0).ToList();
        var missing = selected.Count(l => !l.Price.HasValue);
        if (missing > 0 && missing == selected.Count) return "Sem preço disponível";
        var amount = selected.Sum(l => (Quantity(l) * l.Price).GetValueOrDefault());
        return Money(amount) + (missing > 0 ? $" · parcial ({missing} sem preço)" : "");
    }

    protected override async Task OnInitializedAsync()
    {
        var user = (await Auth.GetAuthenticationStateAsync()).User;
        _actor = user.Identity?.Name ?? "";
        _canEdit = user.IsInRole(AuthRoles.Admin) || user.IsInRole(AuthRoles.Farmacia) || user.IsInRole(AuthRoles.Almoxarifado);
        _draft.Owner = _actor;
        _draft.Reference = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(Clock.GetUtcNow(), "America/Sao_Paulo").DateTime);
        if (SelectedId.HasValue) await OpenAsync(SelectedId.Value);
    }

    protected override async Task OnParametersSetAsync()
    {
        if (SelectedId.HasValue && SelectedId != _loaded) await OpenAsync(SelectedId.Value);
    }

    private Task OpenAsync(Guid id) => RunAsync(async () =>
    {
        _view = await Service.OpenAsync(id);
        _loaded = id;
    });

    private async Task RunAsync(Func<Task> action, string? message = null)
    {
        if (_busy || Loading.IsProcessing) return;
        using var operation = message == null ? null : Loading.TryBegin(message);
        if (message != null && operation == null) return;
        _busy = true;
        _error = null;
        try
        {
            if (operation != null) { await InvokeAsync(StateHasChanged); await Task.Yield(); }
            await action();
        }
        catch (InvalidOperationException e) when (e.GetType() == typeof(InvalidOperationException))
        {
            _error = e.Message;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Logger.LogWarning(ex, "Pedido atualizado em outra sessão.");
            _error = "O pedido foi alterado em outra sessão. Volte ao acompanhamento e abra novamente.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao processar pedido {RequestId}", _view?.Header.Id);
            _error = "Não foi possível concluir. O último estado salvo pode ser aberto no acompanhamento.";
        }
        finally { _busy = false; }
    }

    private Task CreateAsync() => RunAsync(async () =>
    {
        if (!_canEdit) return;
        var policies = Sections.Names.Select(_ => new Coverage()).ToArray();
        await Service.CreateAsync(_draft, policies);
        _view = await Service.OpenAsync(_draft.Id);
        _loaded = _draft.Id;
        await GenerateStagesAsync();
        await OnChanged.InvokeAsync();
    }, "Gerando pedido de compras...");

    private Task GenerateAsync() => RunAsync(async () =>
    {
        if (!Editable) return;
        await SaveReviewAsync(false);
        await GenerateStagesAsync();
        SelectSection();
        await OnChanged.InvokeAsync();
    }, "Recalculando pedido de compras...");

    private async Task GenerateStagesAsync()
    {
        for (var i = 0; i < Sections.Names.Length; i++)
        {
            var policy = JsonSerializer.Deserialize<Coverage>(_view!.Header.Stages.Single(s => s.Section == i).Policy)!;
            await Service.GenerateAsync(_view.Header.Id, _view.Header.Version, i, policy);
            _view = await Service.OpenAsync(_view.Header.Id);
        }
    }

    private void SelectSection()
    {
        ResetPage();
        _stagePolicy = _section >= 0
            ? JsonSerializer.Deserialize<Coverage>(_view!.Header.Stages.Single(s => s.Section == _section).Policy)
            : null;
    }

    private Task GenerateSectionAsync() => RunAsync(async () =>
    {
        if (!Editable || _stagePolicy == null || _section < 0) return;
        await SaveReviewAsync(false);
        await Service.GenerateAsync(_view!.Header.Id, _view.Header.Version, _section, _stagePolicy);
        _view = await Service.OpenAsync(_view.Header.Id);
        SelectSection();
        await OnChanged.InvokeAsync();
    }, "Recalculando categoria...");

    private async Task SaveReviewAsync(bool approve)
    {
        if (!Editable || (!approve && _edits.Count == 0)) return;
        if (InvalidQuantity) throw new InvalidOperationException("Informe uma quantidade igual ou maior que zero nos campos destacados.");
        await Service.SaveReviewAsync(_view!.Header.Id, _view.Header.Version,
            _edits.ToDictionary(p => p.Key, p => p.Value!.Value), approve);
        _edits.Clear();
        _view = await Service.OpenAsync(_view.Header.Id);
        await OnChanged.InvokeAsync();
    }

    private Task SaveDraftAsync() => RunAsync(() => SaveReviewAsync(false));
    private Task ApproveAsync() => RunAsync(() => SaveReviewAsync(true), "Aprovando pedido de compras...");
    public async Task<bool> SaveBeforeLeavingAsync()
    {
        if (_busy) return false;
        if (_edits.Count > 0) await SaveDraftAsync();
        return _edits.Count == 0;
    }
    private async Task BackAsync()
    {
        if (await SaveBeforeLeavingAsync()) await OnBack.InvokeAsync();
    }

    private Task ClassifyAsync() => RunAsync(async () =>
    {
        if (!Editable) return;
        await SaveReviewAsync(false);
        await Service.ClassifyAsync(_view!.Header.Id, _view.Header.Version, _unclassified, _classification);
        _unclassified = 0;
        _view = await Service.OpenAsync(_view.Header.Id);
        await OnChanged.InvokeAsync();
    });

    private Task VerifyAsync(int item, BuyerEvidence evidence) => RunAsync(async () =>
    {
        if (!Editable) return;
        await SaveReviewAsync(false);
        await Service.VerifyAsync(_view!.Header.Id, _view.Header.Version, item, evidence, _actor);
        _view = await Service.OpenAsync(_view.Header.Id);
        await OnChanged.InvokeAsync();
    }, "Atualizando a análise do item...");

    private Task AdjustAsync(int item, (decimal Quantity, string Reason) decision) => RunAsync(async () =>
    {
        if (!Editable) return;
        await SaveReviewAsync(false);
        await Service.AdjustAsync(_view!.Header.Id, _view.Header.Version, item, decision.Quantity, decision.Reason);
        _view = await Service.OpenAsync(_view.Header.Id);
        await OnChanged.InvokeAsync();
    });
}
