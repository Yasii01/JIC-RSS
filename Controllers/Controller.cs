
using JicRss.Data;
using JicRss.Models;
using JicRss.Support;
using JicRss.Support.Exceptions;
using JicRss.Support.Services;
using JicRss.ViewModels;
using Microsoft.Extensions.Options;

namespace JicRss.Controllers;






public abstract class Controller : Microsoft.AspNetCore.Mvc.Controller
{
    private AppDbContext? _db;
    private JicRssOptions? _options;

    
    protected AppDbContext Db => _db ??= HttpContext.RequestServices.GetRequiredService<AppDbContext>();

    
    protected JicRssOptions Config => _options ??= HttpContext.RequestServices.GetRequiredService<IOptions<JicRssOptions>>().Value;

    
    protected Task<Account?> CurrentAccountAsync() => CurrentUser.UserAsync(HttpContext, Db);

    

    
    protected ViewResult ViewOf(string name, Props? data = null) => View(name, data ?? new Props());

    
    protected IActionResult Back()
    {
        var referer = Request.Headers.Referer.ToString();
        return Redirect(string.IsNullOrEmpty(referer) ? "/" : referer);
    }

    
    protected IActionResult RedirectToNamed(string route, object? values = null) => RedirectToRoute(route, values);

    
    protected void With(string key, object? value) => TempData.Put(key, value);

    
    protected IActionResult BackWithErrors(IDictionary<string, string[]>? errors = null, bool withInput = true)
    {
        if (errors == null) TempData.PutErrors(ModelState); else TempData.PutErrors(errors);
        if (withInput) PutOldInput();
        return Back();
    }

    
    protected IActionResult RedirectWithErrors(string route, object? values, IDictionary<string, string[]> errors)
    {
        TempData.PutErrors(errors);
        return RedirectToRoute(route, values);
    }

    
    protected void PutOldInput(params string[] only)
    {
        if (!Request.HasFormContentType) return;
        TempData.PutOld(Request.Form
            .Where(kv => !Handler.DontFlash.Contains(kv.Key) && (only.Length == 0 || only.Contains(kv.Key)))
            .ToDictionary(kv => kv.Key, kv => (string?)kv.Value.ToString()));
    }

    

    
    
    
    
    protected bool ValidateForm(FormRequest form)
    {
        if (!form.Authorize()) throw new HttpException(403);
        ModelState.Clear();
        form.Prepare();
        TryValidateModel(form);
        return ModelState.IsValid;
    }

    

    
    protected static HttpException Abort(int code, string? message = null) => new(code, message);

    
    protected static void AbortIf(bool condition, int code, string? message = null)
    {
        if (condition) throw new HttpException(code, message);
    }

    
    protected static void AbortUnless(bool condition, int code, string? message = null)
    {
        if (!condition) throw new HttpException(code, message);
    }
}
