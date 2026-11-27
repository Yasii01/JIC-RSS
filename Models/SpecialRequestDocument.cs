
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using JicRss.Models.Concerns;

namespace JicRss.Models;

[Table("special_request_documents")]
public class SpecialRequestDocument : ErdTable
{
    
    public const int MAX_BYTES = 5242880;
    public static readonly string[] TYPES = { "pdf", "jpg", "jpeg", "png" };

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("doc_id")] public int DocId { get; set; }
    [Column("doc_file_name")] public string DocFileName { get; set; } = "";
    [Column("doc_file_path")] public string DocFilePath { get; set; } = "";
    [Column("doc_file_type")] public string DocFileType { get; set; } = "";
    
    [Column("doc_file_size")] public int DocFileSize { get; set; }
    
    [Column("doc_upload_date", TypeName = "datetime2(0)")] public DateTime DocUploadDate { get; set; }
    [Column("sreq_id")] public int SreqId { get; set; }

    
    
    public SpecialRequest? Request { get; set; }

    
    [NotMapped]
    public string SizeLabel
    {
        get
        {
            var b = DocFileSize;
            return b >= 1048576
                ? (b / 1048576.0).ToString("N1", CultureInfo.InvariantCulture) + " MB"
                : Math.Max(1, (int)Math.Round(b / 1024.0, MidpointRounding.AwayFromZero)) + " KB";
        }
    }
}
