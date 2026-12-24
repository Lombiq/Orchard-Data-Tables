using Lombiq.DataTables.Models;
using Lombiq.DataTables.Services;
using Lombiq.HelpfulLibraries.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;

namespace Lombiq.DataTables.Controllers.Api;

public sealed class RowsController : Controller
{
    private readonly IEnumerable<IDataTableDataProvider> _dataTableDataProviderAccessor;
    private readonly Dictionary<string, IDataTableExportService> _exportServices;
    private readonly IAuthorizationService _authorizationService;
    private readonly IStringLocalizer T;

    public RowsController(
        IEnumerable<IDataTableDataProvider> dataTableDataProviderAccessor,
        IEnumerable<IDataTableExportService> exportServices,
        IAuthorizationService authorizationService,
        IStringLocalizer<RowsController> stringLocalizer)
    {
        _dataTableDataProviderAccessor = dataTableDataProviderAccessor;
        _exportServices = exportServices.ToDictionary(x => x.Name);
        _authorizationService = authorizationService;
        T = stringLocalizer;
    }

    /// <summary>
    /// Gets the current table view's rows.
    /// </summary>
    /// <param name="request">The request to fulfill serialized as JSON.</param>
    /// <returns>The response for this API call.</returns>
    /// <remarks>
    ///   <list type="bullet">
    ///
    ///     <item>
    ///       <description>
    ///         ASP.Net Core seems to have trouble with binding array properties in the object, so for reliability
    ///         the input is serialized into JSON.
    ///       </description>
    ///     </item>
    ///     <item>
    ///       <description>
    ///         <see cref="IgnoreAntiforgeryTokenAttribute"/> is used because of reported unwanted
    ///         <see cref="Microsoft.AspNetCore.Antiforgery.AntiforgeryValidationException"/>s.
    ///       </description>
    ///     </item>
    ///   </list>
    /// </remarks>
    [SuppressMessage(
        "Security",
        "S4502:CSRF protections should not be disabled",
        Justification = "This read-only GET action still checks the caller's authorization before retrieving rows.")]
    [IgnoreAntiforgeryToken]
    [HttpGet]
    public async Task<ActionResult<DataTableDataResponse>> Get([FromJsonQueryString(Name = "requestJson")] DataTableDataRequest request)
    {
        if (request == null) return BadRequest();
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var dataProvider = _dataTableDataProviderAccessor.GetDataProvider(request.DataProvider);
        if (dataProvider == null)
        {
            var errorText = T["The given data provider name is invalid."].Value;
            return BadRequest(DataTableDataResponse.ErrorResult(errorText));
        }

        if (request.Length == 0)
        {
            return BadRequest(DataTableDataResponse.ErrorResult(T["Length can't be 0."].Value));
        }

        if (!await dataProvider.AuthorizeAsync(_authorizationService, User))
        {
            return DataTableDataResponse.ErrorResult(T["Unauthorized!"]);
        }

        var response = await dataProvider.GetRowsAsync(request);

        // This property identifies the request for the jQuery.DataTables plugin. This needs to be parsed and sent back
        // in order to prevent Cross Site Scripting (XSS) attack.
        // See: https://datatables.net/manual/server-side
        response.Draw = request.Draw;

        return response;
    }

    public async Task<ActionResult<DataTableDataResponse>> Export(
        [FromJsonQueryString(Name = "requestJson")] DataTableDataRequest request,
        string name = null,
        bool exportAll = true)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        if (exportAll)
        {
            request.Start = 0;
            request.Length = 999_999; // One for the header, Excel can take a million rows.
        }

        if (string.IsNullOrWhiteSpace(name)) name = _exportServices.Keys.First();

        var dataProvider = _dataTableDataProviderAccessor.GetDataProvider(request.DataProvider);
        var stream = await _exportServices[name].ExportAsync(dataProvider, request);

        return new FileStreamResult(stream, _exportServices[name].ContentType)
        {
            FileDownloadName = _exportServices[name].DefaultFileName,
        };
    }
}
