using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PeoClientPolicyHandler.Models
{
    /// <summary>
    /// Named Insured / Location rows from the wclocnam transaction table.
    /// loctype: "N" = Named Insured, "L" = Location, "P" = PEO/Client named insured.
    /// </summary>
    [Table("TRANSACTION_WCLOCNAM")]
    public class TransactionWclocnam
    {
        [Key]
        [Column("wclocnam_id")]
        public int WclocnamId { get; set; }

        [Column("policy_number")]
        [MaxLength(20)]
        public string PolicyNumber { get; set; } = string.Empty;

        /// <summary>"N" = Named Insured, "L" = Location, "P" = PEO/Client Named Insured</summary>
        [Column("loc_type")]
        [MaxLength(1)]
        public string LocType { get; set; } = string.Empty;

        [Column("loc")]
        [MaxLength(3)]
        public string Loc { get; set; } = string.Empty;

        /// <summary>Composite key e.g. "001N", "001L"</summary>
        [Column("loctypenum")]
        [MaxLength(10)]
        public string Loctypenum { get; set; } = string.Empty;

        [Column("insured_name")]
        [MaxLength(200)]
        public string InsuredName { get; set; } = string.Empty;

        // Navigation
        [ForeignKey(nameof(PolicyNumber))]
        public Policy? Policy { get; set; }

        public WclocnamPeoFlag? PeoFlag { get; set; }
    }
}
