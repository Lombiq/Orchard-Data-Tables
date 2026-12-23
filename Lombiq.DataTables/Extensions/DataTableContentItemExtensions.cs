using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Diagnostics.CodeAnalysis;

namespace OrchardCore.ContentManagement;

public static class DataTableContentItemExtensions
{
    public static string? CreateEditLink(
        this ContentItem contentItem,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        string? bootstrapTabType = null) =>
        CreateEditLink(contentItem.ContentItemId, linkGenerator, httpContext, bootstrapTabType);

    public static string? CreateEditLink(
        string contentItemId,
        LinkGenerator linkGenerator,
        HttpContext? httpContext,
        string? bootstrapTabType = null) =>
        httpContext == null ? null : linkGenerator.GetUriByAction(
            httpContext,
            "Edit",
            "Admin",
            new
            {
                area = "OrchardCore.Contents",
                contentItemId,
                bootstraptab = GetBootstrapTab(contentItemId, bootstrapTabType),
            });

    [return: NotNullIfNotNull(nameof(bootstrapTabType))]
    private static string? GetBootstrapTab(string contentItemId, string? bootstrapTabType) =>
        bootstrapTabType == null
            ? null
            : $"tab-{bootstrapTabType}-{contentItemId}";
}
