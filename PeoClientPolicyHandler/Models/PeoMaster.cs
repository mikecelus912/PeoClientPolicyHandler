using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PeoClientPolicyHandler.Models
{
    /// <summary>
    /// Represents the PEO master policy record.
    /// One record per PEO master policy. rules = Employee Leasing Type Code.
    /// </summary>
    [Table("PEO_MASTER")]
    public class PeoMaster
    {
        [Key]
        [Column("peo_id")]
        public int PeoId { get; set; }

        [Column("master_policy")]
        [MaxLength(20)]
        public string MasterPolicy { get; set; } = string.Empty;

        [Column("description")]
        [MaxLength(200)]
        public string Description { get; set; } = string.Empty;

        /// <summary>Employee Leasing Policy Type Code (1-8) for the master.</summary>
        [Column("rules")]
        public byte Rules { get; set; }

        [Column("chain_id")]
        [MaxLength(20)]
        public string? ChainId { get; set; }

        // Navigation
        public ICollection<PeoDetail> Details { get; set; } = new List<PeoDetail>();
    }
}
