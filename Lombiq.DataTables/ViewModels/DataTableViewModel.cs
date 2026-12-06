using Lombiq.DataTables.Services;
using OrchardCore.DisplayManagement;
using System.Collections.Generic;

namespace Lombiq.DataTables.ViewModels;

public class DataTableViewModel
{
    public required DataTableDefinitionViewModel Definition { get; set; }
    public required IDataTableDataProvider Provider { get; set; }

    public required IEnumerable<IShape> BeforeTable { get; set; }
    public required IEnumerable<IShape> AfterTable { get; set; }
}
