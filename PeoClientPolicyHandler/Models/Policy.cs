using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PeoClientPolicyHandler.Models
{
    [Table("POLICY")]
    public class Policy
    {
        [Key]
        [Column("policy_number")]
        [MaxLength(20)]
        public string PolicyNumber { get; set; } = string.Empty;

        [Column("policy_holder")]
        [MaxLength(100)]
        public string PolicyHolder { get; set; } = string.Empty;

        [Column("line_of_business")]
        [MaxLength(10)]
        public string LineOfBusiness { get; set; } = string.Empty;

        /// <summary>
        /// Employee Leasing Policy Type Code (1-8). 
        /// Authoritative for single-policy PEO/Client structures (not in PEO_DETAIL).
        /// Read-only display when PEO_MASTER/PEO_DETAIL manages it.
        /// </summary>
        [Column("emp_leasing_type_code")]
        public byte? EmpLeasingTypeCode { get; set; }

        [Column("eff_date")]
        public DateTime EffDate { get; set; }

        [Column("exp_date")]
        public DateTime ExpDate { get; set; }

        // Navigation
        public ICollection<TransactionWclocnam> Wclocnams { get; set; } = new List<TransactionWclocnam>();
    }
}
