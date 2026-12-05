using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RepyPharma.Models.Analytics;
using RepyPharma.Services.Import;
using RepyPharma.Services.Interfaces;

namespace RepyPharma.Api;

[ApiController, Authorize(Policy = Access.ReadModules), Route("api/estoque")]
public sealed class StockController : ControllerBase
{
    [HttpGet("consumo")]
    public Task<ConsumptionOverview> Consumption([FromServices] IStockConsumptionQueryService query,
        [FromServices] TimeProvider clock, CancellationToken token, [FromQuery, StringLength(255)] string busca = "",
        [FromQuery, EnumDataType(typeof(ConsumptionRowFilter))] ConsumptionRowFilter filtro = ConsumptionRowFilter.All,
        [FromQuery, Range(1, int.MaxValue)] int pagina = 1) =>
        query.GetOverviewAsync(ReportCalendar.Today(clock), busca, filtro, pagina, token);
}
