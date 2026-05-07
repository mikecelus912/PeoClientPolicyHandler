using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PeoClientPolicyHandler.Models
{
    /// <summary>
    /// Stores the PEO_Name_Type ("P" = PEO, "C" = Client) for Named Insureds
    /// on single-policy PEO/Client structures (i.e. policies NOT in PEO_DETAIL).
    /// Keyed by policy_number + loctypenum, matching TRANSACTION_WCLOCNAM.
    /// </summary>
    [Table("WCLOCNAM_PEO_FLAGS")]
    public class WclocnamPeoFlag
    {
        [Key]
        [Column("peo_flag_id")]
        public int PeoFlagId { get; set; }

        [Column("policy_number")]
        [MaxLength(20)]
        public string PolicyNumber { get; set; } = string.Empty;

        [Column("loctypenum")]
        [MaxLength(10)]
        public string Loctypenum { get; set; } = string.Empty;

        /// <summary>"P" = PEO, "C" = Client</summary>
        [Column("peo_name_type")]
        [MaxLength(1)]
        public string PeoNameType { get; set; } = string.Empty;

        [Column("created_by")]
        [MaxLength(50)]
        public string CreatedBy { get; set; } = "system";

        [Column("created_dt")]
        public DateTime CreatedDt { get; set; } = DateTime.UtcNow;

        [Column("updated_by")]
        [MaxLength(50)]
        public string? UpdatedBy { get; set; }

        [Column("updated_dt")]
        public DateTime? UpdatedDt { get; set; }

        // Navigation
        [ForeignKey($"{nameof(PolicyNumber)},{nameof(Loctypenum)}")]
        public TransactionWclocnam? Wclocnam { get; set; }
    }
}
