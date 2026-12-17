using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Ketemu.Services;

/// <summary>A rule in a service was broken: 403 (not yours) or 409 (not allowed in this state).</summary>
public class ServiceException : Exception
{
    private ServiceException(int status, string message) : base(message)
    {
        Status = status;
    }

    public int Status { get; }

    public static ServiceException Forbidden(string message) => new(StatusCodes.Status403Forbidden, message);

    public static ServiceException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}

/// <summary>The thing asked for does not exist; shown as the 404 page.</summary>
public class NotFoundException : Exception
{
}

/// <summary>Turns a ServiceException into the 403 page, or into an error message on the page the user came from.</summary>
public class ServiceExceptionFilter : IExceptionFilter
{
    private readonly ITempDataDictionaryFactory _tempData;

    public ServiceExceptionFilter(ITempDataDictionaryFactory tempData)
    {
        _tempData = tempData;
    }

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is NotFoundException)
        {
            context.Result = new StatusCodeResult(StatusCodes.Status404NotFound);
            context.ExceptionHandled = true;
            return;
        }
        if (context.Exception is not ServiceException e) return;
        if (e.Status == StatusCodes.Status403Forbidden)
        {
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
        }
        else
        {
            _tempData.GetTempData(context.HttpContext).Error(e.Message);
            var back = context.HttpContext.Request.Headers.Referer.ToString();
            context.Result = new RedirectResult(Uri.TryCreate(back, UriKind.Absolute, out var u) && u.Host == context.HttpContext.Request.Host.Host
                ? u.PathAndQuery
                : "/");
        }
        context.ExceptionHandled = true;
    }
}
