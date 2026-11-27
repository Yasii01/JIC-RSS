
using System.ComponentModel.DataAnnotations;

namespace JicRss.ViewModels;









public abstract class FormRequest
{
    
    public virtual bool Authorize() => true;

    
    public virtual void Prepare() { }

    
    public virtual Dictionary<string, object?> Validated() => new();

    
    public object? Validated(string key) => Validated().TryGetValue(key, out var v) ? v : null;

    
    protected static T Service<T>(ValidationContext ctx) where T : notnull => (T)ctx.GetService(typeof(T))!;
}
