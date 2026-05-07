using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PeoClientPolicyHandler.Models
{
    /// <summary>
    /// Audit record written every time the Employee Leasing Policy Type Code
    /// is changed on a policy. Both the old and new values are stored along with
    /// a mandatory reason and the acting user, mirroring the mgnotrans pattern
    /// used in the real IIS system.
    /// </summary>
    [Table("LEASING_CODE_TRANSACTIONS")]
    public class LeasingCodeTransaction
    {
        [Key]
        [Column("transaction_id")]
        public int TransactionId { get; set; }

        [Column("policy_number")]
        [MaxLength(20)]
        public string PolicyNumber { get; set; } = string.Empty;

        /// <summary>
        /// "Single-PEO" – change on a single-policy PEO/Client (editable in UI).
        /// "PEO-Master"  – change propagated to PEO_MASTER.rules.
        /// "PEO-Client"  – change propagated to PEO_DETAIL.rules.
        /// </summary>
        [Column("change_source")]
        [MaxLength(20)]
        public string ChangeSource { get; set; } = string.Empty;

        [Column("old_code")]
        public byte? OldCode { get; set; }

        [Column("new_code")]
        public byte NewCode { get; set; }

        /// <summary>Mandatory reason/note entered by the user before saving.</summary>
        [Column("reason")]
        [MaxLength(500)]
        public string? Reason { get; set; }

        [Column("changed_by")]
        [MaxLength(100)]
        public string ChangedBy { get; set; } = "system";

        [Column("changed_dt")]
        public DateTime ChangedDt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Snapshot of the PEO role at the time of the change so history remains
        /// self-contained even if the policy structure changes later.
        /// </summary>
        [Column("peo_role_snapshot")]
        [MaxLength(20)]
        public string? PeoRoleSnapshot { get; set; }

        // Navigation
        [ForeignKey(nameof(PolicyNumber))]
        public Policy? Policy { get; set; }
    }
}