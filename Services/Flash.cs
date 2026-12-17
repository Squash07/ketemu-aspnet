using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Ketemu.Services;

/// <summary>One-time message shown under the header after an action (stored in TempData).</summary>
public static class Flash
{
    public static void Ok(this ITempDataDictionary t, string message) => t["flash"] = "ok|" + message;

    public static void Error(this ITempDataDictionary t, string message) => t["flash"] = "error|" + message;
}
