
using JicRss.Support.Services;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.Staff;


public class DocumentController : StaffController
{
    
    [HttpGet("staff/documents/{doc:int}", Name = "staff.documents.show")]
    public async Task<IActionResult> Invoke(int doc, [FromServices] IWebHostEnvironment env)
    {
        var d = await Db.SpecialRequestDocuments.Include(x => x.Request).ThenInclude(r => r!.Student)
            .FirstOrDefaultAsync(x => x.DocId == doc) ?? throw Abort(404);   
        AbortUnless(d.Request!.Student!.DeptId == (await Me()).DeptIdValue, 404);
        var path = Path.Combine(env.WebRootPath, "storage", RequestService.DiskPath(d));
        AbortUnless(System.IO.File.Exists(path), 404, "This document is not available on the server.");

        return PhysicalFile(path, d.DocFileType == "pdf" ? "application/pdf" : "image/" + d.DocFileType.Replace("jpg", "jpeg"));   
    }
}
