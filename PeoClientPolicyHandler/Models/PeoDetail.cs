using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PeoClientPolicyHandler.Models
{
    /// <summary>
    /// Represents a master/client relationship.
    /// Each row links a client policy to its PEO master.
    /// rules = Employee Leasing Type Code for this client.
    /// </summary>
    [Table("PEO_DETAIL")]
    public class PeoDetail
    {
        [Key]
        [Column("peo_detail_id")]
        public int PeoDetailId { get; set; }

        [Column("peo_id")]
        public int PeoId { get; set; }

        [Column("master_policy")]
        [MaxLength(20)]
        public string MasterPolicy { get; set; } = string.Empty;

        [Column("client_policy")]
        [MaxLength(20)]
        public string ClientPolicy { get; set; } = string.Empty;

        /// <summary>Employee Leasing Policy Type Code (1-8) for this client policy.</summary>
        [Column("rules")]
        public byte Rules { get; set; }

        [Column("chain_id")]
        [MaxLength(20)]
        public string? ChainId { get; set; }

        // Navigation
        [ForeignKey(nameof(PeoId))]
        public PeoMaster? PeoMaster { get; set; }
    }
}
