using Ketemu.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Error pages for 400, 403, 404, 413 and 500 (R24).</summary>
[IgnoreAntiforgeryToken]
public class ErrorController : Controller
{
    [Route("error/{code:int}")]
    public IActionResult Show(int code)
    {
        var view = code switch
        {
            400 or 403 or 404 => code.ToString(),
            413 => "400",
            >= 500 => "500",
            _ => "404",
        };
        Response.StatusCode = code is >= 400 and < 600 ? code : 404;
        return View(view, new ErrorViewModel { Code = code });
    }
}
