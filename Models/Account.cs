
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using JicRss.Models.Concerns;

namespace JicRss.Models;







public abstract class Account : ErdTable
{
    
    

    
    [NotMapped, JsonIgnore] public abstract string Role { get; }

    
    [NotMapped, JsonIgnore] public abstract string Prefix { get; }

    
    [NotMapped, JsonIgnore] public abstract string HistoryRole { get; }

    
    

    
    [NotMapped, JsonIgnore] public abstract string Fname { get; set; }
    [NotMapped, JsonIgnore] public abstract string Lname { get; set; }
    [NotMapped, JsonIgnore] public abstract string EmailValue { get; set; }
    
    [NotMapped, JsonIgnore] public abstract string PasswordHash { get; set; }
    [NotMapped, JsonIgnore] public abstract string Phone { get; set; }
    [NotMapped, JsonIgnore] public abstract bool IsActiveValue { get; set; }
    
    [NotMapped, JsonIgnore] public abstract string StaffId { get; set; }
    
    [NotMapped, JsonIgnore] public abstract int Key { get; }
    
    [NotMapped, JsonIgnore] public virtual int? DeptIdValue { get => null; set { } }

    
    public string[] GetHidden() => new[] { Prefix + "_password" };

    
    public string GetAuthPassword() => PasswordHash;

    
    [NotMapped] public string FullName => Fname + " " + Lname;

    
    [NotMapped] public string FirstName => Fname;

    
    [NotMapped]
    public string Initials =>
        (Substr(Fname, 0, 1) + Substr(Lname, 0, 1)).ToUpperInvariant();

    
    [NotMapped] public string Email => EmailValue;

    
    public bool IsActive() => IsActiveValue;

    
    public static string EmailColumn(string prefix) => prefix + "_email";

    private static string Substr(string s, int start, int len) =>
        string.IsNullOrEmpty(s) ? "" : s.Substring(start, Math.Min(len, s.Length - start));
}
